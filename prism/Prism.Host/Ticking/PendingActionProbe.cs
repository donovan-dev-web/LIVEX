// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using Prism.Core.Actions;

namespace Prism.Host.Ticking;

/// <summary>
/// Sonde temporaire de diagnostic (REV-56, 12 décembre 2026).
/// </summary>
/// <remarks>
/// <para>
/// Elle ne change rien : elle lit et elle écrit une ligne dans un fichier, quand la
/// variable d'environnement <c>LIVEX_PENDING_PROBE</c> donne un chemin. Sans elle, chaque
/// appel rend immédiatement.
/// </para>
/// <para>
/// Objet : nommer la commande qui remplace une action différée en attente pour un agent.
/// `CommandDispatchPhase.Schedule` ne garde qu'une action différée par agent, et le
/// remplacement jette l'entrée précédente sans la résoudre. Le compteur
/// `prism_overwritten_pending_actions_total` dit combien de fois cela arrive, pas qui
/// remplace qui ; cette sonde le dit, pour relier une macro de pierre bloquée à la commande
/// qui l'a délogée.
/// </para>
/// </remarks>
internal static class PendingActionProbe
{
    private static readonly string? Path = Environment.GetEnvironmentVariable("LIVEX_PENDING_PROBE");
    private static readonly object Gate = new();

    /// <summary>Vrai quand un chemin de journal a été fourni.</summary>
    public static bool Enabled => !string.IsNullOrWhiteSpace(Path);

    /// <summary>Écrit une ligne quand une action différée en attente est remplacée.</summary>
    public static void RecordReplacement(
        long tick,
        ulong agentId,
        string? pendingKind,
        string? pendingCommandId,
        string incomingKind,
        string incomingCommandId)
    {
        if (!Enabled)
        {
            return;
        }

        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"W tick={tick} agent={agentId} replaced={pendingKind ?? "none"} replacedId={pendingCommandId ?? "none"} " +
            $"by={incomingKind} byId={incomingCommandId}");
        Write(line);
    }

    /// <summary>Ajoute une ligne au journal de sonde, sans jamais lever.</summary>
    public static void Write(string line)
    {
        if (Path is null)
        {
            return;
        }

        try
        {
            lock (Gate)
            {
                File.AppendAllText(Path, string.Concat(line, Environment.NewLine));
            }
        }
        catch (IOException)
        {
            // Une sonde ne doit pas casser un run.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
