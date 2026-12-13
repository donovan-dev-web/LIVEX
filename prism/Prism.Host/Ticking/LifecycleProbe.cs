using System.Globalization;

namespace Prism.Host.Ticking;

/// <summary>
/// Sonde de cycle de vie des commandes (REV-104), en <b>lecture seule</b>.
/// </summary>
/// <remarks>
/// <para>
/// Elle ne décide rien : elle écrit une ligne par commande reçue et une ligne par
/// issue publiée, uniquement quand <c>LIVEX_LIFECYCLE_PROBE</c> donne un chemin.
/// </para>
/// <para>
/// Objet : mesurer, par agent et par type de commande, le nombre de réémissions
/// avant l'issue, le délai entre l'émission acceptée et l'issue, et le nombre de
/// commandes qui n'ont jamais d'issue. Le refus <c>action_already_active</c> est
/// la réponse de l'hôte à une commande envoyée trop tôt : il ne double pas
/// l'action, il la refuse.
/// </para>
/// </remarks>
internal static class LifecycleProbe
{
    private static readonly string? Path = Environment.GetEnvironmentVariable("LIVEX_LIFECYCLE_PROBE");
    private static readonly object Gate = new();

    /// <summary>Vrai quand un chemin de journal a été fourni.</summary>
    public static bool Enabled => !string.IsNullOrWhiteSpace(Path);

    /// <summary>Commande reçue : acceptée (macro démarrée) ou refusée avec un motif.</summary>
    public static void RecordCommand(long tick, ulong agentId, string kind, string? commandId, bool accepted, string? reason)
    {
        if (!Enabled)
        {
            return;
        }

        Write(string.Concat(
            "LCC t=", tick.ToString(CultureInfo.InvariantCulture),
            " a=", agentId.ToString(CultureInfo.InvariantCulture),
            " kind=", kind,
            " cmd=", commandId ?? "-",
            " accepted=", accepted ? "1" : "0",
            " reason=", reason ?? "-"));
    }

    /// <summary>Issue publiée pour une commande : fin, échec ou annulation.</summary>
    public static void RecordOutcome(long tick, ulong agentId, string commandId, string kind, string? reason)
    {
        if (!Enabled)
        {
            return;
        }

        Write(string.Concat(
            "LCO t=", tick.ToString(CultureInfo.InvariantCulture),
            " a=", agentId.ToString(CultureInfo.InvariantCulture),
            " kind=", kind,
            " cmd=", commandId,
            " reason=", reason ?? "-"));
    }

    private static void Write(string line)
    {
        lock (Gate)
        {
            File.AppendAllText(Path!, line + Environment.NewLine);
        }
    }
}
