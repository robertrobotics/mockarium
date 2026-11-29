namespace Mockarium.ViewModels;

/// <summary>A gradient shared by both desktop renderers. Colors are spread evenly across the gradient.</summary>
/// <param name="X1">Start X for linear gradients; center X for radial gradients (relative, 0-1).</param>
/// <param name="Y1">Start Y for linear gradients; center Y for radial gradients (relative, 0-1).</param>
/// <param name="X2">End X for linear gradients; radius for radial gradients (relative, 0-1).</param>
public sealed record GradientSpec(
    string Key, string[] Day, string[] Night,
    double X1 = 0, double Y1 = 0, double X2 = 1, double Y2 = 1, bool Radial = false);

/// <summary>Semantic color pairs shared by both desktop renderers, including the week planner.</summary>
/// <remarks>Colors are #AARRGGBB. Surfaces are translucent so the aurora backdrop shows through them.</remarks>
public static class StudioPalette
{
    public static IReadOnlyList<(string Key, string Day, string Night)> Brushes { get; } =
        Array.AsReadOnly<(string, string, string)>(
        [
            ("CanvasBrush",       "#F5EEFF", "#150A38"),
            ("SurfaceBrush",      "#B8FFFFFF", "#A3180C45"),
            ("SurfaceSolidBrush", "#FFFFFFFF", "#FF21134F"),
            ("SubtleBrush",       "#14311A7A", "#1FFFFFFF"),
            ("InkBrush",          "#241A4A", "#F7F3FF"),
            ("MutedBrush",        "#5A4F86", "#C6BCEB"),
            ("BorderBrush",       "#2E4B2FA8", "#2EFFFFFF"),
            ("AccentBrush",       "#C42A5E", "#FF9580"),
            ("OnAccentBrush",     "#2B0B33", "#2B0B33"),
            ("AccentSoftBrush",   "#1FE0386E", "#38FF7A59"),
            ("SecondaryBrush",    "#5B3FD6", "#BBA7FF"),
            ("SecondarySoftBrush","#1F5B3FD6", "#38A58BFF"),
            ("WarmBrush",         "#A04A12", "#FFCB92"),
            ("WarmSoftBrush",     "#29FF9A3C", "#33FFC48A"),
            ("PositiveBrush",     "#12724A", "#7DF2BA"),
            ("PositiveSoftBrush", "#2630B97A", "#2E7DF2BA"),
            ("DangerBrush",       "#B3203F", "#FFA3B1"),
            ("DangerSoftBrush",   "#1FD6284E", "#40FF6B86"),
            ("SidebarBrush",      "#CCFFFFFF", "#B80C0524"),
            ("ShadowBrush",       "#33311A7A", "#66050112")
        ]);

    public static IReadOnlyList<GradientSpec> Gradients { get; } =
        Array.AsReadOnly(new[]
        {
            new GradientSpec("BackdropBrush",
                ["#F3EAFF", "#FFE5F1", "#FFF0E1"], ["#180940", "#37116F", "#6A1F8A"]),
            new GradientSpec("AccentGradientBrush",
                ["#FFA06C", "#FF4F8B"], ["#FFA06C", "#FF4F8B"], 0, 0.5, 1, 0.5),
            new GradientSpec("EmailGradientBrush",
                ["#7C5CFF", "#4DA3FF"], ["#7C5CFF", "#4DA3FF"]),
            new GradientSpec("DatabaseGradientBrush",
                ["#22D6A0", "#1A9FCB"], ["#2EE6A8", "#1A9FCB"]),
            new GradientSpec("CalendarGradientBrush",
                ["#FFB347", "#FF6B6B"], ["#FFC857", "#FF6B6B"]),
            new GradientSpec("GlowWarmBrush",
                ["#59FF8A5C", "#00FF8A5C"], ["#7AFF4F8B", "#00FF4F8B"], 0.5, 0.5, 0.5, 0.5, true),
            new GradientSpec("GlowCoolBrush",
                ["#4D8F7CFF", "#008F7CFF"], ["#7A7C5CFF", "#007C5CFF"], 0.5, 0.5, 0.5, 0.5, true)
        });
}
