using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Microsoft.Extensions.Logging;
using Mockarium.Core.Mcp;
using Mockarium.Desktop.Controls;
using Mockarium.Core.Storage;
using Mockarium.ViewModels;

namespace Mockarium.Desktop;

public partial class App : Application
{
    private ILoggerFactory? _loggerFactory;

    public override void Initialize()
    {
        TransformKeyFrameAnimator.Register();
        AvaloniaXamlLoader.Load(this);
        Resources.ThemeDictionaries.Add(ThemeVariant.Light, BuildTheme(night: false));
        Resources.ThemeDictionaries.Add(ThemeVariant.Dark, BuildTheme(night: true));
    }

    // Fluent control resources that should follow the Mockarium palette instead of the stock grays.
    private static readonly (string Fluent, string Palette)[] FluentAliases =
    [
        ("TextControlBackground", "SubtleBrush"), ("TextControlBackgroundPointerOver", "SubtleBrush"),
        ("TextControlBackgroundFocused", "SurfaceBrush"), ("TextControlBackgroundDisabled", "SubtleBrush"),
        ("TextControlBorderBrush", "BorderBrush"), ("TextControlBorderBrushPointerOver", "BorderBrush"),
        ("TextControlBorderBrushFocused", "AccentBrush"), ("TextControlBorderBrushDisabled", "BorderBrush"),
        ("TextControlForeground", "InkBrush"), ("TextControlForegroundPointerOver", "InkBrush"),
        ("TextControlForegroundFocused", "InkBrush"), ("TextControlPlaceholderForeground", "MutedBrush"),
        ("TextControlPlaceholderForegroundPointerOver", "MutedBrush"), ("TextControlPlaceholderForegroundFocused", "MutedBrush"),
        ("ComboBoxBackground", "SubtleBrush"), ("ComboBoxBackgroundPointerOver", "SubtleBrush"),
        ("ComboBoxBackgroundPressed", "SubtleBrush"), ("ComboBoxBackgroundUnfocused", "SubtleBrush"),
        ("ComboBoxBackgroundBorderBrushFocused", "AccentBrush"), ("ComboBoxBackgroundBorderBrushUnfocused", "BorderBrush"),
        ("ComboBoxBorderBrush", "BorderBrush"), ("ComboBoxBorderBrushPointerOver", "BorderBrush"),
        ("ComboBoxBorderBrushPressed", "AccentBrush"), ("ComboBoxForeground", "InkBrush"),
        ("ComboBoxForegroundFocused", "InkBrush"), ("ComboBoxForegroundFocusedPressed", "InkBrush"),
        ("ComboBoxPlaceHolderForeground", "MutedBrush"), ("ComboBoxDropDownBackground", "SurfaceSolidBrush"),
        ("ComboBoxDropDownBorderBrush", "BorderBrush"), ("ComboBoxDropDownGlyphForeground", "MutedBrush"),
        ("ComboBoxItemBackgroundPointerOver", "SubtleBrush"), ("ComboBoxItemBackgroundSelected", "AccentSoftBrush"),
        ("ComboBoxItemBackgroundSelectedPointerOver", "AccentSoftBrush"), ("ComboBoxItemForegroundSelected", "InkBrush")
    ];

    private static ResourceDictionary BuildTheme(bool night)
    {
        var theme = new ResourceDictionary();
        var brushes = new Dictionary<string, IBrush>();
        foreach (var (key, light, dark) in StudioPalette.Brushes)
        {
            var brush = new SolidColorBrush(Color.Parse(night ? dark : light));
            brushes[key] = brush;
            theme.Add(key, brush);
        }
        foreach (var gradient in StudioPalette.Gradients)
            theme.Add(gradient.Key, BuildGradient(gradient, night));
        foreach (var (fluent, palette) in FluentAliases)
            theme.Add(fluent, brushes[palette]);
        return theme;
    }

    private static IBrush BuildGradient(GradientSpec spec, bool night)
    {
        var colors = night ? spec.Night : spec.Day;
        var stops = new GradientStops();
        for (var index = 0; index < colors.Length; index++)
            stops.Add(new GradientStop(Color.Parse(colors[index]), colors.Length == 1 ? 0 : (double)index / (colors.Length - 1)));
        if (spec.Radial)
            return new RadialGradientBrush
            {
                Center = new RelativePoint(spec.X1, spec.Y1, RelativeUnit.Relative),
                GradientOrigin = new RelativePoint(spec.X1, spec.Y1, RelativeUnit.Relative),
                RadiusX = RelativeScalar.Parse($"{spec.X2 * 100}%"),
                RadiusY = RelativeScalar.Parse($"{spec.X2 * 100}%"),
                GradientStops = stops
            };
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(spec.X1, spec.Y1, RelativeUnit.Relative),
            EndPoint = new RelativePoint(spec.X2, spec.Y2, RelativeUnit.Relative),
            GradientStops = stops
        };
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            try
            {
                _loggerFactory = LoggerFactory.Create(builder => builder.AddDebug().SetMinimumLevel(LogLevel.Warning));
                var store = new MockariumStore(MockariumStore.DefaultDatabasePath());
                try
                {
                    var runtime = new McpRuntime(store, _loggerFactory);
                    var window = new MainWindow();
                    window.Initialize(new DesktopViewModel(store, runtime, new AvaloniaPlatformServices(window), _loggerFactory));
                    desktop.MainWindow = window;
                }
                catch
                {
                    store.Dispose();
                    throw;
                }
            }
            catch (Exception exception)
            {
                desktop.MainWindow = new Window
                {
                    Title = "Mockarium - startup error",
                    Width = 560,
                    Height = 220,
                    Content = new ScrollViewer
                    {
                        VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                        Content = new TextBlock
                        {
                            Text = $"Mockarium could not start.\n\n{exception.Message}",
                            Margin = new Thickness(24),
                            TextWrapping = Avalonia.Media.TextWrapping.Wrap
                        }
                    }
                };
            }
            desktop.Exit += (_, _) => _loggerFactory?.Dispose();
        }
        base.OnFrameworkInitializationCompleted();
    }
}
