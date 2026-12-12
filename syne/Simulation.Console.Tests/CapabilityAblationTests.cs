// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Règle du projet (REV-73) — la pile complète est la configuration de
//        référence ; les drapeaux ne servent qu'à RETIRER une capacité. Ce fichier
//        prouve que chaque section allumée s'éteint par `--disable` et que
//        l'ablation est réelle (état du mécanisme, et trajectoire quand elle bouge).

using System.Globalization;
using System.Text;
using Simulation.Core.Cognition;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Loop;
using Simulation.Core.Prng;
using Simulation.Core.World;
using Xunit;
using WorldType = Simulation.Core.World.PrismWorldAdapter;

namespace Simulation.Console.Tests;

/// <summary>
/// Ablation de la pile complète : chaque section active par défaut a un drapeau
/// explicite (<c>--disable &lt;section&gt;</c>), et la retirer change bien ce que la
/// section fait.
/// </summary>
public sealed class CapabilityAblationTests
{
    private const ulong FnvOffsetBasis = 14695981039346656037UL;
    private const ulong FnvPrime = 1099511628211UL;

    /// <summary>Prédicat de section éteinte, nommé par la clé de <c>--disable</c>.</summary>
    private static bool IsDisabled(SimulationOptions options, string section) => section switch
    {
        "knowledge" => !options.Agents.Knowledge.Enabled,
        "planner" => !options.Agents.Planner.Enabled,
        "plans" => !options.Agents.Actions.Plans.Enabled,
        "inventory" => !options.Agents.Actions.Inventory.Enabled,
        "salience" => !options.Agents.Actions.Salience.Enabled,
        "commitments" => !options.Agents.Actions.Commitments.Enabled,
        "instrumental" => !options.Agents.Desires.Instrumental.Enabled,
        "production" => !options.Agents.Desires.Production.Enabled,
        "seasons" => !options.World.Seasons.Enabled,
        "territories" => !options.World.Territories.Enabled,
        "co-presence" => !options.Groups.CoPresenceTrust.Enabled,
        "relay" => !options.Communication.RelayEnabled,
        _ => throw new ArgumentOutOfRangeException(nameof(section), section, "Section inconnue."),
    };

    [Fact]
    public void SansDrapeau_ToutesLesSections_SontActives()
    {
        SimulationOptions options = Program.ResolveOptions(CliOptions.Parse([]));

        foreach (string section in CliOptions.DisableableSections)
        {
            Assert.False(IsDisabled(options, section), $"« {section} » doit être actif sans drapeau.");
        }

        // Les deux clés inertes restent éteintes : aucune fonction à allumer.
        Assert.False(options.World.Events);
        Assert.False(options.World.Books.Enabled);
    }

    [Fact]
    public void ChaqueSection_S_EteintParSonDrapeau()
    {
        foreach (string section in CliOptions.DisableableSections)
        {
            SimulationOptions options = Program.ResolveOptions(
                CliOptions.Parse(["--disable", section]));

            Assert.True(IsDisabled(options, section), $"« {section} » doit s'éteindre par --disable.");

            // Une section retirée n'empêche pas la configuration de rester valide.
            Assert.Empty(SimulationOptionsValidator.Validate(options));
        }
    }

    [Fact]
    public void PlusieursSections_SeRetirentEnUneFois_EtLeDrapeauEstRepetable()
    {
        SimulationOptions options = Program.ResolveOptions(
            CliOptions.Parse(["--disable", "salience,seasons", "--disable", "relay"]));

        Assert.True(IsDisabled(options, "salience"));
        Assert.True(IsDisabled(options, "seasons"));
        Assert.True(IsDisabled(options, "relay"));
        Assert.False(IsDisabled(options, "planner"));
    }

    [Fact]
    public void DesirsInstrumentaux_S_EteignentAvecLInventaire()
    {
        // Un stock n'existe pas sans contenant : le drapeau d'inventaire entraîne
        // l'ablation des désirs instrumentaux, sinon la configuration serait refusée.
        SimulationOptions options = Program.ResolveOptions(CliOptions.Parse(["--disable", "inventory"]));

        Assert.True(IsDisabled(options, "inventory"));
        Assert.True(IsDisabled(options, "instrumental"));
        Assert.Empty(SimulationOptionsValidator.Validate(options));
    }

    [Fact]
    public void SectionInconnue_EstRefusee()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(
            () => CliOptions.Parse(["--disable", "teleportation"]));

        Assert.Contains("Section inconnue pour --disable", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void LeDrapeau_RetireVraimentUnMecanisme_DeLaTrajectoire()
    {
        // La saillance décide quand délibérer : la retirer doit changer la
        // trajectoire observable, pas seulement un booléen de configuration.
        ulong reference = Trajectory(Program.ResolveOptions(CliOptions.Parse([])));
        ulong ablated = Trajectory(Program.ResolveOptions(CliOptions.Parse(["--disable", "salience"])));

        Assert.NotEqual(reference, ablated);
    }

    [Fact]
    public void LeDrapeau_RetireLeMecanisme_SansToucherALaDeterminisme()
    {
        // Deux exécutions de la même graine, même ablation ⇒ même empreinte.
        ulong first = Trajectory(Program.ResolveOptions(CliOptions.Parse(["--disable", "salience"])));
        ulong second = Trajectory(Program.ResolveOptions(CliOptions.Parse(["--disable", "salience"])));

        Assert.Equal(first, second);
    }

    [Fact]
    public void SimulationReference_AppliqueLeProfilDeReference()
    {
        // `--simulation reference` ne change aucune option aujourd'hui (le profil
        // vaut les défauts, ADR-016) mais il applique désormais le profil EXPLICITE
        // au lieu du seul défaut : le drapeau fait ce qu'il annonce.
        SimulationOptions viaFlag = Program.ResolveOptions(CliOptions.Parse(["--simulation", "reference"]));

        Assert.Equal(
            ConfigLoader.ToJson(SimulationProfiles.Reference()),
            ConfigLoader.ToJson(viaFlag));
    }

    [Fact]
    public void SimulationReference_SurcoucheConfig_GardeLaPrioriteDeLaConfig()
    {
        string path = Path.Combine(Path.GetTempPath(), $"livex-reference-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, """{"simulation":{"worldWidth":800}}""");
        try
        {
            SimulationOptions options = Program.ResolveOptions(
                CliOptions.Parse(["--simulation", "reference", "--config", path]));

            Assert.Equal(800, options.Simulation.WorldWidth);
            // Le reste du profil de référence tient.
            Assert.Equal(20_000, options.Resources.Food.Initial);
            Assert.True(options.Agents.Desires.Production.Enabled);
        }
        finally
        {
            File.Delete(path);
        }
    }

    // ── Outillage de mesure ──

    private static SimulationLoop Build(SimulationOptions options)
    {
        var world = new WorldType(new WorldSize(500, 500), spatialCellSize: 50);
        Xoshiro256StarStar rng = Xoshiro256StarStar.Create(12345);
        for (ulong i = 1; i <= 25; i++)
        {
            (Entity entity, Xoshiro256StarStar next) =
                EntityFactory.CreateNext(EntityTemplate.DefaultA, world, rng, i, bornAt: 0);
            rng = next;
            world.AddEntity(entity);
        }

        return new SimulationLoop(world, rng, options);
    }

    /// <summary>Empreinte FNV-1a de la trajectoire (position, énergie, intention) sur 120 ticks.</summary>
    private static ulong Trajectory(SimulationOptions options)
    {
        SimulationLoop loop = Build(options);
        var log = new StringBuilder();
        for (int tick = 1; tick <= 120; tick++)
        {
            loop.AdvanceOneTick();
            foreach (Entity entity in loop.World.Entities.OrderBy(entity => entity.Id.Value))
            {
                MindState mind = loop.Cognition.MindOf(entity.Id.Value);
                log.Append(CultureInfo.InvariantCulture,
                    $"{tick}:{entity.Id.Value}:{entity.Position.X:0.00},{entity.Position.Y:0.00};" +
                    $"E={mind.Needs.Energy:0.00};I={mind.Intention?.Kind.ToString() ?? "None"}\n");
            }
        }

        ulong hash = FnvOffsetBasis;
        foreach (byte value in Encoding.UTF8.GetBytes(log.ToString()))
        {
            hash ^= value;
            hash *= FnvPrime;
        }

        return hash;
    }
}
