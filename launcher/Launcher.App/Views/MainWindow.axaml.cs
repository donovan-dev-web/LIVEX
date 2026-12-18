// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Fenêtre principale de la nouvelle coquille (lot 6) : héberge la vue modèle, sans logique métier.

using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Launcher.Application.RunLibrary;
using Launcher.Presentation.ViewModel;

namespace Launcher.App.Views;

/// <summary>Fenêtre principale : Bibliothèque, fiche Run, tiroir Panneau Système et barre de pile.</summary>
public sealed partial class MainWindow : Window
{
    private LauncherShellViewModel? _shell;
    private RunPlanWindow? _runPlanWindow;
    private RunAnalysisWindow? _analysisWindow;
    private bool _shutdownInProgress;
    private bool _allowClose;

    /// <summary>Initialise la fenêtre. Toute la logique de vue vit dans le ViewModel.</summary>
    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => AttachShell();
        Opened += OnOpened;
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        if (_shell is not null)
        {
            try
            {
                await _shell.InitializeAsync();
            }
            catch (Exception exception)
            {
                _shell.SetStatusMessage($"Initialisation incomplète : {exception.Message}");
            }
        }
    }

    private void AttachShell()
    {
        if (_shell is not null)
        {
            _shell.NewRunRequested -= OnNewRunRequested;
            _shell.ResumeRequested -= OnResumeRequested;
            _shell.OpenFolderRequested -= OnOpenFolderRequested;
            _shell.AnalysisRequested -= OnAnalysisRequested;
        }

        _shell = DataContext as LauncherShellViewModel;
        if (_shell is not null)
        {
            _shell.NewRunRequested += OnNewRunRequested;
            _shell.ResumeRequested += OnResumeRequested;
            _shell.OpenFolderRequested += OnOpenFolderRequested;
            _shell.AnalysisRequested += OnAnalysisRequested;
        }
    }

    private void OnNewRunRequested(object? sender, EventArgs e)
    {
        if (_shell is null)
        {
            return;
        }

        var viewModel = new RunPlanWindowViewModel(_shell.DraftStore, launchContext: _shell.LaunchContext);
        OpenPlanWindow(viewModel);
    }

    private void OnResumeRequested(object? sender, ShellResumeRequest request)
    {
        if (_shell is null)
        {
            return;
        }

        if (!RunPlanWindowViewModel.TryForResume(
                _shell.DraftStore,
                request.Origin,
                request.CheckpointId,
                out RunPlanWindowViewModel? viewModel,
                out string? cause,
                _shell.LaunchContext))
        {
            _shell.SetStatusMessage(cause ?? "reprise refusée : plan de reprise illisible ou incomplet");
            return;
        }

        OpenPlanWindow(viewModel!);
    }

    private void OnAnalysisRequested(object? sender, ShellAnalysisRequest request)
    {
        if (_shell is null)
        {
            return;
        }

        if (_analysisWindow is { IsVisible: true })
        {
            _analysisWindow.Close();
        }

        var viewModel = new RunAnalysisViewModel(new RunAnalysisReader(), request.SourcePath, request.RunId, request.RunName);
        var window = new RunAnalysisWindow(viewModel);
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_analysisWindow, window))
            {
                _analysisWindow = null;
            }
        };
        _analysisWindow = window;
        window.Show(this);
    }

    private void OpenPlanWindow(RunPlanWindowViewModel viewModel)
    {
        if (_shell is null)
        {
            return;
        }

        if (_runPlanWindow is { IsVisible: true })
        {
            _runPlanWindow.Activate();
            return;
        }

        var window = new RunPlanWindow(viewModel);
        viewModel.LaunchRequested += OnPlanLaunchRequested;
        window.Closed += (_, _) =>
        {
            viewModel.LaunchRequested -= OnPlanLaunchRequested;
            if (ReferenceEquals(_runPlanWindow, window))
            {
                _runPlanWindow = null;
            }
        };
        _runPlanWindow = window;
        window.Show(this);
    }

    private async void OnPlanLaunchRequested(object? sender, RunPlanLaunchRequest request)
    {
        if (_shell is null)
        {
            return;
        }

        try
        {
            bool accepted = await _shell.AcceptLaunchRequestAsync(request);
            if (accepted)
            {
                _runPlanWindow?.Close();
                return;
            }

            if (sender is RunPlanWindowViewModel viewModel)
            {
                viewModel.SetLaunchOutcome(_shell.StatusMessage);
            }
        }
        catch (Exception exception)
        {
            _shell.SetStatusMessage($"Demande de lancement non enregistrée : {exception.Message}");
            if (sender is RunPlanWindowViewModel viewModel)
            {
                viewModel.SetLaunchOutcome(_shell.StatusMessage);
            }
        }
    }

    private void OnOpenFolderRequested(object? sender, string path)
    {
        try
        {
            if (!Directory.Exists(path))
            {
                _shell?.SetStatusMessage($"Ouverture du dossier impossible : dossier introuvable ({path})");
                return;
            }

            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or InvalidOperationException
            or System.ComponentModel.Win32Exception)
        {
            _shell?.SetStatusMessage($"Ouverture du dossier impossible : {exception.Message}");
        }
    }

    private void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || IsInteractiveTitleBarSource(e.Source))
        {
            return;
        }

        e.Handled = true;
        BeginMoveDrag(e);
    }

    private static bool IsInteractiveTitleBarSource(object? source)
    {
        for (var current = source as Control; current is not null; current = current.GetVisualParent() as Control)
        {
            if (current is Button or ComboBox or TextBox)
            {
                return true;
            }
        }

        return false;
    }

    private void OnResizeHandlePressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed
            || sender is not Control { Tag: string edgeName })
        {
            return;
        }

        if (e.ClickCount == 2 && edgeName == "North")
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            e.Handled = true;
            return;
        }

        if (Enum.TryParse<WindowEdge>(edgeName, out var edge))
        {
            e.Handled = true;
            BeginResizeDrag(edge, e);
        }
    }

    private void OnMinimizeClick(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        if (!_allowClose && _shell is { IsSessionRunning: true })
        {
            // Fermer pendant une session est un arrêt propre : on annule la fermeture,
            // on arrête la session puis on ferme. Aucune confirmation modale.
            e.Cancel = true;
            if (_shutdownInProgress)
            {
                return;
            }

            _shutdownInProgress = true;
            try
            {
                await _shell.ShutdownAsync();
            }
            catch (Exception exception)
            {
                Trace.WriteLine($"arrêt de la session en échec : {exception.Message}");
            }
            finally
            {
                _shutdownInProgress = false;
                _allowClose = true;
                Close();
            }

            return;
        }

        base.OnClosing(e);
    }
}
