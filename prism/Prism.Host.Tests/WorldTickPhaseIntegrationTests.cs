using System.Text.Json;
using Prism.Contracts;
using Prism.Core.Accounting;
using Prism.Core.Actions;
using Prism.Core.World;
using Prism.Host.Ticking;

namespace Prism.Host.Tests;

public sealed class WorldTickPhaseIntegrationTests
{
    [Fact]
    public void RandomUpdatesPhaseAppliesDeterministicGrassSpread()
    {
        var firstWorld = CreateFlatWorld();
        var secondWorld = CreateFlatWorld();
        RunRandomUpdates(firstWorld);
        RunRandomUpdates(secondWorld);

        Assert.True(firstWorld.TryGetBlockOverride(new BlockCoordinate(1, 0, 5), out var spread));
        Assert.Equal(new BlockOverride(20, 0, false), spread);
        Assert.Equal(
            WorldGridHasher.ComputeWorldHash(firstWorld),
            WorldGridHasher.ComputeWorldHash(secondWorld));
    }

    [Fact]
    public void CommandDispatchIsInvariantToInputPermutation()
    {
        var first = Dispatch(["agent-2", "agent-1"]);
        var second = Dispatch(["agent-1", "agent-2"]);

        Assert.Equal(first, second);
        Assert.Equal(new[] { "agent-1", "agent-2" }, first);
    }

    private static void RunRandomUpdates(WorldGrid world)
    {
        var phases = Enum.GetValues<WorldTickPhase>()
            .Select(phase => phase == WorldTickPhase.RandomUpdates
                ? (IWorldTickPhaseHandler)new RandomUpdatesTickPhase(
                    world,
                    runSeed: 19,
                    ticksPerRegion: 2,
                    new GrassSpreadRule(20, 10))
                : new NoOpPhase(phase));
        new OrderedWorldHost(phases).Step(new TickRequest(ProtocolVersion.Current.ToString(), 0, []));
    }

    private static IReadOnlyList<string> Dispatch(string[] commandIds)
    {
        var handler = new RecordingCommandHandler();
        var dispatch = new CommandDispatchPhase([handler]);
        var actionState = new WorldActionStateTickPhase(
            new MatterLedger(),
            new CraftingStationRegistry(),
            new WorldContainerStore());
        var phases = Enum.GetValues<WorldTickPhase>().Select(phase => phase switch
        {
            WorldTickPhase.Arbitration => (IWorldTickPhaseHandler)actionState,
            WorldTickPhase.StartOrCancelActions => dispatch,
            _ => new NoOpPhase(phase),
        });
        var commands = commandIds
            .Select(id => new CommandEnvelope(
                ProtocolVersion.Current.ToString(),
                0,
                id,
                (ulong)(id == "agent-1" ? 1 : 2),
                "record",
                JsonSerializer.SerializeToElement(new { })))
            .ToArray();

        _ = new OrderedWorldHost(phases).Step(
            new TickRequest(ProtocolVersion.Current.ToString(), 0, commands));
        return handler.ExecutedCommandIds;
    }

    private static WorldGrid CreateFlatWorld()
    {
        var world = new WorldGrid(2, 1, regionSize: 2, verticalSize: 16);
        for (var x = 0; x < world.Width; x++)
        {
            world.SetSurfaceColumn(x, 0, new SurfaceColumn(4, 10, 0, 0));
        }

        world.SetBlockOverride(new BlockCoordinate(0, 0, 5), new BlockOverride(20, 0, false));
        return world;
    }

    private sealed class RecordingCommandHandler : IWorldCommandHandler
    {
        public string Kind => "record";
        public List<string> ExecutedCommandIds { get; } = [];

        public CommandExecutionResult Execute(CommandEnvelope command, WorldTickContext context)
        {
            ExecutedCommandIds.Add(command.CommandId);
            return CommandExecutionResult.Success(JsonSerializer.SerializeToElement(new { }));
        }
    }

    private sealed class NoOpPhase(WorldTickPhase phase) : IWorldTickPhaseHandler
    {
        public WorldTickPhase Phase => phase;

        public void Execute(WorldTickContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
        }
    }
}
