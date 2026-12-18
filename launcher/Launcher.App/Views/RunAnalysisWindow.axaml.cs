// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Fenêtre d'analyse intégrée d'un run archivé (lot 8) : héberge la vue modèle, sans logique métier.

using Avalonia.Controls;
using Launcher.Presentation.ViewModel;

namespace Launcher.App.Views;

/// <summary>Fenêtre d'analyse native d'un run archivé, alimentée par le flux et les journaux locaux.</summary>
public sealed partial class RunAnalysisWindow : Window
{
    private readonly RunAnalysisViewModel? _viewModel;

    /// <summary>Constructeur requis par le chargement XAML et les concepteurs.</summary>
    public RunAnalysisWindow()
    {
        InitializeComponent();
    }

    /// <summary>Initialise la fenêtre sur sa vue modèle et déclenche la lecture à l'ouverture.</summary>
    public RunAnalysisWindow(RunAnalysisViewModel viewModel)
    {
        InitializeComponent();
        DataContext = _viewModel = viewModel;
        Opened += async (_, _) =>
        {
            if (_viewModel is not null)
            {
                await _viewModel.LoadAsync();
            }
        };
    }
}
