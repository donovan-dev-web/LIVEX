// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Connaissance d'atteignabilité (REV-131) : le fait du terrain offert à la cognition.

namespace Simulation.Core.Cognition;

/// <summary>
/// Connaissance d'atteignabilité (REV-131) : une case praticable est-elle dans la
/// même composante de marche que l'agent ?
/// </summary>
/// <remarks>
/// Ce n'est pas une règle de conduite : c'est un <b>fait du terrain</b> offert à la
/// cognition, comme une croyance de gisement. La cognition s'en sert pour ne viser
/// que des lieux atteignables ; aucune consigne n'est donnée sur ce qu'elle doit
/// en faire. Coordonnées en blocs (cases entières), jamais en unités continues.
/// Sans instance fournie, la connaissance est absente et le comportement reste
/// inchangé (les runs sans monde externe ne la branchent pas).
/// </remarks>
public interface IReachabilityKnowledge
{
    /// <summary>
    /// Vrai si les cases (<paramref name="fromX"/>, <paramref name="fromY"/>) et
    /// (<paramref name="toX"/>, <paramref name="toY"/>) sont dans la même composante
    /// de marche. Une case non praticable, ou hors du monde, n'est jamais joignable.
    /// </summary>
    bool CanReach(int fromX, int fromY, int toX, int toY);
}
