using System.Text.Json;
using Prism.Contracts;
using Prism.Host.Ticking;

namespace Prism.Host.Tests;

/// <summary>
/// PRISM-147 : l'outil de la dernière action réussie est retenu depuis l'unique endroit qui juge
/// le succès — le dispatch des commandes. Ces tests fixent les trois cas qui définissent ce qu'une
/// « action réussie » veut dire : un succès immédiat publie, un refus ne publie rien, et une action
/// seulement planifiée ne publie rien tant qu'elle n'a pas eu lieu.
/// </summary>
public sealed class LastToolUseDispatchTests
{
    [Fact]
    public void SuccessfulToolActionPublishesItsToolAndTick()
    {
        var recorded = new List<(ulong AgentId, ushort ToolItemTypeId, long Tick)>();

        Run(new ToolHandler("Miner", toolItemTypeId: 12, outcome: Outcome.Success), recorded);

        var call = Assert.Single(recorded);
        Assert.Equal(3UL, call.AgentId);
        Assert.Equal((ushort)12, call.ToolItemTypeId);
        Assert.Equal(0L, call.Tick);
    }

    [Fact]
    public void RefusedActionPublishesNothing()
    {
        var recorded = new List<(ulong AgentId, ushort ToolItemTypeId, long Tick)>();

        Run(new ToolHandler("Miner", toolItemTypeId: 12, outcome: Outcome.Failure), recorded);

        Assert.Empty(recorded);
    }

    [Fact]
    public void ScheduledActionPublishesOnlyWhenItResolves()
    {
        var recorded = new List<(ulong AgentId, ushort ToolItemTypeId, long Tick)>();

        Run(new ToolHandler("Miner", toolItemTypeId: 12, outcome: Outcome.Scheduled), recorded);

        Assert.Empty(recorded);
    }

    [Fact]
    public void SuccessfulActionWithoutAToolPublishesNothing()
    {
        var recorded = new List<(ulong AgentId, ushort ToolItemTypeId, long Tick)>();

        Run(new ToolHandler("Aller", toolItemTypeId: null, outcome: Outcome.Success), recorded);

        Assert.Empty(recorded);
    }

    private static void Run(
        IWorldCommandHandler handler,
        List<(ulong AgentId, ushort ToolItemTypeId, long Tick)> recorded)
    {
        var dispatch = new CommandDispatchPhase(
            [handler],
            onToolUse: (agentId, toolItemTypeId, tick) => recorded.Add((agentId, toolItemTypeId, tick)));
        var phases = Enum.GetValues<WorldTickPhase>()
            .Select(phase => phase switch
            {
                WorldTickPhase.Receive => (IWorldTickPhaseHandler)dispatch.ReceivePhase,
                WorldTickPhase.StartOrCancelActions => dispatch,
                _ => new NoOpPhase(phase),
            })
            .ToArray();
        var host = new OrderedWorldHost(phases);

        using var payload = JsonDocument.Parse("""{"target":{"x":1,"y":2,"z":5}}""");
        var commands = new List<CommandEnvelope>
        {
            new(ProtocolVersion.Current.ToString(), 0, "cmd-1", 3, handler.Kind, payload.RootElement.Clone()),
        };

        _ = host.Step(new TickRequest(ProtocolVersion.Current.ToString(), 0, commands));
    }

    private enum Outcome
    {
        Success,
        Failure,
        Scheduled,
    }

    private sealed class ToolHandler(string kind, ushort? toolItemTypeId, Outcome outcome)
        : IWorldCommandHandler
    {
        public string Kind { get; } = kind;

        public CommandExecutionResult Execute(CommandEnvelope command, WorldTickContext context) =>
            outcome switch
            {
                Outcome.Success => CommandExecutionResult.Success(
                    JsonSerializer.SerializeToElement(new { ok = true }, ProtocolJson.Options),
                    toolItemTypeId),
                Outcome.Failure => CommandExecutionResult.Failure("tool_tier_insufficient"),
                _ => CommandExecutionResult.Scheduled(
                    JsonSerializer.SerializeToElement(new { durationTicks = 5 }, ProtocolJson.Options))
                    with { ToolItemTypeId = toolItemTypeId },
            };
    }

    private sealed class NoOpPhase(WorldTickPhase phase) : IWorldTickPhaseHandler
    {
        public WorldTickPhase Phase { get; } = phase;

        public void Execute(WorldTickContext context)
        {
        }
    }
}
