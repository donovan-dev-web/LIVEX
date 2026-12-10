// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Définition déclarative d'une campagne.

using System.Text.Json;
using Launcher.Protocol;

namespace Launcher.Domain.Model;

/// <summary>
/// Définition déclarative d'une campagne. Complète et autosuffisante :
/// le fichier suffit à rejouer la campagne, sans le Launcher, si le moteur est disponible.
/// </summary>
public sealed class ExperimentDefinition : ISchemaVersioned
{
    /// <summary>Version de schéma.</summary>
    public int Schema { get; set; } = PackageConstants.SchemaVersion;

    /// <summary>Identifiant stable de la campagne (ex. « EXP-2026-001 »).</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Libellé affichable.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Profil d'exécution.</summary>
    public string Profile { get; set; } = WellKnownProfiles.Analyse;

    /// <summary>Surcouche JSON partielle incluse dans la définition et rejouable.</summary>
    public JsonElement? Config { get; set; }

    /// <summary>Identifiant de la simulation à charger par le moteur.</summary>
    public string Simulation { get; set; } = string.Empty;

    /// <summary>Nombre de runs.</summary>
    public int RunCount { get; set; }

    /// <summary>Horizon de ticks par run.</summary>
    public long Ticks { get; set; }

    /// <summary>
    /// Vitesse d'exécution transmise au moteur (ticks par seconde) : 10 pour un run
    /// regardable en direct, 1000 pour l'exécution batch la plus rapide. Archivée
    /// dans le paquet (config.resolved.json) — le run atteste de sa cadence réelle.
    /// </summary>
    public int TicksPerSecond { get; set; } = 1_000;

    /// <summary>Nombre d'agents initiaux demandé au moteur.</summary>
    public int AgentCount { get; set; } = 50;

    /// <summary>Stratégie de graines. Le Launcher n'invente jamais de graine.</summary>
    public SeedStrategy SeedStrategy { get; set; } = SeedStrategy.Derived;

    /// <summary>Graine de base.</summary>
    public long BaseSeed { get; set; }

    /// <summary>Graines explicites, si la stratégie le prévoit.</summary>
    public List<long>? ExplicitSeeds { get; set; }

    /// <summary>Politique d'échec.</summary>
    public FailurePolicy FailurePolicy { get; set; } = FailurePolicy.Continue;

    /// <summary>Nombre maximal de tentatives par run, pour la politique retry.</summary>
    public int MaxRetries { get; set; } = 1;

    /// <summary>Note libre de l'utilisateur.</summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Monde PRISM engagé dans la campagne, nul si la campagne ne joue pas de monde
    /// (analyse SYNE seule). Archivé dans <c>world.json</c> : deux campagnes de même
    /// définition ne sont reproductibles que si le monde qu'elles ont observé est identifié.
    /// </summary>
    public ExperimentWorld? World { get; set; }

    /// <summary>Valide la définition : refuse tout champ incohérent avant création du paquet.</summary>
    public IReadOnlyList<string> Validate()
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(Id))
        {
            problems.Add("identifiant de campagne manquant");
        }

        if (RunCount <= 0)
        {
            problems.Add("nombre de runs doit être strictement positif");
        }
        else if (RunCount > 65535)
        {
            problems.Add("nombre de runs au-delà de la limite du format (65 535, RUN-nnnn sur quatre chiffres)");
        }

        if (Ticks <= 0)
        {
            problems.Add("horizon de ticks doit être strictement positif");
        }

        if (TicksPerSecond <= 0 || TicksPerSecond > 100_000)
        {
            problems.Add("ticks par seconde doit être dans [1, 100000] (10 = direct, 1000 = batch)");
        }

        if (AgentCount < 0)
        {
            problems.Add("nombre d'agents doit être positif ou nul");
        }

        if (string.IsNullOrWhiteSpace(Simulation))
        {
            problems.Add("identifiant de simulation manquant");
        }

        if (Config is { } config)
        {
            if (config.ValueKind != JsonValueKind.Object)
            {
                problems.Add("config doit être un objet JSON de surcouche");
            }
            else
            {
                foreach (string section in new[] { "agents", "simulation" })
                {
                    if (config.TryGetProperty(section, out JsonElement value) &&
                        value.ValueKind != JsonValueKind.Object)
                    {
                        problems.Add($"config.{section} doit être un objet JSON");
                    }
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(Id)
            && (Id.Length > 128
                || !char.IsAsciiLetterOrDigit(Id[0])
                || Id.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not '.' and not '_' and not '-')))
        {
            problems.Add("identifiant de campagne invalide (lettres, chiffres, point, tiret ou souligné uniquement)");
        }

        if (SeedStrategy is SeedStrategy.Explicit or SeedStrategy.Random
            && (ExplicitSeeds is null || ExplicitSeeds.Count < RunCount))
        {
            problems.Add(SeedStrategy == SeedStrategy.Explicit
                ? "stratégie « explicit » : la liste de graines doit couvrir tous les runs"
                : "stratégie « random » : les graines tirées doivent être enregistrées et couvrir tous les runs (DATA_FLOW.md §4.3)");
        }

        if (FailurePolicy == FailurePolicy.Retry && MaxRetries < 1)
        {
            problems.Add("politique « retry » : maxRetries doit être au moins 1");
        }

        if (World is not null)
        {
            // L'empreinte est recopiée du host PRISM, jamais recalculée par le Launcher :
            // on n'exige donc que sa forme, pas sa provenance — une empreinte vide ferait
            // de world.json un fichier décoratif qui n'identifie aucun monde.
            if (string.IsNullOrWhiteSpace(World.ContentHash))
            {
                problems.Add("monde PRISM : contentHash manquant (le paquet doit identifier le monde engagé)");
            }
            else if (World.ContentHash.Length is < 16 or > 128 || !World.ContentHash.All(Uri.IsHexDigit))
            {
                problems.Add("monde PRISM : contentHash doit être une empreinte hexadécimale de 16 à 128 caractères");
            }

            if (!string.IsNullOrWhiteSpace(World.PackVersion) && string.IsNullOrWhiteSpace(World.PackId))
            {
                problems.Add("monde PRISM : version de pack déclarée sans identifiant de pack");
            }

            if (World.Seed < 0)
            {
                problems.Add("monde PRISM : la graine doit être positive ou nulle");
            }

            if (!Enum.IsDefined(World.SeedStrategy))
            {
                problems.Add("monde PRISM : stratégie de graine inconnue");
            }
            else if (World.SeedStrategy == PrismWorldSeedStrategy.Derived
                && RunCount > 0
                && World.Seed > long.MaxValue - (RunCount - 1L))
            {
                problems.Add("monde PRISM : la dérivation des graines dépasse la limite des entiers 64 bits");
            }
        }

        return problems;
    }

    /// <summary>Dérive la graine du run donné (indexé à partir de 0).</summary>
    public long SeedFor(int runNumber) => SeedDeriver.Derive(SeedStrategy, BaseSeed, runNumber, ExplicitSeeds);
}

/// <summary>
/// Monde PRISM engagé par une campagne : l'empreinte de contenu qui l'identifie, sa
/// graine et, si la campagne en dépend, le pack de contenu employé.
/// </summary>
public sealed class ExperimentWorld
{
    /// <summary>Empreinte du contenu de monde publiée par le host PRISM.</summary>
    public string ContentHash { get; set; } = string.Empty;

    /// <summary>Graine du monde.</summary>
    public long Seed { get; set; }

    /// <summary>Politique de graine PRISM : fixe par campagne ou baseSeed + index de run.</summary>
    public PrismWorldSeedStrategy SeedStrategy { get; set; } = PrismWorldSeedStrategy.Fixed;

    /// <summary>Identifiant du pack de contenu, s'il est déclaré.</summary>
    public string? PackId { get; set; }

    /// <summary>Version du pack de contenu, si elle est déclarée.</summary>
    public string? PackVersion { get; set; }

    /// <summary>Résout la graine PRISM du run (indexé à partir de zéro).</summary>
    public long SeedForRun(int runNumber)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(runNumber);
        return SeedStrategy switch
        {
            PrismWorldSeedStrategy.Fixed => Seed,
            PrismWorldSeedStrategy.Derived => checked(Seed + runNumber),
            _ => throw new InvalidOperationException($"Stratégie de graine PRISM inconnue : {SeedStrategy}."),
        };
    }
}

/// <summary>Stratégie de dérivation des graines indépendantes du monde PRISM.</summary>
public enum PrismWorldSeedStrategy
{
    /// <summary>Le même monde est rejoué pour chaque run.</summary>
    Fixed,
    /// <summary>La graine du run est la graine de base plus son index à partir de zéro.</summary>
    Derived,
}

/// <summary>Statuts d'exécution d'une campagne.</summary>
public static class ExperimentStates
{
    /// <summary>Créée, aucun run lancé.</summary>
    public const string Planifiee = "Planifiee";
    /// <summary>Runs en cours d'exécution.</summary>
    public const string EnCours = "EnCours";
    /// <summary>Interrompue : paquet récupérable, reprise possible.</summary>
    public const string Interrompue = "Interrompue";
    /// <summary>Terminée : paquet scellé.</summary>
    public const string Terminee = "Terminee";
    /// <summary>Annulée par l'utilisateur : paquet scellé documentant l'interruption.</summary>
    public const string Annulee = "Annulee";
}
