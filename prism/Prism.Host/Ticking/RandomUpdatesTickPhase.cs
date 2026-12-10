using Prism.Core.Time;
using Prism.Core.World;

namespace Prism.Host.Ticking;

public sealed class RandomUpdatesTickPhase : IWorldTickPhaseHandler
{
    private readonly WorldGrid? _world;
    private readonly ulong _runSeed;
    private readonly int _ticksPerRegion;
    private readonly GrassSpreadRule? _grassSpreadRule;

    public RandomUpdatesTickPhase(
        WorldGrid? world,
        ulong runSeed,
        int ticksPerRegion,
        GrassSpreadRule? grassSpreadRule)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticksPerRegion);
        grassSpreadRule?.Validate();
        if (world is not null)
        {
            for (var regionId = 0; regionId < world.RegionCount; regionId++)
            {
                var regionX = regionId % world.RegionCountX;
                var regionY = regionId / world.RegionCountX;
                var width = Math.Min(world.RegionSize, world.Width - regionX * world.RegionSize);
                var height = Math.Min(world.RegionSize, world.Height - regionY * world.RegionSize);
                if (ticksPerRegion > checked(width * height))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(ticksPerRegion),
                        $"Configured random ticks per region exceed region {regionId} area ({width * height}).");
                }
            }
        }

        _world = world;
        _runSeed = runSeed;
        _ticksPerRegion = ticksPerRegion;
        _grassSpreadRule = grassSpreadRule;
    }

    public WorldTickPhase Phase => WorldTickPhase.RandomUpdates;

    public void Execute(WorldTickContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_world is null || _ticksPerRegion == 0 || _grassSpreadRule is null)
        {
            return;
        }

        _ = RandomTickProcessor.Execute(
            _world,
            _runSeed,
            context.Tick,
            _ticksPerRegion,
            (grid, sample) => GrassSpreadSystem.TrySpread(grid, _runSeed, sample, _grassSpreadRule));
    }
}
