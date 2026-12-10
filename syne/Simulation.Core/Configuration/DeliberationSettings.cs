// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Section de configuration (DeliberationSettings).

namespace Simulation.Core.Configuration;

public sealed class DeliberationSettings
{
    /// <summary>Fréquence de délibération : ticks entre deux délibérations (défaut 10).</summary>
    public int IntervalTicks { get; set; } = 10;

    /// <summary>Bonus d'alignement avec l'objectif courant (×1.2).</summary>
    public double AlignBonus { get; set; } = 1.2;

    // Arbitrage A0-3 (17/10/2026) : `collectiveAlignBonus` reste supprimé.
    // Le consensus peut servir de repli d'action si aucun choix individuel
    // valide n'existe, sans modifier les scores d'utilité.

    /// <summary>Marge anti-oscillation (hystérésis) : passer à une nouvelle action seulement si elle dépasse l'action courante de cette marge (défaut 0.05).</summary>
    public double ActionSwitchMargin { get; set; } = 0.05;

    /// <summary>Marge de conflit de priorités : candidats à moins de cette marge du maximum → résolution probabiliste confiance×force.</summary>
    public double ConflictTieMargin { get; set; } = 0.5;
}
