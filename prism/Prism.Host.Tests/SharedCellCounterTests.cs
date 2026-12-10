using Prism.Core.World;
using Prism.Host.Ticking;

namespace Prism.Host.Tests;

/// <summary>
/// REV-03 R6 (decision of 10 December 2026): two agents may share a cell, and the host only
/// observes how often it happens. The counter must report one pair for two agents on one cell and
/// zero when every cell holds a single agent.
/// </summary>
public sealed class SharedCellCounterTests
{
    [Fact]
    public void CountsOnePairWhenTwoAgentsShareACellAndNoneOtherwise()
    {
        var counter = new SharedCellCounter();
        var shared = new BlockCoordinate(4, 5, 0);

        Assert.Equal(1, counter.Observe([(1, shared), (2, shared)]));
        Assert.Equal(1L, counter.SharedPairsTotal);
        Assert.Equal(1L, counter.TicksWithSharedCell);
        Assert.Equal(1, counter.LastTickSharedPairs);

        Assert.Equal(0, counter.Observe([(1, shared), (2, new BlockCoordinate(6, 5, 0))]));
        Assert.Equal(1L, counter.SharedPairsTotal);
        Assert.Equal(1L, counter.TicksWithSharedCell);
        Assert.Equal(0, counter.LastTickSharedPairs);
    }

    [Fact]
    public void CountsEveryPairOfACrowdAndIgnoresTheAgentOrder()
    {
        var counter = new SharedCellCounter();
        var cell = new BlockCoordinate(2, 2, 0);
        var elsewhere = new BlockCoordinate(3, 2, 0);

        // Trois agents sur une case : trois paires, quel que soit l'ordre d'arrivée.
        Assert.Equal(3, counter.Observe([(1, cell), (2, cell), (3, cell)]));
        Assert.Equal(3, counter.Observe([(3, cell), (1, cell), (2, cell)]));
        Assert.Equal(6L, counter.SharedPairsTotal);
        Assert.Equal(2L, counter.TicksWithSharedCell);

        // Deux agents sur une case, le troisième ailleurs : une seule paire.
        Assert.Equal(1, counter.Observe([(7, cell), (8, elsewhere), (9, cell)]));
        Assert.Equal(7L, counter.SharedPairsTotal);
        Assert.Equal(3L, counter.TicksWithSharedCell);
    }

    [Fact]
    public void CountsNothingWithoutAgentsOrWithASingleAgent()
    {
        var counter = new SharedCellCounter();

        Assert.Equal(0, counter.Observe([]));
        Assert.Equal(0, counter.Observe([(1, new BlockCoordinate(0, 0, 0))]));
        Assert.Equal(0L, counter.SharedPairsTotal);
        Assert.Equal(0L, counter.TicksWithSharedCell);
    }
}
