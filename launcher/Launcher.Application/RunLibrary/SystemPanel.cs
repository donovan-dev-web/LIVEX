// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Modèle du Panneau Système (lot 4) : pile, packs PRISM (--list-packs), chemins, journaux.

using System.Text.Json;
using Launcher.Domain.Model;
using Launcher.Protocol.Model;

namespace Launcher.Application.RunLibrary;

/// <summary>Rôle affiché dans la barre de pile et le Panneau Système.</summary>
public enum SystemComponentRole
{
    Syne,
    Prism,
    Echos,
    Viewer,
}

/// <summary>Chemins fixes posés par l'installateur, affichés en lecture seule.</summary>
public sealed record SystemPaths(
    string DataRoot,
    string WorkspaceRoot,
    string PackagesRoot,
    string RunsRoot,
    string CheckpointsRoot,
    string InstanceLogsRoot,
    string SessionJournalRoot)
{
    public string PrismCheckpointsRoot => Path.Combine(CheckpointsRoot, "prism");

    public string SyneCheckpointsRoot => Path.Combine(CheckpointsRoot, "syne");
}

/// <summary>État d'un composant de la pile (absent, inactif, prêt, actif…).</summary>
public sealed class SystemComponentStatus
{
    public SystemComponentRole Role { get; init; }

    public string ComponentId { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public bool Installed { get; init; }

    public string? Version { get; init; }

    public string? Location { get; init; }

    public ComponentState State { get; init; }

    public string StateLabel => StateRules.Name(State);

    public string Cause { get; init; } = string.Empty;

    public string? InstanceId { get; init; }

    public int? ProcessId { get; init; }

    public DateTimeOffset? StartedAt { get; init; }

    public string? LogsDirectory { get; init; }
}

/// <summary>Pack PRISM tel que listé par <c>prism-host --list-packs</c>.</summary>
public sealed class PrismPackEntry
{
    public string Id { get; init; } = string.Empty;

    public string Version { get; init; } = string.Empty;

    public string Directory { get; init; } = string.Empty;

    public string? ContentHash { get; init; }

    public bool Valid { get; init; }

    public IReadOnlyList<PrismPackError> Errors { get; init; } = [];
}

public sealed record PrismPackError(string Code, string? Path, string Message);

public sealed class PrismPackCatalog
{
    public string Schema { get; init; } = string.Empty;

    public IReadOnlyList<PrismPackEntry> Packs { get; init; } = [];
}

/// <summary>Lecture de la sortie JSON <c>livex.prism.packs.v1</c> de <c>prism-host --list-packs</c>.</summary>
public static class PrismPackCatalogReader
{
    public const string ExpectedSchema = "livex.prism.packs.v1";

    /// <summary>Arguments à passer à <c>prism-host</c> pour obtenir la liste.</summary>
    public static IReadOnlyList<string> BuildArguments(string contentRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contentRoot);
        return ["--list-packs", contentRoot];
    }

    public static PrismPackCatalog Parse(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        using var document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("liste des packs : objet JSON attendu");
        }

        string? schema = root.TryGetProperty("schema", out var schemaElement) && schemaElement.ValueKind == JsonValueKind.String
            ? schemaElement.GetString()
            : null;
        if (!string.Equals(schema, ExpectedSchema, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"liste des packs : schéma attendu « {ExpectedSchema} », reçu « {schema ?? "(absent)"} »");
        }

        var packs = new List<PrismPackEntry>();
        if (root.TryGetProperty("packs", out var packsElement) && packsElement.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in packsElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var errors = new List<PrismPackError>();
                if (item.TryGetProperty("errors", out var errorsElement) && errorsElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement error in errorsElement.EnumerateArray())
                    {
                        if (error.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }

                        errors.Add(new PrismPackError(
                            ReadString(error, "code") ?? string.Empty,
                            ReadString(error, "path"),
                            ReadString(error, "message") ?? string.Empty));
                    }
                }

                packs.Add(new PrismPackEntry
                {
                    Id = ReadString(item, "id") ?? string.Empty,
                    Version = ReadString(item, "version") ?? string.Empty,
                    Directory = ReadString(item, "directory") ?? string.Empty,
                    ContentHash = ReadString(item, "contentHash"),
                    Valid = item.TryGetProperty("valid", out var valid) && valid.ValueKind == JsonValueKind.True,
                    Errors = errors,
                });
            }
        }

        return new PrismPackCatalog { Schema = schema!, Packs = packs };
    }

    private static string? ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var element) && element.ValueKind == JsonValueKind.String
            ? element.GetString()
            : null;
}

/// <summary>Fichier de journal présent sur disque.</summary>
public sealed record SystemLogFile(string Name, string Path, string? InstanceId, string Kind, long? SizeBytes);

/// <summary>Modèle complet du tiroir Panneau Système.</summary>
public sealed class SystemPanel
{
    public IReadOnlyList<SystemComponentStatus> Components { get; init; } = [];

    public IReadOnlyList<PrismPackEntry> Packs { get; init; } = [];

    public string? PacksCause { get; init; }

    public SystemPaths Paths { get; init; } = new(string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);

    public IReadOnlyList<SystemLogFile> Logs { get; init; } = [];
}

/// <summary>Construit le Panneau Système à partir du registre des composants, des chemins et de --list-packs.</summary>
public sealed class SystemPanelReader
{
    private static readonly (SystemComponentRole Role, string ComponentId, string Name)[] Roles =
    [
        (SystemComponentRole.Syne, "syne", "SYNE"),
        (SystemComponentRole.Prism, "prism-host", "PRISM"),
        (SystemComponentRole.Echos, "echos", "ECHOS"),
        (SystemComponentRole.Viewer, "prism-viewer", "Viewer"),
    ];

    public static SystemPaths PathsFor(string dataRoot, string workspaceRoot, string packagesRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(packagesRoot);
        return new SystemPaths(
            dataRoot,
            workspaceRoot,
            packagesRoot,
            Path.Combine(workspaceRoot, "runs"),
            Path.Combine(workspaceRoot, "checkpoints"),
            Path.Combine(workspaceRoot, "sessions"),
            Path.Combine(dataRoot, "sessions"));
    }

    public SystemPanel Read(
        ServiceRegistry registry,
        SystemPaths paths,
        string? listPacksJson = null)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(paths);

        var components = new List<SystemComponentStatus>();
        foreach ((SystemComponentRole role, string componentId, string name) in Roles)
        {
            components.Add(ReadComponent(registry, role, componentId, name, paths));
        }

        var packs = new List<PrismPackEntry>();
        string? packsCause = null;
        if (listPacksJson is null)
        {
            packsCause = "liste des packs non chargée (prism-host --list-packs)";
        }
        else
        {
            try
            {
                packs.AddRange(PrismPackCatalogReader.Parse(listPacksJson).Packs);
            }
            catch (Exception exception) when (exception is JsonException or InvalidDataException)
            {
                packsCause = $"liste des packs illisible : {exception.Message}";
            }
        }

        return new SystemPanel
        {
            Components = components,
            Packs = packs,
            PacksCause = packsCause,
            Paths = paths,
            Logs = ReadLogs(paths),
        };
    }

    private static SystemComponentStatus ReadComponent(
        ServiceRegistry registry,
        SystemComponentRole role,
        string componentId,
        string name,
        SystemPaths paths)
    {
        ComponentInstallation? installation = registry.GetActiveInstallation(componentId);
        ComponentInstance? instance = registry.FindByComponent(componentId);
        if (installation is null)
        {
            return new SystemComponentStatus
            {
                Role = role,
                ComponentId = componentId,
                DisplayName = name,
                Installed = false,
                State = ComponentState.Absent,
                Cause = "absent — installation non trouvée",
            };
        }

        if (instance is null)
        {
            bool valid = installation.ManifestValid;
            return new SystemComponentStatus
            {
                Role = role,
                ComponentId = componentId,
                DisplayName = name,
                Installed = valid,
                Version = installation.Manifest?.Version,
                Location = installation.Location,
                State = valid ? ComponentState.Inactif : ComponentState.Absent,
                Cause = valid ? "installation présente, aucun processus" : installation.DetectionCause ?? "manifeste invalide",
            };
        }

        string? logsDirectory = string.IsNullOrWhiteSpace(instance.InstanceId)
            ? null
            : Path.Combine(paths.InstanceLogsRoot, instance.InstanceId, "logs");
        return new SystemComponentStatus
        {
            Role = role,
            ComponentId = componentId,
            DisplayName = name,
            Installed = true,
            Version = instance.Installation.Manifest?.Version ?? installation.Manifest?.Version,
            Location = instance.Installation.Location,
            State = instance.Health.State,
            Cause = string.IsNullOrWhiteSpace(instance.Health.Cause)
                ? StateRules.Name(instance.Health.State)
                : instance.Health.Cause,
            InstanceId = instance.InstanceId,
            ProcessId = instance.ProcessId,
            StartedAt = instance.StartedAt,
            LogsDirectory = logsDirectory,
        };
    }

    private static IReadOnlyList<SystemLogFile> ReadLogs(SystemPaths paths)
    {
        var logs = new List<SystemLogFile>();
        CollectLogs(paths.InstanceLogsRoot, "instance", logs, perInstanceDirectory: true);
        CollectLogs(paths.SessionJournalRoot, "session", logs, perInstanceDirectory: false);
        return logs
            .OrderBy(log => log.Path, StringComparer.Ordinal)
            .ToList();
    }

    private static void CollectLogs(string root, string kind, List<SystemLogFile> logs, bool perInstanceDirectory)
    {
        if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
        {
            return;
        }

        try
        {
            if (perInstanceDirectory)
            {
                foreach (string instanceDirectory in Directory.EnumerateDirectories(root))
                {
                    string logsDirectory = Path.Combine(instanceDirectory, "logs");
                    if (!Directory.Exists(logsDirectory))
                    {
                        continue;
                    }

                    string instanceId = Path.GetFileName(instanceDirectory);
                    foreach (string file in Directory.EnumerateFiles(logsDirectory))
                    {
                        logs.Add(new SystemLogFile(Path.GetFileName(file), file, instanceId, kind, LengthOf(file)));
                    }
                }
            }
            else
            {
                foreach (string file in Directory.EnumerateFiles(root, "*.ndjson"))
                {
                    logs.Add(new SystemLogFile(Path.GetFileName(file), file, null, kind, LengthOf(file)));
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Un dossier de journaux illisible ne masque pas le reste du panneau.
        }
    }

    private static long? LengthOf(string path)
    {
        try
        {
            return new FileInfo(path).Length;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
