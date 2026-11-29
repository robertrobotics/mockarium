using Avalonia.Animation;
using Avalonia.Media;
using Avalonia.Media.Transformation;

namespace Mockarium.Desktop.Controls;

// Avalonia only ships TransformOperationsTransition; this lets KeyFrame setters animate "scale(…)" / "translateY(…)" strings on RenderTransform.
public sealed class TransformKeyFrameAnimator : InterpolatingAnimator<ITransform?>
{
    private static bool _registered;

    public static void Register()
    {
        if (_registered) return;
        _registered = true;
        Animation.RegisterCustomAnimator<ITransform?, TransformKeyFrameAnimator>();
    }

    public override ITransform? Interpolate(double progress, ITransform? oldValue, ITransform? newValue) =>
        TransformOperations.Interpolate(Operations(oldValue), Operations(newValue), progress);

    private static TransformOperations Operations(ITransform? value) => value as TransformOperations ?? TransformOperations.Identity;
}
