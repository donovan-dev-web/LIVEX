// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Brouillon éditable du plan de run (lot 4) : catalogue, validation, surcouche, arguments, reprise.

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Launcher.Protocol;
using Launcher.Protocol.Model;

namespace Launcher.Application.RunLibrary;

/// <summary>Erreur du plan nommée par champ.</summary>
public sealed record RunPlanFieldError(string FieldKey, string Message);

/// <summary>État d'un champ du catalogue pour le brouillon courant.</summary>
public sealed class RunPlanFieldState
{
    internal RunPlanFieldState(RunPlanFieldDescriptor descriptor)
    {
        Descriptor = descriptor;
    }

    public RunPlanFieldDescriptor Descriptor { get; }

    public string Key => Descriptor.Key;

    public string Section => Descriptor.Section;

    public string Label => Descriptor.Label;

    public string Type => Descriptor.Type;

    public bool Essential => Descriptor.Essential;

    public bool ReadOnly => Descriptor.ReadOnly;

    public object? Value { get; internal set; }

    public string? Error { get; internal set; }

    public bool IsLocked { get; internal set; }

    public string? LockCause { get; internal set; }

    public bool IsActive =>
        Key.StartsWith("execution.", StringComparison.Ordinal) &&
        CurrentExecutionKind == RunPlanExecutionKinds.Bounded &&
        (Key is "execution.runCount" or "execution.ticksPerRun" or "execution.ticksPerSecond"
            or "execution.failurePolicy" or "execution.maxRetries" or "execution.seedStrategy"
            or "execution.explicitSeeds")
        || Key.StartsWith("execution.", StringComparison.Ordinal) &&
        CurrentExecutionKind == RunPlanExecutionKinds.Continuous &&
        (Key is "execution.maxTicksPerSecond" or "execution.restoreCheckpointId"
            or "execution.autoSave.enabled" or "execution.autoSave.everyTicks"
            or "execution.autoSave.retain" or "execution.autoSave.checkpointOnStop")
        || !Key.StartsWith("execution.", StringComparison.Ordinal);

    internal string CurrentExecutionKind { get; set; } = RunPlanExecutionKinds.Bounded;
}

/// <summary>Contexte des arguments SYNE : chemins et points d'accès propres à une exécution.</summary>
public sealed record RunPlanLaunchContext(
    string ConfigPath,
    string? RunId = null,
    string? PrismUrl = null,
    string? PrismContentDirectory = null,
    string? PrismCheckpointDirectory = null,
    string? ExportDirectory = null,
    string? Simulation = null);

/// <summary>Contexte des arguments de l'hôte PRISM.</summary>
public sealed record RunPlanHostContext(string? ContentDirectory = null);

/// <summary>
/// Brouillon éditable d'un plan de run, indépendant de tout fichier de run. Il
/// s'appuie sur le contrat <see cref="RunPlan"/> et sur le catalogue
/// <see cref="RunPlanFields"/> et recalcule à chaque modification les erreurs
/// nommées par champ, les valeurs verrouillées et les conversions vers le moteur.
/// </summary>
public sealed class RunPlanDraft
{
    private readonly Dictionary<string, RunPlanFieldState> _fields = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _inputErrors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _lockedCauses = new(StringComparer.Ordinal);
    private RunPlanCheckpointIdentity? _resumeOrigin;

    private RunPlanDraft(RunPlan plan)
    {
        Plan = plan ?? throw new ArgumentNullException(nameof(plan));
        foreach (RunPlanFieldDescriptor descriptor in RunPlanFields.All)
        {
            _fields[descriptor.Key] = new RunPlanFieldState(descriptor);
        }

        Refresh();
    }

    /// <summary>Plan sous-jacent (édition directe possible ; appeler <see cref="Refresh"/> ensuite).</summary>
    public RunPlan Plan { get; }

    /// <summary>Champs du catalogue dans l'ordre d'affichage.</summary>
    public IReadOnlyList<RunPlanFieldState> Fields => _fields.Values.ToList();

    /// <summary>Erreurs courantes, nommées par champ.</summary>
    public IReadOnlyList<RunPlanFieldError> Errors { get; private set; } = [];

    public bool IsValid => Errors.Count == 0;

    /// <summary>Brouillon neuf chargé avec les défauts du contrat et du catalogue.</summary>
    public static RunPlanDraft CreateDefault() => new(new RunPlan());

    public static RunPlanDraft FromPlan(RunPlan plan) => new(plan);

    /// <summary>Charge un plan depuis son JSON canonique (schéma vérifié).</summary>
    public static RunPlanDraft FromJson(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        var plan = ContractJson.DeserializeWithSchema<RunPlan>(json, PackageConstants.SchemaVersion, "runPlan");
        return new RunPlanDraft(plan);
    }

    public static RunPlanDraft LoadFromFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return FromJson(File.ReadAllText(path, Encoding.UTF8));
    }

    /// <summary>Remet le brouillon sur les défauts du contrat, sans toucher aux fichiers.</summary>
    public void ResetToDefaults()
    {
        var defaults = new RunPlan();
        Plan.Schema = defaults.Schema;
        Plan.Identity = defaults.Identity;
        Plan.Resume = null;
        Plan.Population = defaults.Population;
        Plan.World = defaults.World;
        Plan.Execution = defaults.Execution;
        Plan.Outputs = defaults.Outputs;
        Plan.ConfigOverlay = defaults.ConfigOverlay;
        _inputErrors.Clear();
        _lockedCauses.Clear();
        _resumeOrigin = null;
        Refresh();
    }

    public string ToJson() => ContractJson.Serialize(Plan);

    public void SaveToFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, ToJson(), new UTF8Encoding(false));
    }

    /// <summary>Valeurs par défaut du catalogue pour un champ.</summary>
    public object? DefaultValue(string key) =>
        _fields.TryGetValue(key, out RunPlanFieldState? field)
            ? field.Descriptor.DefaultValue
            : throw new KeyNotFoundException($"champ de plan inconnu : {key}");

    public RunPlanFieldState Field(string key) =>
        _fields.TryGetValue(key, out RunPlanFieldState? field)
            ? field
            : throw new KeyNotFoundException($"champ de plan inconnu : {key}");

    public string? ErrorFor(string key)
    {
        string? message = Errors
            .Where(error => string.Equals(error.FieldKey, key, StringComparison.Ordinal))
            .Select(error => error.Message)
            .FirstOrDefault();
        return message;
    }

    /// <summary>Modifie un champ typé. Une valeur hors borne est acceptée puis signalée par la validation.</summary>
    public void SetValue(string key, object? value)
    {
        if (!_fields.TryGetValue(key, out RunPlanFieldState? field))
        {
            throw new KeyNotFoundException($"champ de plan inconnu : {key}");
        }

        if (field.IsLocked)
        {
            throw new InvalidOperationException(field.LockCause ?? $"champ verrouillé : {key}");
        }

        if (field.ReadOnly)
        {
            throw new InvalidOperationException($"champ en lecture seule : {key}");
        }

        _inputErrors.Remove(key);
        ApplyValue(key, value);
        Refresh();
    }

    /// <summary>
    /// Modifie un champ depuis son texte (contrôle de formulaire). Renvoie faux si
    /// le texte n'est pas convertible ou si le champ est verrouillé/en lecture seule ;
    /// une valeur convertible mais invalide est enregistrée et visible dans <see cref="Errors"/>.
    /// </summary>
    public bool TrySetText(string key, string? text, out string? error)
    {
        error = null;
        if (!_fields.TryGetValue(key, out RunPlanFieldState? field))
        {
            error = $"champ de plan inconnu : {key}";
            return false;
        }

        if (field.IsLocked)
        {
            error = field.LockCause ?? $"champ verrouillé : {key}";
            return false;
        }

        if (field.ReadOnly)
        {
            error = $"champ en lecture seule : {key}";
            return false;
        }

        if (!TryParseText(field.Descriptor, text, out object? value, out string? parseError))
        {
            _inputErrors[key] = parseError ?? "valeur invalide";
            Refresh();
            error = parseError;
            return false;
        }

        _inputErrors.Remove(key);
        ApplyValue(key, value);
        Refresh();
        return true;
    }

    /// <summary>Recalcule valeurs, verrous et erreurs (après édition directe de <see cref="Plan"/>).</summary>
    public void Refresh()
    {
        var validation = new List<string>(Plan.Validate());
        if (_resumeOrigin is not null)
        {
            validation.AddRange(Plan.ValidateLockedFields(_resumeOrigin));
        }

        var errors = new List<RunPlanFieldError>();
        foreach ((string key, string message) in _inputErrors)
        {
            errors.Add(new RunPlanFieldError(key, message));
        }

        foreach (string raw in validation)
        {
            int separator = raw.IndexOf(" : ", StringComparison.Ordinal);
            string key = separator > 0 ? raw[..separator] : raw;
            errors.Add(new RunPlanFieldError(key, raw));
        }

        Errors = errors;
        string kind = Plan.Execution.Kind;
        foreach (RunPlanFieldState field in _fields.Values)
        {
            field.Value = ReadValue(field.Key);
            List<string> fieldErrors = errors
                .Where(error => string.Equals(error.FieldKey, field.Key, StringComparison.Ordinal))
                .Select(error => error.Message)
                .ToList();
            field.Error = fieldErrors.Count == 0 ? null : string.Join(" ; ", fieldErrors);
            field.IsLocked = _lockedCauses.TryGetValue(field.Key, out string? lockCause);
            field.LockCause = lockCause;
            field.CurrentExecutionKind = kind;
        }
    }

    /// <summary>
    /// Fait entrer le plan en reprise : mêmes vérifications que le moteur, puis
    /// marque comme verrouillés la graine, le monde, le pack, la population et
    /// l'identité avec leur cause.
    /// </summary>
    public IReadOnlyList<string> EnterResume(RunPlanCheckpointIdentity origin, string checkpointId)
    {
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentException.ThrowIfNullOrWhiteSpace(checkpointId);
        IReadOnlyList<string> errors = Plan.TryEnterResume(origin, checkpointId);
        if (errors.Count > 0)
        {
            Refresh();
            return errors;
        }

        _resumeOrigin = origin;
        _lockedCauses["identity.runId"] = $"champ verrouillé « identité » — run-id d'origine {origin.RunId}.";
        _lockedCauses["identity.name"] = $"champ verrouillé « identité » — nom d'origine « {origin.Name} ».";
        _lockedCauses["population.seed"] = $"champ verrouillé « graine » — graine d'origine {origin.Seed}.";
        _lockedCauses["population.agents"] = $"champ verrouillé « population » — population d'origine {origin.AgentCount} agent(s).";
        _lockedCauses["world.coupled"] = $"champ verrouillé « monde » — couplage d'origine {origin.Coupled}.";
        _lockedCauses["world.seed"] = $"champ verrouillé « monde » — graine du monde d'origine {origin.WorldSeed}.";
        _lockedCauses["world.packId"] = $"champ verrouillé « pack » — pack d'origine {origin.PackId} {origin.PackVersion}.";
        _lockedCauses["world.packVersion"] = $"champ verrouillé « pack » — pack d'origine {origin.PackId} {origin.PackVersion}.";
        _lockedCauses["world.contentHash"] = $"champ verrouillé « pack » — empreinte d'origine {origin.ContentHash ?? "inconnue"}.";
        _lockedCauses["resume.originCheckpointId"] = $"champ verrouillé « reprise » — checkpoint d'origine de la reprise : {checkpointId}.";
        Refresh();
        return [];
    }

    /// <summary>Crée un brouillon déjà configuré pour reprendre un checkpoint (déroulement continu).</summary>
    public static RunPlanDraft CreateForResume(RunPlanCheckpointIdentity origin, string checkpointId)
    {
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentException.ThrowIfNullOrWhiteSpace(checkpointId);
        var plan = new RunPlan
        {
            Identity = new RunPlanIdentity { RunId = origin.RunId, Name = origin.Name },
            Population = new RunPlanPopulation { AgentCount = origin.AgentCount, Seed = origin.Seed },
            World = new RunPlanWorld
            {
                Coupled = origin.Coupled,
                PackId = origin.PackId,
                PackVersion = origin.PackVersion,
                ContentHash = origin.ContentHash,
                Seed = origin.WorldSeed,
                SeedStrategy = "fixed",
            },
            Execution = new RunPlanExecution
            {
                Kind = RunPlanExecutionKinds.Continuous,
                RestoreCheckpointId = checkpointId,
            },
        };
        var draft = new RunPlanDraft(plan);
        IReadOnlyList<string> errors = draft.EnterResume(origin, checkpointId);
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(" ; ", errors));
        }

        return draft;
    }

    /// <summary>Surcouche SYNE résolue (objet neuf, modifiable).</summary>
    public JsonObject EngineConfigOverlay() => Plan.EngineConfigOverlay();

    /// <summary>Surcouche SYNE résolue au format JSON canonique.</summary>
    public string EngineConfigOverlayJson() => ContractJson.Serialize(Plan.EngineConfigOverlay());

    /// <summary>Document consultable regroupant plan et surcouche résolue.</summary>
    public string ResolvedConfigurationJson() => ContractJson.Serialize(new
    {
        schema = 1,
        runPlan = Plan,
        engine = new
        {
            configOverlay = Plan.EngineConfigOverlay(),
        },
    });

    /// <summary>Arguments SYNE du déroulement courant (borné headless ou continu visible).</summary>
    public IReadOnlyList<string> BuildSyneArguments(RunPlanLaunchContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(context.ConfigPath);
        var arguments = new List<string>();
        string invariant(long value) => value.ToString(CultureInfo.InvariantCulture);
        string invariantDouble(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        bool bounded = string.Equals(Plan.Execution.Kind, RunPlanExecutionKinds.Bounded, StringComparison.Ordinal);
        bool continuous = string.Equals(Plan.Execution.Kind, RunPlanExecutionKinds.Continuous, StringComparison.Ordinal);

        if (bounded)
        {
            arguments.Add("--headless");
        }

        if (!string.IsNullOrWhiteSpace(context.Simulation))
        {
            arguments.Add("--simulation");
            arguments.Add(context.Simulation);
        }

        arguments.Add("--seed");
        arguments.Add(invariant(Plan.Population.Seed));
        if (bounded)
        {
            arguments.Add("--max-ticks");
            arguments.Add(invariant(Plan.Execution.TicksPerRun));
        }

        arguments.Add("--config");
        arguments.Add(context.ConfigPath);
        if (!string.IsNullOrWhiteSpace(context.RunId))
        {
            arguments.Add("--run-id");
            arguments.Add(context.RunId);
        }

        if (bounded && !string.IsNullOrWhiteSpace(context.ExportDirectory))
        {
            arguments.Add("--export-stream");
            arguments.Add("--export-dir");
            arguments.Add(context.ExportDirectory);
        }

        if (continuous)
        {
            arguments.Add("--prism-standby");
            if (!string.IsNullOrWhiteSpace(Plan.Execution.RestoreCheckpointId))
            {
                arguments.Add("--prism-restore-checkpoint");
                arguments.Add(Plan.Execution.RestoreCheckpointId);
            }

            if (Plan.Execution.AutoSave.Enabled)
            {
                arguments.Add("--prism-checkpoint-every");
                arguments.Add(invariant(Plan.Execution.AutoSave.EveryTicks));
            }

            if (!string.IsNullOrWhiteSpace(context.ExportDirectory))
            {
                arguments.Add("--export-stream");
                arguments.Add("--export-dir");
                arguments.Add(context.ExportDirectory);
            }
        }

        if (Plan.World.Coupled)
        {
            if (!string.IsNullOrWhiteSpace(context.PrismUrl))
            {
                arguments.Add("--prism-url");
                arguments.Add(context.PrismUrl);
            }

            if (bounded)
            {
                arguments.Add("--prism-ticks");
                arguments.Add(invariant(Plan.Execution.TicksPerRun));
            }

            arguments.Add("--prism-seed");
            arguments.Add(invariant(Plan.World.Seed));
            if (!string.IsNullOrWhiteSpace(Plan.World.ContentHash))
            {
                arguments.Add("--prism-content-hash");
                arguments.Add(Plan.World.ContentHash);
            }

            if (!string.IsNullOrWhiteSpace(context.PrismContentDirectory))
            {
                arguments.Add("--prism-content-dir");
                arguments.Add(context.PrismContentDirectory);
            }

            arguments.Add("--prism-agents");
            arguments.Add(invariant(Plan.Population.AgentCount));
            if (!string.IsNullOrWhiteSpace(context.PrismCheckpointDirectory))
            {
                arguments.Add("--prism-checkpoint-dir");
                arguments.Add(context.PrismCheckpointDirectory);
            }

            arguments.Add("--prism-ticks-per-second");
            arguments.Add(bounded
                ? invariant(Plan.Execution.TicksPerSecond)
                : invariantDouble(Plan.Execution.MaxTicksPerSecond));
        }

        return arguments;
    }

    /// <summary>Arguments de l'hôte PRISM : graine du monde, contenu, sauvegarde automatique, préparation.</summary>
    public IReadOnlyList<string> BuildPrismHostArguments(RunPlanHostContext? context = null)
    {
        context ??= new RunPlanHostContext();
        var arguments = new List<string>
        {
            string.Equals(Plan.Execution.Kind, RunPlanExecutionKinds.Continuous, StringComparison.Ordinal)
                ? "--prepare"
                : "--autostart",
            "--seed",
            Plan.World.Seed.ToString(CultureInfo.InvariantCulture),
        };
        if (!string.IsNullOrWhiteSpace(context.ContentDirectory))
        {
            arguments.Add("--content");
            arguments.Add(context.ContentDirectory);
        }

        arguments.AddRange(Plan.Execution.AutoSave.ToHostArguments());
        return arguments;
    }

    private void ApplyValue(string key, object? value)
    {
        switch (key)
        {
            case "identity.runId":
                Plan.Identity.RunId = AsString(value);
                break;
            case "identity.name":
                Plan.Identity.Name = AsString(value) ?? string.Empty;
                break;
            case "identity.notes":
                Plan.Identity.Notes = AsString(value);
                break;
            case "population.agents":
                Plan.Population.AgentCount = Convert.ToInt32(value, CultureInfo.InvariantCulture);
                break;
            case "population.seed":
                Plan.Population.Seed = Convert.ToInt64(value, CultureInfo.InvariantCulture);
                break;
            case "world.coupled":
                Plan.World.Coupled = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
                break;
            case "world.packId":
                Plan.World.PackId = AsString(value) ?? string.Empty;
                break;
            case "world.packVersion":
                Plan.World.PackVersion = AsString(value) ?? string.Empty;
                break;
            case "world.seed":
                Plan.World.Seed = Convert.ToInt64(value, CultureInfo.InvariantCulture);
                break;
            case "world.seedStrategy":
                Plan.World.SeedStrategy = AsString(value) ?? string.Empty;
                break;
            case "execution.kind":
                Plan.Execution.Kind = AsString(value) ?? string.Empty;
                break;
            case "execution.runCount":
                Plan.Execution.RunCount = Convert.ToInt32(value, CultureInfo.InvariantCulture);
                break;
            case "execution.ticksPerRun":
                Plan.Execution.TicksPerRun = Convert.ToInt64(value, CultureInfo.InvariantCulture);
                break;
            case "execution.ticksPerSecond":
                Plan.Execution.TicksPerSecond = Convert.ToInt32(value, CultureInfo.InvariantCulture);
                break;
            case "execution.failurePolicy":
                Plan.Execution.FailurePolicy = AsString(value) ?? string.Empty;
                break;
            case "execution.maxRetries":
                Plan.Execution.MaxRetries = Convert.ToInt32(value, CultureInfo.InvariantCulture);
                break;
            case "execution.seedStrategy":
                Plan.Execution.SeedStrategy = AsString(value) ?? string.Empty;
                break;
            case "execution.explicitSeeds":
                Plan.Execution.ExplicitSeeds = value switch
                {
                    null => null,
                    IEnumerable<long> seeds => seeds.ToList(),
                    IEnumerable<int> seeds => seeds.Select(seed => (long)seed).ToList(),
                    string text when !string.IsNullOrWhiteSpace(text) => ParseLongList(text),
                    _ => throw new InvalidOperationException("execution.explicitSeeds attend une liste de graines."),
                };
                break;
            case "execution.maxTicksPerSecond":
                Plan.Execution.MaxTicksPerSecond = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                break;
            case "execution.restoreCheckpointId":
                Plan.Execution.RestoreCheckpointId = AsString(value);
                break;
            case "execution.autoSave.enabled":
                Plan.Execution.AutoSave.Enabled = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
                break;
            case "execution.autoSave.everyTicks":
                Plan.Execution.AutoSave.EveryTicks = Convert.ToInt32(value, CultureInfo.InvariantCulture);
                break;
            case "execution.autoSave.retain":
                Plan.Execution.AutoSave.Retain = Convert.ToInt32(value, CultureInfo.InvariantCulture);
                break;
            case "execution.autoSave.checkpointOnStop":
                Plan.Execution.AutoSave.CheckpointOnStop = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
                break;
            case "outputs.emergenceReport":
                Plan.Outputs.EmergenceReport = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
                break;
            case "outputs.runLogs":
                Plan.Outputs.RunLogs = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
                break;
            case "configOverlay":
                Plan.ConfigOverlay = value switch
                {
                    null => null,
                    JsonElement element => element.Clone(),
                    string text when string.IsNullOrWhiteSpace(text) => null,
                    string text => ParseOverlay(text),
                    JsonNode node => JsonSerializer.SerializeToElement(node, ContractJson.Options),
                    _ => throw new InvalidOperationException("configOverlay attend un objet JSON."),
                };
                break;
            default:
                throw new InvalidOperationException($"champ non éditable : {key}");
        }
    }

    private object? ReadValue(string key) => key switch
    {
        "identity.runId" => Plan.Identity.RunId,
        "identity.name" => Plan.Identity.Name,
        "identity.notes" => Plan.Identity.Notes,
        "outputs.archiveDirectory" => Plan.Outputs.ArchiveDirectory,
        "population.agents" => Plan.Population.AgentCount,
        "population.seed" => Plan.Population.Seed,
        "world.coupled" => Plan.World.Coupled,
        "world.packId" => Plan.World.PackId,
        "world.packVersion" => Plan.World.PackVersion,
        "world.contentHash" => Plan.World.ContentHash,
        "world.seed" => Plan.World.Seed,
        "world.seedStrategy" => Plan.World.SeedStrategy,
        "execution.kind" => Plan.Execution.Kind,
        "execution.runCount" => Plan.Execution.RunCount,
        "execution.ticksPerRun" => Plan.Execution.TicksPerRun,
        "execution.ticksPerSecond" => Plan.Execution.TicksPerSecond,
        "execution.failurePolicy" => Plan.Execution.FailurePolicy,
        "execution.maxRetries" => Plan.Execution.MaxRetries,
        "execution.seedStrategy" => Plan.Execution.SeedStrategy,
        "execution.explicitSeeds" => Plan.Execution.ExplicitSeeds,
        "execution.maxTicksPerSecond" => Plan.Execution.MaxTicksPerSecond,
        "execution.restoreCheckpointId" => Plan.Execution.RestoreCheckpointId,
        "resume.originCheckpointId" => Plan.Resume?.OriginCheckpointId,
        "execution.autoSave.enabled" => Plan.Execution.AutoSave.Enabled,
        "execution.autoSave.everyTicks" => Plan.Execution.AutoSave.EveryTicks,
        "execution.autoSave.retain" => Plan.Execution.AutoSave.Retain,
        "execution.autoSave.checkpointOnStop" => Plan.Execution.AutoSave.CheckpointOnStop,
        "outputs.archiveFormat" => Plan.Outputs.ArchiveFormat,
        "outputs.emergenceReport" => Plan.Outputs.EmergenceReport,
        "outputs.runLogs" => Plan.Outputs.RunLogs,
        "configOverlay" => Plan.ConfigOverlay?.GetRawText(),
        _ => null,
    };

    private static bool TryParseText(RunPlanFieldDescriptor descriptor, string? text, out object? value, out string? error)
    {
        value = null;
        error = null;
        string trimmed = text?.Trim() ?? string.Empty;
        if (descriptor.Type.StartsWith("enum:", StringComparison.Ordinal))
        {
            value = string.IsNullOrEmpty(trimmed) ? null : trimmed;
            return true;
        }

        switch (descriptor.Type)
        {
            case "string":
            case "path":
            case "hex":
                value = descriptor.Key is "identity.name"
                    ? text ?? string.Empty
                    : string.IsNullOrWhiteSpace(text) ? null : text.Trim();
                return true;
            case "integer":
                if (long.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out long integer))
                {
                    value = integer;
                    return true;
                }

                error = $"{descriptor.Key} : entier attendu (reçu : \"{text}\").";
                return false;
            case "number":
                if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
                {
                    value = number;
                    return true;
                }

                error = $"{descriptor.Key} : nombre attendu (reçu : \"{text}\").";
                return false;
            case "boolean":
                if (bool.TryParse(trimmed, out bool boolean))
                {
                    value = boolean;
                    return true;
                }

                if (trimmed is "1" or "0")
                {
                    value = trimmed == "1";
                    return true;
                }

                error = $"{descriptor.Key} : booléen attendu (true ou false).";
                return false;
            case "list":
                if (string.IsNullOrWhiteSpace(text))
                {
                    value = null;
                    return true;
                }

                var seeds = new List<long>();
                foreach (string item in text.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (!long.TryParse(item, NumberStyles.Integer, CultureInfo.InvariantCulture, out long seed))
                    {
                        error = $"{descriptor.Key} : liste d'entiers attendue (reçu : \"{item}\").";
                        return false;
                    }

                    seeds.Add(seed);
                }

                value = seeds;
                return true;
            case "object":
                if (string.IsNullOrWhiteSpace(text))
                {
                    value = null;
                    return true;
                }

                try
                {
                    using var document = JsonDocument.Parse(text);
                    if (document.RootElement.ValueKind != JsonValueKind.Object)
                    {
                        error = $"{descriptor.Key} : objet JSON attendu.";
                        return false;
                    }

                    value = document.RootElement.Clone();
                    return true;
                }
                catch (JsonException exception)
                {
                    error = $"{descriptor.Key} : JSON invalide ({exception.Message}).";
                    return false;
                }
            default:
                value = text;
                return true;
        }
    }

    private static string? AsString(object? value) => value switch
    {
        null => null,
        string text => text,
        _ => Convert.ToString(value, CultureInfo.InvariantCulture),
    };

    private static List<long> ParseLongList(string text) =>
        text.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(item => long.Parse(item, CultureInfo.InvariantCulture))
            .ToList();

    private static JsonElement ParseOverlay(string text)
    {
        using var document = JsonDocument.Parse(text);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException("configOverlay doit être un objet JSON.");
        }

        return document.RootElement.Clone();
    }
}
