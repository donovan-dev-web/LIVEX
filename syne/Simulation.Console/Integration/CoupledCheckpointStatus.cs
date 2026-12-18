// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Statut réel des sauvegardes couplées (manuelle et automatique), exposé au Launcher.

using System.Globalization;

namespace Simulation.Console.Integration;

/// <summary>Statut réel d'une sauvegarde couplée (REV-12, décision 6).</summary>
public sealed record CoupledCheckpointSaveStatus(
    string State,
    string? CheckpointId,
    long? Tick,
    string? Error,
    string UpdatedAtUtc);

/// <summary>
/// Suit la dernière sauvegarde manuelle demandée et la dernière sauvegarde
/// automatique. Le 202 « en file » ne suffit pas : ce suivi dit quand la sauvegarde
/// a réellement été écrite ou a échoué, avec la cause.
/// </summary>
public sealed class CoupledCheckpointStatusTracker
{
    private readonly object _gate = new();
    private CoupledCheckpointSaveStatus _manual = new("idle", null, null, null, Now());
    private CoupledCheckpointSaveStatus _automatic = new("idle", null, null, null, Now());

    public CoupledCheckpointSaveStatus Manual
    {
        get
        {
            lock (_gate)
            {
                return _manual;
            }
        }
    }

    public CoupledCheckpointSaveStatus Automatic
    {
        get
        {
            lock (_gate)
            {
                return _automatic;
            }
        }
    }

    public void MarkQueued(string checkpointId)
    {
        lock (_gate)
        {
            _manual = new CoupledCheckpointSaveStatus("queued", checkpointId, null, null, Now());
        }
    }

    public void MarkRunning(string origin, string checkpointId, long tick)
    {
        lock (_gate)
        {
            var status = new CoupledCheckpointSaveStatus("running", checkpointId, tick, null, Now());
            if (IsManual(origin))
            {
                _manual = status;
            }
            else
            {
                _automatic = status;
            }
        }
    }

    public void MarkSucceeded(string origin, string checkpointId, long tick)
    {
        lock (_gate)
        {
            var status = new CoupledCheckpointSaveStatus("succeeded", checkpointId, tick, null, Now());
            if (IsManual(origin))
            {
                _manual = status;
            }
            else
            {
                _automatic = status;
            }
        }
    }

    public void MarkFailed(string origin, string checkpointId, long? tick, string error)
    {
        lock (_gate)
        {
            var status = new CoupledCheckpointSaveStatus("failed", checkpointId, tick, error, Now());
            if (IsManual(origin))
            {
                _manual = status;
            }
            else
            {
                _automatic = status;
            }
        }
    }

    private static bool IsManual(string origin) =>
        string.Equals(origin, CoupledCheckpointOrigins.Manual, StringComparison.Ordinal);

    private static string Now() =>
        DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
}

public static class CoupledCheckpointOrigins
{
    public const string Manual = "manual";
    public const string Automatic = "automatic";
}
