using System.Globalization;

namespace Prism.Host.Ticking;

/// <summary>
/// Trace de position (REV-113), en <b>lecture seule</b> : une ligne par agent et
/// par tick, avec le <c>z</c> des pieds. Inerte hors <c>LIVEX_POSITION_PROBE</c>.
/// </summary>
/// <remarks>
/// Elle ne décide rien et ne lit rien que le monde ne publie déjà : elle sert à
/// voir une montée pas à pas, ce qu'aucun flux ne portait.
/// </remarks>
internal static class PositionProbe
{
    private static readonly string? Path = Environment.GetEnvironmentVariable("LIVEX_POSITION_PROBE");
    private static readonly object Gate = new();

    public static bool Enabled => !string.IsNullOrWhiteSpace(Path);

    public static void Record(long tick, ulong agentId, int x, int y, int feetZ)
    {
        if (!Enabled)
        {
            return;
        }

        lock (Gate)
        {
            File.AppendAllText(
                Path!,
                string.Concat(
                    "POS t=", tick.ToString(CultureInfo.InvariantCulture),
                    " a=", agentId.ToString(CultureInfo.InvariantCulture),
                    " x=", x.ToString(CultureInfo.InvariantCulture),
                    " y=", y.ToString(CultureInfo.InvariantCulture),
                    " z=", feetZ.ToString(CultureInfo.InvariantCulture),
                    Environment.NewLine));
        }
    }
}
