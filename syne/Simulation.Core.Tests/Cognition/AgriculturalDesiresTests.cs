// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Core.Cognition;
using Simulation.Core.Configuration;
using Simulation.Core.World;
using Xunit;

namespace Simulation.Core.Tests.Cognition;

/// <summary>
/// REV-93 : la graine est un <b>moyen</b>. Le désir agricole ne se déclenche que
/// si la culture mène quelque part (une parcelle crue), et il vise la prochaine
/// étape selon l'état du monde : semer quand on porte une graine, en obtenir une
/// quand on croit un bloc qui en rend.
/// </summary>
public class AgriculturalDesiresTests
{
    private static readonly GoalTarget Parcel = new(
        "parcel", 1UL, "parcel-5-6-52", new Position(5.5, 6.5), 10, 1.0);

    private static readonly GoalTarget SeedBlock = new(
        "seed", 2UL, "seed-7-8-52", new Position(7.5, 8.5), 10, 1.0);

    private static MindState Mind(params (string Item, int Quantity)[] carried)
    {
        var mind = new MindState(ConfigLoader.LoadDefaults());
        var items = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach ((string item, int quantity) in carried)
        {
            items[item] = quantity;
        }

        mind.ObserveCarried(items);
        return mind;
    }

    private static CognitionKnowledge Knowledge(GoalTarget? parcel, GoalTarget? seed) =>
        new(null, null, null, null, false, false, parcel, false, seed, false);

    [Fact]
    public void Evaluate_WithoutParcel_GivesNothing_EvenWithASeed()
    {
        // Une graine sans terre crue ne mène à rien : le désir serait une impasse.
        Assert.Null(AgriculturalDesires.Evaluate(Mind(("wheat_seed", 1)), Knowledge(null, SeedBlock)));
    }

    [Fact]
    public void Evaluate_WithSeedInHand_TargetsTheParcel()
    {
        GoalTarget? target = AgriculturalDesires.Evaluate(
            Mind(("wheat_seed", 1)), Knowledge(Parcel, SeedBlock));

        Assert.Equal(Parcel, target);
    }

    [Fact]
    public void Evaluate_WithoutSeed_TargetsTheBelievedSeedSource()
    {
        // Le moyen : l'agent croit qu'un bloc perçu lui rendra une graine.
        GoalTarget? target = AgriculturalDesires.Evaluate(Mind(), Knowledge(Parcel, SeedBlock));

        Assert.Equal(SeedBlock, target);
    }

    [Fact]
    public void Evaluate_WithoutSeedNorSource_GivesNothing()
    {
        Assert.Null(AgriculturalDesires.Evaluate(Mind(), Knowledge(Parcel, null)));
    }

    [Fact]
    public void CanAct_WithSeedButNoTool_IsFalse_EvenWithParcel()
    {
        // REV-105 : sans houe, semer serait refuse en tool_missing ; l'agent doit
        // d'abord produire la houe, pas lancer Cultiver.
        Assert.False(AgriculturalDesires.CanAct(
            Mind(("wheat_seed", 1)), Knowledge(Parcel, SeedBlock)));
        Assert.True(AgriculturalDesires.CanAct(
            Mind(("wheat_seed", 1), ("stone_hoe", 1)), Knowledge(Parcel, SeedBlock)));
    }

    [Fact]
    public void CanAct_WithoutSeed_NeedsTheBelievedSeedSource()
    {
        Assert.True(AgriculturalDesires.CanAct(Mind(), Knowledge(Parcel, SeedBlock)));
        Assert.False(AgriculturalDesires.CanAct(Mind(), Knowledge(Parcel, null)));
    }
}
