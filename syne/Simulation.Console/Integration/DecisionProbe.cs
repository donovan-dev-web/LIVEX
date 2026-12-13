using System.Globalization;
using Simulation.Core.Cognition;

namespace Simulation.Console.Integration;

/// <summary>
/// Trace <b>par décision</b> (REV-118), lecture seule : une ligne par décision
/// gagnante, avec sa cible et sa porte de sortie. Inerte hors
/// <c>LIVEX_DECISION_PROBE</c>.
/// </summary>
/// <remarks>
/// Elle existe parce qu'un total de silence ne dit pas sa cause : on compte les
/// portes, puis on groupe. Aucune décision n'est prise ici.
/// </remarks>
internal static class DecisionProbe
{
    private static readonly string? Path = Environment.GetEnvironmentVariable("LIVEX_DECISION_PROBE");
    private static readonly object Gate = new();

    public static bool Enabled => !string.IsNullOrWhiteSpace(Path);

    /// <summary>
    /// Écrit une ligne : tick, agent, désir, cible (libellé, type), porte de sortie
    /// et cause quand la porte est « aucune commande ».
    /// </summary>
    public static void Record(
        long tick,
        ulong agentId,
        string kind,
        string? label,
        string? targetType,
        string door,
        string? cause)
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
                    "DEC t=", tick.ToString(CultureInfo.InvariantCulture),
                    " a=", agentId.ToString(CultureInfo.InvariantCulture),
                    " kind=", kind,
                    " label=", label ?? "-",
                    " type=", targetType ?? "-",
                    " door=", door,
                    " cause=", cause ?? "-",
                    Environment.NewLine));
        }
    }
}
