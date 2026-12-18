// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Prism.Core.World;
using Prism.Content;

namespace Prism.Content.Tests;

/// <summary>
/// Loi du 13 décembre (REV-142) : chaque composante de marche peuplable doit offrir au moins
/// un accès à l'eau et une nourriture atteignables. Un agent SYNE peut être incarné sur
/// n'importe quelle colonne praticable de l'instantané (répartition régulière sur tout le
/// monde), pas seulement sur les sites d'apparition PRISM : la vérification couvre donc
/// toutes les composantes praticables des huit packs livrés.
/// </summary>
public sealed class WorldComponentResourceLawTests
{
    private const ulong ReferenceSeed = 23;

    [Fact]
    public void EveryWalkableComponentOfEveryPackHasReachableWaterAndFood()
    {
        var root = Path.Combine(FindPrismRoot(), "content");
        var packDirectories = Directory.GetDirectories(root)
            .OrderBy(static directory => directory, StringComparer.Ordinal)
            .ToArray();
        Assert.NotEmpty(packDirectories);

        var failures = new List<string>();
        foreach (var directory in packDirectories)
        {
            var packName = Path.GetFileName(directory);
            var compilation = new ContentPackCompiler().CompileDirectory(directory);
            Assert.True(compilation.Succeeded, $"{packName}: {string.Join("; ", compilation.Errors.Select(static error => error.Code))}");
            var pack = compilation.Pack!;
            var config = WorldGenerationConfigCompiler.Compile(pack);
            var world = WorldGenerator.Generate(ReferenceSeed, config);
            var movement = new MovementGraph(world.Grid, MovementRuleRuntimeCompiler.Compile(pack));
            var components = ComponentLabels.Build(world.Grid, movement);

            var waterComponents = CollectWaterComponents(world, config.WaterMaterialId, movement, components);
            var foodComponents = CollectFoodComponents(world, components);
            for (var label = 0; label < components.ComponentCount; label++)
            {
                var missing = new List<string>();
                if (!waterComponents.Contains(label))
                {
                    missing.Add("water");
                }

                if (!foodComponents.Contains(label))
                {
                    missing.Add("food");
                }

                if (missing.Count > 0)
                {
                    failures.Add($"{packName} seed {ReferenceSeed} component {label} ({components.SizeOf(label)} cells): missing {string.Join("+", missing)}");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static HashSet<int> CollectWaterComponents(
        WorldGenerationResult world,
        ushort waterMaterial,
        MovementGraph movement,
        ComponentLabels components)
    {
        var found = new HashSet<int>();
        foreach (var entry in world.Grid.EnumerateOverrides())
        {
            if (entry.Value.IsAir || entry.Value.MaterialId != waterMaterial)
            {
                continue;
            }

            var block = entry.Key;
            foreach ((int dx, int dy) in new[] { (0, -1), (-1, 0), (1, 0), (0, 1) })
            {
                int x = block.X + dx;
                int y = block.Y + dy;
                if (!movement.CanStandAt(x, y, out int feetZ) || Math.Abs(feetZ - block.Z) > 1)
                {
                    continue;
                }

                int label = components.LabelOf(x, y);
                if (label >= 0)
                {
                    found.Add(label);
                }
            }
        }

        return found;
    }

    private static HashSet<int> CollectFoodComponents(
        WorldGenerationResult world,
        ComponentLabels components)
    {
        var found = new HashSet<int>();
        foreach (var item in world.InitialGroundItems)
        {
            int label = components.LabelOf(item.Position.X, item.Position.Y);
            if (label >= 0)
            {
                found.Add(label);
            }
        }

        return found;
    }

    private static string FindPrismRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Prism.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate Prism.sln from the content test output directory.");
    }
}
