using Prism.Core.World;

namespace Prism.Host.Ticking;

/// <summary>
/// One arbitration conflict, kept for the metrics only (REV-03 R3/R4). Claims are written as
/// <c>agentId:commandId</c>; the winner is the claimant the dispatch served.
/// </summary>
public sealed record CellConflictTrace(
    long Tick,
    int X,
    int Y,
    int Z,
    string Cause,
    string Reason,
    string? Winner,
    string[] Claimants);

/// <summary>
/// Observation channel for arbitration conflicts and for deferred actions that a new command
/// replaced. Recording only: nothing here is read by the simulation, no counter enters a seed, an
/// order or a checkpoint. The channel is therefore not persisted — a restored run starts at zero.
/// </summary>
public sealed class ConflictTraces
{
    private const int RetainedTraces = 32;
    private readonly List<CellConflictTrace> _traces = [];
    private readonly Dictionary<ulong, BlockCoordinate> _reservations = [];

    /// <summary>Number of conflicts recorded for one cell, whatever the cause.</summary>
    public long CellConflictCount { get; private set; }

    /// <summary>Number of pending actions replaced by a newer command of the same agent.</summary>
    public long OverwrittenPendingActions { get; private set; }

    public IReadOnlyList<CellConflictTrace> RecentTraces => _traces;

    public void RecordOverwrittenPendingAction() => OverwrittenPendingActions++;

    /// <summary>
    /// Reserves <paramref name="cell"/> for an agent whose action is still in flight. Returns
    /// <see langword="true"/> when another agent already holds the cell, and names that agent.
    /// </summary>
    public bool TryReserve(ulong agentId, BlockCoordinate cell, out ulong ownerAgentId)
    {
        foreach (var (owner, reserved) in _reservations)
        {
            if (owner == agentId)
            {
                continue;
            }

            if (reserved == cell)
            {
                ownerAgentId = owner;
                return true;
            }
        }

        _reservations[agentId] = cell;
        ownerAgentId = 0;
        return false;
    }

    public void Release(ulong agentId) => _reservations.Remove(agentId);

    public void RecordCellConflict(
        long tick,
        BlockCoordinate cell,
        string cause,
        string reason,
        string? winner,
        string[] claimants)
    {
        CellConflictCount++;
        if (_traces.Count == RetainedTraces)
        {
            _traces.RemoveAt(0);
        }

        _traces.Add(new CellConflictTrace(
            tick,
            cell.X,
            cell.Y,
            cell.Z,
            cause,
            reason,
            winner,
            claimants));
    }
}
