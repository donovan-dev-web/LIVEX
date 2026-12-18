// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Stockage des brouillons de plan de run dans l'espace de travail (hors dossiers de run).

using System.Globalization;
using System.Text;

namespace Launcher.Application.RunLibrary;

/// <summary>Brouillon de plan présent dans le dossier de l'espace de travail.</summary>
public sealed record RunPlanDraftInfo(
    string Name,
    string FilePath,
    DateTimeOffset? SavedAtUtc,
    bool Readable,
    string? Cause);

/// <summary>
/// Stockage des plans de run : <c>&lt;espace de travail&gt;/plans/&lt;nom-assaini&gt;.runplan.json</c>.
/// Le dossier est distinct de <c>&lt;espace de travail&gt;/runs</c> : un brouillon
/// n'écrit jamais dans le dossier d'un run existant.
/// </summary>
public sealed class RunPlanDraftStore
{
    public const string PlansFolderName = "plans";
    public const string FileExtension = ".runplan.json";

    public RunPlanDraftStore(string workspaceRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceRoot);
        WorkspaceRoot = Path.GetFullPath(workspaceRoot);
        PlansRoot = Path.Combine(WorkspaceRoot, PlansFolderName);
    }

    public string WorkspaceRoot { get; }

    /// <summary>Dossier des brouillons de plan.</summary>
    public string PlansRoot { get; }

    /// <summary>Chemin de fichier clair pour un nom de plan (sans date ni aléa), toujours dans le dossier des plans.</summary>
    public string PathFor(string planName)
    {
        string slug = Slugify(planName);
        string path = Path.Combine(PlansRoot, slug + FileExtension);
        if (!IsWithinPlansRoot(path))
        {
            throw new InvalidOperationException("chemin de plan hors du dossier des plans");
        }

        return path;
    }

    /// <summary>Vrai si le chemin, une fois résolu, reste dans le dossier des plans.</summary>
    public bool IsWithinPlansRoot(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        string root = Path.GetFullPath(PlansRoot);
        string candidate = Path.GetFullPath(path);
        StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        string rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
        return candidate.StartsWith(rootWithSeparator, comparison);
    }

    /// <summary>Enregistre le plan sous son nom courant. Un même nom remplace le brouillon précédent.</summary>
    public RunPlanDraftInfo Save(RunPlanDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        string path = PathFor(draft.Plan.Identity.Name);
        if (!IsWithinPlansRoot(path))
        {
            throw new InvalidOperationException("écriture refusée hors du dossier des plans");
        }

        draft.SaveToFile(path);
        return Describe(path);
    }

    /// <summary>Charge un brouillon depuis son chemin, uniquement dans le dossier des plans.</summary>
    public RunPlanDraft Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!IsWithinPlansRoot(path))
        {
            throw new InvalidDataException($"chemin hors du dossier des plans : {path}");
        }

        return RunPlanDraft.LoadFromFile(Path.GetFullPath(path));
    }

    /// <summary>Liste les brouillons présents, du plus récent au plus ancien. Un fichier illisible reste listé avec sa cause.</summary>
    public IReadOnlyList<RunPlanDraftInfo> ListDrafts()
    {
        if (!Directory.Exists(PlansRoot))
        {
            return [];
        }

        var drafts = new List<RunPlanDraftInfo>();
        IEnumerable<string> files;
        try
        {
            files = Directory.EnumerateFiles(PlansRoot, "*" + FileExtension, SearchOption.TopDirectoryOnly);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }

        foreach (string file in files)
        {
            drafts.Add(Describe(file));
        }

        return drafts
            .OrderByDescending(draft => draft.SavedAtUtc ?? DateTimeOffset.MinValue)
            .ThenBy(draft => draft.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static RunPlanDraftInfo Describe(string path)
    {
        DateTimeOffset? savedAt = null;
        try
        {
            savedAt = new DateTimeOffset(File.GetLastWriteTimeUtc(path), TimeSpan.Zero);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            savedAt = null;
        }

        string fallbackName = Path.GetFileName(path);
        if (fallbackName.EndsWith(FileExtension, StringComparison.OrdinalIgnoreCase))
        {
            fallbackName = fallbackName[..^FileExtension.Length];
        }

        try
        {
            RunPlanDraft draft = RunPlanDraft.LoadFromFile(path);
            string name = string.IsNullOrWhiteSpace(draft.Plan.Identity.Name) ? fallbackName : draft.Plan.Identity.Name;
            return new RunPlanDraftInfo(name, path, savedAt, true, null);
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or System.Text.Json.JsonException
            or InvalidDataException)
        {
            return new RunPlanDraftInfo(fallbackName, path, savedAt, false, $"brouillon illisible : {exception.Message}");
        }
    }

    /// <summary>Nom de fichier sûr : minuscules, lettres/chiffres, tirets ; vide -> « plan ».</summary>
    public static string Slugify(string? name)
    {
        string source = (name ?? string.Empty).Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(source.Length);
        bool separator = false;
        foreach (char character in source)
        {
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                if (separator && builder.Length > 0)
                {
                    builder.Append('-');
                }

                builder.Append(char.ToLowerInvariant(character));
                separator = false;
            }
            else
            {
                separator = true;
            }
        }

        string slug = builder.ToString().Trim('-');
        if (slug.Length == 0)
        {
            return "plan";
        }

        return slug.Length > 96 ? slug[..96].TrimEnd('-') : slug;
    }
}
