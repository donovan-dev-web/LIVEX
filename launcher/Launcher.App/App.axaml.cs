// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Application Avalonia : composition injectée, nouvelle coquille, console et paquet --package.

using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Launcher.App.Composition;
using Launcher.App.Views;
using Launcher.Presentation.ViewModel;

namespace Launcher.App;

/// <summary>Application Avalonia : composition injectée, coquille Bibliothèque/fiche/tiroir, paquet --package.</summary>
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

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Garde-fous d'exécution (G6-06) : une erreur d'un fil de pool ou du fil
            // d'interface est journalisée, jamais fatale.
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
            var shell = new LauncherShellViewModel(facade) { PendingPackagePath = _packageToOpen };

            // Consoles natives : automatiques au démarrage d'un composant (sauf le viewer),
            // et à la demande depuis le Panneau Système.
            var consoles = new ConsoleWindowHost(_composition.Logs, facade.LogsDirectoryFor);
            facade.ComponentStarted += (_, started) =>
            {
                if (started.ComponentId == "prism-viewer")
                {
                    return;
                }

                Dispatcher.UIThread.Post(() => consoles.Open(started.InstanceId));
            };
            shell.OpenConsoleRequested += (_, instanceId) =>
                Dispatcher.UIThread.Post(() => consoles.Open(instanceId));

            desktop.MainWindow = new MainWindow
            {
                DataContext = shell,
            };
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;

            // État de la pile rafraîchi périodiquement ; les packs et journaux sont relus
            // à la demande (ouverture du tiroir, actualisation) pour ne pas lancer
            // prism-host --list-packs à chaque battement.
            var sampler = new DispatcherTimer(TimeSpan.FromMilliseconds(800), DispatcherPriority.Background,
                (_, _) => shell.RefreshSnapshot());
            sampler.Start();

            desktop.ShutdownRequested += (_, _) =>
            {
                try
                {
                    sampler.Stop();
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
