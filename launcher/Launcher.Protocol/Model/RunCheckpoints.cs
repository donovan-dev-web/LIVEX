// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Modèles de lecture des checkpoints couplés exposés par SYNE (lot 2).

using System.Text.Json.Serialization;

namespace Launcher.Protocol.Model;

/// <summary>Résumé d'un checkpoint couplé (instantané, date, taille, identité).</summary>
public sealed class RunCheckpointSummary
{
    [JsonPropertyName("checkpointId")]
    public string CheckpointId { get; set; } = string.Empty;

    [JsonPropertyName("tick")]
    public long? Tick { get; set; }

    [JsonPropertyName("savedAtUtc")]
    public string? SavedAtUtc { get; set; }

    [JsonPropertyName("sizeBytes")]
    public long? SizeBytes { get; set; }

    [JsonPropertyName("fingerprint")]
    public string? Fingerprint { get; set; }

    [JsonPropertyName("contentHash")]
    public string? ContentHash { get; set; }

    [JsonPropertyName("runId")]
    public string? RunId { get; set; }

    [JsonPropertyName("seed")]
    public long? Seed { get; set; }

    [JsonPropertyName("agents")]
    public int? Agents { get; set; }

    [JsonPropertyName("packId")]
    public string? PackId { get; set; }

    [JsonPropertyName("packVersion")]
    public string? PackVersion { get; set; }

    [JsonPropertyName("origin")]
    public string? Origin { get; set; }

    [JsonPropertyName("complete")]
    public bool Complete { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }
}

/// <summary>Statut réel d'une sauvegarde : idle, queued, running, succeeded ou failed.</summary>
public sealed class RunCheckpointSaveStatus
{
    [JsonPropertyName("state")]
    public string State { get; set; } = "idle";

    [JsonPropertyName("checkpointId")]
    public string? CheckpointId { get; set; }

    [JsonPropertyName("tick")]
    public long? Tick { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }

    [JsonPropertyName("updatedAtUtc")]
    public string? UpdatedAtUtc { get; set; }
}

/// <summary>Réponse de <c>GET /api/control/checkpoints</c> (schéma livex.syne.checkpoints.v1).</summary>
public sealed class RunCheckpointList
{
    [JsonPropertyName("schema")]
    public string? Schema { get; set; }

    [JsonPropertyName("checkpointDirectory")]
    public string? CheckpointDirectory { get; set; }

    [JsonPropertyName("latest")]
    public string? Latest { get; set; }

    [JsonPropertyName("checkpoints")]
    public List<RunCheckpointSummary> Checkpoints { get; set; } = [];

    [JsonPropertyName("saveStatus")]
    public RunCheckpointSaveStatus? SaveStatus { get; set; }

    [JsonPropertyName("lastAutomaticSave")]
    public RunCheckpointSaveStatus? LastAutomaticSave { get; set; }
}

/// <summary>Résultat de lecture des checkpoints côté Launcher : liste ou cause d'échec.</summary>
public sealed record RunCheckpointListResult(RunCheckpointList? List, string? Error);
