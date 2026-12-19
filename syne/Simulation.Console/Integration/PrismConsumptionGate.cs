// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Core.Cognition;

namespace Simulation.Console.Integration;

/// <summary>
/// Loi « manger exige de la nourriture » (REV-93 § 17) : une décision de
/// consommation n'est suivie que si une commande <c>Consommer</c> a réellement été
/// émise, et la faim d'un <c>Eat</c> n'est rendue que si l'hôte confirme un
/// <c>item_consumed</c>. Aucune décision, aucun seuil, aucune pondération.
/// </summary>
public static class PrismConsumptionGate
{
    /// <summary>
    /// Une consommation en attente n'est enregistrée que pour une commande
    /// <c>Consommer</c> ; un <c>Eat</c> sans aliment porté, traduit en
    /// <c>ObtenirObjet</c>, n'entre pas dans l'attente.
    /// </summary>
    public static bool ShouldAwaitConsumption(string commandKind, DesireKind chosen) =>
        commandKind == "Consommer" && chosen is DesireKind.Eat or DesireKind.Drink;

    /// <summary>
    /// La faim d'un <c>Eat</c> n'est appliquée que si la fin de commande porte un
    /// <c>item_consumed</c> réel ; <c>Drink</c> garde son chemin existant.
    /// </summary>
    public static bool ShouldApplyExternalConsumption(DesireKind chosen, bool itemConsumed) =>
        chosen != DesireKind.Eat || itemConsumed;
}
