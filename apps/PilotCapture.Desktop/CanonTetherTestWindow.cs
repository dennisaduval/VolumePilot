using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using PilotCapture.Application.Capture;
using PilotCapture.Infrastructure.Camera;

namespace PilotCapture.Desktop;

// Isolated hardware acceptance surface. It never assigns photos to operational jobs.
public sealed class CanonTetherTestWindow : Window
{
    private readonly TextBox _dll = new() { IsReadOnly = true };
    private readonly ComboBox _source = new() { ItemsSource = new[] { "Canon USB camera", "Folder of images" }, SelectedIndex = 0 };
    private readonly string _sdkPath = Path.Combine(AppContext.BaseDirectory, "runtimes", "canon", "win-x64", "EDSDK.dll");
    private FolderPreviewSource? _folderSource;
    private bool _scanningFolder;
    private DateTime _nextFolderScan;
    private readonly System.Collections.Concurrent.ConcurrentQueue<string> _images = new();
    private readonly ComboBox _cameras = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Button _browse = new() { Content = "Choose image folder…", IsVisible = false };
    private readonly Button _discover = new() { Content = "Discover cameras" };
    private readonly Button _connect = new() { Content = "Connect" };
    private readonly Button _disconnect = new() { Content = "Disconnect", IsEnabled = false };
    private readonly Button _capture = new() { Content = "Take test photo", IsEnabled = false };
    private readonly TextBlock _status = new() { Text = "Not connected", TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private readonly TextBox _log = new() { IsReadOnly = true, AcceptsReturn = true, Height = 110 };
    private readonly PortraitCropView _preview = new() { Zoom = 1, Center = new Point(0.5, 0.5) };
    private readonly TextBlock _destination = new() { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private readonly string _folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "VolumePilot", "PilotCapture", "CanonTetherTests", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..6]);
    private IReadOnlyList<CameraConnectionDevice> _devices = [];
    private CanonConnectionSdk? _sdk;
    private CameraConnectionHost? _host;
    private Bitmap? _bitmap;
    private bool _busy, _closing, _allowClose, _previewBusy, _sessionOpen;
    private int _received;
    private bool _reportedFailure;
    private int _sourceEpoch;
    public CanonTetherTestWindow()
    {
        Title = "Pilot Capture " + CaptureFlightDeck.BuildVersion + " | Camera or folder input";
        Width = 1050; Height = 850; MinWidth = 800; MinHeight = 650;
        var body = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,*,Auto,Auto"), Margin = new Thickness(20), RowSpacing = 10 };
        body.Children.Add(new TextBlock { Text = "Camera or folder · unassigned preview", FontSize = 22 });
        var explanation = new StackPanel { Spacing = 6 };
        explanation.Children.Add(new TextBlock { Text = "Choose Canon USB or a folder of JPEGs. Folder originals are read only. For Canon, close other tethering apps and use a memory card with JPEG capture. This test does not assign photos to a job.", TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        explanation.Children.Add(_source);
        body.Children.Add(explanation); Grid.SetRow(explanation, 1);
        var setup = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8 };
        setup.Children.Add(_dll); setup.Children.Add(_browse); Grid.SetColumn(_browse, 1); body.Children.Add(setup); Grid.SetRow(setup, 2);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (var button in new[] { _discover, _connect, _disconnect, _capture }) actions.Children.Add(button);
        var selection = new StackPanel { Spacing = 8 }; selection.Children.Add(_cameras); selection.Children.Add(actions);
        body.Children.Add(selection); Grid.SetRow(selection, 3);
        body.Children.Add(_preview); Grid.SetRow(_preview, 4);
        var state = new StackPanel { Spacing = 6 }; state.Children.Add(_status);
        _destination.Text = "Camera test photos: " + _folder; state.Children.Add(_destination);
        body.Children.Add(state); Grid.SetRow(state, 5);
        var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,420"), ColumnSpacing = 12 };
        footer.Children.Add(_log);
        var viewControls = CaptureFlightDeck.CreateViewControls(_preview); footer.Children.Add(viewControls); Grid.SetColumn(viewControls, 1);
        body.Children.Add(footer); Grid.SetRow(footer, 6); Content = body; CaptureFlightDeck.Wrap(this);
        _browse.Click += async (_, _) =>
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Choose image folder", AllowMultiple = false });
            if (folders.Count > 0 && folders[0].TryGetLocalPath() is { } path)
            { _sourceEpoch++; _received = 0; while (_images.TryDequeue(out _)) { } _dll.Text = path; _folderSource = new FolderPreviewSource(path); _status.Text = "Reading existing JPEGs and watching for new images."; }
        };
        _source.SelectionChanged += async (_, _) => await RunAsync(async () =>
        {
            await DisposeHostAsync(); _folderSource = null; _sourceEpoch++; _received = 0;
            _preview.Source = null; _bitmap?.Dispose(); _bitmap = null;
            while (_images.TryDequeue(out _)) { }
            _browse.IsVisible = _source.SelectedIndex == 1;
            _destination.IsVisible = _source.SelectedIndex == 0;
            _discover.IsVisible = _connect.IsVisible = _disconnect.IsVisible = _capture.IsVisible = _cameras.IsVisible = _source.SelectedIndex == 0;
            _dll.Text = _source.SelectedIndex == 0 ? (File.Exists(_sdkPath) ? "Canon camera support ready" : "Canon camera support unavailable; folder input is available.") : "Choose a folder to begin.";
        });
        _dll.Text = File.Exists(_sdkPath) ? "Canon camera support ready" : "Canon camera support unavailable; folder input is available.";
        _discover.Click += async (_, _) => await RunAsync(async () =>
        {
            await DisposeHostAsync();
            _reportedFailure = false;
            if (!File.Exists(_sdkPath) || !File.Exists(Path.Combine(Path.GetDirectoryName(_sdkPath)!, "EdsImage.dll")))
                throw new InvalidOperationException("Canon camera support is missing from this application package. Folder input remains available.");
            _sdk = new CanonConnectionSdk(_sdkPath) { TestDownloadFolder = _folder };
            _host = new CameraConnectionHost(_sdk);
            _devices = await _host.DiscoverAsync();
            _cameras.ItemsSource = _devices.Select(d => d.Model).ToArray(); _cameras.SelectedIndex = _devices.Count > 0 ? 0 : -1;
            _status.Text = $"{_devices.Count} camera(s) discovered; not connected.";
        });
        _connect.Click += async (_, _) => await RunAsync(async () =>
        {
            if (_host is null || _cameras.SelectedIndex < 0) throw new InvalidOperationException("Discover and select a camera first.");
            await _host.ConnectAsync(_devices[_cameras.SelectedIndex].ConnectionId);
            _sessionOpen = true;
            _disconnect.IsEnabled = _capture.IsEnabled = true;
            _status.Text = "Session open · use physical shutter or Take test photo.";
        });
        _capture.Click += async (_, _) => await RunAsync(async () =>
        {
            if (_host is null) throw new InvalidOperationException("Connect first.");
            await _host.TakeCanonTestPhotoAsync();
            AddLog("Software shutter command accepted; awaiting transfer.");
        });
        _disconnect.Click += async (_, _) => await RunAsync(DisposeHostAsync);
        _timer.Tick += async (_, _) =>
        {
            if (!_scanningFolder && DateTime.UtcNow >= _nextFolderScan && _folderSource is { } folder)
            {
                _nextFolderScan = DateTime.UtcNow.AddMilliseconds(500);
                _scanningFolder = true;
                try
                {
                    var paths = await Task.Run(folder.Scan);
                    if (ReferenceEquals(folder, _folderSource) && !_closing) foreach (var path in paths) _images.Enqueue(path);
                }
                catch (Exception exception) { _status.Text = exception.Message; }
                finally { _scanningFolder = false; }
            }
            await ReviewTransfersAsync();
        };
        Opened += (_, _) => _timer.Start();
        Closing += async (_, e) =>
        {
            if (_allowClose) return;
            e.Cancel = true;
            if (_closing || _busy) return;
            _closing = true; _timer.Stop();
            try { await DisposeHostAsync(); }
            finally { _preview.Source = null; _bitmap?.Dispose(); _allowClose = true; Close(); }
        };
    }
    private async Task RunAsync(Func<Task> action)
    {
        if (_busy || _closing) return;
        _busy = true; _source.IsEnabled = _browse.IsEnabled = _discover.IsEnabled = _connect.IsEnabled = false;
        _capture.IsEnabled = false;
        try { await action(); }
        catch (Exception exception) { _status.Text = exception.Message; AddLog(exception.ToString()); }
        finally
        {
            _busy = false; _source.IsEnabled = _browse.IsEnabled = _discover.IsEnabled = _connect.IsEnabled = true;
            _capture.IsEnabled = _sessionOpen;
        }
    }
    private void AddLog(string message) { var text = (_log.Text ?? "") + DateTime.Now.ToString("HH:mm:ss ") + message + Environment.NewLine; _log.Text = text.Length > 12000 ? text[^12000..] : text; }
    private async Task DisposeHostAsync()
    {
        var host = _host; _host = null;
        _sessionOpen = false;
        _capture.IsEnabled = _disconnect.IsEnabled = false;
        if (host is not null) try { await host.DisposeAsync(); } catch (Exception exception) { AddLog(exception.Message); }
        _status.Text = "Disconnected · downloaded files retained.";
    }
    private async Task ReviewTransfersAsync()
    {
        if (_previewBusy || _closing) return;
        if (!_reportedFailure && _host?.Failure is { } failure)
        {
            _reportedFailure = true; _sessionOpen = false; _capture.IsEnabled = false;
            _status.Text = "Camera worker stopped: " + failure.Message; AddLog(_status.Text);
        }
        while (_source.SelectedIndex == 0 && _sdk is { } sdk && sdk.Notices.TryDequeue(out var notice))
        {
            AddLog(notice); _status.Text = notice;
            if (notice.Contains("disconnected", StringComparison.OrdinalIgnoreCase)) { _sessionOpen = false; _capture.IsEnabled = false; }
        }
        string? latest = null;
        while (_source.SelectedIndex == 0 && _sdk is { } camera && camera.ReceivedFiles.TryDequeue(out var received)) _images.Enqueue(received);
        while (_images.TryDequeue(out var path)) { latest = path; _received++; AddLog("Received " + Path.GetFileName(path)); }
        if (latest is null) return;
        var epoch = _sourceEpoch;
        _previewBusy = true;
        try
        {
            var portrait = await Task.Run(async () => await PortraitImageDecoder.DecodeAsync(await File.ReadAllBytesAsync(latest)));
            if (_closing || epoch != _sourceEpoch) return;
            using var stream = new MemoryStream(portrait); var bitmap = new Bitmap(stream);
            _preview.Source = bitmap; _bitmap?.Dispose(); _bitmap = bitmap;
            _status.Text = $"{_received} JPEG(s) received · " + (_source.SelectedIndex == 1 ? "folder originals unchanged" : "unassigned test copies; verify card originals");
        }
        catch (Exception exception) { AddLog("Preview failed; saved JPEG retained. " + exception.Message); }
        finally { _previewBusy = false; }
    }
}
