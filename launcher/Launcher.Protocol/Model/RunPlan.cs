// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Contrat « plan de run » : format stable de la configuration résolue d'un run.

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Launcher.Protocol.Model;

/// <summary>Déroulements d'un run. Chaînes stables du plan.</summary>
public static class RunPlanExecutionKinds
{
    /// <summary>Borné · headless : N runs × T ticks, sans viewer.</summary>
    public const string Bounded = "bounded";
    /// <summary>Continu · visible : session sans durée fixe, avec le viewer PRISM.</summary>
    public const string Continuous = "continuous";
}

/// <summary>
/// Plan de run : la configuration résolue d'un run, partagée par la fenêtre du
/// Launcher et le moteur. Le moteur la consomme sous forme de surcouche JSON
/// (<see cref="RunPlan.EngineConfigOverlay"/>) et d'arguments CLI décrits dans
/// <c>docs/launcher/RUN_PLAN.md</c> ; le Launcher l'archive dans
/// <c>runs/RUN-nnnn/config.resolved.json</c> (bloc <c>runPlan</c>).
/// </summary>
public sealed class RunPlan : ISchemaVersioned
{
    /// <summary>Version de schéma du plan.</summary>
    [JsonPropertyName("schema")]
    public int Schema { get; set; } = PackageConstants.SchemaVersion;

    [JsonPropertyName("identity")]
    public RunPlanIdentity Identity { get; set; } = new();

    /// <summary>
    /// Reprise d'un run depuis un checkpoint (décision 10) : absente pour un run
    /// neuf, renseignée quand le plan poursuit un run existant. Une reprise garde
    /// le run-id, le nom, le dossier et le .livexp d'origine.
    /// </summary>
    [JsonPropertyName("resume")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RunPlanResume? Resume { get; set; }

    [JsonPropertyName("population")]
    public RunPlanPopulation Population { get; set; } = new();

    [JsonPropertyName("world")]
    public RunPlanWorld World { get; set; } = new();

    [JsonPropertyName("execution")]
    public RunPlanExecution Execution { get; set; } = new();

    [JsonPropertyName("outputs")]
    public RunPlanOutputs Outputs { get; set; } = new();

    /// <summary>
    /// Surcouche SYNE libre (clés avancées : besoins, modules, ressources…). Les
    /// champs de premier niveau du plan sont autoritaires et la surchargent.
    /// </summary>
    [JsonPropertyName("configOverlay")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? ConfigOverlay { get; set; }

    /// <summary>
    /// Valide le plan : bornes des champs, cohérence du déroulement, et — quand
    /// <paramref name="installedPacks"/> est fourni — présence du pack PRISM demandé
    /// et correspondance de son empreinte. Renvoie des erreurs nommées par champ.
    /// </summary>
    public IReadOnlyList<string> Validate(IReadOnlyCollection<RunPlanPackRef>? installedPacks = null)
    {
        var errors = new List<string>();
        if (Schema > PackageConstants.SchemaVersion)
        {
            errors.Add($"schema : version {Schema} supérieure à la version supportée {PackageConstants.SchemaVersion}.");
        }

        if (string.IsNullOrWhiteSpace(Identity.Name))
        {
            errors.Add("identity.name : le nom du run ne doit pas être vide.");
        }

        if (Resume is { Active: true } resume && string.IsNullOrWhiteSpace(resume.OriginCheckpointId))
        {
            errors.Add("resume.originCheckpointId : une reprise exige le checkpoint d'origine.");
        }

        if (Population.AgentCount < 1 || Population.AgentCount > 100_000)
        {
            errors.Add($"population.agents : doit être dans [1, 100000] (reçu : {Population.AgentCount}).");
        }

        if (Population.Seed < 0)
        {
            errors.Add($"population.seed : doit être positif ou nul (reçu : {Population.Seed}).");
        }

        if (World.Seed < 0)
        {
            errors.Add($"world.seed : doit être positif ou nul (reçu : {World.Seed}).");
        }

        if (!string.Equals(World.SeedStrategy, "fixed", StringComparison.Ordinal)
            && !string.Equals(World.SeedStrategy, "derived", StringComparison.Ordinal))
        {
            errors.Add($"world.seedStrategy : doit être « fixed » ou « derived » (reçu : \"{World.SeedStrategy}\").");
        }

        if (World.Coupled)
        {
            if (string.IsNullOrWhiteSpace(World.PackId))
            {
                errors.Add("world.packId : un run couplé exige l'identifiant du pack PRISM.");
            }
            else if (installedPacks is not null)
            {
                RunPlanPackRef? match = installedPacks
                    .Where(pack => string.Equals(pack.Id, World.PackId, StringComparison.Ordinal))
                    .FirstOrDefault(pack => string.IsNullOrWhiteSpace(World.PackVersion)
                        || string.Equals(pack.Version, World.PackVersion, StringComparison.Ordinal));
                if (match is null)
                {
                    errors.Add(
                        $"world.packId : pack absent — pack « {World.PackId} » version « {World.PackVersion} » n'est pas installé.");
                }
                else if (!string.IsNullOrWhiteSpace(World.ContentHash)
                    && !string.Equals(World.ContentHash, match.ContentHash, StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add(
                        $"world.contentHash : pack modifié — pack attendu {World.PackId} {World.PackVersion}, " +
                        $"empreinte attendue {World.ContentHash}, empreinte trouvée {match.ContentHash}.");
                }
            }
        }

        if (!string.Equals(Execution.Kind, RunPlanExecutionKinds.Bounded, StringComparison.Ordinal)
            && !string.Equals(Execution.Kind, RunPlanExecutionKinds.Continuous, StringComparison.Ordinal))
        {
            errors.Add($"execution.kind : doit être « bounded » ou « continuous » (reçu : \"{Execution.Kind}\").");
        }
        else if (string.Equals(Execution.Kind, RunPlanExecutionKinds.Bounded, StringComparison.Ordinal))
        {
            ValidateBounded(errors);
        }
        else
        {
            ValidateContinuous(errors);
        }

        if (!string.Equals(Outputs.ArchiveFormat, "livexp", StringComparison.Ordinal))
        {
            errors.Add($"outputs.archiveFormat : seul « livexp » est supporté (reçu : \"{Outputs.ArchiveFormat}\").");
        }

        if (ConfigOverlay is { } overlay && overlay.ValueKind != JsonValueKind.Object)
        {
            errors.Add("configOverlay : doit être un objet JSON de surcouche SYNE.");
        }

        return errors;
    }

    private void ValidateBounded(List<string> errors)
    {
        if (Execution.RunCount < 1 || Execution.RunCount > 65_535)
        {
            errors.Add($"execution.runCount : doit être dans [1, 65535] (reçu : {Execution.RunCount}).");
        }

        if (Execution.TicksPerRun < 1)
        {
            errors.Add($"execution.ticksPerRun : doit être > 0 (reçu : {Execution.TicksPerRun}).");
        }

        if (Execution.TicksPerSecond < 1 || Execution.TicksPerSecond > 100_000)
        {
            errors.Add($"execution.ticksPerSecond : doit être dans [1, 100000] (reçu : {Execution.TicksPerSecond}).");
        }

        if (!new[] { "stop", "continue", "retry", "tolerate" }.Contains(Execution.FailurePolicy, StringComparer.OrdinalIgnoreCase))
        {
            errors.Add($"execution.failurePolicy : valeur inconnue \"{Execution.FailurePolicy}\" (stop, continue, retry, tolerate).");
        }

        if (Execution.MaxRetries < 1)
        {
            errors.Add($"execution.maxRetries : doit être >= 1 (reçu : {Execution.MaxRetries}).");
        }

        if (!new[] { "derived", "explicit", "derivedHashed", "random" }
                .Contains(Execution.SeedStrategy, StringComparer.OrdinalIgnoreCase))
        {
            errors.Add(
                $"execution.seedStrategy : valeur inconnue \"{Execution.SeedStrategy}\" (derived, explicit, derivedHashed, random).");
        }
        else if (string.Equals(Execution.SeedStrategy, "explicit", StringComparison.OrdinalIgnoreCase)
            && (Execution.ExplicitSeeds is null || Execution.ExplicitSeeds.Count < Execution.RunCount))
        {
            errors.Add("execution.explicitSeeds : la liste doit couvrir tous les runs.");
        }
    }

    private void ValidateContinuous(List<string> errors)
    {
        if (!double.IsFinite(Execution.MaxTicksPerSecond)
            || Execution.MaxTicksPerSecond <= 0
            || Execution.MaxTicksPerSecond > 1_000)
        {
            errors.Add(
                $"execution.maxTicksPerSecond : doit être un nombre fini dans ]0, 1000] (reçu : {Execution.MaxTicksPerSecond.ToString(CultureInfo.InvariantCulture)}).");
        }

        if (Execution.AutoSave.EveryTicks < 1 || Execution.AutoSave.EveryTicks > 10_000_000)
        {
            errors.Add($"execution.autoSave.everyTicks : doit être dans [1, 10000000] (reçu : {Execution.AutoSave.EveryTicks}).");
        }

        if (Execution.AutoSave.Retain < 1 || Execution.AutoSave.Retain > 1_000)
        {
            errors.Add($"execution.autoSave.retain : doit être dans [1, 1000] (reçu : {Execution.AutoSave.Retain}).");
        }
    }

    /// <summary>
    /// Vérifie les champs verrouillés d'une reprise contre l'identité du checkpoint
    /// d'origine : graine, pack, monde et population. Chaque écart est nommé avec
    /// sa cause ; aucun champ n'est corrigé en silence.
    /// </summary>
    public IReadOnlyList<string> ValidateLockedFields(RunPlanCheckpointIdentity origin)
    {
        ArgumentNullException.ThrowIfNull(origin);
        var errors = new List<string>();
        if (Population.Seed != origin.Seed)
        {
            errors.Add(
                $"population.seed : champ verrouillé « graine » — valeur du checkpoint d'origine {origin.Seed}, " +
                $"valeur demandée {Population.Seed} ; une reprise garde l'identité du run d'origine.");
        }

        if (World.Coupled != origin.Coupled)
        {
            errors.Add(
                $"world.coupled : champ verrouillé « monde » — couplage du checkpoint d'origine " +
                $"{origin.Coupled}, valeur demandée {World.Coupled}.");
        }

        if (World.Seed != origin.WorldSeed)
        {
            errors.Add(
                $"world.seed : champ verrouillé « monde » — graine du monde du checkpoint d'origine " +
                $"{origin.WorldSeed}, valeur demandée {World.Seed}.");
        }

        if (!string.Equals(World.PackId, origin.PackId, StringComparison.Ordinal)
            || !string.Equals(World.PackVersion, origin.PackVersion, StringComparison.Ordinal))
        {
            errors.Add(
                $"world.packId : champ verrouillé « pack » — pack du checkpoint d'origine " +
                $"{origin.PackId} {origin.PackVersion}, pack demandé {World.PackId} {World.PackVersion}.");
        }

        if (!string.IsNullOrWhiteSpace(origin.ContentHash)
            && !string.IsNullOrWhiteSpace(World.ContentHash)
            && !string.Equals(World.ContentHash, origin.ContentHash, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add(
                $"world.contentHash : champ verrouillé « pack » — pack modifié : pack attendu " +
                $"{origin.PackId} {origin.PackVersion}, empreinte attendue {origin.ContentHash}, " +
                $"empreinte trouvée {World.ContentHash}.");
        }

        if (Population.AgentCount != origin.AgentCount)
        {
            errors.Add(
                $"population.agents : champ verrouillé « population » — population du checkpoint d'origine " +
                $"{origin.AgentCount}, valeur demandée {Population.AgentCount}.");
        }

        if (!string.IsNullOrWhiteSpace(origin.RunId)
            && !string.IsNullOrWhiteSpace(Identity.RunId)
            && !string.Equals(Identity.RunId, origin.RunId, StringComparison.Ordinal))
        {
            errors.Add(
                $"identity.runId : champ verrouillé « identité » — run-id d'origine {origin.RunId}, " +
                $"run-id demandé {Identity.RunId} ; une reprise ne crée pas un nouveau run.");
        }

        if (!string.IsNullOrWhiteSpace(origin.Name)
            && !string.Equals(Identity.Name, origin.Name, StringComparison.Ordinal))
        {
            errors.Add(
                $"identity.name : champ verrouillé « identité » — nom d'origine « {origin.Name} », " +
                $"nom demandé « {Identity.Name} » ; une reprise garde l'identité du run d'origine.");
        }

        return errors;
    }

    /// <summary>
    /// Fait entrer le plan en reprise : refuse les champs verrouillés modifiés
    /// (retourne les causes) ou conserve l'identité d'origine et marque le
    /// checkpoint d'origine. Ne crée jamais un nouveau run.
    /// </summary>
    public IReadOnlyList<string> TryEnterResume(RunPlanCheckpointIdentity origin, string checkpointId)
    {
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentException.ThrowIfNullOrWhiteSpace(checkpointId);
        IReadOnlyList<string> errors = ValidateLockedFields(origin);
        if (errors.Count > 0)
        {
            return errors;
        }

        Identity.RunId = origin.RunId;
        Identity.Name = origin.Name;
        Resume = new RunPlanResume
        {
            Active = true,
            OriginCheckpointId = checkpointId,
            OriginRunId = origin.RunId,
            OriginName = origin.Name,
        };
        return [];
    }

    /// <summary>
    /// Surcouche JSON SYNE résolue depuis le plan, prête pour <c>--config</c>.
    /// Les champs du plan écrasent la surcouche libre sur leurs clés propres.
    /// </summary>
    public JsonObject EngineConfigOverlay()
    {
        JsonObject overlay;
        if (ConfigOverlay is { ValueKind: JsonValueKind.Object } existing)
        {
            overlay = JsonNode.Parse(existing.GetRawText())?.AsObject() ?? new JsonObject();
        }
        else
        {
            overlay = new JsonObject();
        }

        JsonObject agents = GetSection(overlay, "agents");
        agents["initialCount"] = Population.AgentCount;

        JsonObject random = GetSection(overlay, "random");
        random["seed"] = checked((ulong)Population.Seed);

        JsonObject world = GetSection(overlay, "world");
        world["externalWorld"] = World.Coupled;

        if (string.Equals(Execution.Kind, RunPlanExecutionKinds.Bounded, StringComparison.Ordinal))
        {
            JsonObject simulation = GetSection(overlay, "simulation");
            simulation["maxTicks"] = Execution.TicksPerRun;
            simulation["ticksPerSecond"] = Execution.TicksPerSecond;
        }

        return overlay;
    }

    private static JsonObject GetSection(JsonObject overlay, string name)
    {
        if (overlay.TryGetPropertyValue(name, out JsonNode? value))
        {
            if (value is JsonObject section)
            {
                return section;
            }

            throw new InvalidDataException($"La section config.{name} doit être un objet JSON.");
        }

        var created = new JsonObject();
        overlay[name] = created;
        return created;
    }
}

/// <summary>Identité et sortie documentaire du run.</summary>
public sealed class RunPlanIdentity
{
    /// <summary>Run-id stable du run ; conservé tel quel à travers une reprise.</summary>
    [JsonPropertyName("runId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? RunId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("notes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Notes { get; set; }
}

/// <summary>Marqueur de reprise : le run poursuit son identité depuis un checkpoint.</summary>
public sealed class RunPlanResume
{
    [JsonPropertyName("active")]
    public bool Active { get; set; }

    [JsonPropertyName("originCheckpointId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? OriginCheckpointId { get; set; }

    [JsonPropertyName("originRunId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? OriginRunId { get; set; }

    [JsonPropertyName("originName")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? OriginName { get; set; }
}

/// <summary>Identité verrouillée lue dans le manifeste d'un checkpoint (reprise).</summary>
public sealed record RunPlanCheckpointIdentity(
    string RunId,
    string Name,
    int AgentCount,
    long Seed,
    long WorldSeed,
    bool Coupled,
    string PackId,
    string PackVersion,
    string? ContentHash = null);

/// <summary>Population initiale du run et graine SYNE.</summary>
public sealed class RunPlanPopulation
{
    [JsonPropertyName("agents")]
    public int AgentCount { get; set; } = 50;

    /// <summary>Graine SYNE (PRNG xoshiro256**).</summary>
    [JsonPropertyName("seed")]
    public long Seed { get; set; }
}

/// <summary>Monde PRISM engagé et graine du monde.</summary>
public sealed class RunPlanWorld
{
    [JsonPropertyName("coupled")]
    public bool Coupled { get; set; } = true;

    [JsonPropertyName("packId")]
    public string PackId { get; set; } = "livex_minimal";

    [JsonPropertyName("packVersion")]
    public string PackVersion { get; set; } = "0.1.0";

    /// <summary>Empreinte du pack, renseignée par le catalogue PRISM (lecture seule).</summary>
    [JsonPropertyName("contentHash")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ContentHash { get; set; }

    /// <summary>Graine du monde PRISM (--prism-seed).</summary>
    [JsonPropertyName("seed")]
    public long Seed { get; set; }

    [JsonPropertyName("seedStrategy")]
    public string SeedStrategy { get; set; } = "fixed";
}

/// <summary>Déroulement : borné headless ou continu visible.</summary>
public sealed class RunPlanExecution
{
    [JsonPropertyName("kind")]
    public string Kind { get; set; } = RunPlanExecutionKinds.Bounded;

    // --- Borné · headless ---
    [JsonPropertyName("runCount")]
    public int RunCount { get; set; } = 1;

    [JsonPropertyName("ticksPerRun")]
    public long TicksPerRun { get; set; } = 1_000;

    [JsonPropertyName("ticksPerSecond")]
    public int TicksPerSecond { get; set; } = 1_000;

    [JsonPropertyName("failurePolicy")]
    public string FailurePolicy { get; set; } = "continue";

    [JsonPropertyName("maxRetries")]
    public int MaxRetries { get; set; } = 1;

    [JsonPropertyName("seedStrategy")]
    public string SeedStrategy { get; set; } = "derived";

    [JsonPropertyName("explicitSeeds")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<long>? ExplicitSeeds { get; set; }

    // --- Continu · visible ---
    [JsonPropertyName("maxTicksPerSecond")]
    public double MaxTicksPerSecond { get; set; } = 1.0;

    [JsonPropertyName("restoreCheckpointId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? RestoreCheckpointId { get; set; }

    [JsonPropertyName("autoSave")]
    public RunPlanAutoSave AutoSave { get; set; } = new();
}

/// <summary>Sauvegarde automatique PRISM (défauts de l'hôte : 500 ticks, 3 conservés).</summary>
public sealed class RunPlanAutoSave
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("everyTicks")]
    public int EveryTicks { get; set; } = 500;

    [JsonPropertyName("retain")]
    public int Retain { get; set; } = 3;

    [JsonPropertyName("checkpointOnStop")]
    public bool CheckpointOnStop { get; set; } = true;

    /// <summary>
    /// Arguments de l'hôte PRISM correspondant au réglage (défauts 500 ticks,
    /// 3 conservés, checkpoint à l'arrêt : conservés). Bornes : everyTicks
    /// [1, 10 000 000], retain [1, 1 000] (voir docs/prism/PERSISTENCE.md).
    /// </summary>
    public IReadOnlyList<string> ToHostArguments() =>
    [
        "--checkpoint-enabled", Enabled ? "true" : "false",
        "--checkpoint-interval", EveryTicks.ToString(CultureInfo.InvariantCulture),
        "--checkpoint-retain", Retain.ToString(CultureInfo.InvariantCulture),
        "--checkpoint-on-stop", CheckpointOnStop ? "true" : "false",
    ];
}

/// <summary>Sorties archivistiques d'un run.</summary>
public sealed class RunPlanOutputs
{
    /// <summary>Dossier des paquets, posé par l'installateur (lecture seule).</summary>
    [JsonPropertyName("archiveDirectory")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ArchiveDirectory { get; set; }

    [JsonPropertyName("archiveFormat")]
    public string ArchiveFormat { get; set; } = "livexp";

    [JsonPropertyName("emergenceReport")]
    public bool EmergenceReport { get; set; } = true;

    [JsonPropertyName("runLogs")]
    public bool RunLogs { get; set; } = true;
}

/// <summary>Pack installé tel que listé par <c>prism-host --list-packs</c>.</summary>
public sealed record RunPlanPackRef(string Id, string Version, string ContentHash);

/// <summary>
/// Catalogue des champs du plan : clé, section, libellé lisible, type, valeur par
/// défaut et bornes. La fenêtre du Plan de run s'en sert pour générer ses
/// contrôles et ses messages ; le contrat reste lisible sans le code.
/// </summary>
public sealed record RunPlanFieldDescriptor(
    string Key,
    string Section,
    string Label,
    string Type,
    object? DefaultValue,
    string? Minimum = null,
    string? Maximum = null,
    string? Unit = null,
    bool Essential = true,
    bool ReadOnly = false);

/// <summary>Catalogue versionné des champs du plan de run.</summary>
public static class RunPlanFields
{
    /// <summary>Tous les champs du plan, dans l'ordre d'affichage.</summary>
    public static IReadOnlyList<RunPlanFieldDescriptor> All { get; } =
    [
        new("identity.runId", "Identité et sortie", "Run-id", "string", null, Essential: false, ReadOnly: true),
        new("identity.name", "Identité et sortie", "Nom", "string", string.Empty, Essential: true),
        new("identity.notes", "Identité et sortie", "Notes", "string", null, Essential: true),
        new("outputs.archiveDirectory", "Identité et sortie", "Dossier d'archive", "path", null, Essential: true, ReadOnly: true),
        new("population.agents", "Population", "Agents", "integer", 50, "1", "100000", Essential: true),
        new("population.seed", "Population", "Graine", "integer", 0L, "0", "9223372036854775807", Essential: true),
        new("world.coupled", "Monde", "Couplage PRISM", "boolean", true, Essential: true),
        new("world.packId", "Monde", "Pack PRISM", "string", "livex_minimal", Essential: true),
        new("world.packVersion", "Monde", "Version du pack", "string", "0.1.0", Essential: true),
        new("world.contentHash", "Monde", "Empreinte du pack", "hex", null, Essential: true, ReadOnly: true),
        new("world.seed", "Monde", "Graine du monde", "integer", 0L, "0", "9223372036854775807", Essential: true),
        new("world.seedStrategy", "Monde", "Stratégie de graine du monde", "enum:fixed,derived", "fixed", Essential: true),
        new("execution.kind", "Déroulement", "Déroulement", "enum:bounded,continuous", "bounded", Essential: true),
        new("execution.runCount", "Déroulement", "Runs", "integer", 1, "1", "65535", Essential: true),
        new("execution.ticksPerRun", "Déroulement", "Ticks par run", "integer", 1000L, "1", null, Essential: true),
        new("execution.ticksPerSecond", "Déroulement", "Cadence", "integer", 1000, "1", "100000", "t/s", Essential: true),
        new("execution.failurePolicy", "Déroulement", "Politique d'échec", "enum:continue,stop,retry,tolerate", "continue", Essential: false),
        new("execution.maxRetries", "Déroulement", "Tentatives maximales", "integer", 1, "1", null, Essential: false),
        new("execution.seedStrategy", "Déroulement", "Stratégie de graines", "enum:derived,explicit,derivedHashed,random", "derived", Essential: false),
        new("execution.maxTicksPerSecond", "Déroulement", "Cadence maximale", "number", 1.0, "0 exclu", "1000", "t/s", Essential: true),
        new("execution.restoreCheckpointId", "Déroulement", "Reprise (checkpoint)", "string", null, Essential: true),
        new("resume.originCheckpointId", "Déroulement", "Checkpoint d'origine (reprise)", "string", null, Essential: false, ReadOnly: true),
        new("execution.autoSave.enabled", "Déroulement", "Sauvegarde automatique", "boolean", true, Essential: true),
        new("execution.autoSave.everyTicks", "Déroulement", "Intervalle de sauvegarde", "integer", 500, "1", "10000000", "ticks", Essential: false),
        new("execution.autoSave.retain", "Déroulement", "Checkpoints conservés", "integer", 3, "1", "1000", Essential: false),
        new("execution.autoSave.checkpointOnStop", "Déroulement", "Checkpoint à l'arrêt", "boolean", true, Essential: false),
        new("outputs.archiveFormat", "Sorties", "Format d'archive", "enum:livexp", "livexp", Essential: false, ReadOnly: true),
        new("outputs.emergenceReport", "Sorties", "Rapport d'émergence ECHOS", "boolean", true, Essential: false),
        new("outputs.runLogs", "Sorties", "Journaux du run", "boolean", true, Essential: false),
        new("configOverlay", "Avancé", "Surcouche SYNE (JSON)", "object", null, Essential: false),
    ];
}
