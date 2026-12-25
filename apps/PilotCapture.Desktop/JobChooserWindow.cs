using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Markup.Xaml.MarkupExtensions;
using PilotCapture.Domain;

namespace PilotCapture.Desktop;

public sealed class JobChooserWindow : Window
{
    public event Action<CaptureJobType>? JobSelected;
    public event Action? LegacySelected;
    public event Action? TeamVolumeSelected;
    public event Action? ResetLocalDataRequested;
    private readonly Grid _jobOptions;
    private readonly Button _legacy;
    public void DisableJobOptions() { _jobOptions.IsEnabled = false; _legacy.IsEnabled = false; }

    public JobChooserWindow()
    {
        Title = "VolumePilot | Pilot Capture"; Width = 1120; Height = 760; MinWidth = 640; MinHeight = 640;
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        root.Children.Add(CaptureFlightDeck.CreateHeader());
        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,*"), RowDefinitions = new RowDefinitions("Auto,*"), ColumnSpacing = 12, RowSpacing = 10, Margin = new Thickness(12) };
        var heading = new TextBlock { Text = "Choose a capture workflow", FontSize = 22, FontWeight = FontWeight.SemiBold };
        body.Children.Add(heading); Grid.SetColumnSpan(heading, 2);
        _jobOptions = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto"), ColumnSpacing = 8, RowSpacing = 8 };
        var workflows = Surface(_jobOptions);
        body.Children.Add(workflows); Grid.SetRow(workflows, 1);

        AddCard("Print on site · Team Only", "Team and performance capture", 0, 0, () => JobSelected?.Invoke(CaptureJobType.PrintOnSiteTeamsOnly));
        AddCard("Print on site · Team and Individuals", "Player slots and team image selection", 0, 1, () => JobSelected?.Invoke(CaptureJobType.PrintOnSiteTeamAndIndividual));
        AddCard("Team Volume", "Roster-based team and individual sessions", 1, 0, () => TeamVolumeSelected?.Invoke());
        AddCard("Action Photography", "Automatic event photo routing", 1, 1, () => JobSelected?.Invoke(CaptureJobType.ActionPhotography));
        AddCard("Leagues and Schools", "Coming later", 2, 0, null);

        var utilities = new StackPanel { Spacing = 8 };
        utilities.Children.Add(new TextBlock { Text = "Utilities", FontSize = 16, FontWeight = FontWeight.SemiBold });
        _legacy = Utility("Open previous roster workspace", () => LegacySelected?.Invoke());
        utilities.Children.Add(_legacy);
        utilities.Children.Add(Utility("Camera / folder input test", () => new CanonTetherTestWindow().Show(this)));
        utilities.Children.Add(new TextBlock { Text = "Camera test is experimental.", FontSize = 12, TextWrapping = TextWrapping.Wrap });
        var localData = new StackPanel { Spacing = 6 };
        localData.Children.Add(new TextBlock { Text = "Operational data reset is separate from interface preferences.", FontSize = 12, TextWrapping = TextWrapping.Wrap });
        localData.Children.Add(Utility("Reset local Pilot Capture data…", () => ResetLocalDataRequested?.Invoke()));
        utilities.Children.Add(new Expander { Header = "Local data settings", Content = localData });

        var utilitySurface = Surface(utilities); body.Children.Add(utilitySurface); Grid.SetRow(utilitySurface, 1); Grid.SetColumn(utilitySurface, 1);
        var scroll = new ScrollViewer { Content = body, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
        root.Children.Add(scroll); Grid.SetRow(scroll, 1); Content = root;
        void ApplyWidth(double width)
        {
            var narrow = width < 850;
            body.ColumnDefinitions = new ColumnDefinitions(narrow ? "*" : "2*,*");
            body.RowDefinitions = new RowDefinitions(narrow ? "Auto,Auto,Auto" : "Auto,*");
            Grid.SetColumnSpan(heading, narrow ? 1 : 2);
            Grid.SetColumn(utilitySurface, narrow ? 0 : 1);
            Grid.SetRow(utilitySurface, narrow ? 2 : 1);
        }
        SizeChanged += (_, e) => ApplyWidth(e.NewSize.Width);

        void AddCard(string label, string description, int row, int column, Action? action)
        {
            var content = new StackPanel { Spacing = 6 };
            content.Children.Add(new TextBlock { Text = label, FontSize = 16, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
            content.Children.Add(new TextBlock { Text = description, FontSize = 13, TextWrapping = TextWrapping.Wrap });
            var button = new Button { Content = content, Padding = new Thickness(12), MinHeight = 100, HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center, IsEnabled = action is not null };
            button.Click += (_, _) => action?.Invoke();
            _jobOptions.Children.Add(button); Grid.SetRow(button, row); Grid.SetColumn(button, column);
            if (action is null) Grid.SetColumnSpan(button, 2);
        }
    }

    private static Button Utility(string title, Action action)
    {
        var button = new Button { Content = new TextBlock { Text = title, TextWrapping = TextWrapping.Wrap }, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        button.Click += (_, _) => action(); return button;
    }
    private static Border Surface(Control content)
    {
        var border = new Border { Padding = new Thickness(10), CornerRadius = new CornerRadius(8), Child = content, VerticalAlignment = VerticalAlignment.Top };
        border.Bind(Border.BackgroundProperty, new DynamicResourceExtension("FlightDeckPanel"));
        return border;
    }
}
