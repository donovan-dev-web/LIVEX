// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : EventSensor - partie World.

using System.Globalization;
using System.Text.Json.Nodes;
using Simulation.Core.Communication;
using Simulation.Core.Population;
using Simulation.Core.Social;

namespace Simulation.Core.Observability;


using System.Globalization;
using System.Text.Json.Nodes;
using Simulation.Core.Communication;
using Simulation.Core.Population;
using Simulation.Core.Social;

public static partial class EventSensor
{

    /// <summary>
    /// Événement <c>world.season_changed</c> (SYNE-072) : basculement d'une saison à
    /// l'autre au tick du changement (cycle actif <c>world.seasons.enabled</c>) —
    /// déterminisme total (fonction pure du tick, 0 tirage PRNG).
    /// Événement d'environnement (pas d'agent porteur) : saisons précédente et courante
    /// en clé JSON camelCase.
    /// </summary>
    public static ExternalEvent SeasonChanged(ulong tick, Simulation.Core.Configuration.SeasonChange change)
    {
        var value = new System.Text.Json.Nodes.JsonObject
        {
            ["previous"] = World.Seasons.Name(change.Previous),
            ["current"] = World.Seasons.Name(change.Current),
        };
        return new ExternalEvent(
            ObservabilityContract.SeasonChanged,
            tick,
            TargetId: World.Seasons.Name(change.Current),
            Value: value);
    }


    /// <summary>
    /// Événement <c>world.territory_membership_changed</c> (SYNE-073) :
    /// une entité est **entrée dans** ou **sortie de** la zone d'un « point de survie »
    /// au tick du franchissement (suivi actif <c>world.territories.enabled</c>) —
    /// déterminisme total (appartenance = fonction pure des positions, 0 tirage PRNG,
    /// Porteur : l'entité (AgentId), cible : la zone (TargetId),
    /// charge utile : le sens du changement {kind} (camelCase).
    /// </summary>
    public static ExternalEvent TerritoryMembershipChanged(ulong tick, Simulation.Core.World.TerritoryMembershipChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var value = new System.Text.Json.Nodes.JsonObject
        {
            ["kind"] = change.Kind == Simulation.Core.World.TerritoryMembershipChangeKind.Entered ? "entered" : "left",
        };
        return new ExternalEvent(
            ObservabilityContract.TerritoryMembershipChanged,
            tick,
            AgentId: change.EntityId.ToString(CultureInfo.InvariantCulture),
            TargetId: change.Zone.Id,
            Value: value);
    }


}
