// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Manifestes des bancs de bout en bout.

namespace Launcher.Tests.EndToEnd;

/// <summary>Manifestes partagés par les bancs de bout en bout.</summary>
internal static class Manifests
{
    /// <summary>SYNE moteur, identique au banc de campagne.</summary>
    public const string Syne =
        """
        {
          "schema": 1,
          "id": "syne",
          "name": "SYNE",
          "type": "engine",
          "version": "0.1.0-stub",
          "executable": { "windows": "Stub.Syne.exe", "linux": "Stub.Syne", "path": "Stub.Syne" },
          "capabilities": ["headless", "seed", "tickLimit", "export", "pause"],
          "endpoints": { "control": { "transport": "http" } },
          "health": { "probe": "http", "path": "/health/ready", "intervalMs": 1000 },
          "timeouts": { "startupMs": 30000, "shutdownMs": 15000 },
          "contributesTo": ["analyse", "immersion"]
        }
        """;
}
