// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Audit BL-19 des primitives optionnelles (plans, inventory, commitments,
//        salience, seasons, territories, books). Garde : elles sont actives par
//        défaut (règle de la pile complète, REV-73), et les primitives
//        d'observation seule (territoires, livres) ne peuvent pas modifier une
//        décision d'agent. L'audit statique de chaque primitive (lecture de son
//        état propre ou d'une abstraction globale déclarée, jamais d'un état
//        privé d'autrui) est consigné dans
//        docs/realignment-evidence/BL19-OPTIONAL-PRIMITIVES-AUDIT.md.

using System.Globalization;
using System.Text;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Loop;
using Simulation.Core.Prng;
using Simulation.Core.World;
using Xunit;
using WorldType = Simulation.Core.World.PrismWorldAdapter;

namespace Simulation.Core.Tests;

/// <summary>
/// Garde de l'audit BL-19, retournée par REV-73 : les primitives optionnelles
/// sont <b>activées par défaut</b> (la pile complète est la configuration de
/// référence), et les deux primitives purement observatrices (territoires,
/// livres) ne modifient aucune décision. L'audit garde aussi <b>l'ablation</b> :
/// chaque section peut être retirée, et la retirer doit rendre son mécanisme
/// inerte.
/// </summary>
public class OptionalPrimitivesAuditTests
{
    private static SimulationLoop BuildScenario(ulong seed, SimulationOptions? options = null)
    {
        var world = new WorldType(new WorldSize(500, 500), spatialCellSize: 50);
        Xoshiro256StarStar rng = Xoshiro256StarStar.Create(seed);
        for (ulong i = 1; i <= 50; i++)
        {
            (Entity entity, rng) = EntityFactory.CreateNext(EntityTemplate.DefaultA, world, rng, i, bornAt: 0);
            world.AddEntity(entity);
        }

        return new SimulationLoop(world, rng, options ?? ConfigLoader.LoadDefaults());
    }

    /// <summary>Journal de décisions comparable : position, énergie, intention et inventaire par entité.</summary>
    private static string DecisionLog(SimulationLoop loop, int ticks)
    {
        var log = new StringBuilder();
        for (int tick = 1; tick <= ticks; tick++)
        {
            loop.AdvanceOneTick();
            foreach (Entity entity in loop.World.Entities.OrderBy(e => e.Id.Value))
            {
                Simulation.Core.Cognition.MindState mind = loop.Cognition.MindOf(entity.Id.Value);
                log.Append(CultureInfo.InvariantCulture,
                    $"{tick}:{entity.Id.Value}:{entity.Position.X:0.00},{entity.Position.Y:0.00};E={mind.Needs.Energy:0.00};I={mind.Intention?.Kind.ToString() ?? "None"};\n");
            }
        }

        return log.ToString();
    }

    /// <summary>
    /// Sections actives par défaut après REV-73 (pile complète). <c>world.books</c>
    /// et <c>world.events</c> restent hors de cette liste : le premier est une API
    /// sans appelant en run, le second n'a aucun consommateur — ils ne s'allument
    /// pas tant qu'une fonction n'existe pas.
    /// </summary>
    private static void AssertCapabilityDefaultsOn(SimulationOptions options)
    {
        Assert.True(options.Agents.Actions.Plans.Enabled, "plans est actif par défaut");
        Assert.True(options.Agents.Actions.Inventory.Enabled, "inventory est actif par défaut");
        Assert.True(options.Agents.Actions.Salience.Enabled, "salience est actif par défaut");
        Assert.True(options.Agents.Actions.Commitments.Enabled, "commitments est actif par défaut");
        Assert.True(options.World.Seasons.Enabled, "seasons est actif par défaut");
        Assert.True(options.World.Territories.Enabled, "territories est actif par défaut");
        Assert.False(options.World.Books.Enabled, "books reste éteint : aucune action ne l'appelle");
        Assert.False(options.World.Events, "world.events reste éteint : aucun consommateur");
    }

    [Fact]
    public void Defaults_EnableEveryFunctionalCapability()
    {
        // Défauts intégrés : c'est la base de tout run sans surcouche.
        AssertCapabilityDefaultsOn(ConfigLoader.LoadDefaults());

        // Profil de référence rejoué explicitement (chemin HTTP/Launcher) : même
        // pile complète, sinon deux configurations de référence coexisteraient.
        AssertCapabilityDefaultsOn(SimulationProfiles.Reference());
    }

    [Fact]
    public void Ablation_TurnsEachCapabilityOff()
    {
        // Le drapeau n'a de sens que s'il retire vraiment la capacité : la même
        // graine, avec une section éteinte, doit rendre une trajectoire différente
        // dès qu'un mécanisme de décision est concerné.
        SimulationOptions full = ConfigLoader.LoadDefaults();
        string baseline = DecisionLog(BuildScenario(seed: 7, full), ticks: 120);

        foreach (string section in new[] { "inventory", "salience", "commitments" })
        {
            SimulationOptions ablated = ConfigLoader.LoadDefaults();
            switch (section)
            {
                case "inventory":
                    ablated.Agents.Actions.Inventory.Enabled = false;
                    break;
                case "salience":
                    ablated.Agents.Actions.Salience.Enabled = false;
                    break;
                case "commitments":
                    ablated.Agents.Actions.Commitments.Enabled = false;
                    break;
            }

            SimulationLoop loop = BuildScenario(seed: 7, ablated);
            for (int tick = 1; tick <= 120; tick++)
            {
                loop.AdvanceOneTick();
            }

            // L'ablation se prouve sur le MÉCANISME, pas seulement sur la
            // trajectoire : l'inventaire retiré n'existe plus (REV-41 notait déjà
            // qu'il ne changeait aucune décision du scénario de référence), et la
            // saillance retirée ne produit plus de score.
            if (section == "inventory")
            {
                foreach (Entity entity in loop.World.Entities)
                {
                    Assert.Null(loop.Cognition.MindOf(entity.Id.Value).Inventory);
                }
            }

            if (section == "salience")
            {
                foreach (Entity entity in loop.World.Entities)
                {
                    Assert.Equal(0.0, loop.Cognition.MindOf(entity.Id.Value).LastSalienceScore, 10);
                }
            }

            if (section == "commitments")
            {
                foreach (Entity entity in loop.World.Entities)
                {
                    Assert.Empty(loop.Cognition.MindOf(entity.Id.Value).Commitments);
                }
            }
        }

        // La saillance retirée change aussi la trajectoire observable : elle décide
        // quand délibérer, donc quand l'intention est conservée ou re-tirée.
        SimulationOptions noSalience = ConfigLoader.LoadDefaults();
        noSalience.Agents.Actions.Salience.Enabled = false;
        Assert.NotEqual(baseline, DecisionLog(BuildScenario(seed: 7, noSalience), ticks: 120));
    }

    [Fact]
    public void ObservationOnlyPrimitives_ChangeNoAgentDecision()
    {
        // Territoires (SYNE-073) et livres (SYNE-121) sont des primitives
        // d'observation/API : activées, elles n'ajoutent aucun candidat, aucun
        // score, aucune cible. Le journal de décisions doit rester identique.
        SimulationOptions on = ConfigLoader.LoadDefaults();
        on.World.Territories.Enabled = true;
        on.World.Territories.Zones.Add(new TerritoryZoneDefinition
        {
            Id = "zone-audit",
            CenterX = 250,
            CenterY = 250,
            Radius = 60,
        });
        on.World.Books.Enabled = true;

        string withObservation = DecisionLog(BuildScenario(seed: 7, on), ticks: 150);
        string baseline = DecisionLog(BuildScenario(seed: 7), ticks: 150);

        Assert.Equal(baseline, withObservation);
    }

    [Fact]
    public void EnabledActionPrimitives_RemainDeterministic()
    {
        // L'activation des primitives de décision (plans, inventory, salience,
        // commitments) change la trajectoire (elles ajoutent candidats/états),
        // mais reste strictement déterministe : même graine + mêmes drapeaux ⇒
        // même journal. Aucun état global non déterministe n'est injecté.
        SimulationOptions options = ConfigLoader.LoadDefaults();
        options.Agents.Actions.Inventory.Enabled = true;
        options.Agents.Actions.Plans.Enabled = true;
        options.Agents.Actions.Salience.Enabled = true;
        options.Agents.Actions.Commitments.Enabled = true;

        string first = DecisionLog(BuildScenario(seed: 42, options), ticks: 120);
        string second = DecisionLog(BuildScenario(seed: 42, options), ticks: 120);

        Assert.Equal(first, second);
    }
}
