// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Réalise IAnalysisService par HTTP contre le port de contrôle d'ECHOS (le Launcher demande, ECHOS produit).

using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Launcher.Application;
using Launcher.Domain;
using Launcher.Domain.Model;
using Launcher.Protocol.Model;

namespace Launcher.App.Composition;

/// <summary>
/// Réalise <see cref="IAnalysisService"/> par HTTP contre le port de contrôle d'ECHOS
/// (le Launcher demande, ECHOS produit).
/// Joignabilité : si une instance ECHOS tourne, son port résolu fait foi ; sinon le port
/// déclaré au manifeste ; sinon la valeur par défaut 5000.
/// Tout échec — refus, délai dépassé, réponse malformée — lève une erreur explicite :
/// l'absence d'analyse est consignée par la campagne, jamais approximée.
/// </summary>
public sealed class EchosAnalysisService : IAnalysisService, IDisposable
{
    /// <summary>Port de contrôle ECHOS par défaut.</summary>
    public const int DefaultControlPort = 5000;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly OrchestrationService _orchestration;
    private readonly string _packagesRoot;
    private readonly HttpClient _client;

    /// <summary>Délai ordinaire (santé, état, lecture) — l'ancien délai du client.</summary>
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Délai réservé aux opérations d'analyse lourdes. Mesuré le 07/10/2026 sur un flux
    /// réel : ingérer un run de 2500 ticks × 50 agents (2,34 Gio) prend <b>5 m 30 s</b>
    /// côté ECHOS — ~11 min à 100 agents. Avec l'ancien plafond de 30 s, l'ingestion
    /// était systématiquement coupée et le rapport de campagne jamais produit.
    /// </summary>
    private static readonly TimeSpan AnalysisTimeout = TimeSpan.FromMinutes(30);

    /// <summary>Initialise le service sur la composition et la racine des paquets.</summary>
    public EchosAnalysisService(OrchestrationService orchestration, string packagesRoot)
    {
        _orchestration = orchestration;
        _packagesRoot = packagesRoot;
        // Le délai est posé par requête (DefaultTimeout, AnalysisTimeout, timeout vif de
        // l'ingestion live) : un Timeout global de 30 s écrêterait les appels longs.
        _client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
    }

    /// <inheritdoc />
    public string? AnalysisComponentVersion =>
        _orchestration.Registry.FindByComponent("echos")?.Installation?.Manifest?.Version;

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, byte[]>> AnalyzeRunAsync(RunResult run, string experimentId, CancellationToken cancellationToken)
    {
        var runPath = RunPath(experimentId, run.RunId);
        var identity = RunIdentity.For(experimentId, run.RunId);

        // L'analyse ne calcule rien : elle lit ce qui est enregistré. Le run vient
        // d'être produit par SYNE et rien ne l'a encore observé, donc on l'ingère
        // d'abord depuis le flux archivé. Sans cette étape ECHOS répondrait
        // « run inconnu » alors que la campagne vient de tourner.
        await IngestAsync(identity, runPath, cancellationToken).ConfigureAwait(false);

        var body = await PostJsonAsync("analysis/run",
            new AnalysisRequest { ExperimentId = experimentId, RunId = identity, RunPath = runPath },
            cancellationToken, AnalysisTimeout).ConfigureAwait(false);
        var files = DecodeFiles(body).ToDictionary(
            entry => entry.Key,
            entry => entry.Value,
            StringComparer.Ordinal);
        if (IsPrismCoupledRun(run))
        {
            string prismIndicators = await GetJsonAsync(
                $"api/runs/{Uri.EscapeDataString(identity)}/prism-indicators",
                cancellationToken,
                AnalysisTimeout).ConfigureAwait(false);
            string entryName = $"{identity}-prism-indicators.json";
            if (!files.TryAdd(entryName, Encoding.UTF8.GetBytes(prismIndicators)))
            {
                throw Malformed($"l'analyse contient déjà l'entrée « {entryName} »");
            }
        }

        return files;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, RunDataFile>> CollectRunDataFilesAsync(
        RunResult run,
        string experimentId,
        CancellationToken cancellationToken)
    {
        if (!IsPrismCoupledRun(run))
        {
            return new Dictionary<string, RunDataFile>(StringComparer.Ordinal);
        }

        var identity = RunIdentity.For(experimentId, run.RunId);
        string dataDirectory = Path.Combine(RunPath(experimentId, run.RunId), "data");
        Directory.CreateDirectory(dataDirectory);
        string streamPath = Path.Combine(dataDirectory, "prism-read.jsonl");
        string summaryPath = Path.Combine(dataDirectory, "prism-read-summary.json");

        long afterSequence = -1;
        long expectedLastSequence = -1;
        bool hasMore;
        bool gotSummary = false;
        await using (var stream = new FileStream(
            streamPath, FileMode.Create, FileAccess.Write, FileShare.Read, 64 * 1024, useAsync: true))
        await using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
        {
            do
            {
                long pageStartSequence = afterSequence;
                string body = await GetJsonAsync(
                    $"api/runs/{Uri.EscapeDataString(identity)}/prism-stream" +
                    $"?after_sequence={afterSequence}&limit={PrismExportPageSize}",
                    cancellationToken,
                    AnalysisTimeout).ConfigureAwait(false);
                using var document = JsonDocument.Parse(body);
                JsonElement root = document.RootElement;
                if (!root.TryGetProperty("run_id", out JsonElement runIdElement)
                    || !string.Equals(runIdElement.GetString(), identity, StringComparison.Ordinal))
                {
                    throw Malformed("le flux PRISM archivé porte une identité de run incorrecte");
                }

                if (!root.TryGetProperty("summary", out JsonElement summary)
                    || summary.ValueKind != JsonValueKind.Object)
                {
                    throw Malformed("résumé du flux PRISM absent");
                }

                if (!gotSummary)
                {
                    if (!summary.TryGetProperty("lastSequence", out JsonElement lastSequence)
                        || !lastSequence.TryGetInt64(out expectedLastSequence)
                        || expectedLastSequence < 0)
                    {
                        throw Malformed("dernière séquence absente ou invalide dans le résumé PRISM");
                    }

                    if (!summary.TryGetProperty("runId", out JsonElement summaryRunId)
                        || summaryRunId.ValueKind != JsonValueKind.String
                        || !string.Equals(summaryRunId.GetString(), identity, StringComparison.Ordinal))
                    {
                        throw Malformed("le résumé PRISM porte une identité de run incorrecte");
                    }

                    await File.WriteAllTextAsync(
                        summaryPath,
                        summary.GetRawText(),
                        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                        cancellationToken).ConfigureAwait(false);
                    gotSummary = true;
                }

                if (!root.TryGetProperty("envelopes", out JsonElement envelopes)
                    || envelopes.ValueKind != JsonValueKind.Array)
                {
                    throw Malformed("page d'enveloppes du flux PRISM absente");
                }

                int pageCount = 0;
                foreach (JsonElement envelope in envelopes.EnumerateArray())
                {
                    if (!envelope.TryGetProperty("sequence", out JsonElement sequenceElement)
                        || !sequenceElement.TryGetInt64(out long sequence)
                        || sequence <= afterSequence)
                    {
                        throw Malformed("séquence PRISM absente, invalide ou non croissante");
                    }

                    if (!envelope.TryGetProperty("kind", out JsonElement kindElement)
                        || kindElement.ValueKind != JsonValueKind.String)
                    {
                        throw Malformed("type d'enveloppe PRISM absent ou invalide");
                    }

                    string? kind = kindElement.GetString();
                    if ((afterSequence < 0 && kind != "world_snapshot")
                        || (afterSequence >= 0
                            && afterSequence < long.MaxValue
                            && sequence != afterSequence + 1
                            && kind != "world_snapshot"))
                    {
                        throw Malformed("lacune de séquence PRISM sans instantané de resynchronisation");
                    }

                    await writer.WriteLineAsync(envelope.GetRawText()).ConfigureAwait(false);
                    afterSequence = sequence;
                    pageCount++;
                }

                if (!root.TryGetProperty("after_sequence", out JsonElement pageStart)
                    || !pageStart.TryGetInt64(out long requestedAfter)
                    || requestedAfter != pageStartSequence)
                {
                    throw Malformed("curseur de pagination PRISM incohérent");
                }

                if (!root.TryGetProperty("has_more", out JsonElement hasMoreElement)
                    || hasMoreElement.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                {
                    throw Malformed("indicateur de pagination PRISM absent");
                }

                hasMore = hasMoreElement.GetBoolean();
                if (hasMore && pageCount == 0)
                {
                    throw Malformed("pagination PRISM annoncée sans enveloppe supplémentaire");
                }
            }
            while (hasMore);

            await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
        }

        if (!gotSummary
            || expectedLastSequence is { } expected && expected != afterSequence)
        {
            throw Malformed("le flux PRISM exporté ne correspond pas à son résumé");
        }

        return new Dictionary<string, RunDataFile>(StringComparer.Ordinal)
        {
            ["data/prism-read.jsonl"] = RunDataFile.FromFile(streamPath),
            ["data/prism-read-summary.json"] = RunDataFile.FromFile(summaryPath),
        };
    }

    private async Task IngestAsync(string identity, string runPath, CancellationToken cancellationToken)
    {
        string body;
        try
        {
            body = await PostJsonAsync("ingest/run",
                new AnalysisRequest { RunId = identity, RunPath = runPath },
                cancellationToken, AnalysisTimeout).ConfigureAwait(false);
        }
        catch (InvalidOperationException exception) when (
            exception.Message.Contains("(409)", StringComparison.Ordinal)
            && exception.Message.Contains("déjà enregistré", StringComparison.Ordinal))
        {
            // Analyse temps réel : le run a déjà été enregistré par le consommateur
            // du flux live pendant son exécution. Le refus « idempotent par refus »
            // est donc attendu — il reste à constater que le run est bien présent
            // avant de demander son analyse, sinon l'absence serait découverte
            // plus tard sous forme de « run inconnu ».
            await RequireRecordedRunAsync(identity, cancellationToken).ConfigureAwait(false);
            return;
        }

        var ingested = Deserialize<IngestPayload>(body)?.Ingested
            ?? throw Malformed("compteurs d'ingestion absents de la réponse");

        // ECHOS fait autorité sur l'identité : c'est le flux qui la porte. Le
        // Launcher n'a donc pas à la redéduire, mais il doit **constater** que
        // l'identité enregistrée est celle qu'il va demander à analyser. Sans ce
        // contrôle, un flux d'une autre campagne produirait un « run inconnu »
        // opaque sur l'analyse suivante, au lieu de nommer le décalage.
        if (!string.IsNullOrWhiteSpace(ingested.RunId)
            && !string.Equals(ingested.RunId, identity, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"ECHOS a enregistré le flux sous « {ingested.RunId} » alors que le run demandé est « {identity} »");
        }
    }

    /// <summary>Meilleur effort : demande à ECHOS de consommer le flux WebSocket
    /// live du run en cours (analyse temps réel). Un échec — ECHOS absent, refus,
    /// délai — n'est jamais fatal : le run reste ingérable en fin de campagne.</summary>
    public async Task<bool> TryStartLiveIngestAsync(int observePort, CancellationToken cancellationToken)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            await PostJsonAsync("ingest/live",
                new LiveIngestRequest { WsUrl = $"ws://127.0.0.1:{observePort}/" },
                timeout.Token).ConfigureAwait(false);
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or OperationCanceledException)
        {
            return false;
        }
    }

    /// <summary>
    /// Demande à ECHOS de consommer le flux PRISM d'un run couplé. L'identité et la
    /// provenance du monde sont fournies par la définition de campagne.
    /// </summary>
    public async Task<(bool Started, string? Error)> TryStartPrismIngestAsync(
        string runId,
        long seed,
        string contentHash,
        int controlPort,
        CancellationToken cancellationToken)
    {
        var wsUrl = $"ws://127.0.0.1:{controlPort}/data/read";
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            var body = await PostJsonAsync("ingest/prism",
                new PrismIngestRequest
                {
                    WsUrl = wsUrl,
                    RunId = runId,
                    Seed = seed,
                    ContentHash = contentHash,
                },
                timeout.Token).ConfigureAwait(false);
            var payload = Deserialize<PrismIngestPayload>(body)
                ?? throw Malformed("accusé de réception d'ingestion PRISM absent");
            if (!string.Equals(payload.RunId, runId, StringComparison.Ordinal)
                || !string.Equals(payload.WsUrl, wsUrl, StringComparison.Ordinal))
            {
                throw Malformed("l'identité ou le flux PRISM accepté ne correspond pas à la demande");
            }

            return (true, null);
        }
        catch (Exception exception) when (
            exception is InvalidOperationException
            || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return (false, exception.Message);
        }
    }

    /// <summary>Attend la fin de l'ingestion PRISM sans rendre ECHOS fatal au run.</summary>
    public async Task<(bool Completed, string? Error)> WaitForPrismIngestAsync(
        string runId,
        CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow + AnalysisTimeout;
        var path = $"ingest/prism/status?runId={Uri.EscapeDataString(runId)}";
        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var baseUri = ResolveControlBase();
                using var requestTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                requestTimeout.CancelAfter(DefaultTimeout);
                using var response = await _client.GetAsync(new Uri(baseUri, path), requestTimeout.Token)
                    .ConfigureAwait(false);
                var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException(
                        $"ECHOS a refusé la lecture de l'état d'ingestion PRISM ({(int)response.StatusCode}){DescribeDetail(body)}");
                }

                var payload = Deserialize<PrismIngestStatusPayload>(body)
                    ?? throw Malformed("état d'ingestion PRISM absent");
                if (!string.Equals(payload.RunId, runId, StringComparison.Ordinal))
                {
                    throw Malformed("l'état d'ingestion PRISM concerne un autre run");
                }

                if (string.Equals(payload.Status, "completed", StringComparison.Ordinal))
                {
                    return (true, null);
                }

                if (string.Equals(payload.Status, "failed", StringComparison.Ordinal))
                {
                    return (false, payload.Error ?? "ECHOS a signalé un échec d'ingestion PRISM");
                }

                if (!string.Equals(payload.Status, "running", StringComparison.Ordinal))
                {
                    throw Malformed($"état d'ingestion PRISM inconnu « {payload.Status} »");
                }
            }
            catch (InvalidOperationException exception)
            {
                return (false, exception.Message);
            }
            catch (HttpRequestException exception)
            {
                return (false, $"ECHOS injoignable pendant l'ingestion PRISM : {exception.Message}");
            }
            catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                return (false, $"délai de lecture de l'état d'ingestion PRISM dépassé : {exception.Message}");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken).ConfigureAwait(false);
        }

        return (false, $"délai dépassé après {AnalysisTimeout.TotalMinutes:0} min");
    }

    /// <summary>Vérifie que le run est déjà présent dans la base analytique.</summary>
    private async Task RequireRecordedRunAsync(string identity, CancellationToken cancellationToken)
    {
        var baseUri = ResolveControlBase();
        var path = $"api/runs/{Uri.EscapeDataString(identity)}";
        HttpResponseMessage response;
        using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            deadline.CancelAfter(DefaultTimeout);
            try
            {
                response = await _client.GetAsync(new Uri(baseUri, path), deadline.Token).ConfigureAwait(false);
            }
            catch (HttpRequestException exception)
            {
                throw new InvalidOperationException($"ECHOS injoignable sur {baseUri} — {exception.Message}");
            }
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                throw new InvalidOperationException(
                    $"ECHOS refuse l'ingestion du run « {identity} » (déjà enregistré) " +
                    $"mais ne le connaît pas ({(int)response.StatusCode}){DescribeDetail(body)}");
            }
        }
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyDictionary<string, byte[]> AggregateFiles, string? EmergenceReport)> AnalyzeExperimentAsync(
        string experimentId,
        IReadOnlyList<string> runIds,
        CancellationToken cancellationToken)
    {
        var experimentPath = ExperimentPath(experimentId);
        await WriteExperimentManifestAsync(experimentPath, experimentId, runIds, cancellationToken)
            .ConfigureAwait(false);
        var filesBody = await PostJsonAsync("analysis/experiment",
            new AnalysisRequest { ExperimentId = experimentId, ExperimentPath = experimentPath },
            cancellationToken, AnalysisTimeout).ConfigureAwait(false);
        var aggregateFiles = DecodeFiles(filesBody);

        var reportBody = await PostJsonAsync("analysis/report",
            new AnalysisRequest { ExperimentId = experimentId, ExperimentPath = experimentPath },
            cancellationToken, AnalysisTimeout).ConfigureAwait(false);
        var report = Deserialize<ReportPayload>(reportBody)?.Report
            ?? throw Malformed("rapport d'émergence absent de la réponse");

        return (aggregateFiles, report);
    }

    /// <summary>Libère le client HTTP.</summary>
    public void Dispose() => _client.Dispose();

    private string ExperimentPath(string experimentId) => Path.Combine(_packagesRoot, "work", experimentId);

    private string RunPath(string experimentId, string runId) => Path.Combine(ExperimentPath(experimentId), runId);

    private static async Task WriteExperimentManifestAsync(
        string experimentPath,
        string experimentId,
        IReadOnlyList<string> runIds,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(experimentPath);
        var manifestPath = Path.Combine(experimentPath, "experiment.json");
        var temporaryPath = Path.Combine(experimentPath, $"experiment.{Guid.NewGuid():N}.tmp");

        // Le manifeste liste les identités analytiques, pas les « RUN-nnnn » :
        // c'est sous ces clés que les runs ont été enregistrés à l'ingestion.
        var contents = JsonSerializer.Serialize(
            new { experimentId, runIds = runIds.Select(runId => RunIdentity.For(experimentId, runId)).ToArray() },
            JsonOptions);
        try
        {
            await File.WriteAllTextAsync(temporaryPath, contents, cancellationToken).ConfigureAwait(false);
            File.Move(temporaryPath, manifestPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    /// <summary>Base de contrôle d'ECHOS : instance en cours, sinon manifeste, sinon 5000.</summary>
    private Uri ResolveControlBase()
    {
        var instance = _orchestration.Registry.FindByComponent("echos");
        if (instance is not null && instance.Endpoints.TryGetValue("control", out var resolved))
        {
            return new Uri(resolved.Url, UriKind.Absolute);
        }

        var installation = _orchestration.Registry.GetActiveInstallation("echos");
        var declaredPort = installation?.ManifestValid == true
            ? installation.Manifest?.Endpoints?.GetValueOrDefault("control")?.Port
            : null;
        return new Uri($"http://127.0.0.1:{declaredPort ?? DefaultControlPort}/", UriKind.Absolute);
    }

    private async Task<string> PostJsonAsync(
        string path,
        object payload,
        CancellationToken cancellationToken,
        TimeSpan? timeout = null)
    {
        var baseUri = ResolveControlBase();
        var json = JsonSerializer.Serialize(payload, JsonOptions);

        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var message = new HttpRequestMessage(HttpMethod.Post, new Uri(baseUri, path)) { Content = content };
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout ?? DefaultTimeout);

        HttpResponseMessage response;
        try
        {
            response = await _client.SendAsync(message, deadline.Token).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            throw new InvalidOperationException($"ECHOS injoignable sur {baseUri} — {exception.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            var granted = timeout ?? DefaultTimeout;
            throw new InvalidOperationException(
                $"ECHOS n'a pas répondu dans le délai accordé ({path}, {granted.TotalMinutes:0.#} min)");
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                // Le détail FastAPI explique le refus (« run inconnu »,
                // « entité introuvable… ») : affiché tel quel dans le journal.
                throw new InvalidOperationException(
                    $"ECHOS a refusé la demande {path} ({(int)response.StatusCode}){DescribeDetail(body)}");
            }

            return body;
        }
    }

    private async Task<string> GetJsonAsync(
        string path,
        CancellationToken cancellationToken,
        TimeSpan? timeout = null)
    {
        var baseUri = ResolveControlBase();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout ?? DefaultTimeout);
        HttpResponseMessage response;
        try
        {
            response = await _client.GetAsync(new Uri(baseUri, path), deadline.Token).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            throw new InvalidOperationException($"ECHOS injoignable sur {baseUri} — {exception.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            var granted = timeout ?? DefaultTimeout;
            throw new InvalidOperationException(
                $"ECHOS n'a pas répondu dans le délai accordé ({path}, {granted.TotalMinutes:0.#} min)");
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"ECHOS a refusé la demande {path} ({(int)response.StatusCode}){DescribeDetail(body)}");
            }

            return body;
        }
    }

    /// <summary>Extrait le champ <c>detail</c> d'une réponse d'erreur FastAPI, vide sinon.</summary>
    private static string DescribeDetail(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return string.Empty;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("detail", out var detail))
            {
                var text = detail.ValueKind == JsonValueKind.String
                    ? detail.GetString()
                    : detail.GetRawText();
                return string.IsNullOrWhiteSpace(text) ? string.Empty : $" — {text}";
            }
        }
        catch (JsonException)
        {
            // Corps non JSON : le code de statut reste seul, jamais d'exception.
        }

        return string.Empty;
    }

    private static IReadOnlyDictionary<string, byte[]> DecodeFiles(string body)
    {
        var payload = Deserialize<AnalysisPayload>(body)
            ?? throw Malformed("liste de fichiers absente de la réponse");

        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var file in payload.Files ?? Array.Empty<AnalysisFile>())
        {
            // Le nom vient d'ECHOS : le contenu est accepté tel quel, le chemin non
            // Un nom refusé fait échouer l'analyse, jamais l'écriture
            // du paquet — la campagne consigne alors une analyse indisponible.
            if (!Launcher.Package.PackageEntryRules.IsSafe(file.Name))
            {
                throw Malformed($"nom d'entrée refusé « {file.Name} » (PACKAGE_FORMAT.md §8)");
            }

            byte[] content;
            try
            {
                content = Convert.FromBase64String(file.Content ?? string.Empty);
            }
            catch (FormatException exception)
            {
                throw Malformed($"contenu base64 illisible pour « {file.Name} » : {exception.Message}");
            }

            files[file.Name] = content;
        }

        return files;
    }

    private static T? Deserialize<T>(string body) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(body, JsonOptions);
        }
        catch (JsonException exception)
        {
            throw Malformed($"réponse illisible : {exception.Message}");
        }
    }

    private static InvalidOperationException Malformed(string detail) =>
        new($"réponse malformée d'ECHOS — {detail}");

    private const int PrismExportPageSize = 500;

    private static bool IsPrismCoupledRun(RunResult run) =>
        run.ComponentVersions?.Any(component =>
            string.Equals(component.Id, "prism-host", StringComparison.Ordinal)) == true;

    /// <summary>Corps des demandes d'analyse.</summary>
    private sealed class AnalysisRequest
    {
        [JsonPropertyName("experimentId")]
        public string? ExperimentId { get; set; }

        [JsonPropertyName("runId")]
        public string? RunId { get; set; }

        [JsonPropertyName("runPath")]
        public string? RunPath { get; set; }

        [JsonPropertyName("experimentPath")]
        public string? ExperimentPath { get; set; }
    }

    /// <summary>Corps de la demande d'ingestion live (flux WebSocket du run).</summary>
    private sealed class LiveIngestRequest
    {
        [JsonPropertyName("wsUrl")]
        public string WsUrl { get; set; } = string.Empty;
    }

    private sealed class PrismIngestRequest
    {
        [JsonPropertyName("wsUrl")]
        public string WsUrl { get; set; } = string.Empty;

        [JsonPropertyName("runId")]
        public string RunId { get; set; } = string.Empty;

        [JsonPropertyName("seed")]
        public long Seed { get; set; }

        [JsonPropertyName("contentHash")]
        public string ContentHash { get; set; } = string.Empty;
    }

    private sealed class PrismIngestPayload
    {
        [JsonPropertyName("started")]
        public bool Started { get; set; }

        [JsonPropertyName("wsUrl")]
        public string? WsUrl { get; set; }

        [JsonPropertyName("runId")]
        public string? RunId { get; set; }
    }

    private sealed class PrismIngestStatusPayload
    {
        [JsonPropertyName("runId")]
        public string? RunId { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("error")]
        public string? Error { get; set; }
    }

    private sealed class AnalysisPayload
    {
        [JsonPropertyName("files")]
        public AnalysisFile[]? Files { get; set; }
    }

    private sealed class AnalysisFile
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }

    private sealed class ReportPayload
    {
        [JsonPropertyName("report")]
        public string? Report { get; set; }
    }

    private sealed class IngestPayload
    {
        [JsonPropertyName("ingested")]
        public IngestedRun? Ingested { get; set; }
    }

    private sealed class IngestedRun
    {
        [JsonPropertyName("runId")]
        public string? RunId { get; set; }

        [JsonPropertyName("ticks")]
        public int Ticks { get; set; }
    }
}
