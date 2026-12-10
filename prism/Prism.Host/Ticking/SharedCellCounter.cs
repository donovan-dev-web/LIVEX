using Prism.Core.World;

namespace Prism.Host.Ticking;

/// <summary>
/// Observation channel for cells held by several agents at once (REV-03 R6, decision of
/// 10 December 2026: sharing a cell is a deliberate property of the world, not a defect).
/// Counting only: nothing here is read by the simulation, no value enters an order, a draw, a
/// checkpoint or a fingerprint. The channel is therefore not persisted — a restored run starts at
/// zero, exactly like <see cref="ConflictTraces"/>.
/// </summary>
public sealed class SharedCellCounter
{
    private readonly Dictionary<(int X, int Y, int Z), int> _occupancy = [];

    /// <summary>
    /// Co-located pairs counted over the run. Three agents on one cell count three pairs
    /// (<c>C(3,2)</c>), so a crowd weighs more than a couple.
    /// </summary>
    public long SharedPairsTotal { get; private set; }

    /// <summary>Number of observed ticks that held at least one co-located pair.</summary>
    public long TicksWithSharedCell { get; private set; }

    /// <summary>Co-located pairs of the last observed tick.</summary>
    public int LastTickSharedPairs { get; private set; }

    /// <summary>
    /// Counts the pairs of the given agent cells, one entry per live agent. The result depends on
    /// the multiset of cells only: the order in which the agents arrive cannot change it.
    /// </summary>
    public int Observe(IReadOnlyList<(ulong AgentId, BlockCoordinate Cell)> agents)
    {
        ArgumentNullException.ThrowIfNull(agents);
        _occupancy.Clear();
        var pairs = 0;
        foreach (var agent in agents)
        {
            var cell = (agent.Cell.X, agent.Cell.Y, agent.Cell.Z);
            var already = _occupancy.GetValueOrDefault(cell);
            // Chaque agent déjà présent forme une paire de plus avec celui-ci : le total vaut
            // C(n,2) par case, sans parcourir le dictionnaire (donc sans ordre à respecter).
            pairs += already;
            _occupancy[cell] = already + 1;
        }

        LastTickSharedPairs = pairs;
        SharedPairsTotal += pairs;
        if (pairs > 0)
        {
            TicksWithSharedCell++;
        }

        return pairs;
    }
}
