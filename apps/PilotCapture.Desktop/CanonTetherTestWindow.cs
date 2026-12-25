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
    private readonly TextBox _dll = new() { IsReadOnly = true, PlaceholderText = "Choose the Windows x64 EDSDK.dll from your downloaded SDK" };
    private readonly ComboBox _cameras = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Button _browse = new() { Content = "Choose EDSDK.dll" };
    private readonly Button _discover = new() { Content = "Discover cameras" };
    private readonly Button _connect = new() { Content = "Connect" };
    private readonly Button _disconnect = new() { Content = "Disconnect", IsEnabled = false };
    private readonly Button _capture = new() { Content = "Take test photo", IsEnabled = false };
    private readonly TextBlock _status = new() { Text = "Not connected", TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private readonly TextBox _log = new() { IsReadOnly = true, AcceptsReturn = true, Height = 110 };
    private readonly Image _preview = new() { Stretch = Avalonia.Media.Stretch.Uniform };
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
    public CanonTetherTestWindow()
    {
        Title = "Pilot Capture 0.1.0-canon-test.1 | Canon USB acceptance test";
        Width = 1050; Height = 850; MinWidth = 800; MinHeight = 650;
        var body = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,*,Auto,Auto"), Margin = new Thickness(20), RowSpacing = 10 };
        body.Children.Add(new TextBlock { Text = "Canon USB test · unassigned photos only", FontSize = 22 });
        var explanation = new TextBlock { Text = "Close Smart Shooter and EOS Utility. Use Windows x64 SDK, a USB cable, a camera memory card, and JPEG capture. Photos are saved to card and this separate test folder. This does not capture into a job.", TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        body.Children.Add(explanation); Grid.SetRow(explanation, 1);
        var setup = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8 };
        setup.Children.Add(_dll); setup.Children.Add(_browse); Grid.SetColumn(_browse, 1); body.Children.Add(setup); Grid.SetRow(setup, 2);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (var button in new[] { _discover, _connect, _disconnect, _capture }) actions.Children.Add(button);
        var selection = new StackPanel { Spacing = 8 }; selection.Children.Add(_cameras); selection.Children.Add(actions);
        body.Children.Add(selection); Grid.SetRow(selection, 3);
        body.Children.Add(_preview); Grid.SetRow(_preview, 4);
        var state = new StackPanel { Spacing = 6 }; state.Children.Add(_status);
        state.Children.Add(new TextBlock { Text = "Test folder: " + _folder, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        body.Children.Add(state); Grid.SetRow(state, 5); body.Children.Add(_log); Grid.SetRow(_log, 6); Content = body;
        _browse.Click += async (_, _) =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Choose Windows x64 EDSDK.dll", AllowMultiple = false });
            if (files.Count > 0) _dll.Text = files[0].TryGetLocalPath();
        };
        _discover.Click += async (_, _) => await RunAsync(async () =>
        {
            await DisposeHostAsync();
            _reportedFailure = false;
            _sdk = new CanonConnectionSdk(_dll.Text ?? "") { TestDownloadFolder = _folder };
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
        _timer.Tick += async (_, _) => await ReviewTransfersAsync();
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
        _busy = true; _browse.IsEnabled = _discover.IsEnabled = _connect.IsEnabled = false;
        _capture.IsEnabled = false;
        try { await action(); }
        catch (Exception exception) { _status.Text = exception.Message; AddLog(exception.ToString()); }
        finally
        {
            _busy = false; _browse.IsEnabled = _discover.IsEnabled = _connect.IsEnabled = true;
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
        if (_previewBusy || _closing || _sdk is not { } sdk) return;
        if (!_reportedFailure && _host?.Failure is { } failure)
        {
            _reportedFailure = true; _sessionOpen = false; _capture.IsEnabled = false;
            _status.Text = "Camera worker stopped: " + failure.Message; AddLog(_status.Text);
        }
        while (sdk.Notices.TryDequeue(out var notice))
        {
            AddLog(notice); _status.Text = notice;
            if (notice.Contains("disconnected", StringComparison.OrdinalIgnoreCase)) { _sessionOpen = false; _capture.IsEnabled = false; }
        }
        string? latest = null;
        while (sdk.ReceivedFiles.TryDequeue(out var path)) { latest = path; _received++; AddLog("Received " + Path.GetFileName(path)); }
        if (latest is null) return;
        _previewBusy = true;
        try
        {
            var portrait = await Task.Run(async () => await PortraitImageDecoder.DecodeAsync(await File.ReadAllBytesAsync(latest)));
            if (_closing) return;
            using var stream = new MemoryStream(portrait); var bitmap = new Bitmap(stream);
            _preview.Source = bitmap; _bitmap?.Dispose(); _bitmap = bitmap;
            _status.Text = $"{_received} JPEG(s) received · unassigned test copies · originals on card.";
        }
        catch (Exception exception) { AddLog("Preview failed; saved JPEG retained. " + exception.Message); }
        finally { _previewBusy = false; }
    }
}
