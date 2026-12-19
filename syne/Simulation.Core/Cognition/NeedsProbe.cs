// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using Simulation.Core.Configuration;

namespace Simulation.Core.Cognition;

/// <summary>
/// Trace des besoins (REV-126), en <b>lecture seule</b> : valeur de la faim, de
/// la soif et de la fatigue, seuil de déclenchement, et chaque satisfaction
/// appliquée (repas, boisson) avec son montant.
/// </summary>
/// <remarks>
/// Inerte hors <c>LIVEX_NEEDS_PROBE</c>. Elle ne change aucune valeur : sans
/// elle, « la faim reste haute » ne dit ni de combien ni depuis quand.
/// </remarks>
public static class NeedsProbe
{
    private static readonly string? Path = Environment.GetEnvironmentVariable("LIVEX_NEEDS_PROBE");

    private static readonly object Gate = new();

    public static bool Enabled => !string.IsNullOrWhiteSpace(Path);

    /// <summary>Tick courant, posé par la boucle couplée : la trace le lit sans le deviner.</summary>
    public static ulong CurrentTick { get; private set; }

    public static void SetTick(ulong tick) => CurrentTick = tick;

    /// <summary>Valeur courante des trois besoins, une ligne par tick et par agent.</summary>
    public static void Emit(ulong tick, ulong agentId, BodyNeeds needs, NeedsSettings settings)
    {
        if (ConsumptionProbe.IsEnabled)
        {
            ConsumptionProbe.ObserveNeeds(tick, agentId, needs);
        }

        if (!Enabled)
        {
            return;
        }

        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"NEED t={tick} a={agentId} " +
            $"faim={needs.Hunger:0.##} soif={needs.Thirst:0.##} fatigue={needs.Fatigue:0.##} " +
            $"seuil={settings.HungerTriggerThreshold:0.##}");
        Write(line);
    }

    /// <summary>Satisfaction appliquée : le besoin, le montant, et la valeur après.</summary>
    public static void EmitRecovery(
        ulong tick,
        ulong agentId,
        string need,
        double amount,
        double before,
        double after)
    {
        if (!Enabled)
        {
            return;
        }

        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"SAT t={tick} a={agentId} besoin={need} montant={amount:0.##} " +
            $"avant={before:0.##} apres={after:0.##}");
        Write(line);
    }

    private static void Write(string line)
    {
        lock (Gate)
        {
            File.AppendAllText(Path!, line + Environment.NewLine);
        }
    }
}
