// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Tests du protocole HTTP du serveur de contrôle.

using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using Simulation.Console.Control;
using Simulation.Core.Configuration;
using Xunit;

namespace Simulation.Console.Tests;

public class ControlServerWireTests : IAsyncLifetime
{
    private readonly ControlServer _server = new(FreePort());
    private readonly HttpClient _http = new()
    {
        BaseAddress = null,
        Timeout = TimeSpan.FromSeconds(15),
    };

    public Task InitializeAsync()
    {
        _server.Start();
        return Task.CompletedTask;
    }

    public sealed class CoupledCheckpointControlTests : IAsyncLifetime
    {
        private const string SessionToken = "test-session-token";
        private readonly int _port;
        private readonly Channel<string> _requests;
        private readonly ControlServer _server;
        private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(5) };
        private readonly string _checkpointDirectory =
            Path.Combine(Path.GetTempPath(), "livex-wire-checkpoints", Guid.NewGuid().ToString("N"));
        private readonly Simulation.Console.Integration.CoupledCheckpointStatusTracker _status = new();

        public CoupledCheckpointControlTests()
        {
            _port = FreePort();
            _requests = Channel.CreateBounded<string>(4);
            _server = new ControlServer(
                _port,
                sessionToken: SessionToken,
                healthOnly: true,
                coupledCheckpointRequests: _requests.Writer,
                coupledCheckpointDirectory: _checkpointDirectory,
                coupledCheckpointStatus: _status);
        }

        public Task InitializeAsync()
        {
            _server.Start();
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            _http.Dispose();
            await _server.DisposeAsync();
            if (Directory.Exists(_checkpointDirectory))
            {
                Directory.Delete(_checkpointDirectory, recursive: true);
            }
        }

        [Fact]
        public async Task CheckpointsListReportsRealStatusAndRequiresToken()
        {
            using var unauthorized = new HttpRequestMessage(
                HttpMethod.Get,
                $"http://127.0.0.1:{_port}/api/control/checkpoints");
            using var unauthorizedResponse = await _http.SendAsync(unauthorized);
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, unauthorizedResponse.StatusCode);

            using var post = Authenticated("""{"checkpointId":"manual-1"}""");
            using var postResponse = await _http.SendAsync(post);
            Assert.Equal(System.Net.HttpStatusCode.Accepted, postResponse.StatusCode);
            string postBody = await postResponse.Content.ReadAsStringAsync();
            Assert.Contains("\"state\":\"queued\"", postBody, StringComparison.Ordinal);
            Assert.Contains("/api/control/checkpoints", postBody, StringComparison.Ordinal);
            Assert.Equal("queued", _status.Manual.State);

            using var get = new HttpRequestMessage(
                HttpMethod.Get,
                $"http://127.0.0.1:{_port}/api/control/checkpoints");
            get.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", SessionToken);
            using var response = await _http.SendAsync(get);
            Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
            string body = await response.Content.ReadAsStringAsync();
            Assert.Contains("livex.syne.checkpoints.v1", body, StringComparison.Ordinal);
            Assert.Contains("\"state\":\"queued\"", body, StringComparison.Ordinal);
            Assert.Contains("\"checkpoints\":[]", body, StringComparison.Ordinal);
        }

        [Fact]
        public async Task CheckpointRequestRequiresTokenAndValidId()
        {
            using var unauthorized = new HttpRequestMessage(HttpMethod.Post, Url())
            {
                Content = new StringContent("""{"checkpointId":"manual-1"}""", Encoding.UTF8, "application/json"),
            };
            using var unauthorizedResponse = await _http.SendAsync(unauthorized);
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, unauthorizedResponse.StatusCode);

            using var valid = Authenticated("""{"checkpointId":"manual-1"}""");
            using var validResponse = await _http.SendAsync(valid);
            Assert.Equal(System.Net.HttpStatusCode.Accepted, validResponse.StatusCode);
            Assert.True(_requests.Reader.TryRead(out var checkpointId));
            Assert.Equal("manual-1", checkpointId);

            using var invalid = Authenticated("""{"checkpointId":"../outside"}""");
            using var invalidResponse = await _http.SendAsync(invalid);
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, invalidResponse.StatusCode);
        }

        private HttpRequestMessage Authenticated(string body)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, Url())
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
            request.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", SessionToken);
            return request;
        }

        private string Url() => $"http://127.0.0.1:{_port}/api/control/checkpoint";

        private static int FreePort()
        {
            using var listener = new TcpListener(System.Net.IPAddress.Loopback, 0);
            listener.Start();
            return ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        }
    }

    public async Task DisposeAsync()
    {
        _http.Dispose();
        await _server.DisposeAsync();
    }

    [Fact]
    public async Task Prepare_ExplicitCall_RequiresReadyBeforeStart()
    {
        using var invalidPrepare = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/prepare"))
        {
            Content = JsonBody("{ \"seed\": 123, \"ticksPerSecond\": 0 }"),
        };
        using HttpResponseMessage invalidPrepared = await _http.SendAsync(invalidPrepare);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, invalidPrepared.StatusCode);

        using var prepare = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/prepare"))
        {
            Content = JsonBody("""
                {
                  "seed": 123,
                  "ticksPerSecond": 24
                }
                """),
        };
        using HttpResponseMessage prepared = await _http.SendAsync(prepare);
        Assert.Equal(System.Net.HttpStatusCode.OK, prepared.StatusCode);

        using HttpResponseMessage worldResponse = await _http.GetAsync(Url("/api/world"));
        Assert.Equal(System.Net.HttpStatusCode.OK, worldResponse.StatusCode);
        JsonNode? worldBody = await ReadJsonAsync(worldResponse);
        Assert.Equal(24, (int?)worldBody?["ticksPerSecond"]);
        // SYNE-220 étape 3c : la géométrie locale (obstacles) n'est plus publiée
        // par SYNE — PRISM est autoritaire. La description du monde ne porte plus
        // d'obstacles ; on vérifie seulement que les agents sont bien présents.
        JsonArray? initialAgents = worldBody?["agents"]?.AsArray();
        Assert.NotNull(initialAgents);
        Assert.NotEmpty(initialAgents);
        Assert.All(initialAgents!, agent =>
        {
            Assert.NotNull(agent?["id"]);
            Assert.NotNull(agent?["species"]);
            Assert.NotNull(agent?["position"]?["x"]);
            Assert.NotNull(agent?["position"]?["y"]);
        });

        using var start = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/start"))
        {
            Content = JsonBody("{ \"maxTicks\": 1 }"),
        };
        using HttpResponseMessage rejected = await _http.SendAsync(start);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, rejected.StatusCode);
        JsonNode? rejectedBody = await ReadJsonAsync(rejected);
        Assert.Equal("world_not_ready", (string?)rejectedBody!["error"]);

        using var ready = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/ready"))
        {
            // Version du contrat de description (1.0 → 1.1) — épinglée
            // sur la constante du moteur pour ne plus casser à chaque bump mineur.
            Content = JsonBody($"{{ \"worldVersion\": \"{Simulation.Core.World.WorldDescriptionBuilder.Version}\" }}"),
        };
        using HttpResponseMessage acknowledged = await _http.SendAsync(ready);
        Assert.Equal(System.Net.HttpStatusCode.OK, acknowledged.StatusCode);

        using var startAfterReady = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/start"))
        {
            Content = JsonBody("{ \"seed\": 123, \"maxTicks\": 1 }"),
        };
        using var mismatchedStart = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/start"))
        {
            Content = JsonBody("{ \"seed\": 124, \"maxTicks\": 1 }"),
        };
        using HttpResponseMessage mismatch = await _http.SendAsync(mismatchedStart);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, mismatch.StatusCode);
        JsonNode? mismatchBody = await ReadJsonAsync(mismatch);
        Assert.Equal("prepared_seed_mismatch", (string?)mismatchBody?["error"]);

        using HttpResponseMessage started = await _http.SendAsync(startAfterReady);
        Assert.Equal(System.Net.HttpStatusCode.OK, started.StatusCode);
        using HttpResponseMessage statusAfterStart = await _http.GetAsync(Url("/api/control/status"));
        JsonNode? runningStatus = await ReadJsonAsync(statusAfterStart);
        Assert.Equal(24, (int?)runningStatus?["ticksPerSecond"]);
    }

    [Fact]
    public async Task Start_AfterFinished_ReturnsRunFinishedInsteadOfWorldNotReady()
    {
        // D2 : après un run terminé naturellement, le monde est prêt mais le run
        // n'avancera plus. Le 409 générique world_not_ready orientait le client
        // vers /prepare au lieu de /reset.
        using var start = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/start"))
        {
            Content = JsonBody("{ \"seed\": 21, \"maxTicks\": 1 }"),
        };
        using var _ = await _http.SendAsync(start);
        await WaitUntilAsync(() => _server.Controller.State == SimulationControlState.Finished);

        using var restart = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/start"))
        {
            Content = JsonBody("{ \"seed\": 21, \"maxTicks\": 1 }"),
        };
        using HttpResponseMessage response = await _http.SendAsync(restart);

        Assert.Equal(System.Net.HttpStatusCode.Conflict, response.StatusCode);
        JsonNode? body = await ReadJsonAsync(response);
        Assert.Equal("run_finished", (string?)body!["error"]);
    }

    [Fact]
    public async Task Start_ReturnsRunIdAndStatusShowsRunning()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/start"))
        {
            Content = JsonBody("{ \"seed\": 42, \"maxTicks\": 5000 }"),
        };

        using HttpResponseMessage response = await _http.SendAsync(request);
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);

        JsonNode? body = await ReadJsonAsync(response);
        Assert.True((bool?)body!["ok"]);
        Assert.Equal("started", (string?)body["action"]);
        Assert.False(string.IsNullOrWhiteSpace((string?)body["runId"]));
        Assert.Equal(42ul, (ulong?)body["seed"]);
        Assert.True(_server.Controller.HasRun);
    }

    [Fact]
    public async Task Pause_FreezesTick_Resume_Resumes()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/start"))
        {
            Content = JsonBody("{ \"seed\": 7, \"maxTicks\": 1000000 }"),
        };
        using var _ = await _http.SendAsync(request);

        // Laisse la boucle avancer.
        await WaitUntilAsync(() => _server.Controller.Status().Tick > 0);

        using var pause = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/pause"));
        using var pauseResponse = await _http.SendAsync(pause);
        Assert.Equal(System.Net.HttpStatusCode.OK, pauseResponse.StatusCode);

        await WaitUntilAsync(() => _server.Controller.State == SimulationControlState.Paused);

        ulong frozen = _server.Controller.Status().Tick;
        await Task.Delay(150);
        Assert.Equal(frozen, _server.Controller.Status().Tick);

        using var resume = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/resume"));
        using var resumeResponse = await _http.SendAsync(resume);
        Assert.Equal(System.Net.HttpStatusCode.OK, resumeResponse.StatusCode);

        await WaitUntilAsync(() => _server.Controller.Status().Tick > frozen);
    }

    [Fact]
    public async Task Status_ExposesFullState()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/start"))
        {
            Content = JsonBody("{ \"seed\": 12345, \"maxTicks\": 100 }"),
        };
        using var _ = await _http.SendAsync(request);

        await WaitUntilAsync(() => _server.Controller.Status().Tick > 0);

        using HttpResponseMessage response = await _http.GetAsync(Url("/api/control/status"));
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);

        JsonNode? status = await ReadJsonAsync(response);
        string state = (string?)status!["state"] ?? "";
        Assert.True(state is "running" or "finished", $"État inattendu : {state}");
        Assert.NotNull(status["runId"]);
        Assert.True((ulong?)status["tick"] >= 1);
        Assert.Equal(12345ul, (ulong?)status["seed"]);
        Assert.Equal(100, (int?)status["maxTicks"]);
    }

    [Fact]
    public async Task Reset_RestartsWithNewRunId()
    {
        using var start = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/start"))
        {
            Content = JsonBody("{ \"seed\": 11, \"maxTicks\": 50000 }"),
        };
        using HttpResponseMessage startResponse = await _http.SendAsync(start);
        JsonNode? firstBody = await ReadJsonAsync(startResponse);
        string firstRunId = (string?)firstBody!["runId"] ?? "";
        await WaitUntilAsync(() => _server.Controller.Status().Tick > 5);

        using var reset = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/reset"))
        {
            Content = JsonBody("{ \"seed\": 99, \"maxTicks\": 50000 }"),
        };
        using HttpResponseMessage resetResponse = await _http.SendAsync(reset);
        Assert.Equal(System.Net.HttpStatusCode.OK, resetResponse.StatusCode);

        JsonNode? resetBody = await ReadJsonAsync(resetResponse);
        Assert.Equal("reset", (string?)resetBody!["action"]);
        Assert.False(string.IsNullOrWhiteSpace((string?)resetBody["runId"]));

        await WaitUntilAsync(() => _server.Controller.Status().Tick > 0);
        Assert.Equal(99ul, _server.Controller.Status().Seed);
    }

    [Fact]
    public async Task Reset_WithConfig_BuildsTheNewRunWithThatSurcouche()
    {
        // Le reset doit accepter une surcouche comme start/prepare : sans elle,
        // une campagne chaînée par reset ne peut pas changer de population
        // (défaut initialCount=100) et rejouerait toujours le même scénario.
        using var reset = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/reset"))
        {
            Content = JsonBody("{ \"seed\": 7, \"maxTicks\": 1, \"config\": { \"agents\": { \"initialCount\": 7 } } }"),
        };

        using HttpResponseMessage response = await _http.SendAsync(reset);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        JsonNode? body = await ReadJsonAsync(response);
        Assert.Equal("reset", (string?)body!["action"]);
        Assert.Equal(7, (int?)body["aliveCount"]);
        Assert.Equal(7ul, (ulong?)body["seed"]);
        await _server.Controller.StopAsync();
    }

    [Fact]
    public async Task Reset_WithNonObjectConfig_IsRejected()
    {
        // Mêmes garde-fous que start/prepare : un type invalide doit produire un
        // 400 explicite, jamais un repli silencieux sur le profil de référence.
        using var reset = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/reset"))
        {
            Content = JsonBody("{ \"config\": \"pas-un-objet\" }"),
        };

        using HttpResponseMessage response = await _http.SendAsync(reset);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        JsonNode? body = await ReadJsonAsync(response);
        Assert.Equal("invalid_config", (string?)body!["error"]);
    }

    [Fact]
    public async Task ControlledRun_MatchesBatchRun_TickForTick()
    {
        // SYNE-113/081 : le contrôle HTTP ne doit pas altérer la trajectoire.
        // Un run piloté (start + pause + resume arbitraires) doit produire un
        // état identique à un run ininterrompu, à seed et population égales.
        const ulong seed = 4242;
        const int maxTicks = 120;

        using var request = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/start"))
        {
            Content = JsonBody($"{{\"seed\":{seed},\"maxTicks\":{maxTicks}}}"),
        };
        using var _ = await _http.SendAsync(request);

        // Interrompt plusieurs fois la boucle (la trajectoire ne doit pas changer).
        for (int i = 0; i < 3; i++)
        {
            await WaitUntilAsync(() => _server.Controller.Status().Tick >= (ulong)(10 * (i + 1)));
            using var pause = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/pause"));
            using var pauseResponse = await _http.SendAsync(pause);
            await Task.Delay(30);
            using var resume = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/resume"));
            using var resumeResponse = await _http.SendAsync(resume);
        }

        await WaitUntilAsync(() => _server.Controller.State == SimulationControlState.Finished);
        Assert.Equal((ulong)maxTicks, _server.Controller.Status().Tick);

        // Rendu de référence ininterrompu (même construction que SimulationFactory).
        var options = SimulationProfiles.Reference();
        var (_, referenceLoop) = SimulationFactory.Build(options, seed);
        referenceLoop.Run(maxTicks);

        Assert.Equal(referenceLoop.CurrentTick, _server.Controller.Status().Tick);
        Assert.Equal(referenceLoop.World.Entities.Count, _server.Controller.Status().AliveCount);
    }

    [Fact]
    public async Task UnknownAction_Returns404WithErrorJson()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Url("/api/control/bogus"));
        using HttpResponseMessage response = await _http.SendAsync(request);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);

        JsonNode? body = await ReadJsonAsync(response);
        Assert.False((bool?)body!["ok"]);
        Assert.Equal("not_found", (string?)body["error"]);
    }

    private string Url(string path) => $"http://127.0.0.1:{_server.Port}{path}";

    private static async Task<JsonNode?> ReadJsonAsync(HttpResponseMessage response)
    {
        string text = await response.Content.ReadAsStringAsync();
        return JsonNode.Parse(text);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        // À 10 ticks/s, un run de 120 ticks dure au moins 12 secondes.
        for (int i = 0; i < 800 && !condition(); i++)
        {
            await Task.Delay(25);
        }

        Assert.True(condition(), "Condition non remplie dans le délai imparti.");
    }

    private static HttpContent? JsonBody(string json) => new StringContent(json, Encoding.UTF8, "application/json");

    private static int FreePort()
    {
        var listener = new TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        int port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
