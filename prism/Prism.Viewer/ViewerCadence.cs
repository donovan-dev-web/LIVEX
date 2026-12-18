namespace Prism.Viewer;

/// <summary>
/// REV-13 : la cadence de rendu du viewer est réglable par <c>--render-fps</c> (défaut 60) et
/// reste distincte de la cadence des ticks. La cadence des ticks d'une session vient de l'hôte
/// ou de SYNE (<c>--ticks-per-second</c>, <c>--prism-ticks-per-second</c>,
/// <c>execution.maxTicksPerSecond</c> du plan de run) ; le rendu ne la ralentit ni ne la pilote.
/// </summary>
public static class ViewerCadence
{
    public const int DefaultRenderFps = 60;
    public const int MinimumRenderFps = 1;
    public const int MaximumRenderFps = 1000;

    public static int ValidateRenderFps(int framesPerSecond)
    {
        if (framesPerSecond is < MinimumRenderFps or > MaximumRenderFps)
        {
            throw new ArgumentOutOfRangeException(
                nameof(framesPerSecond),
                $"Render frames per second must be between {MinimumRenderFps} and {MaximumRenderFps}.");
        }

        return framesPerSecond;
    }
}
