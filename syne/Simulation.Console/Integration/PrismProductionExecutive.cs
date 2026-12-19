// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Exécutif de production couplé (SYNE-223) : plan de recettes → prochaine commande PRISM.

using Simulation.Core.Cognition;

namespace Simulation.Console.Integration;

/// <summary>Commande de production à traduire en commande PRISM.</summary>
public abstract record ProductionCommand;

/// <summary>Prélever une matière première par la macro-action d'acquisition de l'hôte.</summary>
/// <remarks>
/// REV-43 : l'indice est la position d'un gisement connu de cette matière. Sans lui,
/// l'hôte ne choisit que parmi les sources déjà perçues au dispatch, donc jamais une
/// matière enterrée — la récolte rendait <c>source_not_found</c> à chaque tentative.
/// </remarks>
public sealed record GatherProductionCommand(
    string Item,
    int Quantity,
    PrismBlockPosition? Hint = null) : ProductionCommand;

/// <summary>Fabriquer une recette ; <paramref name="StationItem"/> est nulle à mains nues.</summary>
public sealed record CraftProductionCommand(string RecipeId, string? StationItem) : ProductionCommand;

/// <summary>Poser la station fabriquée pour que la recette suivante l'utilise.</summary>
public sealed record PlaceProductionCommand(string StationItem) : ProductionCommand;

/// <summary>
/// Engagement de production observé (REV-46) : l'objectif visé, l'étape courante,
/// la commande en vol et son échéance, et le motif brut de la dernière issue.
/// <b>Donnée brute</b> : aucun compteur global, aucune moyenne. Le motif
/// (<c>macro_stalled</c>, <c>source_not_found</c>, <c>station_missing</c>) est celui
/// de l'hôte, repris tel quel — aucun second vocabulaire.
/// </summary>
/// <remarks>
/// REV-46 : le nombre d'échecs n'est <b>pas</b> publié (décision du propriétaire du
/// 11 décembre 2026) — un compteur se recalcule à la lecture sur <see cref="LastReason"/>
/// et les trames d'événement. L'exécutif le garde en interne pour borner les essais.
/// </remarks>
public sealed record ProductionEngagementObservation(
    ulong AgentId,
    string Goal,
    int StepIndex,
    int StepCount,
    string? Step,
    string? CommandId,
    long IssuedTick,
    long RetryAtTick,
    string? LastReason);

/// <summary>
/// Exécutif du <b>plan de production</b> (SYNE-223, étape 4) : il avance dans un
/// <see cref="ProductionPlan"/> dérivé du graphe de recettes et de l'inventaire
/// observé, et rend la prochaine commande à émettre. Il ne contient aucune chaîne
/// d'étapes écrite : le plan vient de <see cref="ProductionPlanner"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Avancement par les faits, pas par une horloge.</b> Une étape n'est franchie
/// que lorsque l'hôte publie <c>action_completed</c> pour la commande émise (le
/// programme appelant lui transmet l'identifiant). Tant qu'une commande est en
/// vol, aucune autre n'est émise : une macro-action dure des dizaines de ticks et
/// la redemander à chaque fenêtre ne ferait que produire des refus.
/// </para>
/// <para>
/// <b>Échec borné, et prospecté.</b> Un refus arme un délai de réessai ; au-delà de
/// <see cref="MaxStepFailures"/> refus sur la même étape, le plan est abandonné
/// plutôt que de boucler indéfiniment sur une matière absente. Le refus
/// <c>source_not_found</c> est traité à part : il ne dit pas « non » mais « je ne
/// perçois rien ». Réessayer depuis la même case ne peut pas mieux finir, donc
/// l'exécutif expose la matière manquante (<see cref="TrySearch"/>) pour que
/// l'appelant conduise l'agent vers un gisement connu de cette famille.
/// </para>
/// <para>
/// <b>Inventaire observé.</b> Ce qui est déjà porté n'est ni prélevé ni fabriqué
/// à nouveau : le plan est construit avec l'inventaire du moment, et un
/// prélèvement déjà couvert est sauté.
/// </para>
/// </remarks>
public sealed class PrismProductionExecutive
{
    /// <summary>Nombre de refus tolérés sur une même étape avant abandon du plan.</summary>
    public const int MaxStepFailures = 5;

    /// <summary>Rayon de l'indice de prélèvement, en blocs (même calibrage que le pont de décision).</summary>
    public const int GatherHintRadius = 8;

    /// <summary>
    /// Durée d'une prospection, en ticks : le temps d'aller vers un gisement
    /// connu et d'y percevoir la matière.
    /// </summary>
    public const int SearchTicks = 240;

    private readonly IReadOnlyList<ProductionRecipe> _recipes;
    private readonly int _maxPlanNodes;
    private readonly int _retryTicks;
    private readonly Dictionary<ulong, ProductionRun> _runs = [];

    public PrismProductionExecutive(
        IReadOnlyList<ProductionRecipe> recipes,
        int maxPlanNodes = 128,
        int retryTicks = 30)
    {
        ArgumentNullException.ThrowIfNull(recipes);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPlanNodes, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(retryTicks, 0);
        _recipes = recipes;
        _maxPlanNodes = maxPlanNodes;
        _retryTicks = retryTicks;
    }

    /// <summary>Plans menés jusqu'au bout (objet final observé dans l'inventaire).</summary>
    public int CompletedRuns { get; private set; }

    /// <summary>Plans abandonnés (matière introuvable, étape refusée trop souvent).</summary>
    public int AbandonedRuns { get; private set; }

    /// <summary>Objectifs pour lesquels le pack ne fournit aucune recette.</summary>
    public SortedSet<string> UnsupportedGoals { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Refus <c>station_missing</c> (REV-43) : la recette exige une station et l'agent
    /// n'en a pas posé. Compté pour que le refus soit visible dans le bilan de run.
    /// </summary>
    public int StationMissingRefusals { get; private set; }

    /// <summary>Refus reçus pour une commande qui n'était plus en vol (attribution perdue).</summary>
    public int StaleFailures { get; private set; }

    /// <summary>
    /// Refus <c>source_not_found</c> alors que l'agent n'était pas sur la case d'approche
    /// de son indice (cause a, REV-43) : le trajet n'a pas abouti.
    /// </summary>
    public int GatherMissOffApproach { get; private set; }

    /// <summary>
    /// Refus <c>source_not_found</c> alors que l'agent était sur la case d'approche
    /// (cause b, REV-43) : le bloc n'est pas dans son volume de perception.
    /// </summary>
    public int GatherMissUnperceived { get; private set; }

    /// <summary>
    /// Unités prélevées, par objet de contenu (mesure de bout en bout).
    /// </summary>
    /// <remarks>
    /// REV-43 (11 décembre 2026) : une prise porte <b>une unité</b>, donc ce compteur compte des
    /// unités et non des étapes. Deux prélèvements de pierre pour une étape qui en demande deux.
    /// </remarks>
    public SortedDictionary<string, int> GathersCompleted { get; } = new(StringComparer.Ordinal);

    /// <summary>Fabrications réussies (toutes recettes confondues).</summary>
    public int CraftsCompleted { get; private set; }

    /// <summary>Compte un refus de récolte selon que l'agent était sur la case d'approche ou non.</summary>
    public void NoteGatherMiss(bool onApproach)
    {
        if (onApproach)
        {
            GatherMissUnperceived++;
        }
        else
        {
            GatherMissOffApproach++;
        }
    }

    /// <summary>Objectifs accomplis au moins une fois (détail du bilan de run).</summary>
    public SortedSet<string> CompletedGoals { get; } = new(StringComparer.Ordinal);

    /// <summary>Vrai si un plan est en cours pour cet agent.</summary>
    public bool IsRunning(ulong agentId) => _runs.ContainsKey(agentId);

    /// <summary>Index de l'étape courante (pour l'identifiant de commande), ou -1.</summary>
    public int CurrentStepIndex(ulong agentId) =>
        _runs.TryGetValue(agentId, out ProductionRun? run) ? run.Index : -1;

    /// <summary>
    /// Longueur du plan de production en cours (dépliage des sous-recettes), ou 0.
    /// Lecture seule : sert à mesurer la décomposition, pas à décider.
    /// </summary>
    public int CurrentStepCount(ulong agentId) =>
        _runs.TryGetValue(agentId, out ProductionRun? run) ? run.Plan.Steps.Count : 0;

    /// <summary>Objectif du plan en cours, ou <c>null</c>. Lecture seule.</summary>
    public string? CurrentGoal(ulong agentId) =>
        _runs.TryGetValue(agentId, out ProductionRun? run) ? run.Goal : null;

    /// <summary>
    /// Trace de diagnostic (REV-121) : un plan dont la commande est en vol depuis
    /// plus de <see cref="StallTicks"/> ticks ne produit plus rien et ne s'abandonne
    /// pas — c'est un plan qui meurt sans le dire. Une ligne par run et par
    /// <see cref="StallTracePeriod"/> ticks, sur la sortie d'erreur uniquement
    /// quand <c>PRISM_DEBUG_PRODUCTION=1</c>.
    /// </summary>
    public void TraceStalls(long tick)
    {
        if (!_trace)
        {
            return;
        }

        foreach (var entry in _runs.OrderBy(entry => entry.Key))
        {
            ProductionRun run = entry.Value;
            if (run.PendingCommandId is null ||
                tick - run.IssuedTick < StallTicks ||
                tick - run.LastStallTrace < StallTracePeriod)
            {
                continue;
            }

            run.LastStallTrace = tick;
            string step = DescribeStep(run);
            System.Console.Error.WriteLine(
                $"[prod-stall] tick {tick} agent {entry.Key} goal {run.Goal} " +
                $"step {run.Index}/{run.Plan.Steps.Count} {step} " +
                $"en_vol={run.IssuedTick} attente={tick - run.IssuedTick} " +
                $"echecs={run.Failures} motif={run.LastReason ?? "-"} " +
                $"recherche={run.SearchItem ?? "-"} atelier={run.StationPlaced}");
        }
    }

    private static string DescribeStep(ProductionRun run)
    {
        if (run.Index >= run.Plan.Steps.Count)
        {
            return "fin";
        }

        return run.Plan.Steps[run.Index] switch
        {
            GatherStep gather => $"Gather({gather.Item}x{gather.Quantity})",
            CraftStep craft => $"Craft({craft.RecipeId})",
            PlaceStep place => $"Place({place.StationItem})",
            var other => other.GetType().Name,
        };
    }

    /// <summary>Délai au-delà duquel une commande en vol est un plan mort (REV-121).</summary>
    public const long StallTicks = 50;

    /// <summary>Période de la trace d'immobilité, pour ne pas noyer la mesure (REV-121).</summary>
    public const long StallTracePeriod = 200;

    private readonly bool _trace =
        Environment.GetEnvironmentVariable("PRISM_DEBUG_PRODUCTION") == "1";

    /// <summary>
    /// Prochaine commande à émettre pour <paramref name="goal"/>, ou <c>false</c>
    /// s'il faut attendre (commande en vol, délai de réessai, plan terminé).
    /// </summary>
    public bool TryNext(
        ulong agentId,
        string goal,
        IReadOnlyDictionary<string, int> carried,
        long tick,
        out ProductionCommand command,
        Func<string, PrismBlockPosition?>? hintFor = null,
        PrismBlockPosition? feet = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(goal);
        ArgumentNullException.ThrowIfNull(carried);
        command = null!;

        if (carried.TryGetValue(goal, out int goalQuantity) && goalQuantity > 0)
        {
            if (_runs.Remove(agentId))
            {
                CompletedRuns++;
                CompletedGoals.Add(goal);
            }

            return false;
        }

        if (!_runs.TryGetValue(agentId, out ProductionRun? run) ||
            !string.Equals(run.Goal, goal, StringComparison.Ordinal))
        {
            if (run is not null)
            {
                _runs.Remove(agentId);
            }

            // Un objectif de production doit être produit par une recette : sans
            // cela, « fabriquer une pioche » deviendrait « ramasser une pioche »,
            // qui n'existe pas dans le monde. Le pack le dit ; on ne l'invente pas.
            if (!_recipes.Any(recipe => recipe.OutputQuantity(goal) > 0))
            {
                UnsupportedGoals.Add(goal);
                return false;
            }

            ProductionPlan plan = ProductionPlanner.Build(goal, 1, _recipes, carried, _maxPlanNodes);
            if (plan.IsEmpty)
            {
                // Aucune recette ne produit l'objet et il n'est pas porté : le
                // pack ne permet pas cet objectif. Le dire vaut mieux que de
                // laisser l'agent tenter de « prélever » un objet fabriqué.
                UnsupportedGoals.Add(goal);
                return false;
            }

            run = new ProductionRun(goal, plan);
            _runs[agentId] = run;
        }

        if (run.PendingCommandId is not null || tick < run.RetryAtTick)
        {
            return false;
        }

        while (run.Index < run.Plan.Steps.Count)
        {
            ProductionStep step = run.Plan.Steps[run.Index];
            if (step is GatherStep gather &&
                carried.GetValueOrDefault(gather.Item) >= RequiredGather(run.Plan, run.Index, gather))
            {
                run.Index++;
                run.StepGathered = 0;
                continue;
            }

            if (step is PlaceStep && run.StationPlaced)
            {
                run.Index++;
                run.StepGathered = 0;
                continue;
            }

            command = step switch
            {
                GatherStep missing => BuildGather(run, missing, hintFor, feet, tick),
                CraftStep craft => new CraftProductionCommand(craft.RecipeId, craft.Station),
                PlaceStep place => new PlaceProductionCommand(place.StationItem),
                _ => throw new InvalidOperationException($"Étape de production inconnue : {step.GetType().Name}."),
            };

            // Le trajet est armé et l'agent est encore loin : la récolte attend qu'il
            // soit à portée. La condition exige la case de l'agent ; sans elle (appel
            // hors exécution), l'étape part comme avant.
            if (step is GatherStep pendingGather &&
                run.SearchItem is not null &&
                feet is { } here &&
                hintFor?.Invoke(pendingGather.Item) is { } site &&
                Math.Abs((long)site.X - here.X) +
                Math.Abs((long)site.Y - here.Y) +
                Math.Abs((long)site.Z - here.Z) > GatherHintRadius)
            {
                command = null!;
                return false;
            }

            return true;
        }

        // Plan épuisé sans que l'objet final soit observé : la dernière étape a
        // peut-être été perdue, mais insister n'a plus de sens.
        _runs.Remove(agentId);
        AbandonedRuns++;
        return false;
    }

    /// <summary>
    /// Quantité que l'inventaire doit porter pour que l'étape de prélèvement
    /// <paramref name="step"/> soit sautée : sa quantité, et ce que les pas suivants
    /// du plan réservent déjà de la matière (entrées des fabrications à venir,
    /// moins les sorties et les prélèvements ultérieurs du même objet). Une matière
    /// portée mais réservée par un pas suivant ne fait donc pas sauter le prélèvement.
    /// </summary>
    private int RequiredGather(ProductionPlan plan, int index, GatherStep step)
    {
        int reserved = 0;
        for (int next = index + 1; next < plan.Steps.Count; next++)
        {
            switch (plan.Steps[next])
            {
                case GatherStep later when string.Equals(later.Item, step.Item, StringComparison.Ordinal):
                    reserved -= later.Quantity;
                    break;
                case CraftStep craft:
                    ProductionRecipe? recipe = _recipes.FirstOrDefault(
                        candidate => string.Equals(candidate.Id, craft.RecipeId, StringComparison.Ordinal));
                    if (recipe is not null)
                    {
                        foreach (ProductionIngredient input in recipe.Inputs)
                        {
                            if (string.Equals(input.Item, step.Item, StringComparison.Ordinal))
                            {
                                reserved += input.Quantity;
                            }
                        }
                    }

                    if (string.Equals(craft.OutputItem, step.Item, StringComparison.Ordinal))
                    {
                        reserved -= craft.OutputQuantity;
                    }

                    break;
            }
        }

        return Math.Max(step.Quantity, reserved);
    }

    /// <summary>
    /// Prépare un prélèvement, ou demande le trajet d'abord (REV-43).
    /// </summary>
    /// <remarks>
    /// L'hôte ne choisit une source que parmi ce que l'agent <b>perçoit</b> : envoyer
    /// la récolte depuis l'autre bout de la carte rend <c>source_not_found</c> à coup
    /// sûr, et le plan s'abandonne après cinq refus. Quand la case de l'agent est
    /// connue et qu'elle est hors du rayon d'indice, l'étape arme la prospection au
    /// lieu d'émettre : l'appelant conduit l'agent vers le gisement, et la récolte
    /// part quand il est arrivé.
    /// </remarks>
    private ProductionCommand BuildGather(
        ProductionRun run,
        GatherStep step,
        Func<string, PrismBlockPosition?>? hintFor,
        PrismBlockPosition? feet,
        long tick)
    {
        PrismBlockPosition? hint = hintFor?.Invoke(step.Item);
        if (hint is { } target && feet is { } position)
        {
            long distance =
                Math.Abs((long)target.X - position.X) +
                Math.Abs((long)target.Y - position.Y) +
                Math.Abs((long)target.Z - position.Z);
            if (distance > GatherHintRadius)
            {
                run.SearchItem = step.Item;
                run.SearchUntilTick = tick + SearchTicks;
                run.RetryAtTick = tick;
            }
        }

        // REV-43 (11 décembre 2026) : une prise porte une unité, jamais la quantité de l'étape.
        // Une macro qui demande deux blocs d'un coup n'en ramène qu'un quand le second n'est pas
        // à portée, et l'étape n'aboutit jamais. L'étape se répète ; `TryNext` la saute dès que
        // l'inventaire observé atteint la quantité demandée.
        return new GatherProductionCommand(step.Item, 1, hint);
    }

    /// <summary>Enregistre la commande émise : aucune autre ne partira avant son issue.</summary>
    public void MarkIssued(ulong agentId, string commandId)
        => MarkIssued(agentId, commandId, 0);

    /// <summary>
    /// Enregistre la commande émise avec son tick d'émission (REV-46) : sans lui, un
    /// engagement en vol ne dit pas depuis quand il attend son issue.
    /// </summary>
    public void MarkIssued(ulong agentId, string commandId, long tick)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(commandId);
        if (_runs.TryGetValue(agentId, out ProductionRun? run))
        {
            run.PendingCommandId = commandId;
            run.IssuedTick = tick;
        }
    }

    /// <summary>
    /// Engagements ouverts, un par agent, triés par agent (REV-46) : c'est la trace
    /// brute que lit l'observabilité — objectif, étape, commande en vol, échéance du
    /// prochain essai et motif de la dernière issue.
    /// </summary>
    public IReadOnlyList<ProductionEngagementObservation> ObserveEngagements()
    {
        var observed = new List<ProductionEngagementObservation>(_runs.Count);
        foreach ((ulong agentId, ProductionRun run) in _runs.OrderBy(pair => pair.Key))
        {
            string? step = run.Index < run.Plan.Steps.Count ? run.Plan.Steps[run.Index].Label : null;
            observed.Add(new ProductionEngagementObservation(
                agentId,
                run.Goal,
                run.Index,
                run.Plan.Steps.Count,
                step,
                run.PendingCommandId,
                run.IssuedTick,
                run.RetryAtTick,
                run.LastReason));
        }

        return observed;
    }

    /// <summary>L'hôte a publié <c>action_completed</c> : l'étape est franchie.</summary>
    public void MarkCompleted(ulong agentId, string commandId, long tick)
    {
        if (!_runs.TryGetValue(agentId, out ProductionRun? run) ||
            !string.Equals(run.PendingCommandId, commandId, StringComparison.Ordinal))
        {
            return;
        }

        run.PendingCommandId = null;
        run.IssuedTick = 0;
        run.Failures = 0;
        run.RetryAtTick = tick;
        bool stepReachedQuantity = true;
        if (run.Index < run.Plan.Steps.Count)
        {
            switch (run.Plan.Steps[run.Index])
            {
                case GatherStep gather:
                    // Une unité est entrée : l'étape ne se termine que si la quantité demandée
                    // est atteinte. Sinon elle reste à son index, et la prise suivante part sur
                    // une autre source perçue (REV-43).
                    GathersCompleted[gather.Item] = GathersCompleted.GetValueOrDefault(gather.Item) + 1;
                    run.StepGathered++;
                    stepReachedQuantity = run.StepGathered >= gather.Quantity;
                    break;
                case CraftStep:
                    CraftsCompleted++;
                    break;
            }
        }
        // L'étape a abouti : la source est trouvée, la prospection n'a plus d'objet.
        run.SearchItem = null;
        if (run.Index < run.Plan.Steps.Count &&
            run.Plan.Steps[run.Index] is PlaceStep placed)
        {
            run.StationPlaced = true;
            run.StationItem = placed.StationItem;
        }

        if (stepReachedQuantity)
        {
            run.Index++;
            run.StepGathered = 0;
        }
    }

    /// <summary>L'hôte a publié <c>action_failed</c> : réarmer l'étape, ou abandonner.</summary>
    public void MarkFailed(ulong agentId, string commandId, string reason, long tick)
    {
        if (!_runs.TryGetValue(agentId, out ProductionRun? run) ||
            !string.Equals(run.PendingCommandId, commandId, StringComparison.Ordinal))
        {
            // Le refus concerne une commande qui n'est plus en vol : il ne peut plus
            // armer d'étape, mais il ne doit pas disparaître du bilan (REV-43).
            StaleFailures++;
            return;
        }

        run.PendingCommandId = null;
        run.IssuedTick = 0;
        run.Failures++;
        // REV-46 : la raison de l'hôte est conservée telle quelle pour la trace.
        run.LastReason = reason;
        run.RetryAtTick = tick + _retryTicks;

        // `source_not_found` n'est pas un refus de l'hôte : c'est un agent qui ne
        // perçoit aucune source. Réessayer la même commande depuis la même case
        // ne peut pas mieux finir ; il faut aller voir ailleurs. L'étape courante
        // dit quelle matière manque.
        if (string.Equals(reason, "source_not_found", StringComparison.Ordinal) &&
            run.Index < run.Plan.Steps.Count &&
            run.Plan.Steps[run.Index] is GatherStep gather)
        {
            run.SearchItem = gather.Item;
            run.SearchUntilTick = tick + SearchTicks;
        }

        if (run.Failures >= MaxStepFailures)
        {
            _runs.Remove(agentId);
            AbandonedRuns++;
        }
    }

    /// <summary>
    /// Matière à prospecter, si une récolte vient d'échouer faute de source :
    /// l'appelant conduit l'agent vers un gisement de cette famille. La
    /// prospection expire d'elle-même après <see cref="SearchTicks"/>.
    /// </summary>
    public bool TrySearch(ulong agentId, long tick, out string item)
    {
        item = string.Empty;
        if (!_runs.TryGetValue(agentId, out ProductionRun? run) ||
            run.SearchItem is null ||
            tick >= run.SearchUntilTick)
        {
            return false;
        }

        item = run.SearchItem;
        return true;
    }

    /// <summary>
    /// La recette exige une station et l'agent n'en a pas posé : refus explicite
    /// <c>station_missing</c> (REV-43). Aucune commande n'est émise, mais le refus
    /// est compté et le plan attend un délai avant de le redemander, au lieu de
    /// supprimer l'étape en silence.
    /// </summary>
    public void NoteStationMissing(ulong agentId, long tick)
    {
        StationMissingRefusals++;
        if (_runs.TryGetValue(agentId, out ProductionRun? run))
        {
            run.RetryAtTick = tick + _retryTicks;
        }
    }

    /// <summary>
    /// L'inventaire observé porte l'objet final : la chaîne est <b>accomplie</b>. À
    /// appeler à chaque observation, sans attendre une nouvelle décision de
    /// production — l'objet satisfait le désir, donc <see cref="TryNext"/> ne
    /// serait plus rappelé et l'accomplissement passerait inaperçu.
    /// </summary>
    public void ObserveInventory(ulong agentId, IReadOnlyDictionary<string, int> carried)
    {
        ArgumentNullException.ThrowIfNull(carried);
        if (_runs.TryGetValue(agentId, out ProductionRun? run) &&
            carried.GetValueOrDefault(run.Goal) > 0)
        {
            _runs.Remove(agentId);
            CompletedRuns++;
            CompletedGoals.Add(run.Goal);
        }
    }

    /// <summary>Oublie un agent (arrêt, restauration, nouveau run).</summary>
    public void Forget(ulong agentId) => _runs.Remove(agentId);

    /// <summary>Vrai si la station de l'agent est posée (pour choisir la cible du craft).</summary>
    public bool HasStation(ulong agentId) =>
        _runs.TryGetValue(agentId, out ProductionRun? run) && run.StationPlaced;

    /// <summary>Objet-station posé par l'agent, ou <c>null</c>.</summary>
    public string? StationItem(ulong agentId) =>
        _runs.TryGetValue(agentId, out ProductionRun? run) ? run.StationItem : null;

    /// <summary>
    /// Capture l'état de l'exécutif au checkpoint : plans en cours (étapes, index,
    /// commande en vol, échecs, prospection) et compteurs de bilan. Sans les plans,
    /// une reprise réémet une commande déjà en vol ou reconstruit un plan différent.
    /// </summary>
    public ProductionExecutiveState CaptureState()
    {
        var state = new ProductionExecutiveState
        {
            CompletedRuns = CompletedRuns,
            AbandonedRuns = AbandonedRuns,
            UnsupportedGoals = UnsupportedGoals.ToList(),
            StationMissingRefusals = StationMissingRefusals,
            StaleFailures = StaleFailures,
            GatherMissOffApproach = GatherMissOffApproach,
            GatherMissUnperceived = GatherMissUnperceived,
            CraftsCompleted = CraftsCompleted,
            CompletedGoals = CompletedGoals.ToList(),
            GathersCompleted = GathersCompleted
                .Select(static pair => new BridgeCarriedKeyEntry { Item = pair.Key, Quantity = pair.Value })
                .ToList(),
        };
        foreach ((ulong agentId, ProductionRun run) in _runs.OrderBy(static pair => pair.Key))
        {
            state.Runs.Add(new ProductionRunState
            {
                AgentId = agentId,
                Goal = run.Goal,
                Truncated = run.Plan.Truncated,
                Steps = run.Plan.Steps.Select(static step => step switch
                {
                    GatherStep gather => new ProductionStepState
                    {
                        Kind = "gather",
                        Item = gather.Item,
                        Quantity = gather.Quantity,
                    },
                    CraftStep craft => new ProductionStepState
                    {
                        Kind = "craft",
                        RecipeId = craft.RecipeId,
                        OutputItem = craft.OutputItem,
                        OutputQuantity = craft.OutputQuantity,
                        Station = craft.Station,
                    },
                    PlaceStep place => new ProductionStepState
                    {
                        Kind = "place",
                        StationItem = place.StationItem,
                    },
                    _ => throw new InvalidOperationException(
                        $"Étape de production inconnue : {step.GetType().Name}."),
                }).ToList(),
                Index = run.Index,
                PendingCommandId = run.PendingCommandId,
                IssuedTick = run.IssuedTick,
                LastReason = run.LastReason,
                Failures = run.Failures,
                RetryAtTick = run.RetryAtTick,
                StationPlaced = run.StationPlaced,
                StationItem = run.StationItem,
                SearchItem = run.SearchItem,
                LastStallTrace = run.LastStallTrace,
                SearchUntilTick = run.SearchUntilTick,
                StepGathered = run.StepGathered,
            });
        }

        return state;
    }

    /// <summary>Restaure l'état capturé par <see cref="CaptureState"/> dans un exécutif neuf.</summary>
    public void RestoreState(ProductionExecutiveState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _runs.Clear();
        foreach (ProductionRunState runState in state.Runs.OrderBy(static run => run.AgentId))
        {
            if (runState.AgentId == 0 || string.IsNullOrWhiteSpace(runState.Goal))
            {
                throw new InvalidDataException("Plan de production restauré invalide (agent ou objectif absent).");
            }

            var steps = new List<ProductionStep>(runState.Steps.Count);
            foreach (ProductionStepState step in runState.Steps)
            {
                steps.Add(step.Kind switch
                {
                    "gather" => new GatherStep(
                        step.Item ?? throw new InvalidDataException("Étape « gather » sans objet."),
                        step.Quantity),
                    "craft" => new CraftStep(
                        step.RecipeId ?? throw new InvalidDataException("Étape « craft » sans recette."),
                        step.OutputItem ?? throw new InvalidDataException("Étape « craft » sans sortie."),
                        step.OutputQuantity,
                        step.Station),
                    "place" => new PlaceStep(
                        step.StationItem ?? throw new InvalidDataException("Étape « place » sans station.")),
                    _ => throw new InvalidDataException($"Étape de production restaurée inconnue : « {step.Kind} »."),
                });
            }

            var run = new ProductionRun(runState.Goal, new ProductionPlan(runState.Goal, steps, runState.Truncated))
            {
                Index = runState.Index,
                PendingCommandId = runState.PendingCommandId,
                IssuedTick = runState.IssuedTick,
                LastReason = runState.LastReason,
                Failures = runState.Failures,
                RetryAtTick = runState.RetryAtTick,
                StationPlaced = runState.StationPlaced,
                StationItem = runState.StationItem,
                SearchItem = runState.SearchItem,
                LastStallTrace = runState.LastStallTrace,
                SearchUntilTick = runState.SearchUntilTick,
                StepGathered = runState.StepGathered,
            };
            _runs[runState.AgentId] = run;
        }

        CompletedRuns = state.CompletedRuns;
        AbandonedRuns = state.AbandonedRuns;
        UnsupportedGoals.Clear();
        UnsupportedGoals.UnionWith(state.UnsupportedGoals);
        StationMissingRefusals = state.StationMissingRefusals;
        StaleFailures = state.StaleFailures;
        GatherMissOffApproach = state.GatherMissOffApproach;
        GatherMissUnperceived = state.GatherMissUnperceived;
        GathersCompleted.Clear();
        foreach (BridgeCarriedKeyEntry entry in state.GathersCompleted)
        {
            GathersCompleted[entry.Item] = entry.Quantity;
        }

        CraftsCompleted = state.CraftsCompleted;
        CompletedGoals.Clear();
        CompletedGoals.UnionWith(state.CompletedGoals);
    }

    private sealed class ProductionRun
    {
        public ProductionRun(string goal, ProductionPlan plan)
        {
            Goal = goal;
            Plan = plan;
        }

        public string Goal { get; }

        public ProductionPlan Plan { get; }

        public int Index { get; set; }

        public string? PendingCommandId { get; set; }

        /// <summary>Tick d'émission de la commande en vol (REV-46), 0 hors vol.</summary>
        public long IssuedTick { get; set; }

        /// <summary>Motif brut de la dernière issue d'action (REV-46), <c>null</c> avant tout refus.</summary>
        public string? LastReason { get; set; }

        public int Failures { get; set; }

        public long RetryAtTick { get; set; }

        public bool StationPlaced { get; set; }

        public string? StationItem { get; set; }

        public string? SearchItem { get; set; }

        /// <summary>Dernier tick tracé comme immobile (REV-121), 0 avant la première trace.</summary>
        public long LastStallTrace { get; set; }

        public long SearchUntilTick { get; set; }

        /// <summary>Unités déjà prélevées pour l'étape de récolte courante (REV-43).</summary>
        public int StepGathered { get; set; }
    }
}
