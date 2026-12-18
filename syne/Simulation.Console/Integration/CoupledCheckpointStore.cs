// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Point de reprise couplé (SYNE-225) : snapshot SYNE aligné sur un checkpoint PRISM.

using System.Globalization;
using System.Text.Json;
using Prism.Contracts;
using Simulation.Core.Loop;
using Simulation.Core.Persistence;
using Simulation.Core.Prng;

namespace Simulation.Console.Integration;

/// <summary>
/// Enveloppe d'un snapshot SYNE couplé (SYNE-225) : le tick <b>couplé</b> (celui de
/// PRISM), l'identifiant du checkpoint PRISM correspondant, l'empreinte de l'état
/// SYNE et le snapshot lui-même dans son format canonique.
/// </summary>
/// <remarks>
/// Le tick est stocké ici et non lu dans le snapshot : en mode couplé, SYNE ne
/// fait pas avancer sa propre horloge (c'est PRISM qui pilote), donc
/// <c>snapshot.Tick</c> vaut 0 alors que le run est au tick N. C'est l'enveloppe
/// qui porte l'alignement des deux côtés.
/// </remarks>
public sealed record CoupledCheckpointFile(
    int Schema,
    string CheckpointId,
    long Tick,
    string Fingerprint,
    ulong SnapshotHash,
    string SnapshotJson,
    ObservationEnvelope[]? PreviousObservations = null,
    ulong PreviousObservationsHash = 0,
    CoupledBridgeSnapshot? BridgeState = null,
    CoupledCheckpointIdentity? Identity = null);

/// <summary>
/// Identité verrouillée d'un checkpoint couplé (REV-12, décision 9/10) : la graine,
/// la population et le pack sont figés à la sauvegarde ; une reprise qui demande une
/// autre valeur est refusée avec la cause écrite, avant toute restauration.
/// </summary>
public sealed record CoupledCheckpointIdentity(
    string? RunId,
    ulong Seed,
    int Agents,
    string? PackId,
    string? PackVersion,
    string? Origin = null);

public sealed record CoupledCheckpointManifest(
    int Schema,
    string CheckpointId,
    long Tick,
    string ContentHash,
    string Fingerprint,
    ulong SnapshotHash,
    ulong PreviousObservationsHash,
    CoupledCheckpointIdentity? Identity = null);

/// <summary>Résultat de lecture d'un manifeste seul (sans charger le snapshot).</summary>
public sealed record CoupledManifestLoad(CoupledCheckpointManifest? Manifest, string Path, string? Error)
{
    public bool Succeeded => Manifest is not null;
}

/// <summary>Résumé d'un checkpoint couplé pour la liste exposée au Launcher.</summary>
public sealed record CoupledCheckpointSummary(
    string CheckpointId,
    long? Tick,
    string? SavedAtUtc,
    long? SizeBytes,
    string? Fingerprint,
    string? ContentHash,
    string? RunId,
    ulong? Seed,
    int? Agents,
    string? PackId,
    string? PackVersion,
    string? Origin,
    bool Complete,
    string? Error);

/// <summary>Résultat d'un chargement : le checkpoint et son chemin, ou l'erreur motivée.</summary>
public sealed record CoupledCheckpointLoad(CoupledCheckpointFile? Checkpoint, string Path, string? Error)
{
    public bool Succeeded => Checkpoint is not null;
}

/// <summary>
/// Magasin des snapshots SYNE couplés (SYNE-225). Écriture <b>atomique</b> (fichier
/// temporaire puis remplacement) : un arrêt brutal ne laisse jamais un snapshot
/// tronqué à la place d'un point de reprise valide.
/// </summary>
/// <remarks>
/// Le chargement refuse un snapshot dont l'empreinte de contenu ne correspond pas
/// (fichier corrompu ou édité) et un snapshot dont le tick ne correspond pas au
/// checkpoint PRISM restauré : mieux vaut un refus explicite qu'une cognition
/// silencieusement désalignée du monde.
/// </remarks>
public static class CoupledCheckpointStore
{
    /// <summary>Version du format d'enveloppe (3 : état de pont et identité de reprise).</summary>
    public const int Schema = 3;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = false,
    };

    /// <summary>Répertoire par défaut (relatif au répertoire courant).</summary>
    public const string DefaultDirectory = ".livex/coupled-checkpoints";

    /// <summary>
    /// Premier tick à demander après une reprise : le checkpoint contient le
    /// dernier tick <b>achevé</b>, que PRISM refuse de rejouer
    /// (<c>unexpected_tick</c> : « Expected tick 2500, received 2499 »).
    /// </summary>
    public static long NextTickAfterRestore(long lastCompletedTick)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(lastCompletedTick);
        return checked(lastCompletedTick + 1);
    }

    public static string PathFor(string directory, string checkpointId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ValidateCheckpointId(checkpointId);
        return Path.Combine(directory, string.Concat(checkpointId, ".syne.json"));
    }

    public static string ManifestPathFor(string directory, string checkpointId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ValidateCheckpointId(checkpointId);
        return Path.Combine(directory, string.Concat(checkpointId, ".pair.json"));
    }

    public static void EnsureCheckpointIdAvailable(string directory, string checkpointId)
    {
        string snapshotPath = PathFor(directory, checkpointId);
        string manifestPath = ManifestPathFor(directory, checkpointId);
        if (File.Exists(snapshotPath) || File.Exists(manifestPath))
        {
            throw new IOException(
                $"Checkpoint identifier '{checkpointId}' has already been used; choose a new identifier.");
        }
    }

    internal static void ValidateCheckpointId(string checkpointId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(checkpointId);
        if (checkpointId.Length > 128 ||
            !char.IsAsciiLetterOrDigit(checkpointId[0]) ||
            checkpointId.Any(static character =>
                !char.IsAsciiLetterOrDigit(character) && character is not ('.' or '_' or '-')))
        {
            throw new ArgumentException(
                "Checkpoint identifiers must start with an ASCII letter or digit and contain only letters, digits, '.', '_' or '-'.",
                nameof(checkpointId));
        }
    }

    /// <summary>
    /// Écrit le snapshot <b>cognitif</b> de la boucle et rend le chemin du fichier.
    /// </summary>
    /// <remarks>
    /// Étape 3a de SYNE-220 : seul l'état que PRISM ne peut pas reconstruire est
    /// persisté ici — esprits, groupes, PRNG, tick et identité de configuration.
    /// Le monde appartient à l'hôte et vit dans <c>SaveCheckpointAsync</c> ; en
    /// embarquer une copie laissait croire qu'une reprise locale était possible, et
    /// c'est cette copie que la restauration aurait pu écraser l'état autoritaire.
    /// Le fichier porte une <see cref="WorldReferenceDto"/> à la place.
    /// </remarks>
    public static string Save(
        string directory,
        string checkpointId,
        long tick,
        SimulationLoop loop,
        string contentHash,
        IReadOnlyList<ObservationEnvelope>? previousObservations = null,
        CoupledBridgeSnapshot? bridgeState = null,
        CoupledCheckpointIdentity? identity = null)
    {
        ArgumentNullException.ThrowIfNull(loop);
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentHash);

        SimulationSnapshot snapshot = SimulationSnapshotCodec.CaptureCognition(loop, contentHash);
        ObservationEnvelope[] observations = previousObservations?.ToArray() ?? [];
        if (!AreObservationsAligned(observations, tick))
        {
            throw new ArgumentException(
                "Previous observations must be unique per agent and belong to the checkpoint tick.",
                nameof(previousObservations));
        }

        var file = new CoupledCheckpointFile(
            Schema,
            checkpointId,
            tick,
            CoupledFingerprint.Compute(loop, (ulong)tick),
            SimulationSnapshotCodec.Hash(snapshot),
            SimulationSnapshotCodec.ToJson(snapshot),
            observations,
            HashObservations(observations),
            bridgeState,
            identity);

        EnsureCheckpointIdAvailable(directory, checkpointId);
        string path = PathFor(directory, checkpointId);
        Directory.CreateDirectory(directory);
        string temporary = string.Concat(path, ".tmp");
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(file, SerializerOptions));
            File.Move(temporary, path, overwrite: false);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }

        return path;
    }

    /// <summary>
    /// Charge un snapshot et vérifie qu'il correspond au checkpoint PRISM restauré.
    /// </summary>
    public static CoupledCheckpointLoad Load(
        string directory,
        string checkpointId,
        long expectedTick,
        string expectedContentHash)
        => LoadCore(directory, checkpointId, expectedTick, expectedContentHash, requireManifest: true);

    public static void Commit(
        string directory,
        string checkpointId,
        long tick,
        string contentHash,
        CoupledCheckpointIdentity? identity = null)
    {
        CoupledCheckpointLoad validated = LoadCore(
            directory,
            checkpointId,
            tick,
            contentHash,
            requireManifest: false);
        if (!validated.Succeeded)
        {
            throw new InvalidDataException(
                $"Cannot commit incomplete coupled checkpoint '{checkpointId}': {validated.Error}");
        }

        CoupledCheckpointFile file = validated.Checkpoint!;
        var manifest = new CoupledCheckpointManifest(
            ManifestSchema,
            checkpointId,
            tick,
            contentHash,
            file.Fingerprint,
            file.SnapshotHash,
            file.PreviousObservationsHash,
            identity ?? file.Identity);
        string path = ManifestPathFor(directory, checkpointId);
        string temporary = string.Concat(path, ".tmp");
        File.WriteAllText(temporary, JsonSerializer.Serialize(manifest, SerializerOptions));
        try
        {
            File.Move(temporary, path, overwrite: false);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    private static CoupledCheckpointLoad LoadCore(
        string directory,
        string checkpointId,
        long expectedTick,
        string expectedContentHash,
        bool requireManifest)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(expectedTick);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedContentHash);

        string path = PathFor(directory, checkpointId);
        if (!File.Exists(path))
        {
            return new CoupledCheckpointLoad(
                null,
                path,
                $"aucun snapshot SYNE couplé pour « {checkpointId} » ({path})");
        }

        CoupledCheckpointFile? file;
        try
        {
            file = JsonSerializer.Deserialize<CoupledCheckpointFile>(File.ReadAllText(path), SerializerOptions);
        }
        catch (JsonException exception)
        {
            return new CoupledCheckpointLoad(null, path, $"snapshot illisible : {exception.Message}");
        }

        if (file is null)
        {
            return new CoupledCheckpointLoad(null, path, "snapshot vide");
        }

        if (!string.Equals(file.CheckpointId, checkpointId, StringComparison.Ordinal))
        {
            return new CoupledCheckpointLoad(
                null,
                path,
                "identifiant du snapshot différent de celui demandé — reprise refusée");
        }

        if (file.Schema != Schema)
        {
            return new CoupledCheckpointLoad(
                null,
                path,
                $"format de snapshot {file.Schema} inconnu (attendu : {Schema})");
        }

        if (file.BridgeState is { } bridgeState && bridgeState.Schema != 1)
        {
            return new CoupledCheckpointLoad(
                null,
                path,
                $"format d'état de pont {bridgeState.Schema} inconnu (attendu : 1)");
        }

        if (file.Tick != expectedTick)
        {
            return new CoupledCheckpointLoad(
                null,
                path,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"snapshot au tick {file.Tick} alors que PRISM reprend au tick {expectedTick} — reprise refusée"));
        }

        if (file.PreviousObservations is null ||
            HashObservations(file.PreviousObservations) != file.PreviousObservationsHash ||
            !AreObservationsAligned(file.PreviousObservations, file.Tick))
        {
            return new CoupledCheckpointLoad(
                null,
                path,
                "observations du dernier tick absentes, corrompues ou désalignées — reprise refusée");
        }

        SimulationSnapshot snapshot;
        try
        {
            snapshot = SimulationSnapshotCodec.FromJson(file.SnapshotJson);
        }
        catch (Exception exception) when (exception is JsonException or FormatException or ArgumentException or InvalidOperationException)
        {
            return new CoupledCheckpointLoad(null, path, $"snapshot SYNE invalide : {exception.Message}");
        }

        ulong hash = SimulationSnapshotCodec.Hash(snapshot);
        if (hash != file.SnapshotHash)
        {
            return new CoupledCheckpointLoad(
                null,
                path,
                string.Create(CultureInfo.InvariantCulture, $"empreinte de snapshot divergente ({hash:x16} ≠ {file.SnapshotHash:x16})"));
        }

        if (!string.Equals(
                snapshot.WorldReference?.ContentHash,
                expectedContentHash,
                StringComparison.Ordinal))
        {
            return new CoupledCheckpointLoad(
                null,
                path,
                "contentHash du snapshot SYNE différent de celui du monde PRISM — reprise refusée");
        }

        if (requireManifest)
        {
            string manifestPath = ManifestPathFor(directory, checkpointId);
            if (!File.Exists(manifestPath))
            {
                return new CoupledCheckpointLoad(
                    null,
                    path,
                    $"manifeste de checkpoint couplé absent ({manifestPath}) — reprise refusée");
            }

            CoupledCheckpointManifest? manifest;
            try
            {
                manifest = JsonSerializer.Deserialize<CoupledCheckpointManifest>(
                    File.ReadAllText(manifestPath),
                    SerializerOptions);
            }
            catch (JsonException exception)
            {
                return new CoupledCheckpointLoad(null, path, $"manifeste de checkpoint illisible : {exception.Message}");
            }

            if (manifest is null ||
                manifest.Schema != ManifestSchema ||
                !string.Equals(manifest.CheckpointId, checkpointId, StringComparison.Ordinal) ||
                manifest.Tick != file.Tick ||
                !string.Equals(manifest.ContentHash, expectedContentHash, StringComparison.Ordinal) ||
                !string.Equals(manifest.Fingerprint, file.Fingerprint, StringComparison.Ordinal) ||
                manifest.SnapshotHash != file.SnapshotHash ||
                manifest.PreviousObservationsHash != file.PreviousObservationsHash ||
                !IdentityMatches(manifest.Identity, file.Identity))
            {
                return new CoupledCheckpointLoad(
                    null,
                    path,
                    "manifeste de checkpoint couplé désaligné avec le snapshot SYNE/PRISM — reprise refusée");
            }
        }

        return new CoupledCheckpointLoad(file, path, null);
    }

    private const int ManifestSchema = 2;

    /// <summary>Lit le manifeste d'un checkpoint sans charger le snapshot (contrôle des champs verrouillés).</summary>
    public static CoupledManifestLoad InspectManifest(string directory, string checkpointId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ValidateCheckpointId(checkpointId);
        string path = ManifestPathFor(directory, checkpointId);
        if (!File.Exists(path))
        {
            return new CoupledManifestLoad(
                null,
                path,
                $"manifeste de checkpoint couplé absent ({path}) — reprise refusée");
        }

        try
        {
            CoupledCheckpointManifest? manifest = JsonSerializer.Deserialize<CoupledCheckpointManifest>(
                File.ReadAllText(path),
                SerializerOptions);
            if (manifest is null || manifest.Schema is not (1 or ManifestSchema))
            {
                return new CoupledManifestLoad(null, path, "manifeste de checkpoint illisible ou version inconnue");
            }

            if (!string.Equals(manifest.CheckpointId, checkpointId, StringComparison.Ordinal))
            {
                return new CoupledManifestLoad(null, path, "manifeste d'un autre checkpoint");
            }

            return new CoupledManifestLoad(manifest, path, null);
        }
        catch (JsonException exception)
        {
            return new CoupledManifestLoad(null, path, $"manifeste de checkpoint illisible : {exception.Message}");
        }
    }

    /// <summary>
    /// Liste les checkpoints couplés d'un répertoire : manifestes complets et fichiers
    /// SYNE orphelins (paire incomplète, non reprisable). Le plus récent est celui de
    /// plus grand tick. Lecture seule, aucun fichier n'est modifié.
    /// </summary>
    public static IReadOnlyList<CoupledCheckpointSummary> List(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return [];
        }

        const string manifestSuffix = ".pair.json";
        const string snapshotSuffix = ".syne.json";
        var summaries = new List<CoupledCheckpointSummary>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string manifestPath in Directory.EnumerateFiles(directory, "*.pair.json"))
        {
            string fileName = Path.GetFileName(manifestPath);
            string checkpointId = fileName[..^manifestSuffix.Length];
            seen.Add(checkpointId);
            DateTime modifiedUtc = File.GetLastWriteTimeUtc(manifestPath);
            long? sizeBytes = null;
            string snapshotPath = PathFor(directory, checkpointId);
            if (File.Exists(snapshotPath))
            {
                sizeBytes = new FileInfo(snapshotPath).Length;
                DateTime snapshotUtc = File.GetLastWriteTimeUtc(snapshotPath);
                if (snapshotUtc > modifiedUtc)
                {
                    modifiedUtc = snapshotUtc;
                }
            }

            CoupledManifestLoad load = InspectManifest(directory, checkpointId);
            if (!load.Succeeded)
            {
                summaries.Add(new CoupledCheckpointSummary(
                    checkpointId, null, FormatUtc(modifiedUtc), sizeBytes, null, null, null, null, null,
                    null, null, null, false, load.Error));
                continue;
            }

            CoupledCheckpointManifest manifest = load.Manifest!;
            string? error = File.Exists(snapshotPath) ? null : "snapshot SYNE absent — paire incomplète";
            summaries.Add(new CoupledCheckpointSummary(
                checkpointId,
                manifest.Tick,
                FormatUtc(modifiedUtc),
                sizeBytes,
                manifest.Fingerprint,
                manifest.ContentHash,
                manifest.Identity?.RunId,
                manifest.Identity?.Seed,
                manifest.Identity?.Agents,
                manifest.Identity?.PackId,
                manifest.Identity?.PackVersion,
                manifest.Identity?.Origin,
                error is null,
                error));
        }

        foreach (string snapshotPath in Directory.EnumerateFiles(directory, "*.syne.json"))
        {
            string fileName = Path.GetFileName(snapshotPath);
            string checkpointId = fileName[..^snapshotSuffix.Length];
            if (!seen.Add(checkpointId))
            {
                continue;
            }

            summaries.Add(new CoupledCheckpointSummary(
                checkpointId,
                null,
                FormatUtc(File.GetLastWriteTimeUtc(snapshotPath)),
                new FileInfo(snapshotPath).Length,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                false,
                "manifeste de checkpoint absent — paire incomplète"));
        }

        return summaries
            .OrderByDescending(static summary => summary.Tick ?? long.MinValue)
            .ThenByDescending(static summary => summary.SavedAtUtc, StringComparer.Ordinal)
            .ThenBy(static summary => summary.CheckpointId, StringComparer.Ordinal)
            .ToArray();
    }

    private static string FormatUtc(DateTime value) =>
        new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)).ToString("O", CultureInfo.InvariantCulture);

    private static bool IdentityMatches(CoupledCheckpointIdentity? manifest, CoupledCheckpointIdentity? file)
    {
        if (manifest is null && file is null)
        {
            return true;
        }

        if (manifest is null || file is null)
        {
            return false;
        }

        return string.Equals(manifest.RunId, file.RunId, StringComparison.Ordinal) &&
               manifest.Seed == file.Seed &&
               manifest.Agents == file.Agents &&
               string.Equals(manifest.PackId, file.PackId, StringComparison.Ordinal) &&
               string.Equals(manifest.PackVersion, file.PackVersion, StringComparison.Ordinal) &&
               string.Equals(manifest.Origin, file.Origin, StringComparison.Ordinal);
    }

    private static ulong HashObservations(IReadOnlyList<ObservationEnvelope> observations)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(observations, SerializerOptions);
        return Fnv1a64.Append(Fnv1a64.Seed, bytes);
    }

    private static bool AreObservationsAligned(IReadOnlyList<ObservationEnvelope> observations, long tick)
    {
        var agentIds = new HashSet<ulong>();
        foreach (ObservationEnvelope? observation in observations)
        {
            if (observation is null || observation.Tick != tick || !agentIds.Add(observation.AgentId))
            {
                return false;
            }
        }

        return true;
    }
}
