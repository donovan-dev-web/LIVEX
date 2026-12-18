using System.Text.Json;
using System.Threading.Channels;
using Prism.Contracts;
using Simulation.Console.Integration;
using Simulation.Core.Cognition;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Loop;
using Simulation.Core.Perception;
using Simulation.Core.Prng;
using Simulation.Core.World;
using Xunit;

namespace Simulation.Console.Tests;

public sealed class PrismCoupledRunnerTests
{
    [Fact]
    public async Task RunsAllTicksAndMapsObservations()
    {
        var observed = new List<(ulong AgentId, int Count)>();
        Func<TickRequest, CancellationToken, Task<TickResult>> step = (request, _) =>
        {
            var envelope = new ObservationEnvelope(
                ProtocolVersion.Current.ToString(),
                request.Tick,
                7,
                JsonSerializer.SerializeToElement(new { changes = Array.Empty<object>() }, ProtocolJson.Options),
                JsonSerializer.SerializeToElement(new { position = new { x = 1, y = 2, z = 3 } }, ProtocolJson.Options));
            var result = new TickResult(ProtocolVersion.Current.ToString(), request.Tick, [envelope], []);
            return Task.FromResult(result);
        };

        var runner = new PrismCoupledRunner(step, onObservations: (agentId, obs, _) => observed.Add((agentId, obs.Count)));
        var run = await runner.RunAsync(5);

        Assert.True(run.Succeeded);
        Assert.Equal(5, run.TicksCompleted);
        Assert.Equal(5, observed.Count);
        Assert.All(observed, o => Assert.Equal(7UL, o.AgentId));
    }

    [Fact]
    public async Task StopsOnFailureAndReportsTick()
    {
        Func<TickRequest, CancellationToken, Task<TickResult>> step = (request, _) =>
        {
            if (request.Tick == 2)
            {
                throw new InvalidOperationException("boom");
            }

            var result = new TickResult(ProtocolVersion.Current.ToString(), request.Tick, [], []);
            return Task.FromResult(result);
        };

        var runner = new PrismCoupledRunner(step);
        var run = await runner.RunAsync(5);

        Assert.False(run.Succeeded);
        Assert.Equal(2, run.TicksCompleted);
        Assert.Equal(2, run.FailedAtTick);
        Assert.IsType<InvalidOperationException>(run.Failure);
    }

    [Fact]
    public async Task RejectsMismatchedTick()
    {
        Func<TickRequest, CancellationToken, Task<TickResult>> step = (request, _) =>
        {
            var result = new TickResult(ProtocolVersion.Current.ToString(), request.Tick + 1, [], []);
            return Task.FromResult(result);
        };

        var runner = new PrismCoupledRunner(step);
        var run = await runner.RunAsync(1);

        Assert.False(run.Succeeded);
        Assert.Equal(0, run.TicksCompleted);
    }

    [Fact]
    public async Task ResumesFromStartTick()
    {
        Func<TickRequest, CancellationToken, Task<TickResult>> step = (request, _) =>
        {
            var result = new TickResult(ProtocolVersion.Current.ToString(), request.Tick, [], []);
            return Task.FromResult(result);
        };

        var runner = new PrismCoupledRunner(step);
        var run = await runner.RunAsync(3, startTick: 7);

        Assert.True(run.Succeeded);
        Assert.Equal(7, run.StartTick);
        Assert.Equal(3, run.TicksCompleted);
    }

    [Fact]
    public async Task ResumePassesTheLastCompletedTickObservationsToTheFirstDecision()
    {
        var previousObservations = new[]
        {
            new ObservationEnvelope(
                ProtocolVersion.Current.ToString(),
                tick: 6,
                agentId: 7,
                JsonSerializer.SerializeToElement(new { changes = Array.Empty<object>() }, ProtocolJson.Options),
                JsonSerializer.SerializeToElement(new { position = new { x = 1, y = 2, z = 3 } }, ProtocolJson.Options)),
        };
        IReadOnlyList<ObservationEnvelope>? receivedObservations = null;
        var runner = new PrismCoupledRunner(
            (request, _) => Task.FromResult(
                new TickResult(ProtocolVersion.Current.ToString(), request.Tick, [], [])),
            decide: (_, observations) =>
            {
                receivedObservations = observations;
                return [];
            });

        var run = await runner.RunAsync(1, startTick: 7, initialObservations: previousObservations);

        Assert.True(run.Succeeded);
        Assert.Same(previousObservations, receivedObservations);
    }

    [Fact]
    public async Task SavesARequestedCoupledCheckpointAtTheNextCompletedTick()
    {
        var requests = Channel.CreateUnbounded<string>();
        await requests.Writer.WriteAsync("manual-save");
        var saved = new List<(string CheckpointId, long Tick)>();
        Func<TickRequest, CancellationToken, Task<TickResult>> step = (request, _) =>
            Task.FromResult(new TickResult(ProtocolVersion.Current.ToString(), request.Tick, [], []));
        var runner = new PrismCoupledRunner(
            step,
            saveCheckpointAsync: (id, tick, observations, _, _) =>
            {
                saved.Add((id, tick));
                Assert.Empty(observations);
                return Task.CompletedTask;
            },
            manualCheckpointRequests: requests.Reader);

        var run = await runner.RunAsync(2);

        Assert.True(run.Succeeded);
        Assert.Equal(("manual-save", 0), Assert.Single(saved));
        Assert.Equal("manual-save", run.LastCheckpointId);
        Assert.Equal(0, run.LastCheckpointTick);
    }

    [Fact]
    public async Task HandlesLargeTickHorizonWithoutCrash()
    {
        Func<TickRequest, CancellationToken, Task<TickResult>> step = (request, _) =>
        {
            var result = new TickResult(ProtocolVersion.Current.ToString(), request.Tick, [], []);
            return Task.FromResult(result);
        };

        var runner = new PrismCoupledRunner(step);
        var run = await runner.RunAsync(5000);

        Assert.True(run.Succeeded);
        Assert.Equal(5000, run.TicksCompleted);
    }

    [Fact]
    public async Task SameTickObservationCannotChangeTheSameTickCommand()
    {
        // Le runner décide avant d'appliquer : la décision du tick `t` ne voit que les
        // observations du tick `t-1`, jamais celles que `step(t)` va renvoyer.
        var seen = new List<(long Tick, int Count, long? ObservationTick)>();
        Func<TickRequest, CancellationToken, Task<TickResult>> step = (request, _) =>
        {
            var envelope = new ObservationEnvelope(
                ProtocolVersion.Current.ToString(),
                request.Tick,
                7,
                JsonSerializer.SerializeToElement(new { changes = Array.Empty<object>() }, ProtocolJson.Options),
                JsonSerializer.SerializeToElement(new { position = new { x = 1, y = 2, z = 3 } }, ProtocolJson.Options));
            return Task.FromResult(new TickResult(ProtocolVersion.Current.ToString(), request.Tick, [envelope], []));
        };
        var runner = new PrismCoupledRunner(
            step,
            decide: (tick, observations) =>
            {
                seen.Add((tick, observations.Count, observations.Count == 0 ? null : observations[0].Tick));
                return [];
            });

        var run = await runner.RunAsync(3);

        Assert.True(run.Succeeded);
        Assert.Equal([(0L, 0, (long?)null), (1L, 1, 0L), (2L, 1, 1L)], seen);
    }

    [Fact]
    public async Task TwoRunsWithTheSameSeedEmitTheSameCommandStream()
    {
        static async Task<List<string>> RunOnceAsync()
        {
            var stream = new List<string>();
            Func<TickRequest, CancellationToken, Task<TickResult>> step = (request, _) =>
            {
                var envelope = new ObservationEnvelope(
                    ProtocolVersion.Current.ToString(),
                    request.Tick,
                    7,
                    JsonSerializer.SerializeToElement(new { changes = Array.Empty<object>() }, ProtocolJson.Options),
                    JsonSerializer.SerializeToElement(new { position = new { x = 1, y = 2, z = 3 } }, ProtocolJson.Options));
                return Task.FromResult(new TickResult(ProtocolVersion.Current.ToString(), request.Tick, [envelope], []));
            };
            var runner = new PrismCoupledRunner(
                step,
                decide: (tick, observations) =>
                {
                    var command = new CommandEnvelope(
                        ProtocolVersion.Current.ToString(),
                        tick,
                        $"walk-{tick}",
                        7,
                        "Aller",
                        JsonSerializer.SerializeToElement(
                            new { target = new { x = tick + 1, y = 2, z = 3 }, seen = observations.Count },
                            ProtocolJson.Options));
                    stream.Add($"{command.CommandId}|{command.Payload.GetRawText()}");
                    return [command];
                });

            var run = await runner.RunAsync(4);
            Assert.True(run.Succeeded);
            return stream;
        }

        Assert.Equal(await RunOnceAsync(), await RunOnceAsync());
    }

    [Fact]
    public async Task MessagesOfTwoAgentsReachTheOtherAgentThroughTheRunner()
    {
        static (SimulationLoop Loop, Entity Sender) BuildLoop()
        {
            var world = new PrismWorldAdapter(new WorldSize(500, 500));
            Entity sender = new(new EntityId(1), "Entité A", null, new Position(50, 50), TraitSet.NeutralAll, bornAt: 0);
            Entity receiver = new(new EntityId(2), "Entité A", null, new Position(80, 50), TraitSet.NeutralAll, bornAt: 0);
            world.AddEntity(sender);
            world.AddEntity(receiver);
            SimulationOptions options = ConfigLoader.LoadDefaults();
            options.Communication.ShareObservedFacts = true;
            options.Agents.Actions.Deliberation.IntervalTicks = 1;
            // Faim forte et ressources localisées : la décision de l'agent 2 dépend alors de ce
            // qu'il croit savoir des gisements, donc de la pulsation reçue.
            options.Resources.Localized = true;
            options.Agents.Needs.HungerRate = 100;
            return (new SimulationLoop(world, Xoshiro256StarStar.Create(7), options), sender);
        }

        static async Task<(List<string> Commands, bool PulseSent, bool BeliefReceived)> RunAsync(bool share)
        {
            (SimulationLoop loop, Entity sender) = BuildLoop();
            var commands = new List<string>();
            var pulseSent = false;
            Func<TickRequest, CancellationToken, Task<TickResult>> step = (request, _) =>
            {
                var envelope = new ObservationEnvelope(
                    ProtocolVersion.Current.ToString(),
                    request.Tick,
                    1,
                    JsonSerializer.SerializeToElement(new { changes = Array.Empty<object>() }, ProtocolJson.Options),
                    JsonSerializer.SerializeToElement(new { position = new { x = 50, y = 50, z = 0 } }, ProtocolJson.Options));
                return Task.FromResult(new TickResult(ProtocolVersion.Current.ToString(), request.Tick, [envelope], []));
            };
            var runner = new PrismCoupledRunner(
                step,
                decide: (tick, _) =>
                {
                    IReadOnlyList<DecisionRecord> decisions = loop.Cognition.StepCoupled((ulong)tick);
                    // `LastSent` ne garde que le tick courant : on relève la pulsation au moment où
                    // elle part, pas à la fin du run.
                    pulseSent |= loop.Cognition.Communication.LastSent.Any(sent => sent.SenderId == 1);
                    DecisionRecord? decision = decisions.FirstOrDefault(record => record.EntityId == 2);
                    if (decision is null)
                    {
                        return [];
                    }

                    // La destination fait partie de la trace : depuis REV-78, les deux
                    // agents poursuivent la même faim et seule la cible les distingue.
                    commands.Add($"{tick}:{decision.Chosen}:{decision.Target?.Label ?? "-"}");
                    return
                    [
                        new CommandEnvelope(
                            ProtocolVersion.Current.ToString(),
                            tick,
                            $"agent2-{tick}",
                            2,
                            "Aller",
                            JsonSerializer.SerializeToElement(new { target = new { x = 80, y = 50, z = 0 } }, ProtocolJson.Options)),
                    ];
                },
                onObservations: (agentId, _, tick) =>
                {
                    if (share && agentId == 1)
                    {
                        // Le libellé vient des attributs de l'observation, comme pour une
                        // observation PRISM : c'est lui qui donne le type de gisement.
                        loop.Cognition.ApplyExternalObservations(
                            sender,
                            [
                                new Observation(
                                    99,
                                    "node",
                                    new Position(120, 120),
                                    1.0,
                                    (ulong)tick,
                                    new Dictionary<string, string>(StringComparer.Ordinal)
                                    {
                                        ["label"] = "resource-food-1",
                                        ["amount"] = "10",
                                    }),
                            ],
                            (ulong)tick);
                    }
                });

            var run = await runner.RunAsync(3);
            Assert.True(run.Succeeded);
            bool beliefReceived = loop.Cognition.MindOf(2).Beliefs.All.Any(
                belief => belief.Fact.Subject == "node-resource-food-1");
            return (commands, pulseSent, beliefReceived);
        }

        var informed = await RunAsync(share: true);
        var control = await RunAsync(share: false);

        Assert.True(informed.PulseSent, "l'agent 1 doit émettre une pulsation depuis l'observation appliquée");
        Assert.True(informed.BeliefReceived, "l'agent 2 doit recevoir la croyance par la pulsation");
        Assert.False(control.PulseSent, "sans partage, aucune pulsation ne part");
        Assert.False(control.BeliefReceived, "sans partage, aucune croyance n'arrive");
        Assert.NotEmpty(informed.Commands);
        Assert.NotEqual(control.Commands, informed.Commands);
    }

    [Fact]
    public async Task AttributesARefusalToTheCommandThatCausedIt()
    {
        // Le refus PRISM ne porte qu'un `commandId` : sans attribution, SYNE sait
        // qu'une commande a échoué mais pas laquelle, donc ne peut pas cesser de
        // redemander cette cible.
        var failures = new List<(ulong AgentId, string Kind, string Reason, string Payload)>();
        Func<long, IReadOnlyList<ObservationEnvelope>, IReadOnlyList<CommandEnvelope>> decide =
            (tick, _) =>
            [
                new CommandEnvelope(
                    ProtocolVersion.Current.ToString(),
                    tick,
                    "walk-42",
                    42,
                    "Aller",
                    JsonSerializer.SerializeToElement(new { target = new { x = 5, y = 6, z = 57 } }, ProtocolJson.Options)),
            ];
        Func<TickRequest, CancellationToken, Task<TickResult>> step = (request, _) =>
        {
            EventEnvelope refused = new(
                ProtocolVersion.Current.ToString(),
                request.Tick,
                "walk-42:0",
                "action_failed",
                42,
                JsonSerializer.SerializeToElement(new { commandId = "walk-42", reason = "path_not_found" }, ProtocolJson.Options));
            return Task.FromResult(new TickResult(ProtocolVersion.Current.ToString(), request.Tick, [], [refused]));
        };

        var runner = new PrismCoupledRunner(
            step,
            decide: decide,
            onCommandFailed: (agentId, kind, payload, reason, _) => failures.Add((agentId, kind, reason, payload)));
        var run = await runner.RunAsync(1);

        Assert.True(run.Succeeded);
        var failure = Assert.Single(failures);
        Assert.Equal(42UL, failure.AgentId);
        Assert.Equal("Aller", failure.Kind);
        Assert.Equal("path_not_found", failure.Reason);
        Assert.Contains("\"x\":5", failure.Payload, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StopPropreSauvegardeUnCheckpointAuDernierTickAcheve()
    {
        using var cts = new CancellationTokenSource();
        var checkpoints = new List<(string Id, long Tick)>();
        Func<TickRequest, CancellationToken, Task<TickResult>> step = (request, _) =>
        {
            if (request.Tick == 7)
            {
                cts.Cancel();
            }

            return Task.FromResult(new TickResult(ProtocolVersion.Current.ToString(), request.Tick, [], []));
        };
        Func<string, long, IReadOnlyList<ObservationEnvelope>, string, CancellationToken, Task> save =
            (id, tick, _, _, _) =>
            {
                checkpoints.Add((id, tick));
                return Task.CompletedTask;
            };

        var runner = new PrismCoupledRunner(step, saveCheckpointAsync: save);
        var run = await runner.RunAsync(10, startTick: 5, cancellationToken: cts.Token);

        Assert.True(run.Succeeded);
        Assert.True(run.Stopped);
        Assert.Equal(3, run.TicksCompleted);
        var checkpoint = Assert.Single(checkpoints);
        Assert.Equal("stop-7", checkpoint.Id);
        Assert.Equal(7, checkpoint.Tick);
        Assert.Equal("stop-7", run.LastCheckpointId);
        Assert.Equal(7, run.LastCheckpointTick);
    }
}
