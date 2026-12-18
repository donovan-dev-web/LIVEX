// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Tests unitaires de la vue modèle de la fenêtre « Plan de run » (lot 5).

using System.Text.Json;
using Launcher.Application.RunLibrary;
using Launcher.Presentation.ViewModel;
using Launcher.Protocol.Model;
using Xunit;

namespace Launcher.Tests.Unit.Presentation;

public sealed class RunPlanWindowViewModelTests : IDisposable
{
    private readonly string _workspace = Path.Combine(Path.GetTempPath(), $"livex-plan-ui-{Guid.NewGuid():N}");
    private readonly RunPlanDraftStore _store;

    public RunPlanWindowViewModelTests()
    {
        Directory.CreateDirectory(_workspace);
        _store = new RunPlanDraftStore(_workspace);
    }

    private static RunPlanCheckpointIdentity Origin() => new(
        RunId: "RUN-0001",
        Name: "Run repris",
        AgentCount: 12,
        Seed: 77,
        WorldSeed: 77,
        Coupled: true,
        PackId: "livex_minimal",
        PackVersion: "0.1.0",
        ContentHash: "4c73929b3cd15459f935f36acec4a89531c38b8cd4ba1b810291cf2a9299ddb6");

    private RunPlanWindowViewModel NewViewModel(string name = "Récolte de pierre — graine 42")
    {
        var viewModel = new RunPlanWindowViewModel(_store);
        viewModel.NameField.Text = name;
        return viewModel;
    }

    [Fact]
    public void Ouverture_plan_neuf_charge_les_defauts_du_catalogue_et_desactive_les_actions()
    {
        var viewModel = new RunPlanWindowViewModel(_store);

        Assert.Equal(RunPlanFields.All.Select(field => field.Key), viewModel.Fields.Select(field => field.Key));
        Assert.Equal(RunPlanFields.All.Select(field => field.Section).Distinct(), viewModel.Sections.Select(section => section.Name));
        Assert.Equal(RunPlanFields.All.Select(field => field.Label), viewModel.Fields.Select(field => field.Label));
        Assert.Equal(50, viewModel.Draft.Plan.Population.AgentCount);
        Assert.Equal(string.Empty, viewModel.NameField.Text);
        Assert.True(viewModel.Sections[0].IsExpanded);
        Assert.False(viewModel.Sections[1].IsExpanded);
        Assert.True(viewModel.IsEssentialOnly);
        Assert.False(viewModel.ShowAllFields);

        Assert.False(viewModel.IsValid);
        Assert.True(viewModel.IsInvalid);
        Assert.False(viewModel.SaveCommand.CanExecute(null));
        Assert.False(viewModel.LaunchCommand.CanExecute(null));
        Assert.Contains("Enregistrement et lancement indisponibles", viewModel.DisabledCause, StringComparison.Ordinal);
        Assert.Contains("Nom", viewModel.DisabledCause, StringComparison.Ordinal);
        Assert.True(viewModel.NameField.HasError);
        Assert.Contains("Nom", viewModel.NameField.Error, StringComparison.Ordinal);
        Assert.Contains("Non valide", viewModel.SummaryText, StringComparison.Ordinal);

        viewModel.NameField.Text = "Plan valide";
        Assert.True(viewModel.IsValid);
        Assert.False(viewModel.NameField.HasError);
        Assert.Equal(string.Empty, viewModel.DisabledCause);
        Assert.True(viewModel.SaveCommand.CanExecute(null));
        Assert.True(viewModel.LaunchCommand.CanExecute(null));
        Assert.StartsWith("Valide", viewModel.SummaryText, StringComparison.Ordinal);
        Assert.Contains("50 agents", viewModel.SummaryText, StringComparison.Ordinal);
        Assert.Contains("1000 ticks", viewModel.SummaryText, StringComparison.Ordinal);
        Assert.Contains("livex_minimal 0.1.0", viewModel.SummaryText, StringComparison.Ordinal);
    }

    [Fact]
    public void Niveaux_essentiel_et_tout_et_recherche_par_libelle_et_cle()
    {
        RunPlanWindowViewModel viewModel = NewViewModel();

        // Essentiel : pas de surcouche JSON, pas de champ de cadence continue.
        Assert.False(viewModel.Field("configOverlay").IsVisible);
        Assert.False(viewModel.Field("execution.maxTicksPerSecond").IsVisible);
        Assert.True(viewModel.Field("population.agents").IsVisible);
        Assert.DoesNotContain(viewModel.Field("configOverlay"),
            viewModel.Sections.SelectMany(section => section.VisibleFields));

        // Tout : toutes les sections dépliées, toutes les clés actives visibles.
        viewModel.ShowAllCommand.Execute(null);
        Assert.True(viewModel.ShowAllFields);
        Assert.False(viewModel.IsEssentialOnly);
        Assert.All(viewModel.Sections, section => Assert.True(section.IsExpanded));
        Assert.True(viewModel.Field("configOverlay").IsVisible);
        Assert.False(viewModel.Field("execution.maxTicksPerSecond").IsVisible);

        // Le déroulement continu rend actifs ses champs propres et masque ceux du borné.
        viewModel.ExecutionKindField.SelectedOption = RunPlanExecutionKinds.Continuous;
        Assert.Equal(RunPlanExecutionKinds.Continuous, viewModel.Draft.Plan.Execution.Kind);
        Assert.True(viewModel.Field("execution.maxTicksPerSecond").IsVisible);
        Assert.False(viewModel.Field("execution.ticksPerRun").IsVisible);
        Assert.True(viewModel.Field("execution.autoSave.everyTicks").IsVisible);

        // Recherche par libellé.
        viewModel.SearchText = "Graine";
        RunPlanSectionViewModel population = viewModel.Sections.Single(section => section.Name == "Population");
        Assert.Contains(population.VisibleFields, field => field.Key == "population.seed");
        Assert.DoesNotContain(population.VisibleFields, field => field.Key == "population.agents");
        Assert.Contains(viewModel.Sections.SelectMany(section => section.VisibleFields),
            field => field.Key == "world.seed");

        // Recherche par clé, toutes sections confondues.
        viewModel.SearchText = "configOverlay";
        RunPlanFieldViewModel overlay = Assert.Single(viewModel.Sections.SelectMany(section => section.VisibleFields));
        Assert.Equal("configOverlay", overlay.Key);
        Assert.DoesNotContain(viewModel.Sections, section => !section.IsVisible && section.Name == "Avancé");
        Assert.All(viewModel.Sections.Where(section => section.IsVisible), section => Assert.True(section.IsExpanded));

        // Libellé accentué.
        viewModel.SearchText = "Empreinte";
        Assert.Contains(viewModel.Sections.SelectMany(section => section.VisibleFields),
            field => field.Key == "world.contentHash");

        // Aucun résultat : aucune section visible.
        viewModel.SearchText = "introuvable-xyz";
        Assert.All(viewModel.Sections, section => Assert.False(section.IsVisible));

        viewModel.SearchText = string.Empty;
        Assert.Contains(viewModel.Sections, section => section.IsVisible);

        // Retour Essentiel : la surcouche JSON redevient masquée.
        viewModel.ShowEssentialCommand.Execute(null);
        Assert.True(viewModel.IsEssentialOnly);
        Assert.False(viewModel.Field("configOverlay").IsVisible);
        Assert.False(viewModel.Field("configOverlay").HasError);
    }

    [Fact]
    public void Validation_au_fil_de_l_eau_nomme_le_champ_et_les_bornes_du_catalogue()
    {
        RunPlanWindowViewModel viewModel = NewViewModel();

        RunPlanFieldViewModel agents = viewModel.Field("population.agents");
        agents.Text = "0";
        Assert.True(agents.HasError);
        Assert.Contains("Agents", agents.Error, StringComparison.Ordinal);
        Assert.Contains("[1, 100000]", agents.Error, StringComparison.Ordinal);
        Assert.False(viewModel.IsValid);
        Assert.False(viewModel.SaveCommand.CanExecute(null));
        Assert.False(viewModel.LaunchCommand.CanExecute(null));
        Assert.Contains("Agents", viewModel.DisabledCause, StringComparison.Ordinal);
        Assert.False(viewModel.Field("population.seed").HasError);

        agents.Text = "50";
        Assert.False(agents.HasError);
        Assert.True(viewModel.IsValid);

        // Saisie non convertible : le texte fautif reste affiché avec son erreur, sans perdre le champ.
        agents.Text = "abc";
        Assert.Equal("abc", agents.Text);
        Assert.True(agents.HasError);
        Assert.Contains("Agents", agents.Error, StringComparison.Ordinal);
        Assert.Contains("entier attendu", agents.Error, StringComparison.Ordinal);
        Assert.False(viewModel.IsValid);
        agents.Text = "12";
        Assert.Equal("12", agents.Text);
        Assert.False(agents.HasError);
        Assert.True(viewModel.IsValid);

        RunPlanFieldViewModel ticks = viewModel.Field("execution.ticksPerRun");
        ticks.Text = "0";
        Assert.Contains("Ticks par run", ticks.Error, StringComparison.Ordinal);
        ticks.Text = "2500";
        Assert.False(ticks.HasError);

        RunPlanFieldViewModel overlay = viewModel.Field("configOverlay");
        overlay.Text = "{oops";
        Assert.Contains("Surcouche SYNE (JSON)", overlay.Error, StringComparison.Ordinal);
        Assert.Contains("JSON invalide", overlay.Error, StringComparison.Ordinal);
        overlay.Text = "{\"agents\":{\"initialCount\":10}}";
        Assert.False(overlay.HasError);
        Assert.True(viewModel.IsValid);

        viewModel.ExecutionKindField.SelectedOption = RunPlanExecutionKinds.Continuous;
        RunPlanFieldViewModel cadence = viewModel.Field("execution.maxTicksPerSecond");
        cadence.Text = "0";
        Assert.Contains("Cadence maximale", cadence.Error, StringComparison.Ordinal);
        Assert.Contains("0, 1000", cadence.Error, StringComparison.Ordinal);
        cadence.Text = "0.5";
        Assert.False(cadence.HasError);
        Assert.True(viewModel.IsValid);
    }

    [Fact]
    public void Configuration_resolue_en_lecture_et_arguments_des_deux_deroulements()
    {
        var context = new RunPlanLaunchContext(
            ConfigPath: "config.resolved.json",
            RunId: "RUN-0001",
            PrismUrl: "http://127.0.0.1:5201",
            PrismContentDirectory: "content/minimal",
            PrismCheckpointDirectory: "checkpoints/prism",
            ExportDirectory: "sortie");
        var viewModel = new RunPlanWindowViewModel(_store, launchContext: context);
        viewModel.NameField.Text = "Plan résolu";
        viewModel.Field("population.seed").Text = "42";
        viewModel.Field("world.seed").Text = "42";
        viewModel.Field("population.agents").Text = "20";
        viewModel.Field("execution.ticksPerRun").Text = "2500";
        viewModel.Field("configOverlay").Text = "{\"agents\":{\"needs\":{\"hungerRate\":0.02}}}";

        using (var overlay = JsonDocument.Parse(viewModel.ResolvedOverlayJson))
        {
            Assert.Equal(20, overlay.RootElement.GetProperty("agents").GetProperty("initialCount").GetInt32());
            Assert.Equal(42UL, overlay.RootElement.GetProperty("random").GetProperty("seed").GetUInt64());
            Assert.Equal(2500, overlay.RootElement.GetProperty("simulation").GetProperty("maxTicks").GetInt32());
            Assert.Equal(0.02, overlay.RootElement.GetProperty("agents").GetProperty("needs").GetProperty("hungerRate").GetDouble());
        }

        Assert.Contains("--headless", viewModel.CurrentSyneArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--max-ticks 2500", viewModel.CurrentSyneArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--config config.resolved.json", viewModel.CurrentSyneArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--seed 42", viewModel.CurrentSyneArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--prism-seed 42", viewModel.CurrentSyneArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--prism-agents 20", viewModel.CurrentSyneArgumentsText, StringComparison.Ordinal);

        // Les deux déroulements sont consultables sans changer le plan.
        Assert.Contains("--headless", viewModel.BoundedSyneArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--max-ticks 2500", viewModel.BoundedSyneArgumentsText, StringComparison.Ordinal);
        Assert.DoesNotContain("--headless", viewModel.ContinuousSyneArgumentsText, StringComparison.Ordinal);
        Assert.DoesNotContain("--max-ticks", viewModel.ContinuousSyneArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--prism-standby", viewModel.ContinuousSyneArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--prism-ticks-per-second 1", viewModel.ContinuousSyneArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--autostart", viewModel.HostArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--seed 42", viewModel.HostArgumentsText, StringComparison.Ordinal);

        // Le déroulement courant pilote les arguments courants et l'hôte.
        viewModel.ExecutionKindField.SelectedOption = RunPlanExecutionKinds.Continuous;
        viewModel.Field("execution.maxTicksPerSecond").Text = "0.5";
        Assert.Contains("--prism-standby", viewModel.CurrentSyneArgumentsText, StringComparison.Ordinal);
        Assert.DoesNotContain("--headless", viewModel.CurrentSyneArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--prism-ticks-per-second 0.5", viewModel.CurrentSyneArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--prepare", viewModel.HostArgumentsText, StringComparison.Ordinal);
        Assert.DoesNotContain("--autostart", viewModel.HostArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--prism-content-dir content/minimal", viewModel.CurrentSyneArgumentsText, StringComparison.Ordinal);
        Assert.Contains("--prism-checkpoint-dir checkpoints/prism", viewModel.CurrentSyneArgumentsText, StringComparison.Ordinal);

        // La configuration résolue suit le plan, sans édition manuelle.
        viewModel.Field("population.agents").Text = "33";
        Assert.Contains("\"initialCount\": 33", viewModel.ResolvedOverlayJson, StringComparison.Ordinal);
        Assert.Contains("--prism-agents 33", viewModel.CurrentSyneArgumentsText, StringComparison.Ordinal);
        Assert.True(viewModel.ShowResolvedConfiguration == false);
        viewModel.ToggleResolvedCommand.Execute(null);
        Assert.True(viewModel.ShowResolvedConfiguration);
    }

    [Fact]
    public void Enregistrement_et_rechargement_brouillon_hors_dossier_de_run()
    {
        string runsDirectory = Path.Combine(_workspace, "runs", "VIEWER-0001-RUN-0001");
        Directory.CreateDirectory(runsDirectory);
        string runMarker = Path.Combine(runsDirectory, "run.json");
        File.WriteAllText(runMarker, "{\"runId\":\"RUN-0001\"}");
        string[] runFilesBefore = Directory.GetFiles(Path.Combine(_workspace, "runs"), "*", SearchOption.AllDirectories);

        RunPlanWindowViewModel viewModel = NewViewModel("Récolte de pierre — graine 42");
        viewModel.Field("population.agents").Text = "12";
        viewModel.Field("execution.ticksPerRun").Text = "50";
        viewModel.Field("population.seed").Text = "9";
        viewModel.Field("world.seed").Text = "9";
        viewModel.Field("configOverlay").Text = "{\"agents\":{\"needs\":{\"hungerRate\":0.05}}}";

        Assert.Equal(Path.Combine(_workspace, "plans"), viewModel.PlansRoot);
        Assert.True(viewModel.SaveCommand.CanExecute(null));
        viewModel.SaveCommand.Execute(null);

        string expectedPath = Path.Combine(_workspace, "plans", "recolte-de-pierre-graine-42.runplan.json");
        Assert.Equal(expectedPath, viewModel.CurrentPath);
        Assert.True(File.Exists(expectedPath));
        Assert.StartsWith(viewModel.PlansRoot, viewModel.CurrentPath!, StringComparison.Ordinal);
        Assert.DoesNotContain($"{Path.DirectorySeparatorChar}runs{Path.DirectorySeparatorChar}", viewModel.CurrentPath!, StringComparison.Ordinal);
        Assert.Contains("Plan enregistré", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Equal(runFilesBefore, Directory.GetFiles(Path.Combine(_workspace, "runs"), "*", SearchOption.AllDirectories));
        Assert.Equal("{\"runId\":\"RUN-0001\"}", File.ReadAllText(runMarker));

        IReadOnlyList<RunPlanDraftInfo> drafts = _store.ListDrafts();
        RunPlanDraftInfo saved = Assert.Single(drafts);
        Assert.Equal("Récolte de pierre — graine 42", saved.Name);
        Assert.True(saved.Readable);
        Assert.Equal(saved.FilePath, Assert.Single(viewModel.Drafts).FilePath);

        // Plan neuf puis rechargement du brouillon.
        viewModel.NewPlanCommand.Execute(null);
        Assert.Null(viewModel.CurrentPath);
        Assert.Equal(string.Empty, viewModel.NameField.Text);
        Assert.Equal("50", viewModel.Field("population.agents").Text);
        viewModel.SelectedDraft = viewModel.Drafts.Single();
        Assert.True(viewModel.LoadSelectedDraftCommand.CanExecute(null));
        viewModel.LoadSelectedDraftCommand.Execute(null);
        Assert.Equal("Récolte de pierre — graine 42", viewModel.NameField.Text);
        Assert.Equal("12", viewModel.Field("population.agents").Text);
        Assert.Equal("50", viewModel.Field("execution.ticksPerRun").Text);
        using (var overlay = JsonDocument.Parse(viewModel.Field("configOverlay").Text))
        {
            Assert.Equal(0.05, overlay.RootElement.GetProperty("agents").GetProperty("needs").GetProperty("hungerRate").GetDouble());
        }

        Assert.Contains("Brouillon chargé", viewModel.StatusMessage, StringComparison.Ordinal);

        // Un plan invalide ne s'enregistre pas et ne crée aucun fichier.
        viewModel.NewPlan();
        int filesBefore = Directory.GetFiles(_store.PlansRoot).Length;
        Assert.False(viewModel.SaveCommand.CanExecute(null));
        viewModel.Save();
        Assert.Equal(filesBefore, Directory.GetFiles(_store.PlansRoot).Length);
        Assert.Contains("indisponibles", viewModel.StatusMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Brouillon_illisible_reste_liste_avec_cause_et_chargement_refuse()
    {
        Directory.CreateDirectory(_store.PlansRoot);
        string corrupt = Path.Combine(_store.PlansRoot, "corrompu.runplan.json");
        File.WriteAllText(corrupt, "{ pas du json");

        RunPlanDraftInfo info = Assert.Single(_store.ListDrafts());
        Assert.False(info.Readable);
        Assert.Equal("corrompu", info.Name);
        Assert.Contains("brouillon illisible", info.Cause, StringComparison.Ordinal);

        RunPlanWindowViewModel viewModel = NewViewModel("Plan conservé");
        viewModel.RefreshDrafts();
        Assert.Single(viewModel.Drafts);
        viewModel.SelectedDraft = viewModel.Drafts.Single();
        Assert.False(viewModel.LoadSelectedDraftCommand.CanExecute(null));
        Assert.False(viewModel.LoadDraft(corrupt));
        Assert.Contains("Chargement du brouillon impossible", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Equal("Plan conservé", viewModel.NameField.Text);
    }

    [Fact]
    public void Reprise_charge_le_plan_avec_champs_verrouilles_non_modifiables_et_cause_lisible()
    {
        RunPlanCheckpointIdentity origin = Origin();
        RunPlanWindowViewModel viewModel = RunPlanWindowViewModel.ForResume(_store, origin, "manual-9");

        Assert.True(viewModel.Draft.Plan.Resume?.Active);
        Assert.Equal("manual-9", viewModel.Draft.Plan.Resume!.OriginCheckpointId);
        Assert.Equal(RunPlanExecutionKinds.Continuous, viewModel.ExecutionKindField.SelectedOption);
        Assert.Equal("Run repris", viewModel.NameField.Text);
        Assert.Equal("12", viewModel.Field("population.agents").Text);
        Assert.Equal("77", viewModel.Field("population.seed").Text);
        Assert.Equal("77", viewModel.Field("world.seed").Text);
        Assert.True(viewModel.IsValid);
        Assert.Contains("reprise", viewModel.StatusMessage, StringComparison.OrdinalIgnoreCase);

        foreach (string key in new[]
        {
            "population.seed", "population.agents", "world.coupled", "world.seed",
            "world.packId", "world.packVersion", "world.contentHash",
            "identity.runId", "identity.name", "resume.originCheckpointId",
        })
        {
            RunPlanFieldViewModel field = viewModel.Field(key);
            Assert.True(field.IsLocked, $"champ non verrouillé : {key}");
            Assert.False(field.CanEdit, $"champ éditable : {key}");
            Assert.True(field.IsRestricted);
            Assert.True(field.HasRestriction);
            Assert.Contains("verrouillé", field.RestrictionText, StringComparison.OrdinalIgnoreCase);
            Assert.False(string.IsNullOrWhiteSpace(field.LockCause));
        }

        RunPlanFieldViewModel seed = viewModel.Field("population.seed");
        Assert.Contains("graine d'origine 77", seed.RestrictionText, StringComparison.Ordinal);
        Assert.Contains("population d'origine 12", viewModel.Field("population.agents").RestrictionText, StringComparison.Ordinal);
        Assert.Contains("pack d'origine livex_minimal 0.1.0", viewModel.Field("world.packId").RestrictionText, StringComparison.Ordinal);

        // Tentative d'édition directe sur un champ verrouillé : refusée, valeur d'origine conservée.
        seed.Text = "999";
        Assert.Equal("77", seed.Text);
        Assert.Equal(77L, viewModel.Draft.Plan.Population.Seed);
        viewModel.Field("world.seed").Text = "5";
        Assert.Equal("77", viewModel.Field("world.seed").Text);
        viewModel.Field("world.packId").Text = "autre_pack";
        Assert.Equal("livex_minimal", viewModel.Field("world.packId").Text);

        // Les champs non verrouillés restent éditables et le plan valide se lance.
        viewModel.Field("execution.maxTicksPerSecond").Text = "2";
        Assert.False(viewModel.Field("execution.maxTicksPerSecond").IsLocked);
        Assert.True(viewModel.Field("execution.maxTicksPerSecond").CanEdit);
        Assert.Equal("2", viewModel.Field("execution.maxTicksPerSecond").Text);
        Assert.True(viewModel.LaunchCommand.CanExecute(null));

        bool closed = false;
        viewModel.RequestClose += (_, _) => closed = true;
        viewModel.CancelCommand.Execute(null);
        Assert.True(closed);
    }

    [Fact]
    public void Lancement_valide_publie_une_demande_sans_demarrer_de_processus()
    {
        var context = new RunPlanLaunchContext("config.resolved.json", RunId: "RUN-0001");
        var viewModel = new RunPlanWindowViewModel(_store, launchContext: context);
        var requests = new List<RunPlanLaunchRequest>();
        viewModel.LaunchRequested += (_, request) => requests.Add(request);

        // Plan neuf invalide : la commande est indisponible, la cause est visible et rien n'est émis.
        Assert.False(viewModel.LaunchCommand.CanExecute(null));
        Assert.Contains("indisponibles", viewModel.DisabledCause, StringComparison.Ordinal);
        viewModel.LaunchCommand.Execute(null);
        viewModel.Launch();
        Assert.Empty(requests);
        Assert.Null(viewModel.LastLaunchRequest);
        Assert.Contains("indisponibles", viewModel.StatusMessage, StringComparison.Ordinal);

        viewModel.NameField.Text = "Plan à lancer";
        viewModel.Field("population.agents").Text = "7";
        viewModel.Field("population.seed").Text = "123";
        Assert.True(viewModel.LaunchCommand.CanExecute(null));
        viewModel.LaunchCommand.Execute(null);

        RunPlanLaunchRequest request = Assert.Single(requests);
        Assert.Same(request, viewModel.LastLaunchRequest);
        Assert.Contains("Plan à lancer", request.PlanJson, StringComparison.Ordinal);
        Assert.Contains("\"initialCount\": 7", request.OverlayJson, StringComparison.Ordinal);
        Assert.Contains("--config config.resolved.json", string.Join(" ", request.CurrentSyneArguments), StringComparison.Ordinal);
        Assert.Contains("--headless", string.Join(" ", request.BoundedSyneArguments), StringComparison.Ordinal);
        Assert.DoesNotContain("--headless", string.Join(" ", request.ContinuousSyneArguments), StringComparison.Ordinal);
        Assert.Contains("--autostart", string.Join(" ", request.HostArguments), StringComparison.Ordinal);
        Assert.Contains("démarrage en cours", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Null(request.DraftPath);

        viewModel.SetLaunchOutcome("Lancement refusé : pack absent");
        Assert.Equal("Lancement refusé : pack absent", viewModel.StatusMessage);
    }

    [Fact]
    public void Brouillon_hors_dossier_des_plans_refuse_et_ecriture_confinée()
    {
        Directory.CreateDirectory(_store.PlansRoot);
        string outsideDirectory = Path.Combine(_workspace, "hors-plans");
        Directory.CreateDirectory(outsideDirectory);
        string outside = Path.Combine(outsideDirectory, "evade.runplan.json");
        File.WriteAllText(outside, "{}");

        Assert.False(_store.IsWithinPlansRoot(outside));
        Assert.Throws<InvalidDataException>(() => _store.Load(outside));
        Assert.Throws<InvalidDataException>(() => _store.Load(Path.Combine(_store.PlansRoot, "..", "hors-plans", "evade.runplan.json")));

        var fromOutside = new RunPlanWindowViewModel(_store, initialPath: outside);
        Assert.Contains("hors du dossier des plans", fromOutside.StatusMessage, StringComparison.Ordinal);
        RunPlanWindowViewModel viewModel = NewViewModel("Plan confiné");
        Assert.False(viewModel.LoadDraft(outside));
        Assert.Contains("hors du dossier des plans", viewModel.StatusMessage, StringComparison.Ordinal);

        // Un nom traversant reste assaini sous plans/ ; aucune écriture ne sort du dossier.
        viewModel.NameField.Text = "../../Évasion plan";
        string expected = _store.PathFor(viewModel.NameField.Text);
        Assert.True(_store.IsWithinPlansRoot(expected));
        Assert.False(_store.IsWithinPlansRoot(Path.Combine(_workspace, "evasion-plan.runplan.json")));
        viewModel.Save();
        Assert.Equal(expected, viewModel.CurrentPath);
        Assert.True(File.Exists(expected));
        Assert.False(File.Exists(Path.Combine(_workspace, "evasion-plan.runplan.json")));
        Assert.False(File.Exists(Path.Combine(_workspace, "..", "evasion-plan.runplan.json")));
    }

    [Fact]
    public void Reprise_refuse_plan_incomplet_avec_cause_sans_ouvrir_de_fenetre()
    {
        var incomplete = new RunPlanCheckpointIdentity(
            RunId: string.Empty,
            Name: string.Empty,
            AgentCount: 0,
            Seed: 77,
            WorldSeed: 77,
            Coupled: true,
            PackId: "livex_minimal",
            PackVersion: "0.1.0",
            ContentHash: Origin().ContentHash);

        Assert.False(RunPlanWindowViewModel.TryForResume(_store, incomplete, "manual-9", out RunPlanWindowViewModel? viewModel, out string? cause));
        Assert.Null(viewModel);
        Assert.Contains("reprise refusée", cause, StringComparison.Ordinal);
        Assert.Contains("plan de reprise", cause, StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(() => RunPlanWindowViewModel.ForResume(_store, incomplete, "manual-9"));
        Assert.Empty(_store.ListDrafts());
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_workspace, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
