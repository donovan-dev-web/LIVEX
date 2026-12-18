// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Validation nommée d'une surcouche de configuration, sans démarrer de simulation.

using System.Text.Json;
using System.Text.RegularExpressions;

namespace Simulation.Core.Configuration;

/// <summary>
/// Résultat de la validation d'une surcouche JSON : les options résolues (si le
/// JSON a pu être lu) et la liste des erreurs nommées par champ.
/// </summary>
public sealed record ConfigValidationResult(
    SimulationOptions? Options,
    IReadOnlyList<string> Errors)
{
    /// <summary>Vrai si la configuration est valide (aucune erreur).</summary>
    public bool IsValid => Errors.Count == 0;
}

/// <summary>
/// Valide une surcouche de configuration JSON sur un profil de base, en
/// nommant chaque erreur par son champ : clé inconnue, type faux, JSON mal formé,
/// borne hors plage (règles de <see cref="SimulationOptionsValidator"/>).
/// </summary>
public static class ConfigValidation
{
    private static readonly Regex QuotedToken = new("'([^']+)'", RegexOptions.CultureInvariant);

    /// <summary>
    /// Fusionne <paramref name="overlayJson"/> sur <paramref name="baseOptions"/>
    /// puis valide le résultat. Ne lève jamais pour une erreur de configuration :
    /// les erreurs sont rendues dans <see cref="ConfigValidationResult.Errors"/>.
    /// </summary>
    public static ConfigValidationResult ValidateOverlay(SimulationOptions baseOptions, string overlayJson)
    {
        ArgumentNullException.ThrowIfNull(baseOptions);

        var errors = new List<string>();
        SimulationOptions? options = null;
        if (string.IsNullOrWhiteSpace(overlayJson))
        {
            errors.Add("config : contenu JSON vide.");
            return new ConfigValidationResult(null, errors);
        }

        try
        {
            options = ConfigLoader.MergeJson(baseOptions, overlayJson);
        }
        catch (InvalidDataException exception)
        {
            errors.Add($"config : {exception.Message}");
            return new ConfigValidationResult(null, errors);
        }
        catch (JsonException exception)
        {
            errors.Add(DescribeJsonError(exception));
            return new ConfigValidationResult(null, errors);
        }

        errors.AddRange(SimulationOptionsValidator.Validate(options));
        return new ConfigValidationResult(options, errors);
    }

    /// <summary>
    /// Traduit une erreur JSON de System.Text.Json en erreur nommée par champ, sans
    /// dépendre de la culture. Une clé inconnue est rapportée avec son nom, pas
    /// seulement le chemin de l'objet parent.
    /// </summary>
    public static string DescribeJsonError(JsonException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        string field = NormalizePath(exception.Path);
        string message = exception.Message ?? string.Empty;
        if (message.Contains("could not be mapped", StringComparison.OrdinalIgnoreCase)
            || message.Contains("not a valid property", StringComparison.OrdinalIgnoreCase)
            || message.Contains("cannot be mapped", StringComparison.OrdinalIgnoreCase)
            || message.Contains("invalid property", StringComparison.OrdinalIgnoreCase))
        {
            Match match = QuotedToken.Match(message);
            if (match.Success)
            {
                field = string.IsNullOrEmpty(field)
                    ? match.Groups[1].Value
                    : $"{field}.{match.Groups[1].Value}";
            }

            return $"{field} : clé inconnue.";
        }

        if (message.StartsWith("The JSON value could not be converted", StringComparison.OrdinalIgnoreCase))
        {
            return $"{field} : type invalide ({message}).";
        }

        return $"{field} : JSON invalide ({message}).";
    }

    private static string NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || path == "$")
        {
            return "config";
        }

        string normalized = path.StartsWith("$.", StringComparison.Ordinal)
            ? path[2..]
            : path.TrimStart('$', '.');
        return string.IsNullOrWhiteSpace(normalized) ? "config" : normalized;
    }
}
