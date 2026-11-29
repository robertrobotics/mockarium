using System.Windows;
using System.Windows.Media;

namespace Mockarium.Wpf.Controls;

public sealed class ArcGauge : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(ArcGauge),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ValueBrushProperty = DependencyProperty.Register(
        nameof(ValueBrush), typeof(Brush), typeof(ArcGauge),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TrackBrushProperty = DependencyProperty.Register(
        nameof(TrackBrush), typeof(Brush), typeof(ArcGauge),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public Brush? ValueBrush
    {
        get => (Brush?)GetValue(ValueBrushProperty);
        set => SetValue(ValueBrushProperty, value);
    }

    public Brush? TrackBrush
    {
        get => (Brush?)GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var radius = Math.Min(ActualWidth, ActualHeight) / 2 - 8;
        if (radius <= 0) return;
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        if (TrackBrush is not null) DrawArc(drawingContext, center, radius, 270, TrackBrush);
        var value = double.IsFinite(Value) ? Math.Clamp(Value, 0, 1) : 0;
        if (ValueBrush is not null && value > 0) DrawArc(drawingContext, center, radius, 270 * value, ValueBrush);
    }

    private static void DrawArc(DrawingContext context, Point center, double radius, double sweep, Brush brush)
    {
        static Point PointAt(Point center, double radius, double angle)
        {
            var radians = angle * Math.PI / 180;
            return new Point(center.X + radius * Math.Cos(radians), center.Y + radius * Math.Sin(radians));
        }

        var path = new StreamGeometry();
        using (var geometry = path.Open())
        {
            geometry.BeginFigure(PointAt(center, radius, 135), false, false);
            geometry.ArcTo(PointAt(center, radius, 135 + sweep), new Size(radius, radius), 0,
                sweep > 180, SweepDirection.Clockwise, true, false);
        }
        path.Freeze();
        var pen = new Pen(brush, 9) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        context.DrawGeometry(null, pen, path);
    }
}
