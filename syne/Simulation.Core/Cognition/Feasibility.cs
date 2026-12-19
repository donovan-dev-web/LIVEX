// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Loi de faisabilité (REV-106) : un bénéfice qu'on ne vivra pas vaut zéro.

using Simulation.Core.Configuration;

namespace Simulation.Core.Cognition;

/// <summary>
/// Faisabilité d'un bénéfice : le <b>délai</b> de sa réalisation face à
/// l'<b>horizon</b> de survie restant de l'agent.
/// </summary>
/// <remarks>
/// <para>
/// Décision de Donovan (13 décembre 2026) : la <b>faisabilité d'abord</b>. Un
/// bénéfice que l'agent ne vivra pas pour recevoir vaut <b>zéro</b> — pas une
/// pondération, pas un coefficient, <b>zéro</b>. Sous l'horizon, le bénéfice
/// reste intact : aucune décote.
/// </para>
/// <para>
/// <b>Loi uniforme.</b> Elle ne nomme aucun désir : elle ne dit pas
/// « agriculture ». Un long trajet vers un repas et une récolte lointaine
/// passent par la même porte. Les durées de réalisation sont des <b>données</b>
/// de contenu et de configuration, pas des cas particuliers du code.
/// </para>
/// <para>
/// <b>Rien de prescrit.</b> Elle ne dit pas « ne cultive pas si tu as faim » :
/// elle dit « le bénéfice d'une chose que tu ne vivras pas ne vaut rien ». Le
/// choix reste entier dès que l'agent peut survivre jusqu'au paiement.
/// </para>
/// </remarks>
public readonly record struct Feasibility(double DelayTicks, double HorizonTicks)
{
    /// <summary>Vrai quand le bénéfice arrive dans l'horizon de survie restant.</summary>
    public bool Permits => DelayTicks <= HorizonTicks;

    /// <summary>Bénéfice barré : <c>0</c> s'il arrive trop tard, intact sinon.</summary>
    public double BenefitOf(double benefit) => Permits ? benefit : 0.0;
}

/// <summary>Calculs de la loi de faisabilité, à partir des lois du monde connues.</summary>
public static class FeasibilityLaw
{
    /// <summary>Pas de grille franchis par tick (loi du monde : une case par tick).</summary>
    public const double StepsPerTick = 1.0;

    /// <summary>
    /// Horizon de survie restant des besoins courants : ticks avant la limite
    /// irréversible du besoin le plus proche. Lue des taux de dérive et de l'état
    /// courant, sans croyance nouvelle. Un taux nul ne borne rien (infini).
    /// </summary>
    public static double HorizonTicks(BodyNeeds needs, NeedsSettings settings)
    {
        ArgumentNullException.ThrowIfNull(needs);
        ArgumentNullException.ThrowIfNull(settings);

        double hunger = settings.HungerRate > 0.0
            ? (BodyNeeds.MaxResource - needs.Hunger) / settings.HungerRate
            : double.PositiveInfinity;
        double thirst = settings.ThirstRate > 0.0
            ? (BodyNeeds.MaxResource - needs.Thirst) / settings.ThirstRate
            : double.PositiveInfinity;
        return Math.Min(hunger, thirst);
    }

    /// <summary>
    /// Horizon de survie pour un bénéfice différé : ticks avant la seule limite
    /// létale réelle du monde, la mort par épuisement d'énergie. La faim et la
    /// soif à 100 ne tuent pas et restent récupérables par <c>Consommer</c> :
    /// elles ne peuvent pas servir de plafond à une culture qui mûrit en 450
    /// ticks. Plancher pessimiste : énergie restante divisée par le coût de
    /// déplacement par tick (le repos et les repas l'étendent). Un coût nul ne
    /// borne rien (infini).
    /// </summary>
    public static double SurvivalHorizonTicks(BodyNeeds needs, ActionSettings actions, LifeSettings life)
    {
        ArgumentNullException.ThrowIfNull(needs);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(life);

        double aboveFatal = needs.Energy - life.DeathEnergyThreshold;
        if (aboveFatal <= 0.0)
        {
            return 0.0;
        }

        return actions.MoveEnergyCost > 0.0
            ? aboveFatal / actions.MoveEnergyCost
            : double.PositiveInfinity;
    }

    /// <summary>
    /// Délai de réalisation d'un bénéfice : le trajet vers le lieu du paiement
    /// (distance de grille divisée par les pas par tick) plus la durée de
    /// réalisation déclarée par le contenu (une culture mûrit, une fabrication
    /// dure).
    /// </summary>
    public static double DelayTicks(double travelDistance, double fulfillmentTicks) =>
        Math.Max(0.0, travelDistance) / StepsPerTick + Math.Max(0.0, fulfillmentTicks);
}
