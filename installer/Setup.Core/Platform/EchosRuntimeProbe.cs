// SPDX-License-Identifier: GPL-3.0-or-later
using System.IO.Compression;

namespace Setup.Core.Platform;

/// <summary>
/// Contrôle de l'interpréteur Python livré avec ECHOS.
///
/// La distribution embarque l'interpréteur et les dépendances d'ECHOS dans
/// `runtime/`. Un paquet sans cet interpréteur est un paquet qui ne démarrera
/// pas sur une machine sans Python : c'est exactement le défaut que ce contrôle
/// doit attraper avant l'installation, et non après.
/// </summary>
public static class EchosRuntimeProbe
{
    public const string ArchivePrefix = "echos-";

    private static readonly string[] RequiredModules =
        { "fastapi", "uvicorn", "pydantic", "httpx", "websockets", "pyarrow" };

    /// <summary>Entrées attendues dans l'archive, selon la plateforme.</summary>
    private static bool IsWindows => OperatingSystem.IsWindows();

    private static string RuntimeRoot => "runtime/";

    private static string InterpreterPath => IsWindows
        ? "runtime/python.exe"
        : "runtime/bin/python3";

    private static string SitePackages => IsWindows
        ? "runtime/Lib/site-packages/"
        : "runtime/lib/python3.12/site-packages/";

    private static string PathDefinitionFile => IsWindows
        ? "runtime/python312._pth"
        : "runtime/python312._pth";

    public static IReadOnlyList<string> Check(IReadOnlyList<string> archives)
    {
        var issues = new List<string>();

        foreach (var archive in archives)
        {
            if (!Path.GetFileName(archive).StartsWith(ArchivePrefix, StringComparison.Ordinal))
            {
                continue;
            }

            issues.AddRange(CheckArchive(archive));
        }

        return issues;
    }

    private static IReadOnlyList<string> CheckArchive(string archivePath)
    {
        var issues = new List<string>();

        if (!File.Exists(archivePath))
        {
            // Le contrôle de charge utile signale déjà l'absence ; la sonde ne
            // double pas le message, elle vérifie le contenu quand il existe.
            return issues;
        }

        string[] entries;
        try
        {
            using var archive = ZipFile.OpenRead(archivePath);
            entries = archive.Entries.Select(entry => entry.FullName.Replace('\\', '/')).ToArray();
        }
        catch (InvalidDataException)
        {
            issues.Add($"ECHOS : archive illisible ({Path.GetFileName(archivePath)})");
            return issues;
        }
        catch (IOException exception)
        {
            issues.Add($"ECHOS : archive illisible ({Path.GetFileName(archivePath)}) : {exception.Message}");
            return issues;
        }

        if (!entries.Contains(InterpreterPath, StringComparer.Ordinal))
        {
            issues.Add($"ECHOS : interpréteur embarqué absent ({InterpreterPath})");
        }

        var pathFile = entries.FirstOrDefault(entry =>
            string.Equals(entry, PathDefinitionFile, StringComparison.Ordinal));
        if (pathFile is null)
        {
            issues.Add($"ECHOS : définition de chemins absente ({PathDefinitionFile})");
        }

        foreach (var module in RequiredModules)
        {
            var expected = $"{SitePackages}{module}/__init__.py";
            if (!entries.Contains(expected, StringComparer.Ordinal))
            {
                issues.Add($"ECHOS : dépendance embarquée absente ({module})");
            }
        }

        if (!entries.Any(entry => entry.StartsWith(RuntimeRoot, StringComparison.Ordinal)))
        {
            issues.Add("ECHOS : la distribution ne contient aucun interpréteur embarqué");
        }

        return issues;
    }
}
