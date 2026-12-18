// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Lecture d'un paquet .livexp : ouverture en lecture seule et vérification d'intégrité.

using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Launcher.Domain.Model;
using Launcher.Protocol;
using Launcher.Protocol.Model;

namespace Launcher.Package;

/// <summary>Ligne du journal d'exécution du paquet (journal.ndjson, ajout seul).</summary>
public sealed class JournalLine
{
    /// <summary>Horodatage UTC ISO 8601.</summary>
    public string Ts { get; init; } = string.Empty;

    /// <summary>Type d'événement stable.</summary>
    public string Event { get; init; } = string.Empty;

    /// <summary>Message lisible.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>Identifiant de run si applicable.</summary>
    public string? RunId { get; init; }

    /// <summary>Construit une ligne d'horodatage donnée.</summary>
    public static JournalLine Pack(DateTimeOffset at, string @event, string message, string? runId = null) => new()
    {
        Ts = at.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture),
        Event = @event,
        Message = message,
        RunId = runId,
    };

    /// <summary>Sérialise en une ligne JSON compacte.</summary>
    public string ToJsonLine() => Launcher.Protocol.ContractJson.SerializeLine(new Dictionary<string, string?>
    {
        ["ts"] = Ts,
        ["event"] = Event,
        ["message"] = Message,
        ["runId"] = RunId,
    });

    internal static JournalLine Parse(string line)
    {
        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(line);
            var root = document.RootElement;
            return new JournalLine
            {
                Ts = root.TryGetProperty("ts", out var ts) ? ts.GetString() ?? string.Empty : string.Empty,
                Event = root.TryGetProperty("event", out var @event) ? @event.GetString() ?? string.Empty : string.Empty,
                Message = root.TryGetProperty("message", out var message) ? message.GetString() ?? string.Empty : string.Empty,
                RunId = root.TryGetProperty("runId", out var runId) && runId.ValueKind == System.Text.Json.JsonValueKind.String
                    ? runId.GetString()
                    : null,
            };
        }
        catch (System.Text.Json.JsonException)
        {
            return new JournalLine { Event = "unparsed", Message = line };
        }
    }
}

/// <summary>
/// Lecture d'un paquet.livexp : ouverture en lecture seule,
/// vérification d'intégrité, contre-mesures zip-bomb et chemins dangereux à la lecture.
/// </summary>
public sealed class LivexPackageReader : IDisposable
{
    // Plafond d'entrée relevé de 4 à 16 Gio : une donnée de campagne réelle pèse
    // ~2,34 Gio pour 50 agents × 2500 ticks et ~4,7 Gio pour 100 — le plafond d'entrée
    // du format est une garde-fou zip-bomb, pas une borne ZIP.
    // Le ratio 100:1 reste en place : un vrai stream.jsonl reste très loin dedans.
    private const long MaxUncompressedBytes = 16L * 1024 * 1024 * 1024;
    private const long MaxCompressionRatio = 100;
    private const long MaxTextLogBytes = 16L * 1024 * 1024;
    private const long MaxRunLogExportBytes = 256L * 1024 * 1024;

    private readonly ZipArchive _archive;

    /// <summary>Initialise la lecture et valide immédiatement la sécurité des noms d'entrées.</summary>
    public LivexPackageReader(string path)
    {
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        _archive = new ZipArchive(stream, ZipArchiveMode.Read);

        try
        {
            foreach (var entry in _archive.Entries)
            {
                EnsureSafeEntryName(entry.FullName);

                // Plafond zip-bomb : taille décompressée déclarée et ratio plafonnés.
                if (entry.Length > MaxUncompressedBytes
                    || (entry.CompressedLength > 0 && entry.Length / entry.CompressedLength > MaxCompressionRatio))
                {
                    throw new CorruptedPackageException(entry.FullName, "entrée au-delà des plafonds de décompression");
                }
            }
        }
        catch
        {
            _archive.Dispose();
            throw;
        }
    }

    /// <summary>Manifeste du paquet.</summary>
    public PackageManifest Manifest => ReadJson<PackageManifest>(PackageConstants.ManifestEntry);

    /// <summary>Index des runs (source de reprise).</summary>
    public RunIndex RunIndex => ReadJson<RunIndex>(PackageConstants.RunsIndexEntry);

    /// <summary>Définition de campagne.</summary>
    public ExperimentDefinition Experiment => ReadJson<ExperimentDefinition>(PackageConstants.ExperimentEntry);

    /// <summary>
    /// Monde PRISM engagé dans la campagne (<c>world.json</c>), ou <c>null</c> si la
    /// campagne n'en déclare pas. Un paquet antérieur à LAUNCHER-201 n'a pas cette
    /// entrée : l'absence est un état normal, jamais une erreur de lecture.
    /// </summary>
    public PackageWorld? ReadWorld() =>
        _archive.GetEntry(PackageConstants.WorldEntry) is null
            ? null
            : ReadJson<PackageWorld>(PackageConstants.WorldEntry);

    /// <summary>Lignes du journal d'exécution.</summary>
    public IReadOnlyList<JournalLine> Journal()
    {
        var entry = _archive.GetEntry(PackageConstants.JournalEntry);
        if (entry is null)
        {
            return Array.Empty<JournalLine>();
        }

        using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
        var lines = new List<JournalLine>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0)
            {
                lines.Add(JournalLine.Parse(line));
            }
        }

        return lines;
    }

    /// <summary>Lit le rapport d'émergence, ou null s'il n'est pas encore produit.</summary>
    public string? ReadEmergenceReport()
    {
        var entry = _archive.GetEntry(PackageConstants.EmergenceReportEntry);
        if (entry is null)
        {
            return null;
        }

        using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>
    /// Lit une entrée du paquet par son nom. Réservé aux entrées courtes (métadonnées,
    /// journaux, analyses) : la taille retombe dans un <c>byte[]</c> borné à 2 Gio —
    /// les données de run volumineuses se vérifient (<see cref="VerifyRunIntegrity"/>)
    /// ou se copient en flux, jamais ainsi.
    /// </summary>
    public byte[]? ReadEntry(string entryName)
    {
        var entry = _archive.GetEntry(entryName);
        if (entry is null)
        {
            return null;
        }

        using var source = entry.Open();
        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// <summary>Longueur décompressée déclarée d'une entrée, ou null si elle est absente.</summary>
    public long? TryGetEntryLength(string entryName) => _archive.GetEntry(entryName)?.Length;

    /// <summary>
    /// Ouvre une entrée du paquet en lecture en flux, ou null si elle est absente.
    /// Le flux appartient à l'appelant, qui doit le libérer avant ce lecteur.
    /// </summary>
    public Stream? OpenEntryStream(string entryName)
    {
        var entry = _archive.GetEntry(entryName);
        return entry is null ? null : entry.Open();
    }

    /// <summary>Liste les fichiers de journal des runs, sans extraire le paquet.</summary>
    public IReadOnlyList<string> ListRunLogEntries() =>
        _archive.Entries
            .Where(entry => entry.FullName.StartsWith("runs/", StringComparison.Ordinal)
                && entry.FullName.Contains("/logs/", StringComparison.Ordinal)
                && !entry.FullName.EndsWith("/", StringComparison.Ordinal))
            .Select(entry => entry.FullName)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

    /// <summary>Lit un journal de run avec un plafond de taille pour l'affichage dans l'interface.</summary>
    public string ReadRunLog(string entryName)
    {
        var entry = GetRunLogEntry(entryName);
        if (entry.Length > MaxTextLogBytes)
        {
            throw new CorruptedPackageException(entryName, "journal trop volumineux pour l'affichage (limite 16 Mio)");
        }

        using var source = entry.Open();
        using var reader = new StreamReader(source, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    /// <summary>Copie un journal vers une destination avec un plafond supérieur au plafond d'affichage.</summary>
    public async Task CopyRunLogToAsync(string entryName, Stream destination, CancellationToken cancellationToken = default)
    {
        var entry = GetRunLogEntry(entryName);
        if (entry.Length > MaxRunLogExportBytes)
        {
            throw new CorruptedPackageException(entryName, "journal trop volumineux pour l'export (limite 256 Mio)");
        }

        await using var source = entry.Open();
        await source.CopyToAsync(destination, cancellationToken).ConfigureAwait(false);
    }

    private ZipArchiveEntry GetRunLogEntry(string entryName)
    {
        if (!ListRunLogEntries().Contains(entryName, StringComparer.Ordinal))
        {
            throw new ArgumentException("l'entrée n'est pas un journal de run du paquet", nameof(entryName));
        }

        return _archive.GetEntry(entryName)
            ?? throw new CorruptedPackageException(entryName, "entrée de journal absente");
    }

    /// <summary>
    /// Vérifie l'intégrité d'un run : recalcul des empreintes contre integrity.json.
    /// Hachage en flux, entrée par entrée : une donnée de campagne dépasse les 2 Gio
    /// d'un <c>byte[]</c> et ne doit jamais être chargée en mémoire pour être vérifiée.
    /// </summary>
    public bool VerifyRunIntegrity(string runId, out IReadOnlyList<string> problems)
    {
        var problemsList = new List<string>();
        var integrityEntry = ReadJson<RunIntegrity>($"runs/{runId}/{PackageConstants.RunIntegrityEntry}");
        foreach (var expected in integrityEntry.Files)
        {
            var entry = _archive.GetEntry(expected.Path);
            if (entry is null)
            {
                problemsList.Add($"entrée manquante : {expected.Path}");
                continue;
            }

            string digest;
            long size;
            using (var source = entry.Open())
            {
                using var hash = System.Security.Cryptography.IncrementalHash.CreateHash(
                    System.Security.Cryptography.HashAlgorithmName.SHA256);
                var buffer = new byte[81920];
                size = 0;
                int read;
                while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
                {
                    hash.AppendData(buffer, 0, read);
                    size += read;
                }

                digest = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
            }

            if (size != expected.SizeBytes)
            {
                problemsList.Add($"taille incohérente : {expected.Path}");
                continue;
            }

            if (!string.Equals(digest, expected.Sha256, StringComparison.Ordinal))
            {
                problemsList.Add($"empreinte incohérente : {expected.Path}");
            }
        }

        problems = problemsList;
        return problemsList.Count == 0;
    }

    private T ReadJson<T>(string entryName)
        where T : ISchemaVersioned
    {
        var entry = _archive.GetEntry(entryName)
            ?? throw new CorruptedPackageException(entryName, "entrée manquante");
        using var source = entry.Open();
        using var reader = new StreamReader(source, Encoding.UTF8);
        var json = reader.ReadToEnd();
        return ContractJson.DeserializeWithSchema<T>(json, PackageConstants.SchemaVersion, entryName);
    }

    // Même règle qu'à l'écriture : le refus d'un nom non conforme —
    // chemin ou extension exécutable — vaut à l'ouverture, donc aussi à l'extraction.
    private static void EnsureSafeEntryName(string entryName) => PackageEntryRules.EnsureSafe(entryName);

    /// <inheritdoc />
    public void Dispose() => _archive.Dispose();
}
