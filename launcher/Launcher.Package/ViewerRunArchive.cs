// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Scellement d'un run continu visible (session viewer) au même format qu'un run borné.

using Launcher.Domain.Model;
using Launcher.Protocol;
using Launcher.Protocol.Model;

namespace Launcher.Package;

/// <summary>Éléments nécessaires pour archiver un run continu visible dans un paquet .livexp scellé.</summary>
public sealed record ViewerRunArchiveRequest(
    string PackagePath,
    ExperimentDefinition Definition,
    string LauncherVersion,
    DateTimeOffset StartedAt,
    DateTimeOffset SealedAt,
    string RunId,
    long Seed,
    string RunJson,
    string ConfigResolvedJson,
    IReadOnlyDictionary<string, RunDataFile> DataFiles,
    IReadOnlyList<(string Name, byte[] Content)> LogFiles,
    IReadOnlyList<JsonComponentRef> Components,
    string? Cause = null);

/// <summary>
/// Archive un run continu visible : un seul run dans le paquet, même squelette,
/// même index, même intégrité et même scellement que les runs bornés. Le paquet
/// est écrit puis scellé en une opération ; un arrêt propre passe toujours par ici.
/// </summary>
public static class ViewerRunArchive
{
    /// <summary>Écrit le paquet vivant, clôt le run, ajoute les versions et scelle.</summary>
    public static string WriteAndSeal(ViewerRunArchiveRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        string cause = string.IsNullOrWhiteSpace(request.Cause)
            ? "arrêt propre de la session viewer"
            : request.Cause;

        using var writer = LivexPackageWriter.CreateNew(
            request.PackagePath,
            request.Definition,
            request.LauncherVersion,
            request.StartedAt);
        if (request.Components.Count > 0)
        {
            writer.RegisterComponents(request.Components);
        }

        writer.CompleteRun(
            request.RunId,
            new RunIndexEntry
            {
                RunId = request.RunId,
                Status = RunStatuses.Annule,
                Seed = request.Seed,
                Attempt = 1,
                StartedAt = FormatUtc(request.StartedAt),
                EndedAt = FormatUtc(request.SealedAt),
                Cause = cause,
            },
            request.RunJson,
            request.ConfigResolvedJson,
            request.DataFiles,
            request.LogFiles,
            JournalLine.Pack(
                request.SealedAt,
                "run_cancelled",
                $"run {request.RunId} arrêté proprement — {cause}",
                request.RunId));
        return writer.Seal(request.SealedAt);
    }

    private static string FormatUtc(DateTimeOffset moment) =>
        moment.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture);
}
