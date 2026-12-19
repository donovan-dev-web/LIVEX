// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Rôle : Tests de préparation E6 — surcouche de besoins (0.6/0.8, seuil 45) et
//        contrôle de saturation du bras abondant (packs réels, graine 1601).

using System.Diagnostics;
using System.Text.Json;
using Prism.Content;
using Prism.Core.World;
using Simulation.Core.Configuration;
using Xunit;
using Xunit.Abstractions;

namespace Simulation.Console.Tests;

public sealed class ExperimentEconomyTests
{
    private readonly ITestOutputHelper _output;

    public ExperimentEconomyTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void E6ScarcityOverlay_CarriesValidatedNeedsRatesAndThresholds()
    {
        string path = Path.Combine(
            FindRepoRoot(), "configs", "simulation", "experiments", "e6-economy-scarce.json");
        using JsonDocument raw = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement needs = raw.RootElement.GetProperty("agents").GetProperty("needs");
        Assert.Equal(0.6, needs.GetProperty("hungerRate").GetDouble());
        Assert.Equal(0.8, needs.GetProperty("thirstRate").GetDouble());
        Assert.Equal(45.0, needs.GetProperty("hungerTriggerThreshold").GetDouble());
        Assert.Equal(45.0, needs.GetProperty("thirstTriggerThreshold").GetDouble());

        SimulationOptions options = ConfigLoader.MergeJson(
            SimulationProfiles.Reference(), File.ReadAllText(path));
        Assert.Equal(0.6, options.Agents.Needs.HungerRate);
        Assert.Equal(0.8, options.Agents.Needs.ThirstRate);
        Assert.Equal(45.0, options.Agents.Needs.HungerTriggerThreshold);
        Assert.Equal(45.0, options.Agents.Needs.ThirstTriggerThreshold);
        Assert.True(options.World.ShuffleSpawnAssignment);
        Assert.True(options.Groups.Enabled);
        Assert.True(options.Communication.RelayEnabled);
        Assert.Equal(2, options.Communication.MaxSendsPerTick);
        Assert.Equal(2, options.Communication.MaxReceivesPerTick);
        Assert.Empty(SimulationOptionsValidator.Validate(options));

        // Le protocole E6 déclare une seule surcouche, identique dans les deux bras :
        // le contrôle abondant se joue par le pack, pas par un second profil.
        string[] overlays = Directory.GetFiles(
            Path.Combine(FindRepoRoot(), "configs", "simulation", "experiments"), "e6-*.json");
        Assert.Equal(["e6-economy-scarce.json"], overlays.Select(static path => Path.GetFileName(path)!).Order().ToArray());
    }

    [Fact]
    public void E6AbundantArm_QuadruplesEveryStockWithoutSaturatingAgentCapacity()
    {
        CompiledContentPack scarcePack = CompilePack("e6-economy-scarce");
        CompiledContentPack abundantPack = CompilePack("e6-economy-abundant");
        Dictionary<string, StockDeclaration> scarce = ReadInitialResources(scarcePack);
        Dictionary<string, StockDeclaration> abundant = ReadInitialResources(abundantPack);

        Assert.Equal(
            scarce.Keys.Order(StringComparer.Ordinal),
            abundant.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(8, scarce.Count);
        long scarceUnits = 0;
        long abundantUnits = 0;
        foreach ((string item, StockDeclaration control) in abundant)
        {
            StockDeclaration reference = scarce[item];
            Assert.Equal(reference.Quantity, control.Quantity);
            Assert.Equal(reference.Area, control.Area);
            Assert.Equal(reference.Count * 4, control.Count);
            scarceUnits += (long)reference.Quantity * reference.Count;
            abundantUnits += (long)control.Quantity * control.Count;
        }

        Assert.Equal(4, abundantUnits / scarceUnits);

        string overlayPath = Path.Combine(
            FindRepoRoot(), "configs", "simulation", "experiments", "e6-economy-scarce.json");
        SimulationOptions options = ConfigLoader.MergeJson(
            SimulationProfiles.Reference(), File.ReadAllText(overlayPath));
        const int agents = 100;
        double weightCapacityPerAgent = options.Agents.Actions.Inventory.CapacityWeight;
        double scarceWeight = TotalWeight(scarcePack, scarce);
        double abundantWeight = TotalWeight(abundantPack, abundant);
        Assert.True(
            abundantWeight < agents * weightCapacityPerAgent,
            $"Le stock abondant ({abundantWeight}) ne doit pas saturer la capacité cumulée " +
            $"des {agents} agents ({agents * weightCapacityPerAgent}).");
        Assert.True(
            abundantWeight / agents < weightCapacityPerAgent,
            "Le poids moyen disponible par agent doit rester sous sa capacité.");
        Assert.True(abundantWeight > scarceWeight);

        var stopwatch = Stopwatch.StartNew();
        WorldGenerationResult scarceWorld = WorldGenerator.Generate(
            1601, WorldGenerationConfigCompiler.Compile(scarcePack));
        WorldGenerationResult abundantWorld = WorldGenerator.Generate(
            1601, WorldGenerationConfigCompiler.Compile(abundantPack));
        stopwatch.Stop();
        Dictionary<string, (int Stacks, int Units)> scarceGround =
            CountGroundItems(scarcePack, scarceWorld, scarce);
        Dictionary<string, (int Stacks, int Units)> abundantGround =
            CountGroundItems(abundantPack, abundantWorld, abundant);
        foreach ((string item, (int Stacks, int Units) control) in abundantGround)
        {
            (int Stacks, int Units) reference = scarceGround[item];
            // Les piles de départ sont filtrées sur les composantes peuplées et complétées
            // par la garantie par composante (identique dans les deux bras) : l'écart au sol
            // entre les bras vaut exactement les trois quarts déclarés en plus.
            Assert.Equal(reference.Stacks + (abundant[item].Count - scarce[item].Count), control.Stacks);
            Assert.Equal(
                reference.Units + (abundant[item].Count - scarce[item].Count) * abundant[item].Quantity,
                control.Units);
        }

        _output.WriteLine(
            $"E6 pack : rareté={scarceUnits} unités ({scarceWeight:F0} poids), " +
            $"abondant={abundantUnits} unités ({abundantWeight:F0} poids), " +
            $"capacité cumulée={agents * weightCapacityPerAgent:F0} ({agents} agents × {weightCapacityPerAgent:F0}) ; " +
            $"graine 1601 : rareté={scarceGround.Values.Sum(static stock => stock.Stacks)} piles / " +
            $"{scarceGround.Values.Sum(static stock => stock.Units)} unités, " +
            $"abondant={abundantGround.Values.Sum(static stock => stock.Stacks)} piles / " +
            $"{abundantGround.Values.Sum(static stock => stock.Units)} unités ; " +
            $"génération={stopwatch.Elapsed.TotalSeconds:F2}s");
    }

    private static CompiledContentPack CompilePack(string directoryName)
    {
        string path = Path.Combine(FindRepoRoot(), "prism", "content", directoryName);
        ContentCompilationResult compilation = new ContentPackCompiler().CompileDirectory(path);
        Assert.True(
            compilation.Succeeded,
            string.Join("; ", compilation.Errors.Select(static error => error.Code)));
        return compilation.Pack!;
    }

    private static Dictionary<string, StockDeclaration> ReadInitialResources(CompiledContentPack pack)
    {
        JsonElement resources = pack.Parameters!.Value.GetProperty("initialResources");
        var result = new Dictionary<string, StockDeclaration>(StringComparer.Ordinal);
        foreach (JsonElement resource in resources.EnumerateArray())
        {
            result[resource.GetProperty("item").GetString()!] = new StockDeclaration(
                resource.GetProperty("count").GetInt32(),
                resource.GetProperty("quantity").GetInt32(),
                string.Join(",", resource.GetProperty("area").EnumerateArray().Select(static value => value.GetInt32())));
        }

        return result;
    }

    private static double TotalWeight(
        CompiledContentPack pack,
        Dictionary<string, StockDeclaration> stocks)
    {
        double total = 0;
        foreach ((string item, StockDeclaration stock) in stocks)
        {
            int weight = pack.Items.Single(definition =>
                string.Equals(definition.Id, item, StringComparison.Ordinal)).Weight;
            total += (double)weight * stock.Quantity * stock.Count;
        }

        return total;
    }

    private static Dictionary<string, (int Stacks, int Units)> CountGroundItems(
        CompiledContentPack pack,
        WorldGenerationResult world,
        Dictionary<string, StockDeclaration> stocks)
    {
        var result = new Dictionary<string, (int Stacks, int Units)>(StringComparer.Ordinal);
        foreach (string item in stocks.Keys)
        {
            Assert.True(pack.Registries.Items.TryGetId(item, out ushort itemId));
            int stacks = 0;
            int units = 0;
            foreach (InitialGroundItemSpawn spawn in world.InitialGroundItems)
            {
                if (spawn.Stack.ItemTypeId != itemId)
                {
                    continue;
                }

                stacks++;
                units += spawn.Stack.Quantity;
            }

            result[item] = (stacks, units);
        }

        return result;
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "prism", "content")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Racine du dépôt introuvable depuis les tests SYNE.");
    }

    private sealed record StockDeclaration(int Count, int Quantity, string Area);
}
