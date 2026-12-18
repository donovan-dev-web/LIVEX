// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Fenêtre « Plan de run » (lot 5) : héberge la vue modèle, sans logique métier.

using Avalonia.Controls;
using Launcher.Application.RunLibrary;
using Launcher.Presentation.ViewModel;

namespace Launcher.App.Views;

/// <summary>Fenêtre d'édition d'un plan de run, branchée sur <see cref="RunPlanWindowViewModel"/>.</summary>
public sealed partial class RunPlanWindow : Window
{
    private RunPlanWindowViewModel? _viewModel;

    /// <summary>Constructeur requis par le chargement XAML et les concepteurs.</summary>
    public RunPlanWindow()
        : this(new RunPlanWindowViewModel(new RunPlanDraftStore(
            Path.Combine(Path.GetTempPath(), "livex-launcher-designer", "workspace"))))
    {
    }

    /// <summary>Initialise la fenêtre sur sa vue modèle.</summary>
    public RunPlanWindow(RunPlanWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = _viewModel = viewModel;
        viewModel.RequestClose += OnRequestClose;
        Closed += (_, _) =>
        {
            if (_viewModel is not null)
            {
                _viewModel.RequestClose -= OnRequestClose;
            }
        };
    }

    private void OnRequestClose(object? sender, EventArgs e)
    {
        Close();
    }
}
