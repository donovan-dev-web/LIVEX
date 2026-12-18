// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Commande --validate-config du processus SYNE (code 0 valide / 2 invalide, erreurs par champ, sans run).

using System.Diagnostics;
using Xunit;

namespace Simulation.Console.Tests;

public sealed class ValidateConfigCommandTests
{
    [Fact]
    public async Task Valid_config_exits_zero_without_running_a_simulation()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"syne-validate-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        string configPath = Path.Combine(directory, "config.json");
        await File.WriteAllTextAsync(configPath, """{"agents":{"initialCount":3},"simulation":{"ticksPerSecond":5}}""");
        try
        {
            (int exitCode, string stdout, string stderr) = await RunAsync("--validate-config", configPath);

            Assert.Equal(0, exitCode);
            Assert.Contains("Configuration valide.", stdout, StringComparison.Ordinal);
            Assert.Equal(string.Empty, stderr.Trim());
            // Aucun run : aucun dossier de travail, aucun résultat créé.
            Assert.Equal(
                new[] { configPath },
                Directory.EnumerateFileSystemEntries(directory).OrderBy(path => path, StringComparer.Ordinal).ToArray());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Invalid_config_exits_two_and_names_the_field_and_rule()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"syne-validate-bad-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        string configPath = Path.Combine(directory, "config.json");
        await File.WriteAllTextAsync(configPath, """{"agents":{"initialCount":"beaucoup"},"communication":{"relayEnabeld":true}}""");
        try
        {
            (int exitCode, string stdout, string stderr) = await RunAsync("--validate-config", configPath);

            Assert.Equal(2, exitCode);
            Assert.Contains("Configuration invalide", stderr, StringComparison.Ordinal);
            Assert.Contains("agents.initialCount", stderr, StringComparison.Ordinal);
            Assert.Equal(string.Empty, stdout.Trim());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Out_of_bounds_config_exits_two_with_the_bounds()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"syne-validate-bound-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        string configPath = Path.Combine(directory, "config.json");
        await File.WriteAllTextAsync(configPath, """{"simulation":{"ticksPerSecond":0}}""");
        try
        {
            (int exitCode, _, string stderr) = await RunAsync("--validate-config", configPath);

            Assert.Equal(2, exitCode);
            Assert.Contains("simulation.ticksPerSecond", stderr, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Unknown_key_exits_two_with_its_name()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"syne-validate-key-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        string configPath = Path.Combine(directory, "config.json");
        await File.WriteAllTextAsync(configPath, """{"communication":{"relayEnabeld":true}}""");
        try
        {
            (int exitCode, _, string stderr) = await RunAsync("--validate-config", configPath);

            Assert.Equal(2, exitCode);
            Assert.Contains("communication.relayEnabeld", stderr, StringComparison.Ordinal);
            Assert.Contains("clé inconnue", stderr, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Cli_overrides_are_applied_before_validation()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"syne-validate-cli-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        string configPath = Path.Combine(directory, "config.json");
        await File.WriteAllTextAsync(configPath, """{"agents":{"initialCount":3}}""");
        try
        {
            (int exitCode, _, string stderr) = await RunAsync(
                "--validate-config", configPath,
                "--max-ticks", "0");

            Assert.Equal(2, exitCode);
            Assert.Contains("simulation.maxTicks", stderr, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static async Task<(int ExitCode, string Stdout, string Stderr)> RunAsync(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add(typeof(global::Simulation.Console.Program).Assembly.Location);
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("SYNE validate-config process failed to start.");
        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        Task<string> stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
        return (process.ExitCode, await stdout, await stderr);
    }
}
