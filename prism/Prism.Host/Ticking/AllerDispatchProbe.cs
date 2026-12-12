// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;

namespace Prism.Host.Ticking;

/// <summary>
/// Sonde temporaire de diagnostic (REV-56, verrou résiduel de la pierre, 12 décembre 2026).
/// </summary>
/// <remarks>
/// <para>
/// Elle ne change rien : elle lit et elle écrit une ligne dans un fichier, quand la
/// variable d'environnement <c>LIVEX_ALLER_PROBE</c> donne un chemin. Sans elle, chaque
/// appel rend immédiatement.
/// </para>
/// <para>
/// Objet : vérifier qu'un `Aller` refusé (`macro_in_flight`) n'a pas de conséquence
/// durable. Un agent qui aurait dû se déplacer et qui ne se déplace plus du tout serait
/// une régression silencieuse ; la ligne dit, par agent et par tick, si le `Aller` a été
/// accepté ou refusé, donc on peut lire ce qui vient après le dernier refus.
/// </para>
/// </remarks>
internal static class AllerDispatchProbe
{
    private static readonly string? Path = Environment.GetEnvironmentVariable("LIVEX_ALLER_PROBE");
    private static readonly object Gate = new();

    /// <summary>Vrai quand un chemin de journal a été fourni.</summary>
    public static bool Enabled => !string.IsNullOrWhiteSpace(Path);

    /// <summary>Écrit une ligne pour un `Aller` reçu, accepté ou refusé.</summary>
    public static void Record(long tick, ulong agentId, bool accepted)
    {
        if (!Enabled)
        {
            return;
        }

        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"A tick={tick} agent={agentId} result={(accepted ? "accepted" : "refused")}");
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
