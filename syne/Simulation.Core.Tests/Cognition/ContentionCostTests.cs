// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Core.Cognition;
using Xunit;

namespace Simulation.Core.Tests.Cognition;

public sealed class ContentionCostTests
{
    [Fact]
    public void WeightFallsWithTheAgeOfTheBeliefAndDiesAtTheStaleThreshold()
    {
        Assert.Equal(1000, ContentionCost.WeightPermille(0));
        Assert.Equal(500, ContentionCost.WeightPermille(60));
        Assert.Equal(0, ContentionCost.WeightPermille(120));
        Assert.Equal(0, ContentionCost.WeightPermille(500));
        Assert.Equal(0, ContentionCost.WeightPermille(-1));
    }

    [Fact]
    public void AZeroWeightKeepsTheNearestTargetOrdering()
    {
        // À poids nul, le score est la distance au carré à l'échelle près : l'ordre ne bouge pas.
        Assert.True(ContentionCost.Score(4, 0) < ContentionCost.Score(9, 0));
        Assert.True(ContentionCost.Score(9, 0) < ContentionCost.Score(16, 0));
        Assert.Equal(4000, ContentionCost.Score(4, 0));
    }

    [Fact]
    public void AFreshOccupationCostsTheEquivalentOfADetour()
    {
        long detour = ContentionCost.DefaultDetourCells * ContentionCost.DefaultDetourCells *
                      ContentionCost.Scale;
        Assert.Equal(detour, ContentionCost.Score(0, ContentionCost.WeightPermille(0)));
        Assert.Equal(detour / 2, ContentionCost.Score(0, ContentionCost.WeightPermille(60)));
        Assert.Equal(0, ContentionCost.Score(0, ContentionCost.WeightPermille(120)));
    }

    [Fact]
    public void ReadsTheTargetCellOfAnActivityBeliefAndIgnoresAnActionWithoutOne()
    {
        Assert.True(ContentionCost.TryParseTarget("Miner|3,4,5|0", out int x, out int y, out int z));
        Assert.Equal((3, 4, 5), (x, y, z));

        Assert.False(ContentionCost.TryParseTarget("Aller|-|0", out _, out _, out _));
        Assert.False(ContentionCost.TryParseTarget("Miner|3,4|0", out _, out _, out _));
        Assert.False(ContentionCost.TryParseTarget(string.Empty, out _, out _, out _));
    }

    [Fact]
    public void FreshestOccupationAgeComesFromTheYoungestBeliefOnThatCell()
    {
        Belief older = new(
            new Fact("entity-7", KnowledgeBuilder.AgentActivityPredicate, "Miner|3,4,5|0"),
            confidence: 0.9,
            source: "perception",
            bornTick: 10,
            expiryTick: 1000);
        Belief younger = new(
            new Fact("entity-8", KnowledgeBuilder.AgentActivityPredicate, "Miner|3,4,5|0"),
            confidence: 0.9,
            source: "perception",
            bornTick: 25,
            expiryTick: 1000);
        Belief elsewhere = new(
            new Fact("entity-9", KnowledgeBuilder.AgentActivityPredicate, "Miner|7,7,7|0"),
            confidence: 0.9,
            source: "perception",
            bornTick: 39,
            expiryTick: 1000);
        Belief[] beliefs = [older, younger, elsewhere];

        // La plus fraîche des deux croyances qui visent la case 3,4,5.
        Assert.Equal(15, ContentionCost.FreshestOccupationAge(beliefs, 40, 3, 4, 5));
        Assert.Equal(1, ContentionCost.FreshestOccupationAge(beliefs, 40, 7, 7, 7));
        Assert.Null(ContentionCost.FreshestOccupationAge(beliefs, 40, 3, 4, 6));
    }
}
