using System.Text.Json;
using Prism.Contracts;
using Prism.Core.Accounting;
using Prism.Core.Actions;
using Prism.Core.World;
using Prism.Host.Ticking;

namespace Prism.Host.Tests;

/// <summary>
/// Mesure du biais d'identifiant de REV-03 R2. Protocole : 1 000 conflits à deux agents par cible
/// (bloc et station), graine <c>20261218</c> ; à chaque essai l'attribution des identifiants 1 et 2
/// aux deux positions et l'ordre d'arrivée des commandes sont tirés au hasard ; l'exécution passe
/// par la phase d'arbitrage réelle (`WorldActionStateTickPhase` + `CommandDispatchPhase`) et par les
/// systèmes réels `BlockActionSystem.Mine` et `CraftingSystem.Craft`.
/// </summary>
public sealed class ArbitrationIdentifierBiasTests
{
    private const int Trials = 1000;
    private const int Seed = 20261218;

    [Fact]
    public void IdentifierBiasDistributionOnBlockAndStationConflicts()
    {
        var random = new Random(Seed);
        var blockWinsById = new Dictionary<ulong, int> { [1] = 0, [2] = 0 };
        var stationWinsById = new Dictionary<ulong, int> { [1] = 0, [2] = 0 };

        for (var trial = 0; trial < Trials; trial++)
        {
            var agent1OnLeft = random.Next(2) == 0;
            var agent1First = random.Next(2) == 0;

            var blockWinner = RunBlockConflict(agent1OnLeft, agent1First);
            blockWinsById[blockWinner]++;

            var stationWinner = RunStationConflict(agent1OnLeft, agent1First);
            stationWinsById[stationWinner]++;
        }

        Assert.Equal(Trials, blockWinsById[1]);
        Assert.Equal(0, blockWinsById[2]);
        Assert.Equal(Trials, stationWinsById[1]);
        Assert.Equal(0, stationWinsById[2]);
    }

    private static ulong RunBlockConflict(bool agent1OnLeft, bool agent1First)
    {
        var world = CreateWorld();
        var movement = new MovementGraph(
            world,
            new MovementRules(new HashSet<ushort> { 1 }, new HashSet<ushort>()));
        var registry = new AgentRegistry();
        var leftId = agent1OnLeft ? 1UL : 2UL;
        var rightId = agent1OnLeft ? 2UL : 1UL;
        var left = registry.Incarnate(
            leftId, AgentPosition.AtCell(0, 0, 5), new AgentBodyProfile(CarrySlots: 4), movement);
        var right = registry.Incarnate(
            rightId, AgentPosition.AtCell(2, 0, 5), new AgentBodyProfile(CarrySlots: 4), movement);
        var bodies = new Dictionary<ulong, AgentBody> { [leftId] = left, [rightId] = right };
        var ledger = new MatterLedger();
        var groundItems = new GroundItemStore();
        var rules = new BlockActionRules(
            [
                new MiningMaterialRule(
                    1,
                    Mineable: true,
                    Hardness: 2,
                    MinimumToolTier: 0,
                    [new ActionDropRule(10, 3, 3, ChancePermille: 1000, RequiredState: null)],
                    Placeable: true),
            ],
            [new ActionItemRule(10, 10, ToolTier: 0, PlaceMaterialId: 1)]);
        var outcomes = new Dictionary<ulong, CommandExecutionResult>();

        using var payload = JsonDocument.Parse("""{"target":{"x":1,"y":0,"z":4}}""");
        var handler = new CallbackCommandHandler("Miner", command =>
        {
            var result = BlockActionSystem.Mine(
                world,
                bodies[command.AgentId],
                groundItems,
                rules,
                ledger,
                runSeed: 42,
                tick: command.Tick,
                new BlockCoordinate(1, 0, 4),
                targetPerceived: true);
            var mapped = result.Succeeded
                ? CommandExecutionResult.Success(payload.RootElement.Clone())
                : CommandExecutionResult.Failure(result.ErrorCode ?? "failed");
            outcomes[command.AgentId] = mapped;
            return mapped;
        });
        StepConflict(
            handler,
            payload.RootElement,
            leftId,
            rightId,
            agent1First,
            outcomes);

        return Winner(outcomes, "block");
    }

    private static ulong RunStationConflict(bool agent1OnLeft, bool agent1First)
    {
        var world = CreateWorld();
        world.SetBlockOverride(new BlockCoordinate(1, 0, 5), new BlockOverride(20, 0, IsAir: false));
        var movement = new MovementGraph(
            world,
            new MovementRules(new HashSet<ushort> { 1, 20 }, new HashSet<ushort>()));
        var registry = new AgentRegistry();
        var leftId = agent1OnLeft ? 1UL : 2UL;
        var rightId = agent1OnLeft ? 2UL : 1UL;
        var left = IncarnateCrafter(registry, movement, leftId, 0);
        var right = IncarnateCrafter(registry, movement, rightId, 2);
        var bodies = new Dictionary<ulong, AgentBody> { [leftId] = left, [rightId] = right };
        var ledger = new MatterLedger();
        ledger.SetInitialCount(10, 1);
        ledger.SetInitialCount(11, 1);
        var stations = new CraftingStationRegistry();
        var rules = CreateCraftingRules();
        var outcomes = new Dictionary<ulong, CommandExecutionResult>();

        using var payload = JsonDocument.Parse("""{"recipe":"craft_items","station":{"x":1,"y":0,"z":5}}""");
        var handler = new CallbackCommandHandler("Fabriquer", command =>
        {
            var result = CraftingSystem.Craft(
                world,
                bodies[command.AgentId],
                stations,
                rules,
                ledger,
                recipeId: 1,
                new BlockCoordinate(1, 0, 5),
                tick: command.Tick,
                mastery: 100);
            var mapped = result.Succeeded
                ? CommandExecutionResult.Success(payload.RootElement.Clone())
                : CommandExecutionResult.Failure(result.ErrorCode ?? "failed");
            outcomes[command.AgentId] = mapped;
            return mapped;
        });
        StepConflict(
            handler,
            payload.RootElement,
            leftId,
            rightId,
            agent1First,
            outcomes);

        return Winner(outcomes, "station");
    }

    private static ulong Winner(Dictionary<ulong, CommandExecutionResult> outcomes, string target)
    {
        var winners = outcomes.Where(entry => entry.Value.Succeeded).Select(entry => entry.Key).ToArray();
        var losers = outcomes.Where(entry => !entry.Value.Succeeded).Select(entry => entry.Key).ToArray();
        Assert.Single(winners);
        Assert.Single(losers);
        var expectedLoser = target == "block" ? "block_already_mined" : "station_busy";
        Assert.Equal(expectedLoser, outcomes[losers[0]].ErrorCode);
        return winners[0];
    }

    private static void StepConflict(
        IWorldCommandHandler handler,
        JsonElement payload,
        ulong leftId,
        ulong rightId,
        bool agent1First,
        Dictionary<ulong, CommandExecutionResult> outcomes)
    {
        var dispatch = new CommandDispatchPhase([handler]);
        var actionState = new WorldActionStateTickPhase(
            new MatterLedger(), new CraftingStationRegistry(), new WorldContainerStore());
        var phases = Enum.GetValues<WorldTickPhase>().Select(phase => phase switch
        {
            WorldTickPhase.Arbitration => (IWorldTickPhaseHandler)actionState,
            WorldTickPhase.Receive => (IWorldTickPhaseHandler)dispatch.ReceivePhase,
            WorldTickPhase.StartOrCancelActions => dispatch,
            _ => new NoOpPhase(phase),
        });

        var version = ProtocolVersion.Current.ToString();
        var first = new CommandEnvelope(version, 0, "first", 1, handler.Kind, payload);
        var second = new CommandEnvelope(version, 0, "second", 2, handler.Kind, payload);
        // L'ordre d'entrée alterne avec `agent1First` ; la phase d'arbitrage trie ensuite.
        var commands = agent1First ? new[] { first, second } : new[] { second, first };

        _ = new OrderedWorldHost(phases).Step(new TickRequest(version, 0, commands));
        Assert.Equal(2, outcomes.Count);
    }

    private static AgentBody IncarnateCrafter(
        AgentRegistry registry,
        MovementGraph movement,
        ulong agentId,
        int x)
    {
        var agent = registry.Incarnate(
            agentId, AgentPosition.AtCell(x, 0, 5), new AgentBodyProfile(CarrySlots: 4), movement);
        Assert.True(agent.Inventory.TryAdd(10, 1, 10, out var remaining));
        Assert.Equal(0, remaining);
        Assert.True(agent.Inventory.TryAdd(11, 1, 10, out remaining));
        Assert.Equal(0, remaining);
        return agent;
    }

    private static CraftingRules CreateCraftingRules() =>
        new(
            [
                new CraftingRecipeRule(
                    1,
                    "craft_items",
                    [
                        new CraftingIngredientRule([10], 1),
                        new CraftingIngredientRule([11], 1),
                    ],
                    [new CraftingProductRule(12, 2)],
                    [],
                    StationMaterialId: 20,
                    ToolItemTypeId: null,
                    DurationTicks: 20,
                    MinimumMastery: 0,
                    MasteryCategory: "craft"),
            ],
            [
                new ActionItemRule(10, 10, 0),
                new ActionItemRule(11, 10, 0),
                new ActionItemRule(12, 10, 0),
            ]);

    private static WorldGrid CreateWorld()
    {
        var world = new WorldGrid(3, 1, verticalSize: 16);
        for (var x = 0; x < 3; x++)
        {
            world.SetSurfaceColumn(x, 0, new SurfaceColumn(4, 1, 0, 0));
        }

        return world;
    }

    private sealed class CallbackCommandHandler(
        string kind,
        Func<CommandEnvelope, CommandExecutionResult> execute) : IWorldCommandHandler
    {
        public string Kind => kind;

        public CommandExecutionResult Execute(CommandEnvelope command, WorldTickContext context) =>
            execute(command);
    }

    private sealed class NoOpPhase(WorldTickPhase phase) : IWorldTickPhaseHandler
    {
        public WorldTickPhase Phase => phase;

        public void Execute(WorldTickContext context)
        {
        }
    }
}
