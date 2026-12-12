// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Section de configuration (PlansSettings).

namespace Simulation.Core.Configuration;

public sealed class PlansSettings
{
    /// <summary>
    /// Bibliothèque de plans active (D3) — <b>vraie par défaut</b> (pile complète).
    /// Le drapeau <c>--disable plans</c> la retire.
    /// </summary>
    public bool Enabled { get; set; } = true;
}
