using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Mockarium.Desktop.Controls;

/// <summary>A 270-degree gauge with a hatched track and a rounded gradient arc.</summary>
public sealed class ArcGauge : Control
{
    private const double StartAngle = 135;
    private const double TotalSweep = 270;

    public static readonly StyledProperty<double> ValueProperty = AvaloniaProperty.Register<ArcGauge, double>(nameof(Value));
    public static readonly StyledProperty<double> ThicknessProperty = AvaloniaProperty.Register<ArcGauge, double>(nameof(Thickness), 16);
    public static readonly StyledProperty<IBrush?> ValueBrushProperty = AvaloniaProperty.Register<ArcGauge, IBrush?>(nameof(ValueBrush));
    public static readonly StyledProperty<IBrush?> TrackBrushProperty = AvaloniaProperty.Register<ArcGauge, IBrush?>(nameof(TrackBrush));

    static ArcGauge() => AffectsRender<ArcGauge>(ValueProperty, ThicknessProperty, ValueBrushProperty, TrackBrushProperty);

    /// <summary>The filled share of the gauge, from 0 to 1.</summary>
    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Thickness { get => GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }
    public IBrush? ValueBrush { get => GetValue(ValueBrushProperty); set => SetValue(ValueBrushProperty, value); }
    public IBrush? TrackBrush { get => GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }

    public override void Render(DrawingContext context)
    {
        var size = Math.Min(Bounds.Width, Bounds.Height);
        var radius = size / 2 - Thickness / 2 - 2;
        if (radius <= 0) return;
        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);

        if (TrackBrush is { } track)
        {
            var hatch = new Pen(track, Thickness, new DashStyle([0.14, 0.5], 0), PenLineCap.Flat);
            context.DrawGeometry(null, hatch, Arc(center, radius, TotalSweep));
        }

        var value = Math.Clamp(Value, 0, 1);
        if (value <= 0 || ValueBrush is not { } fill) return;
        context.DrawGeometry(null, new Pen(fill, Thickness, lineCap: PenLineCap.Round), Arc(center, radius, TotalSweep * value));
    }

    private static StreamGeometry Arc(Point center, double radius, double sweep)
    {
        var geometry = new StreamGeometry();
        using var context = geometry.Open();
        context.BeginFigure(PointAt(center, radius, StartAngle), false);
        context.ArcTo(PointAt(center, radius, StartAngle + sweep), new Size(radius, radius), 0, sweep > 180,
            SweepDirection.Clockwise);
        context.EndFigure(false);
        return geometry;
    }

    private static Point PointAt(Point center, double radius, double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return new Point(center.X + radius * Math.Cos(radians), center.Y + radius * Math.Sin(radians));
    }
}
