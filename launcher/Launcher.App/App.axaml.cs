// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Application Avalonia: composition injectée, fenêtre principale, paquet ouvert par --package.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Launcher.App.Composition;
using Launcher.App.Views;

namespace Launcher.App;

/// <summary>Application Avalonia : composition injectée, fenêtre principale, paquet ouvert par --package.</summary>
public sealed class App : Avalonia.Application
{
    private readonly LauncherComposition _composition;
    private readonly string? _packageToOpen;

    /// <summary>Initialise l'application avec sa composition. Constructeur aussi requis par le designer.</summary>
    public App()
        : this(new LauncherComposition(), null)
    {
    }

    /// <summary>Initialise l'application avec une composition et un paquet à ouvrir (tests, CLI).</summary>
    public App(LauncherComposition composition, string? packageToOpen)
    {
        _composition = composition;
        _packageToOpen = packageToOpen;
    }

    /// <summary>Composition racine.</summary>
    public LauncherComposition Composition => _composition;

    /// <summary>Chemin du paquet passé par --package, s'il y en a un.</summary>
    public string? PackageToOpen => _packageToOpen;

    /// <inheritdoc />
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private async Task RunToggleAsync(Presentation.ViewModel.MainWindowViewModel viewModel, string componentId, bool start)
    {
        try
        {
            var error = await _composition.Facade.ToggleComponentAsync(componentId, start).ConfigureAwait(false);
            if (error is not null)
            {
                _composition.Journal.Warn("ComponentToggle", $"composant {componentId} : {error}");
            }
        }
        catch (Exception exception)
        {
            _composition.Journal.Fail("ComponentToggle", $"composant {componentId} : {exception.Message}");
        }

        await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(viewModel.RefreshFromRegistry);
    }

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Garde-fous d'exécution (G6-06) : une erreur venue d'un fil de pool, d'une tâche
            // abandonnée ou du fil d'interface est journalisée, jamais fatale. Sans eux, la
            // moindre exception d'observation pendant un arrêt fermait la fenêtre et le
            // Launcher avec elle. Un composant qui meurt ne tue ni les autres ni l'interface.
            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
                _composition.Journal.Fail(
                    "Unhandled",
                    args.ExceptionObject is Exception failure
                        ? failure.ToString()
                        : "exception non gérée sans détail");
            TaskScheduler.UnobservedTaskException += (_, args) =>
            {
                args.SetObserved();
                _composition.Journal.Warn("UnobservedTask", args.Exception.GetBaseException().Message);
            };
            Dispatcher.UIThread.UnhandledException += (_, args) =>
            {
                args.Handled = true;
                _composition.Journal.Fail(
                    "UnhandledUi",
                    args.Exception?.ToString() ?? "exception d'interface sans détail");
            };

            var facade = _composition.Facade;
            var viewModel = new Presentation.ViewModel.MainWindowViewModel(facade);
            facade.CampaignProgressChanged += (_, progress) =>
                Dispatcher.UIThread.Post(() => viewModel.UpdateCampaignProgress(progress));

            // Consoles de composant : une fenêtre native par instance supervisée,
            // ouverte automatiquement au démarrage et à la demande depuis les cartes.
            var consoles = new ConsoleWindowHost(_composition.Logs, facade.LogsDirectoryFor);
            facade.ComponentStarted += (_, started) =>
            {
                // Le viewer EST sa fenêtre : ouvrir une console par-dessus masquerait
                // le rendu. Les autres composants gardent leur console.
                if (started.ComponentId == "prism-viewer")
                {
                    return;
                }

                Dispatcher.UIThread.Post(() => consoles.Open(started.InstanceId));
            };
            viewModel.SetConsoleHandler(instanceId => consoles.Open(instanceId));

            // Fenêtre d'analyse native : une seule fenêtre, alimentée par l'API
            // REST d'ECHOS — l'interface web/Electron d'ECHOS a été supprimée.
            var analysis = new AnalysisWindowHost(_composition.EchosTelemetry);
            viewModel.SetAnalysisHandler(analysis.Open);

            // Cycle de vie réel des cartes : l'erreur éventuelle
            // est journalisée puis rafraîchie, jamais masquée. Le rafraîchissement revient
            // toujours sur le fil d'interface (Avalonia : collections liées non thread-safe).
            viewModel.SetLifecycleHandler((componentId, start) =>
            {
                _ = RunToggleAsync(viewModel, componentId, start);
            });

            // Profil sélectionné (G7) : démarrage dans l'ordre de résolution,
            // arrêt en ordre inverse strict. Chaque erreur est journalisée, jamais masquée.
            viewModel.SetProfileLifecycleHandler(async (order, start) =>
            {
                try
                {
                    foreach (var componentId in order)
                    {
                        var error = await facade.ToggleComponentAsync(componentId, start).ConfigureAwait(false);
                        if (error is not null)
                        {
                            _composition.Journal.Warn("ProfileToggle",
                                $"profil {viewModel.SelectedProfile} : {componentId} : {error}");
                        }
                    }
                }
                catch (Exception exception)
                {
                    _composition.Journal.Fail("ProfileToggle",
                        $"profil {viewModel.SelectedProfile} : {exception.Message}");
                }

                await Dispatcher.UIThread.InvokeAsync(viewModel.RefreshFromRegistry);
            });

            desktop.MainWindow = new MainWindow
            {
                DataContext = viewModel,
            };

            // Une console ouverte ne doit pas prolonger la vie de l'application après la
            // fermeture de la fenêtre principale.
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;

            viewModel.RefreshFromRegistry();
            viewModel.RefreshExperiences();

            // Échantillonnage périodique : état, ressources, journaux.
            var sampler = new DispatcherTimer(TimeSpan.FromMilliseconds(800), DispatcherPriority.Background,
                (_, _) => viewModel.RefreshFromRegistry());
            sampler.Start();

            // --package : le paquet est ouvert en lecture au démarrage
            // paquet scellé consultable, paquet vivant avec avertissement).
            if (_packageToOpen is not null)
            {
                viewModel.OpenPackage(_packageToOpen);
            }

            // La surface HTTP et les processus lancés sont libérés à la fermeture.
            desktop.ShutdownRequested += (_, _) =>
            {
                // La fermeture libère ce qu'elle peut : un échec de libération ne doit pas
                // empêcher la fermeture de la fenêtre (G6-06).
                try
                {
                    analysis.Dispose();
                    consoles.Dispose();
                    _composition.Dispose();
                }
                catch (Exception exception)
                {
                    _composition.Journal.Fail("Shutdown", $"libération incomplète : {exception.Message}");
                }
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
