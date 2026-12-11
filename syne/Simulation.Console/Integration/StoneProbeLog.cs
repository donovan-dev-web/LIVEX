// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Sonde temporaire REV-43 (reprise du 11 décembre 2026), côté SYNE.

using System.Globalization;

namespace Simulation.Console.Integration;

/// <summary>
/// Sonde temporaire de diagnostic : journalise ce que SYNE <b>croit</b> au moment d'une
/// récolte, pour le comparer à ce que PRISM <b>voit</b> (sonde <c>StoneProbe</c> de l'hôte).
/// </summary>
/// <remarks>
/// Inerte sans la variable d'environnement <c>LIVEX_STONE_PROBE</c>. Elle ne décide de rien
/// et ne modifie aucun compteur.
/// </remarks>
public static class StoneProbeLog
{
    private static readonly string? Path = Environment.GetEnvironmentVariable("LIVEX_STONE_PROBE");
    private static readonly object Gate = new();

    /// <summary>Vrai quand un chemin de journal a été fourni.</summary>
    public static bool Enabled => !string.IsNullOrWhiteSpace(Path);

    /// <summary>Issue d'une commande de récolte : case crue de l'agent et distance à l'indice.</summary>
    public static void RecordGather(
        long tick,
        ulong agentId,
        GatherProductionCommand command,
        PrismBlockPosition? feet,
        string outcome)
    {
        if (!Enabled)
        {
            return;
        }

        // Toute la pierre, un échantillon du bois (une réussite sur vingt).
        if (!string.Equals(command.Item, "stone", StringComparison.Ordinal) &&
            !SampleWood(command))
        {
            return;
        }

        string feetText = feet is { } position
            ? string.Create(CultureInfo.InvariantCulture, $"{position.X},{position.Y},{position.Z}")
            : "none";
        string hintText = command.Hint is { } hint
            ? string.Create(CultureInfo.InvariantCulture, $"{hint.X},{hint.Y},{hint.Z}")
            : "none";
        long distance = -1;
        if (feet is { } here && command.Hint is { } cell)
        {
            distance = Math.Abs((long)cell.X - here.X) +
                       Math.Abs((long)cell.Y - here.Y) +
                       Math.Abs((long)cell.Z - here.Z);
        }

        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"S tick={tick} agent={agentId} item={command.Item} feet={feetText} hint={hintText} dist={distance} outcome={outcome}");
        Write(line);
    }

    // Un échantillon de bois suffit pour comparer : une ligne sur vingt.
    private static int _woodSeen;

    private static bool SampleWood(GatherProductionCommand command)
    {
        if (!string.Equals(command.Item, "log", StringComparison.Ordinal))
        {
            return false;
        }

        _woodSeen++;
        return _woodSeen % 20 == 0;
    }

    private static void Write(string line)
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
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
