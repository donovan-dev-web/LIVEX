// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Ports sortants de la couche application (l'application dépend du domaine).

using Launcher.Domain;
using System.Text.Json;
using Launcher.Domain.Model;
using Launcher.Protocol.Model;

namespace Launcher.Application;

/// <summary>Ports sortants de la couche application (l'application dépend du domaine).</summary>
public interface IPackageService
{
    /// <summary>Crée le paquet d'une campagne et renvoie son chemin.</summary>
    string Create(ExperimentDefinition experiment);

    /// <summary>Clôture un run dans le paquet selon la séquence normative.</summary>
    void CompleteRun(string packagePath, RunCompletion completion);

    /// <summary>Scelle le paquet d'une campagne.</summary>
    string Seal(string packagePath);

    /// <summary>Marque le paquet comme récupérable après interruption.</summary>
    void MarkRecoverable(string packagePath);

    /// <summary>Écrit le rapport d'émergence et les fichiers d'analyse agrégée (canal 3 — restitution).</summary>
    void WriteAnalysisReport(string packagePath, string emergenceReport, IReadOnlyDictionary<string, byte[]> aggregateFiles);

    /// <summary>Enregistre les versions des composants engagés dans le manifeste.</summary>
    void RegisterComponents(string packagePath, IReadOnlyList<Protocol.Model.JsonComponentRef> components);

    /// <summary>Lit l'état du paquet et son index des runs.</summary>
    (string State, RunIndex Index) ReadState(string packagePath);
}

/// <summary>Résultat d'un run exécuté par le moteur.</summary>
public sealed record RunResult(
    string RunId,
    long Seed,
    string Status,
    int Attempt,
    string? Cause,
    IReadOnlyDictionary<string, RunDataFile> DataFiles,
    IReadOnlyList<(string Name, byte[] Content)> LogFiles,
    long TicksReached,
    TimeSpan Duration,
    int ExitCode = 0,
    DateTimeOffset? StartedAt = null,
    DateTimeOffset? EndedAt = null,
    IReadOnlyList<Protocol.Model.JsonComponentRef>? ComponentVersions = null);

/// <summary>Éléments écrits dans le paquet à la clôture d'un run.</summary>
public sealed class RunCompletion
{
    /// <summary>Identifiant du run (RUN-nnnn).</summary>
    public string RunId { get; init; } = string.Empty;

    /// <summary>Entrée d'index à enregistrer (source de reprise).</summary>
    public RunIndexEntry IndexEntry { get; init; } = new();

    /// <summary>Contenu de run.json.</summary>
    public string RunJson { get; init; } = string.Empty;

    /// <summary>Contenu de config.resolved.json.</summary>
    public string ConfigResolvedJson { get; init; } = string.Empty;

    /// <summary>Fichiers de données du run, collectés depuis les composants.
    /// Source fichier (jamais chargée en mémoire) : un <c>stream.jsonl</c> dépasse
    /// les 2 Gio d'un <c>byte[]</c> — voir <see cref="RunDataFile"/>.</summary>
    public IReadOnlyDictionary<string, RunDataFile> DataFiles { get; init; } = new Dictionary<string, RunDataFile>();

    /// <summary>Journaux corrélés au run.</summary>
    public IReadOnlyList<(string Name, byte[] Content)> LogFiles { get; init; } = Array.Empty<(string, byte[])>();

    /// <summary>Événement de journal à ajouter au paquet.</summary>
    public RunJournalEvent? CompletionEvent { get; set; }

    /// <summary>Analyse individuelle d'ECHOS pour ce run, écrite sous analysis/individual/.</summary>
    public IReadOnlyDictionary<string, byte[]> AnalysisFiles { get; init; } = new Dictionary<string, byte[]>();

    /// <summary>Versions des composants engagés, lues de leurs manifestes.</summary>
    public IReadOnlyList<Protocol.Model.JsonComponentRef> ComponentVersions { get; init; } = Array.Empty<Protocol.Model.JsonComponentRef>();
}

/// <summary>Exécution d'un run par le moteur (pilotage SYNE, réel ou stub).</summary>
public interface IRunExecutor
{
    /// <summary>
    /// Avancement du run en cours, émis tant qu'il tourne. Sans
    /// abonné, l'exécution est identique : la progression est une commodité d'affichage.
    /// </summary>
    event EventHandler<RunTickProgress>? TickProgress;

    /// <summary>Exécute un run et renvoie son résultat normalisé.</summary>
    Task<RunResult> ExecuteAsync(RunSpec spec, CancellationToken cancellationToken);
}

/// <summary>Spécification d'exécution d'un run, résolue par l'application.</summary>
public sealed class RunSpec
{
    /// <summary>Identifiant de campagne.</summary>
    public string ExperimentId { get; init; } = string.Empty;

    /// <summary>Identifiant du run (RUN-nnnn).</summary>
    public string RunId { get; init; } = string.Empty;

    /// <summary>Graine dérivée du run.</summary>
    public long Seed { get; init; }

    /// <summary>Horizon de ticks.</summary>
    public long Ticks { get; init; }

    /// <summary>
    /// Vitesse d'exécution demandée au moteur (ticks par seconde). 0 = valeur non
    /// spécifiée : le profil moteur applique son plancher batch
    /// (<c>RunEngineProfile.BatchTicksPerSecond</c>). Une valeur basse (10) rend le
    /// run regardable en direct, une valeur haute (1000) l'exécute au plus vite.
    /// </summary>
    public int TicksPerSecond { get; init; }

    /// <summary>Nombre d'agents initiaux demandé au moteur.</summary>
    public int AgentCount { get; init; } = 50;

    /// <summary>Identifiant de la simulation à charger.</summary>
    public string Simulation { get; init; } = string.Empty;

    /// <summary>Surcouche de configuration incluse dans la définition de campagne.</summary>
    public JsonElement? Config { get; init; }

    /// <summary>Monde PRISM engagé pour ce run, si la campagne est couplée.</summary>
    public ExperimentWorld? World { get; init; }

    /// <summary>Graine PRISM résolue pour ce run, distincte de la graine de base de la campagne.</summary>
    public long? PrismWorldSeed { get; init; }

    /// <summary>Numéro de tentative (politique retry).</summary>
    public int Attempt { get; init; } = 1;

    /// <summary>Répertoire de travail du run, où le composant écrit ses sorties.</summary>
    public string WorkDirectory { get; init; } = string.Empty;

    /// <summary>Jeton de session, transmis par variable d'environnement.</summary>
    public string SessionToken { get; init; } = string.Empty;
}

/// <summary>Demande d'analyse à ECHOS (le Launcher demande, ECHOS produit).</summary>
public interface IAnalysisService
{
    /// <summary>Demande l'analyse d'un run. Renvoie les fichiers produits.</summary>
    Task<IReadOnlyDictionary<string, byte[]>> AnalyzeRunAsync(RunResult run, string experimentId, CancellationToken cancellationToken);

    /// <summary>
    /// Collecte les données brutes supplémentaires produites par l'analyste.
    /// Les fichiers peuvent rester sur disque afin de ne pas charger un flux volumineux
    /// en mémoire.
    /// </summary>
    Task<IReadOnlyDictionary<string, RunDataFile>> CollectRunDataFilesAsync(
        RunResult run,
        string experimentId,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, RunDataFile>>(
            new Dictionary<string, RunDataFile>(StringComparer.Ordinal));

    /// <summary>Demande l'analyse agrégée et le rapport d'émergence en fin de campagne.</summary>
    Task<(IReadOnlyDictionary<string, byte[]> AggregateFiles, string? EmergenceReport)> AnalyzeExperimentAsync(
        string experimentId,
        IReadOnlyList<string> runIds,
        CancellationToken cancellationToken);

    /// <summary>
    /// Version du composant d'analyse tel qu'il a répondu, ou <c>null</c> si elle n'est
    /// pas déterminable. Permet au paquet de consigner la version d'ECHOS qui a produit
    /// le rapport (J3), sans la supposer du côté du Launcher.
    /// </summary>
    string? AnalysisComponentVersion => null;
}
