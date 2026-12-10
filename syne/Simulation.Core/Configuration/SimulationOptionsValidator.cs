// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Validation des plages à l'import.

using Simulation.Core.Entities;

namespace Simulation.Core.Configuration;

/// <summary>
/// Validation des plages à l'import.
/// Une configuration invalide stoppe avec un message d'erreur explicite.
/// </summary>
public static partial class SimulationOptionsValidator
{
    public static IReadOnlyList<string> Validate(SimulationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var errors = new List<string>();

        if (options.Simulation.WorldWidth <= 0)
        {
            errors.Add($"simulation.worldWidth doit être &gt; 0 (reçu : {options.Simulation.WorldWidth}).");
        }

        if (options.Simulation.WorldHeight <= 0)
        {
            errors.Add($"simulation.worldHeight doit être &gt; 0 (reçu : {options.Simulation.WorldHeight}).");
        }

        if (options.Simulation.MaxTicks <= 0)
        {
            errors.Add($"simulation.maxTicks doit être &gt; 0 (reçu : {options.Simulation.MaxTicks}).");
        }

        if (options.Simulation.AutoSaveEveryNTicks <= 0)
        {
            errors.Add($"simulation.autoSaveEveryNTicks doit être &gt; 0 (reçu : {options.Simulation.AutoSaveEveryNTicks}).");
        }

        if (options.Simulation.MaxBackups < 0)
        {
            errors.Add($"simulation.maxBackups doit être &gt;= 0 (reçu : {options.Simulation.MaxBackups}).");
        }

        if (options.Simulation.TicksPerSecond <= 0)
        {
            errors.Add($"simulation.ticksPerSecond doit être &gt; 0 (reçu : {options.Simulation.TicksPerSecond}).");
        }

        if (options.Simulation.SimulatedSecondsPerTick is < SimulationClock.MinSimulatedSecondsPerTick
            or > SimulationClock.MaxSimulatedSecondsPerTick)
        {
            errors.Add(
                $"simulation.simulatedSecondsPerTick doit être dans " +
                $"[{SimulationClock.MinSimulatedSecondsPerTick}, {SimulationClock.MaxSimulatedSecondsPerTick}] " +
                $"(reçu : {options.Simulation.SimulatedSecondsPerTick}).");
        }

        if (!double.IsFinite(options.World.MetersPerUnit) || options.World.MetersPerUnit <= 0.0)
        {
            errors.Add($"world.metersPerUnit doit être &gt; 0 (reçu : {options.World.MetersPerUnit}).");
        }

        if (options.Agents.InitialCount < 0)
        {
            errors.Add($"agents.initialCount doit être &gt;= 0 (reçu : {options.Agents.InitialCount}).");
        }

        foreach (var (key, value) in options.Agents.Traits)
        {
            if (!double.IsFinite(value) || value < TraitSet.Min || value > TraitSet.Max)
            {
                errors.Add($"agents.traits.{key} doit être dans [{TraitSet.Min}, {TraitSet.Max}] (reçu : {value}).");
            }
        }

        if (options.Agents.TraitRanges is null)
        {
            errors.Add("agents.traitRanges ne peut pas être null.");
        }
        else
        {
            foreach (var (key, range) in options.Agents.TraitRanges)
            {
                if (!TraitSet.TraitNames.Contains(key, StringComparer.Ordinal))
                {
                    errors.Add($"agents.traitRanges.{key} ne correspond pas à un trait connu.");
                    continue;
                }

                if (range is null)
                {
                    errors.Add($"agents.traitRanges.{key} ne peut pas être null.");
                    continue;
                }

                if (!double.IsFinite(range.Min) || !double.IsFinite(range.Max)
                    || range.Min < TraitSet.Min || range.Max > TraitSet.Max || range.Min > range.Max)
                {
                    errors.Add(
                        $"agents.traitRanges.{key} doit définir min et max dans [{TraitSet.Min}, {TraitSet.Max}] avec min <= max.");
                }
            }
        }

        if (options.Agents.Perception.Radius <= 0)
        {
            errors.Add($"agents.perception.radius doit être &gt; 0 (reçu : {options.Agents.Perception.Radius}).");
        }
        else if (options.Agents.Perception.Radius < 20 || options.Agents.Perception.Radius > 70)
        {
            errors.Add($"agents.perception.radius doit être dans [20, 70] (décision n°6 — reçu : {options.Agents.Perception.Radius}).");
        }

        if (options.Agents.Perception.ConfidenceFalloff is < 0.0 or > 1.0)
        {
            errors.Add($"agents.perception.confidenceFalloff doit être dans [0, 1] (reçu : {options.Agents.Perception.ConfidenceFalloff}).");
        }

        if (options.Agents.Perception.RotationInterval is < 1 or > 64)
        {
            errors.Add($"agents.perception.rotationInterval doit être dans [1, 64] (reçu : {options.Agents.Perception.RotationInterval}).");
        }

        if (options.Random.Engine != "xoshiro256**")
        {
            errors.Add($"random.engine doit être \"xoshiro256**\" (reçu : \"{options.Random.Engine}\").");
        }

        if (options.Communication.MaxSendsPerTick < 0)
        {
            errors.Add($"communication.maxSendsPerTick doit être &gt;= 0 (reçu : {options.Communication.MaxSendsPerTick}).");
        }

        if (options.Communication.MaxReceivesPerTick < 0)
        {
            errors.Add($"communication.maxReceivesPerTick doit être &gt;= 0 (reçu : {options.Communication.MaxReceivesPerTick}).");
        }

        if (options.Communication.TransmissionRange is <= 0 or > 70)
        {
            errors.Add($"communication.transmissionRange doit être dans [1, 70] (reçu : {options.Communication.TransmissionRange}).");
        }

        if (options.Communication.MaxHops < 0)
        {
            errors.Add($"communication.maxHops doit être &gt;= 0 (reçu : {options.Communication.MaxHops}).");
        }

        if (options.Communication.SendEnergyCost < 0.0 || options.Communication.SendEnergyPayloadFactor < 0.0)
        {
            errors.Add("communication.sendEnergyCost et sendEnergyPayloadFactor doivent être &gt;= 0.");
        }

        if (options.Communication.ReceiveEnergyCost < 0.0 || options.Communication.ReceiveEnergyPayloadFactor < 0.0)
        {
            errors.Add("communication.receiveEnergyCost et receiveEnergyPayloadFactor doivent être &gt;= 0.");
        }

        if (options.Communication.IncomprehensionRate is < 0.0 or > 1.0)
        {
            errors.Add($"communication.incomprehensionRate doit être dans [0, 1] (reçu : {options.Communication.IncomprehensionRate}).");
        }

        if (options.Communication.HopConfidenceDecay is <= 0.0 or > 1.0)
        {
            errors.Add($"communication.hopConfidenceDecay doit être dans (0, 1] (reçu : {options.Communication.HopConfidenceDecay}).");
        }

        if (options.Agents.Memory.MaxCapacity <= 0)
        {
            errors.Add($"agents.memory.maxCapacity doit être &gt; 0 (reçu : {options.Agents.Memory.MaxCapacity}).");
        }

        if (options.Agents.Memory.RecallThreshold is < 0.0 or > 1.0)
        {
            errors.Add($"agents.memory.recallThreshold doit être dans [0, 1] (reçu : {options.Agents.Memory.RecallThreshold}).");
        }

        if (options.Agents.Memory.ObservationDecayRate < 0.0 ||
            options.Agents.Memory.EventDecayRate < 0.0 ||
            options.Agents.Memory.InteractionDecayRate < 0.0)
        {
            errors.Add("agents.memory.*DecayRate doivent être &gt;= 0.");
        }

        if (options.Agents.Needs.HungerRate < 0.0 || options.Agents.Needs.ThirstRate < 0.0 || options.Agents.Needs.FatigueRate < 0.0)
        {
            errors.Add("agents.needs.*Rate doivent être &gt;= 0.");
        }

        if (options.Agents.Needs.HungerTriggerThreshold is < 0.0 or > 100.0)
        {
            errors.Add($"agents.needs.hungerTriggerThreshold doit être dans [0, 100] (reçu : {options.Agents.Needs.HungerTriggerThreshold}).");
        }

        if (options.Agents.Needs.ThirstTriggerThreshold is < 0.0 or > 100.0)
        {
            errors.Add($"agents.needs.thirstTriggerThreshold doit être dans [0, 100] (reçu : {options.Agents.Needs.ThirstTriggerThreshold}).");
        }

        if (options.Agents.Needs.FatigueTriggerThreshold is < 0.0 or > 100.0)
        {
            errors.Add($"agents.needs.fatigueTriggerThreshold doit être dans [0, 100] (reçu : {options.Agents.Needs.FatigueTriggerThreshold}).");
        }

        if (options.Agents.Needs.SafetyDriftRate < 0.0 || options.Agents.Needs.SocialDriftRate < 0.0 || options.Agents.Needs.CuriosityDriftRate < 0.0)
        {
            errors.Add("agents.needs.*DriftRate doivent être &gt;= 0.");
        }

        if (options.Agents.Beliefs.UpdateStrength is <= 0.0 or > 1.0)
        {
            errors.Add($"agents.beliefs.updateStrength doit être dans (0, 1] (reçu : {options.Agents.Beliefs.UpdateStrength}).");
        }

        if (options.Agents.Beliefs.MaxChangePerSnap is <= 0.0 or > 1.0)
        {
            errors.Add($"agents.beliefs.maxChangePerSnap doit être dans (0, 1] (reçu : {options.Agents.Beliefs.MaxChangePerSnap}).");
        }

        if (options.Agents.Beliefs.ExpiredCap is < 0.0 or > 1.0)
        {
            errors.Add($"agents.beliefs.expiredCap doit être dans [0, 1] (reçu : {options.Agents.Beliefs.ExpiredCap}).");
        }

        if (options.Agents.Beliefs.TimeDecayPerTick is <= 0.0 or > 1.0)
        {
            errors.Add($"agents.beliefs.timeDecayPerTick doit être dans (0, 1] (reçu : {options.Agents.Beliefs.TimeDecayPerTick}).");
        }

        SpatialMemorySettings spatialMemory = options.Agents.Beliefs.SpatialMemory;
        if (spatialMemory.MaxChunksPerAgent < 1)
        {
            errors.Add($"agents.beliefs.spatialMemory.maxChunksPerAgent doit être >= 1 (reçu : {spatialMemory.MaxChunksPerAgent}).");
        }

        if (spatialMemory.DecayPerTick is <= 0.0 or > 1.0)
        {
            errors.Add($"agents.beliefs.spatialMemory.decayPerTick doit être dans (0, 1] (reçu : {spatialMemory.DecayPerTick}).");
        }

        if (spatialMemory.ForgetThreshold is < 0.0 or >= 1.0)
        {
            errors.Add($"agents.beliefs.spatialMemory.forgetThreshold doit être dans [0, 1) (reçu : {spatialMemory.ForgetThreshold}).");
        }

        ValidateKnowledge(options, errors);
        ValidatePlanner(options, errors);
        ValidateDesires(options, errors);

        if (options.Agents.Actions.Deliberation.IntervalTicks < 1)
        {
            errors.Add($"agents.actions.deliberation.intervalTicks doit être &gt;= 1 (reçu : {options.Agents.Actions.Deliberation.IntervalTicks}).");
        }

        if (options.Agents.Actions.Deliberation.AlignBonus <= 0.0)
        {
            errors.Add($"agents.actions.deliberation.alignBonus doit être &gt; 0 (reçu : {options.Agents.Actions.Deliberation.AlignBonus}).");
        }

        if (options.Agents.Actions.Deliberation.ActionSwitchMargin < 0.0)
        {
            errors.Add($"agents.actions.deliberation.actionSwitchMargin doit être &gt;= 0 (reçu : {options.Agents.Actions.Deliberation.ActionSwitchMargin}).");
        }

        if (options.Agents.Actions.Deliberation.ConflictTieMargin < 0.0)
        {
            errors.Add($"agents.actions.deliberation.conflictTieMargin doit être &gt;= 0 (reçu : {options.Agents.Actions.Deliberation.ConflictTieMargin}).");
        }

        if (options.Agents.Actions.Interruption.UtilityExcessMargin < 0.0)
        {
            errors.Add($"agents.actions.interruption.utilityExcessMargin doit être &gt;= 0 (reçu : {options.Agents.Actions.Interruption.UtilityExcessMargin}).");
        }

        if (options.Agents.Actions.Interruption.CriticalHunger is <= 0.0 or > 100.0)
        {
            errors.Add($"agents.actions.interruption.criticalHunger doit être dans (0, 100] (reçu : {options.Agents.Actions.Interruption.CriticalHunger}).");
        }

        if (options.Agents.Actions.Interruption.CriticalEnergy is < 0.0 or >= 100.0)
        {
            errors.Add($"agents.actions.interruption.criticalEnergy doit être dans [0, 100) (reçu : {options.Agents.Actions.Interruption.CriticalEnergy}).");
        }

        foreach (var (name, entry) in options.Agents.Actions.Catalog.Entries)
        {
            if (entry.EnergyCost is < 0.0)
            {
                errors.Add($"agents.actions.catalog.{name}.energyCost doit être &gt;= 0 (reçu : {entry.EnergyCost}).");
            }

            if (entry.EnergyRecovery is < 0.0)
            {
                errors.Add($"agents.actions.catalog.{name}.energyRecovery doit être &gt;= 0 (reçu : {entry.EnergyRecovery}).");
            }

            if (entry.FatigueRecovery is < 0.0)
            {
                errors.Add($"agents.actions.catalog.{name}.fatigueRecovery doit être &gt;= 0 (reçu : {entry.FatigueRecovery}).");
            }

            if (entry.HungerRecovery is < 0.0)
            {
                errors.Add($"agents.actions.catalog.{name}.hungerRecovery doit être &gt;= 0 (reçu : {entry.HungerRecovery}).");
            }

            if (entry.ThirstRecovery is < 0.0)
            {
                errors.Add($"agents.actions.catalog.{name}.thirstRecovery doit être &gt;= 0 (reçu : {entry.ThirstRecovery}).");
            }

            if (entry.ReserveConsumption is <= 0.0)
            {
                errors.Add($"agents.actions.catalog.{name}.reserveConsumption doit être &gt; 0 (reçu : {entry.ReserveConsumption}).");
            }
        }

        if (options.Groups.ReviewIntervalTicks < 1)
        {
            errors.Add($"groups.reviewIntervalTicks doit être &gt;= 1 (reçu : {options.Groups.ReviewIntervalTicks}).");
        }

        if (options.Groups.TrustThreshold is < 0.0 or > 1.0)
        {
            errors.Add($"groups.trustThreshold doit être dans [0, 1] (reçu : {options.Groups.TrustThreshold}).");
        }

        if (options.Groups.MinGroupSize < 2)
        {
            errors.Add($"groups.minGroupSize doit être &gt;= 2 (reçu : {options.Groups.MinGroupSize}).");
        }

        if (options.Groups.SharedBeliefBonus < 0.0 || options.Groups.GoalAlignmentBonus < 0.0)
        {
            errors.Add("groups.sharedBeliefBonus et groups.goalAlignmentBonus doivent être &gt;= 0.");
        }

        if (options.Groups.ConsensusThreshold is < 0.0 or > 1.0)
        {
            errors.Add($"groups.consensusThreshold doit être dans [0, 1] (reçu : {options.Groups.ConsensusThreshold}).");
        }

        // Confiance par co-présence (REV-02, décision P2) : les valeurs ne sont
        // contrôlées que lorsque la règle est allumée — un profil de référence la
        // laisse éteinte et ne doit rien payer pour son existence.
        if (options.Groups.CoPresenceTrust.Enabled)
        {
            if (options.Groups.CoPresenceTrust.Radius <= 0.0)
            {
                errors.Add($"groups.coPresenceTrust.radius doit être > 0 (reçu : {options.Groups.CoPresenceTrust.Radius}).");
            }

            if (options.Groups.CoPresenceTrust.BonusPerTick <= 0.0)
            {
                errors.Add($"groups.coPresenceTrust.bonusPerTick doit être > 0 (reçu : {options.Groups.CoPresenceTrust.BonusPerTick}).");
            }

            if (options.Groups.CoPresenceTrust.Ceiling is <= 0.0 or > 1.0)
            {
                errors.Add($"groups.coPresenceTrust.ceiling doit être dans ]0, 1] (reçu : {options.Groups.CoPresenceTrust.Ceiling}).");
            }
        }

        if (options.Reproduction.IntervalTicks < 1)
        {
            errors.Add($"reproduction.intervalTicks doit être &gt;= 1 (reçu : {options.Reproduction.IntervalTicks}).");
        }

        if (options.Reproduction.ConsentTrustThreshold is < 0.0 or > 1.0)
        {
            errors.Add($"reproduction.consentTrustThreshold doit être dans [0, 1] (reçu : {options.Reproduction.ConsentTrustThreshold}).");
        }

        if (options.Reproduction.MaxBirthsPerTick < 0)
        {
            errors.Add($"reproduction.maxBirthsPerTick doit être &gt;= 0 (reçu : {options.Reproduction.MaxBirthsPerTick}).");
        }

        if (options.Reproduction.MergeRange <= 0)
        {
            errors.Add($"reproduction.mergeRange doit être &gt; 0 (reçu : {options.Reproduction.MergeRange}).");
        }

        if (options.Reproduction.MergeMinimumEnergy is < 0.0 or > 100.0)
        {
            errors.Add($"reproduction.mergeMinimumEnergy doit être dans [0, 100] (reçu : {options.Reproduction.MergeMinimumEnergy}).");
        }

        if (options.Agents.Inheritance.Dominance is < 0.0 or > 1.0)
        {
            errors.Add($"agents.inheritance.dominance doit être dans [0, 1] (reçu : {options.Agents.Inheritance.Dominance}).");
        }

        if (options.Agents.Inheritance.MutationRate is < 0.0 or > 1.0)
        {
            errors.Add($"agents.inheritance.mutationRate doit être dans [0, 1] (reçu : {options.Agents.Inheritance.MutationRate}).");
        }

        if (options.Agents.Inheritance.MutationMagnitude < 0.0)
        {
            errors.Add($"agents.inheritance.mutationMagnitude doit être &gt;= 0 (reçu : {options.Agents.Inheritance.MutationMagnitude}).");
        }

        if (options.Agents.Inheritance.SalienceThreshold is <= 0.0 or > 1.0)
        {
            errors.Add($"agents.inheritance.salienceThreshold doit être dans (0, 1] (reçu : {options.Agents.Inheritance.SalienceThreshold}).");
        }

        if (options.Agents.Life.DeathEnergyThreshold is < 0.0 or >= 100.0)
        {
            errors.Add($"agents.life.deathEnergyThreshold doit être dans [0, 100) (reçu : {options.Agents.Life.DeathEnergyThreshold}).");
        }

        if (string.IsNullOrWhiteSpace(options.Agents.Life.EnergyExhaustionCause))
        {
            errors.Add("agents.life.energyExhaustionCause ne doit pas être vide.");
        }

        if (options.Agents.Pathfinding.CellSize <= 0.0)
        {
            errors.Add($"agents.pathfinding.cellSize doit être &gt; 0 (reçu : {options.Agents.Pathfinding.CellSize}).");
        }

        if (options.Agents.Pathfinding.MaxExpansionCells < 1)
        {
            errors.Add($"agents.pathfinding.maxExpansionCells doit être &gt;= 1 (reçu : {options.Agents.Pathfinding.MaxExpansionCells}).");
        }

        if (options.Agents.Pathfinding.CacheCapacity < 0)
        {
            errors.Add($"agents.pathfinding.cacheCapacity doit être &gt;= 0 (reçu : {options.Agents.Pathfinding.CacheCapacity}).");
        }

        foreach (var (key, spec) in new[]
                 {
                     ("food", options.Resources.Food),
                     ("water", options.Resources.Water),
                     ("wood", options.Resources.Wood),
                     ("mineral", options.Resources.Mineral),
                 })
        {
            if (spec.Initial < 0)
            {
                errors.Add($"resources.{key}.initial doit être &gt;= 0 (reçu : {spec.Initial}).");
            }

            if (spec.RegenerationRate < 0.0)
            {
                errors.Add($"resources.{key}.regenerationRate doit être &gt;= 0 (reçu : {spec.RegenerationRate}).");
            }

            if (spec.DegradationTick is <= 0)
            {
                errors.Add($"resources.{key}.degradationTick doit être &gt; 0 ou absent (reçu : {spec.DegradationTick}).");
            }
        }

        if (options.World.ObstacleLayout.Count > 0 && !options.World.Obstacles)
        {
            errors.Add("world.obstacleLayout est fourni alors que world.obstacles est false — activer world.obstacles pour placer le layout.");
        }

        foreach (StaticObstacleSettings obstacle in options.World.ObstacleLayout)
        {
            if (string.IsNullOrWhiteSpace(obstacle.Id))
            {
                errors.Add("world.obstacleLayout[].id ne doit pas être vide.");
            }

            if (obstacle.Radius <= 0)
            {
                errors.Add($"world.obstacleLayout[{obstacle.Id}].radius doit être &gt; 0 (reçu : {obstacle.Radius}).");
            }

            if (options.Simulation.WorldWidth > 0 &&
                (obstacle.X < 0 || obstacle.X > options.Simulation.WorldWidth))
            {
                errors.Add($"world.obstacleLayout[{obstacle.Id}].x doit être dans [0, worldWidth] (reçu : {obstacle.X}).");
            }

            if (options.Simulation.WorldHeight > 0 &&
                (obstacle.Y < 0 || obstacle.Y > options.Simulation.WorldHeight))
            {
                errors.Add($"world.obstacleLayout[{obstacle.Id}].y doit être dans [0, worldHeight] (reçu : {obstacle.Y}).");
            }
        }

        if (options.World.Seasons.SeasonLengthTicks <= 0)
        {
            errors.Add($"world.seasons.seasonLengthTicks doit être &gt; 0 (reçu : {options.World.Seasons.SeasonLengthTicks}).");
        }

        if (Simulation.Core.World.Seasons.TryParse(options.World.Seasons.InitialSeason) is null)
        {
            errors.Add($"world.seasons.initialSeason doit être l'une de {{spring, summer, autumn, winter}} (reçu : \"{options.World.Seasons.InitialSeason}\").");
        }

        var seen = new HashSet<Simulation.Core.World.Season>();
        foreach (SeasonDefinition definition in options.World.Seasons.Cycle)
        {
            Simulation.Core.World.Season? parsed = Simulation.Core.World.Seasons.TryParse(definition.Name);
            if (parsed is null)
            {
                errors.Add($"world.seasons.cycle[].name doit être l'une de {{spring, summer, autumn, winter}} (reçu : \"{definition.Name}\").");
                continue;
            }

            if (!seen.Add(parsed.Value))
            {
                errors.Add($"world.seasons.cycle définit deux fois la saison \"{definition.Name}\" — une seule entrée par saison attendue.");
            }

            if (definition.FoodFactor < 0 || definition.WaterFactor < 0 || definition.WoodFactor < 0 || definition.MineralFactor < 0)
            {
                errors.Add($"world.seasons.cycle[{definition.Name}] : les facteurs de régénération doivent être &gt;= 0.");
            }
        }

        foreach (Simulation.Core.World.Season season in Enum.GetValues<Simulation.Core.World.Season>())
        {
            if (!seen.Contains(season))
            {
                errors.Add($"world.seasons.cycle doit définir les 4 saisons — manquante : \"{Simulation.Core.World.Seasons.Name(season)}\".");
            }
        }

        if (options.World.Territories.Zones.Count > 0 && !options.World.Territories.Enabled)
        {
            errors.Add("world.territories.zones est fournie alors que world.territories.enabled est false — activer le suivi du territoire pour placer les zones.");
        }

        var zoneIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (TerritoryZoneDefinition zone in options.World.Territories.Zones)
        {
            if (string.IsNullOrWhiteSpace(zone.Id))
            {
                errors.Add("world.territories.zones[].id ne doit pas être vide.");
            }

            if (!zoneIds.Add(zone.Id))
            {
                errors.Add($"world.territories.zones définit deux fois l'identifiant \"{zone.Id}\" — un identifiant unique par zone attendu.");
            }

            if (zone.Radius <= 0)
            {
                errors.Add($"world.territories.zones[{zone.Id}].radius doit être &gt; 0 (reçu : {zone.Radius}).");
            }

            if (options.Simulation.WorldWidth > 0 &&
                (zone.CenterX < 0 || zone.CenterX > options.Simulation.WorldWidth))
            {
                errors.Add($"world.territories.zones[{zone.Id}].centerX doit être dans [0, worldWidth] (reçu : {zone.CenterX}).");
            }

            if (options.Simulation.WorldHeight > 0 &&
                (zone.CenterY < 0 || zone.CenterY > options.Simulation.WorldHeight))
            {
                errors.Add($"world.territories.zones[{zone.Id}].centerY doit être dans [0, worldHeight] (reçu : {zone.CenterY}).");
            }
        }

        if (!double.IsFinite(options.World.Books.WriteCostEnergy) || options.World.Books.WriteCostEnergy < 0.0)
        {
            errors.Add($"world.books.writeCostEnergy doit être fini et >= 0 (reçu : {options.World.Books.WriteCostEnergy}).");
        }

        if (!double.IsFinite(options.World.Books.ReadBenefit) || options.World.Books.ReadBenefit < 0.0)
        {
            errors.Add($"world.books.readBenefit doit être fini et >= 0 (reçu : {options.World.Books.ReadBenefit}).");
        }

        if (!double.IsFinite(options.Simulation.WorldCellSize) || options.Simulation.WorldCellSize <= 0.0)
        {
            errors.Add($"simulation.worldCellSize doit être fini et > 0 (reçu : {options.Simulation.WorldCellSize}).");
        }

        if (!double.IsFinite(options.Agents.Perception.SpatialCellSize) || options.Agents.Perception.SpatialCellSize <= 0.0)
        {
            errors.Add($"agents.perception.spatialCellSize doit être fini et > 0 (reçu : {options.Agents.Perception.SpatialCellSize}).");
        }

        errors.AddRange(FindNonFiniteNumbers(options));

        return errors;
    }

    /// <summary>
    /// Recettes déclarées (SYNE-222) : une recette désactivée dont la liste n'est
    /// pas vide est une coquille (même doctrine que <c>world.obstacleLayout</c>),
    /// un identifiant vide ou dupliqué rendrait la connaissance ambiguë, et une
    /// quantité non positive produirait une croyance inutilisable.
    /// </summary>
    /// <summary>
    /// Planificateur (SYNE-223) : un plan doit pouvoir porter au moins une étape,
    /// et une capacité de cache négative n'a pas de sens (0 = cache désactivé).
    /// </summary>
    private static void ValidatePlanner(SimulationOptions options, List<string> errors)
    {
        PlannerSettings planner = options.Agents.Planner;
        if (planner.MaxPlanSteps < 1)
        {
            errors.Add($"agents.planner.maxPlanSteps doit être >= 1 (reçu : {planner.MaxPlanSteps}).");
        }

        if (planner.CacheCapacity < 0)
        {
            errors.Add($"agents.planner.cacheCapacity doit être >= 0 (reçu : {planner.CacheCapacity}).");
        }
    }

    /// <summary>
    /// Désirs instrumentaux (SYNE-222) : un horizon d'anticipation au moins d'un
    /// tick et une réserve visée d'au moins une unité ; et un stock exige un
    /// contenant — la section est refusée si l'inventaire est inactif, plutôt que
    /// de produire des désirs qu'aucune action ne peut satisfaire.
    /// </summary>
    private static void ValidateDesires(SimulationOptions options, List<string> errors)
    {
        InstrumentalSettings instrumental = options.Agents.Desires.Instrumental;
        if (instrumental.AnticipateTicks < 1)
        {
            errors.Add($"agents.desires.instrumental.anticipateTicks doit être >= 1 (reçu : {instrumental.AnticipateTicks}).");
        }

        if (instrumental.ReserveTarget < 1)
        {
            errors.Add($"agents.desires.instrumental.reserveTarget doit être >= 1 (reçu : {instrumental.ReserveTarget}).");
        }

        if (instrumental.Enabled && !options.Agents.Actions.Inventory.Enabled)
        {
            errors.Add("agents.desires.instrumental.enabled exige agents.actions.inventory.enabled : une réserve de nourriture n'existe pas sans inventaire.");
        }

        ProductionSettings production = options.Agents.Desires.Production;
        if (production.Enabled && production.Goals.Count == 0)
        {
            errors.Add("agents.desires.production.enabled exige au moins un objectif dans agents.desires.production.goals.");
        }

        var goals = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < production.Goals.Count; index++)
        {
            string goal = production.Goals[index];
            if (string.IsNullOrWhiteSpace(goal))
            {
                errors.Add($"agents.desires.production.goals[{index}] ne doit pas être vide.");
            }
            else if (!goals.Add(goal))
            {
                errors.Add($"agents.desires.production.goals définit deux fois \"{goal}\" — un objectif n'a de sens qu'une fois.");
            }
        }

        if (!double.IsFinite(production.Benefit) || production.Benefit < 0.0)
        {
            errors.Add($"agents.desires.production.benefit doit être un nombre fini >= 0 (reçu : {production.Benefit}).");
        }

        if (production.MaxPlanNodes < 1)
        {
            errors.Add($"agents.desires.production.maxPlanNodes doit être >= 1 (reçu : {production.MaxPlanNodes}).");
        }

        if (production.RetryTicks < 0)
        {
            errors.Add($"agents.desires.production.retryTicks doit être >= 0 (reçu : {production.RetryTicks}).");
        }
    }

    private static void ValidateKnowledge(SimulationOptions options, List<string> errors)
    {
        KnowledgeSettings knowledge = options.Agents.Knowledge;
        if (knowledge.Recipes.Count > 0 && !knowledge.Enabled)
        {
            errors.Add("agents.knowledge.recipes est fourni alors que agents.knowledge.enabled est false — activer la connaissance déclarée pour injecter les recettes.");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < knowledge.Recipes.Count; index++)
        {
            RecipeKnowledgeSettings recipe = knowledge.Recipes[index];
            // Une recette sans identifiant n'est pas indexée par son nom dans les
            // chemins d'erreur, mais le reste de ses lignes est quand même validé :
            // s'arrêter ici masquerait une quantité nulle derrière un id vide.
            string label = string.IsNullOrWhiteSpace(recipe.Id) ? index.ToString(System.Globalization.CultureInfo.InvariantCulture) : recipe.Id;
            if (string.IsNullOrWhiteSpace(recipe.Id))
            {
                errors.Add($"agents.knowledge.recipes[{index}].id ne doit pas être vide.");
            }
            else if (!seen.Add(recipe.Id))
            {
                errors.Add($"agents.knowledge.recipes définit deux fois la recette \"{recipe.Id}\" — un identifiant unique par recette attendu.");
            }

            if (recipe.Station is not null && string.IsNullOrWhiteSpace(recipe.Station))
            {
                errors.Add($"agents.knowledge.recipes[{label}].station, quand elle est fournie, ne doit pas être vide.");
            }

            if (recipe.Outputs.Count == 0)
            {
                errors.Add($"agents.knowledge.recipes[{label}].outputs doit déclarer au moins une sortie.");
            }

            if (recipe.Inputs.Count == 0)
            {
                errors.Add($"agents.knowledge.recipes[{label}].inputs doit déclarer au moins une entrée.");
            }

            ValidateIngredients(recipe.Inputs, $"agents.knowledge.recipes[{label}].inputs", errors);
            ValidateIngredients(recipe.Outputs, $"agents.knowledge.recipes[{label}].outputs", errors);
        }
    }

    private static void ValidateIngredients(
        List<RecipeIngredientSettings> ingredients,
        string path,
        List<string> errors)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (RecipeIngredientSettings ingredient in ingredients)
        {
            if (string.IsNullOrWhiteSpace(ingredient.Item))
            {
                errors.Add($"{path}[].item ne doit pas être vide.");
                continue;
            }

            if (!seen.Add(ingredient.Item))
            {
                errors.Add($"{path} définit deux fois l'objet \"{ingredient.Item}\" — une seule ligne par objet attendue.");
            }

            if (ingredient.Quantity < 1)
            {
                errors.Add($"{path}[{ingredient.Item}].quantity doit être >= 1 (reçu : {ingredient.Quantity}).");
            }
        }
    }
}
