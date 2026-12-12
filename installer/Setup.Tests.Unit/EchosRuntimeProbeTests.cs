// SPDX-License-Identifier: GPL-3.0-or-later
using System.IO.Compression;
using Setup.Core.Platform;
using Xunit;

namespace Setup.Tests.Unit;

/// <summary>
/// La sonde de prérequis contrôle l'interpréteur Python livré dans l'archive
/// d'ECHOS. Un contrôle qui passe toujours ne vaut rien : ces tests prouvent
/// qu'il échoue quand l'interpréteur ou une dépendance manque.
/// </summary>
public class EchosRuntimeProbeTests
{
    private static string Interpreter => OperatingSystem.IsWindows()
        ? "runtime/python.exe"
        : "runtime/bin/python3";

    private static string SitePackages => OperatingSystem.IsWindows()
        ? "runtime/Lib/site-packages/"
        : "runtime/lib/python3.12/site-packages/";

    private static string[] CompleteArchive() => new[]
    {
        Interpreter,
        "runtime/python312._pth",
        $"{SitePackages}fastapi/__init__.py",
        $"{SitePackages}uvicorn/__init__.py",
        $"{SitePackages}pydantic/__init__.py",
        $"{SitePackages}httpx/__init__.py",
        $"{SitePackages}websockets/__init__.py",
        $"{SitePackages}pyarrow/__init__.py",
    };

    [Fact]
    public void Passe_Quand_L_Interpreteur_Et_Les_Dependances_Sont_Livres()
    {
        var archive = CreateArchive("echos-0.1.0-win-x64.zip", CompleteArchive());

        Assert.Empty(EchosRuntimeProbe.Check(new[] { archive }));
    }

    [Fact]
    public void Echoue_Quand_L_Interpreteur_Embarque_Manque()
    {
        var entries = CompleteArchive().Where(entry => entry != Interpreter).ToArray();
        var archive = CreateArchive("echos-0.1.0-win-x64.zip", entries);

        var issues = EchosRuntimeProbe.Check(new[] { archive });

        Assert.Contains(issues, issue => issue.Contains("interpréteur embarqué absent", StringComparison.Ordinal));
    }

    [Fact]
    public void Echoue_Quand_Une_Dependance_Manque()
    {
        var entries = CompleteArchive()
            .Where(entry => !entry.StartsWith($"{SitePackages}pyarrow/", StringComparison.Ordinal))
            .ToArray();
        var archive = CreateArchive("echos-0.1.0-win-x64.zip", entries);

        var issues = EchosRuntimeProbe.Check(new[] { archive });

        Assert.Contains(issues, issue => issue.Contains("pyarrow", StringComparison.Ordinal));
    }

    [Fact]
    public void Ignore_Les_Archives_Des_Autres_Composants()
    {
        var archive = CreateArchive("syne-0.19.0-win-x64.zip", "Simulation.Console.exe");

        Assert.Empty(EchosRuntimeProbe.Check(new[] { archive }));
    }

    [Fact]
    public void Signale_Une_Archive_Illisible()
    {
        var directory = Directory.CreateTempSubdirectory("livex-echos-broken-");
        var archive = Path.Combine(directory.FullName, "echos-0.1.0-win-x64.zip");
        File.WriteAllText(archive, "pas un zip");

        var issues = EchosRuntimeProbe.Check(new[] { archive });

        Assert.Contains(issues, issue => issue.Contains("illisible", StringComparison.Ordinal));
    }

    private static string CreateArchive(string name, params string[] entries)
    {
        var directory = Directory.CreateTempSubdirectory("livex-echos-");
        var path = Path.Combine(directory.FullName, name);
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var entry in entries)
        {
            using var stream = archive.CreateEntry(entry).Open();
            stream.WriteByte((byte)' ');
        }

        return path;
    }
}
