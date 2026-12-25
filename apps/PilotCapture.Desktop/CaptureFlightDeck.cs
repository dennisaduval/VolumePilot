using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using VolumePilot.FlightDeck.Avalonia;

namespace PilotCapture.Desktop;

public static class CaptureFlightDeck
{
    public const string BuildVersion = "0.1.0-flightdeck-preview.2";
    private static readonly string PreferencesPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VolumePilot", "PilotCapture", "interface.json");
    private static FlightDeckPreferences _preferences = new();
    private static readonly List<WeakReference<FlightDeckHeader>> Headers = [];
    private static bool _applying;
    private static readonly Avalonia.Threading.DispatcherTimer SaveTimer = new() { Interval = TimeSpan.FromMilliseconds(400) };
    public static bool HasSavedView => _preferences.HasView;
    public static void Initialize(Avalonia.Application app)
    {
        _preferences = FlightDeckPreferences.Load(PreferencesPath); Apply(app);
        SaveTimer.Tick += (_, _) => { SaveTimer.Stop(); Save(); };
    }
    private static void Apply(Avalonia.Application app)
    {
        app.RequestedThemeVariant = _preferences.Theme == "light" ? ThemeVariant.Light : ThemeVariant.Dark;
        app.Styles.OfType<FlightDeckTheme>().Single().SetDensity(_preferences.Density);
        _applying = true;
        try
        {
            Headers.RemoveAll(reference => !reference.TryGetTarget(out _));
            foreach (var reference in Headers)
                if (reference.TryGetTarget(out var header)) Configure(header);
        }
        finally { _applying = false; }
    }
    private static void Configure(FlightDeckHeader header)
    {
        header.ThemePicker.SelectedIndex = _preferences.Theme == "light" ? 1 : 0;
        header.DensityPicker.SelectedIndex = _preferences.Density switch { "compact" => 0, "desktop" => 1, _ => 2 };
    }
    public static FlightDeckHeader CreateHeader()
    {
        var header = new FlightDeckHeader { ModuleName = "PILOT CAPTURE", BuildLabel = BuildVersion + " · layout FD 0.6.0 · native FD " + FlightDeckTheme.DesignVersion };
        Configure(header); Headers.Add(new(header));
        header.PreferencesChanged += (theme, density) =>
        {
            if (_applying) return;
            _preferences = (_preferences with { Theme = theme, Density = density }).Validate();
            if (Avalonia.Application.Current is { } app) Apply(app);
            Save();
        };
        return header;
    }
    public static void Wrap(Window window)
    {
        var content = window.Content; window.Content = null;
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };
        root.Children.Add(CreateHeader());
        var body = new ContentControl { Content = content };
        root.Children.Add(body); Grid.SetRow(body, 1); window.Content = root;
        var status = new TextBlock { Text = "Local capture · cloud synchronization not configured", FontSize = 12, Margin = new Thickness(16, 4) };
        root.Children.Add(status); Grid.SetRow(status, 2);
        window.Closing += (_, _) => Save();
    }
    public static Control CreateViewControls(FlightDeckImagePreview view)
    {
        view.Center = new Point(_preferences.X, _preferences.Y); view.Zoom = _preferences.Zoom;
        view.ViewChanged += (_, _) =>
        {
            _preferences = (_preferences with { Zoom = view.Zoom, X = view.Center.X, Y = view.Center.Y, HasView = true }).Validate();
            SaveTimer.Stop(); SaveTimer.Start();
        };
        return new FlightDeckViewControls(view);
    }
    private static void Save()
    {
        try { _preferences.Save(PreferencesPath); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { System.Diagnostics.Trace.WriteLine("Interface preferences were not saved: " + error.Message); }
    }
}

