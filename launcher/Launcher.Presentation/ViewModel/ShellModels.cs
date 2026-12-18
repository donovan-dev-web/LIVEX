// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Modèles partagés entre la coquille, la façade d'orchestration et la fenêtre d'analyse.

namespace Launcher.Presentation.ViewModel;

/// <summary>Entrée du lecteur de documentation.</summary>
public sealed record DocumentationItemViewModel(string RelativePath, string Title);

/// <summary>
/// Résultat du démarrage d'une session PRISM : les points d'accès exposés par l'hôte
/// (API de contrôle HTTP + diffusion WebSocket). `Error` non nul si le démarrage a échoué ;
/// les URLs sont alors absentes.
/// </summary>
public sealed record PrismEngineStart(string? Error, string? ComponentId, string? ControlUrl, string? ObserveUrl);

/// <summary>Une ligne de composant de la pile (barre du bas, Panneau Système).</summary>
public sealed class ComponentRowViewModel : ObservableObject
{
    private string _stateLabel = string.Empty;
    private string _cause = string.Empty;
    private int? _processId;

    /// <summary>Identifiant de type (« syne », « echos », « prism »).</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Identifiant réel du processus contrôlé.</summary>
    public string RuntimeComponentId { get; init; } = string.Empty;

    /// <summary>Identifiant d'instance en cours, null si le composant n'est pas démarré ; ouvre la console.</summary>
    public string? InstanceId { get; init; }

    /// <summary>Vrai si une console peut être ouverte : il faut une instance vivante.</summary>
    public bool CanOpenConsole => !string.IsNullOrEmpty(InstanceId);

    /// <summary>Nom affichable du composant.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Version déclarée.</summary>
    public string Version { get; init; } = string.Empty;

    /// <summary>Sous-titre de la carte, selon le composant.</summary>
    public string Subtitle { get; init; } = string.Empty;

    /// <summary>Technologie affichée sur la carte.</summary>
    public string Technology { get; init; } = string.Empty;

    /// <summary>Description de la carte, deux lignes.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>Couleur d'accent du composant.</summary>
    public string Accent { get; init; } = "#9aa0aa";

    /// <summary>Vrai si une installation détectée et son manifeste permettent un démarrage.</summary>
    public bool IsAvailable { get; init; }

    /// <summary>Actions permises selon la disponibilité et l'état courant.</summary>
    public bool CanStart => IsAvailable && !IsRunning;
    public bool CanStop => IsRunning;

    /// <summary>Le bouton bascule démarrer/arrêter est actif si l'une des deux actions est permise.</summary>
    public bool CanToggle => CanStart || CanStop;

    /// <summary>Libellé français de l'état, jamais la couleur seule.</summary>
    public string StateLabel { get => _stateLabel; private set => SetProperty(ref _stateLabel, value); }

    /// <summary>Cause principale, obligatoire sur un état autre qu'Inactif.</summary>
    public string Cause { get => _cause; private set => SetProperty(ref _cause, value); }

    /// <summary>PID du processus, masqué si arrêté.</summary>
    public int? ProcessId { get => _processId; private set => SetProperty(ref _processId, value); }

    /// <summary>Vrai si le composant est considéré démarré (Actif, Prêt, Démarrage, Suspendu).</summary>
    public bool IsRunning { get; private set; }

    /// <summary>Couleur d'état : vert actif, bleu démarrage, rouge défaillant, gris arrêté.</summary>
    public string StateColor { get; private set; } = "#9da6b0";

    /// <summary>Libellé du bouton principal : « Arrêter » si démarré, « Démarrer » sinon.</summary>
    public string ToggleLabel => IsRunning ? "Arrêter" : "Démarrer";

    /// <summary>Met à jour l'état affiché et recalcule les dérivés.</summary>
    public void Update(string stateLabel, string cause, int? processId)
    {
        StateLabel = stateLabel;
        Cause = cause;
        ProcessId = processId;
        IsRunning = stateLabel is "Actif" or "Prêt" or "Démarrage" or "Suspendu";
        StateColor = stateLabel switch
        {
            "Actif" or "Prêt" => "#2ecc71",
            "Démarrage" => "#2d9bf0",
            "Défaillant" => "#e05252",
            _ => "#9da6b0",
        };
        OnPropertyChanged(nameof(ToggleLabel));
        OnPropertyChanged(nameof(IsRunning));
        OnPropertyChanged(nameof(CanStart));
        OnPropertyChanged(nameof(CanStop));
        OnPropertyChanged(nameof(CanToggle));
        OnPropertyChanged(nameof(StateColor));
    }
}

/// <summary>Une entrée du journal de session affichée dans le Panneau Système.</summary>
public sealed class LogEntryViewModel : ObservableObject
{
    private string _level = "Info";
    private string _message = string.Empty;
    private string _timestamp = string.Empty;

    /// <summary>Niveau : Info, Warn, Error.</summary>
    public string Level { get => _level; init => _level = value; }

    /// <summary>Message lisible.</summary>
    public string Message { get => _message; init => _message = value; }

    /// <summary>Horodatage affiché, localisé.</summary>
    public string Timestamp { get => _timestamp; init => _timestamp = value; }

    /// <summary>Réécrit la ligne sur place, pour ne pas remplacer l'élément dans la liste.</summary>
    public void Update(LogEntryViewModel source)
    {
        if (_level != source.Level)
        {
            _level = source.Level;
            OnPropertyChanged(nameof(Level));
            OnPropertyChanged(nameof(LevelColor));
        }

        if (_message != source.Message)
        {
            _message = source.Message;
            OnPropertyChanged(nameof(Message));
        }

        if (_timestamp != source.Timestamp)
        {
            _timestamp = source.Timestamp;
            OnPropertyChanged(nameof(Timestamp));
        }
    }

    /// <summary>Couleur du niveau : bleu INFO, ambre WARN, rouge ERROR.</summary>
    public string LevelColor => Level switch
    {
        "Warn" => "#f0a05a",
        "Error" => "#e05252",
        _ => "#2d9bf0",
    };
}
