// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : CognitionPipeline - partie couplée (P9) : délibération pilotée par les
//        observations externes, sans perception ni exécution locale.

namespace Simulation.Core.Cognition;

using Simulation.Core.Actions;
using Simulation.Core.Entities;
using Simulation.Core.Performance;
using Simulation.Core.Social;

public sealed partial class CognitionPipeline
{
    /// <summary>
    /// Exécute la cognition d'un tick couplé : délibération individuelle, puis
    /// influence d'un consensus de groupe uniquement si l'agent n'a pas de choix
    /// individuel valide, et enfin communication/groupes. Renvoie les décisions
    /// du tick, à traduire en commandes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Différence avec <see cref="Step"/> : rien n'est perçu localement (les
    /// observations viennent de PRISM, via <see cref="ApplyExternalObservations"/>)
    /// et <b>rien n'est exécuté</b> — l'action appartient au monde externe, SYNE ne
    /// fait que la décider. Les conséquences locales (déplacement, prélèvement,
    /// construction) ne sont donc jamais appliquées deux fois.
    /// </para>
    /// <para>
    /// SYNE conserve l'autorité sur cognition, communication et groupes. Il ne
    /// crée ni ne retire d'entité dans le monde couplé : cycle de vie physique et
    /// régénération des réserves restent hors de ce chemin.
    /// </para>
    /// <para>
    /// La décision renvoyée porte l'action <b>effectivement retenue</b> (étape de
    /// plan courante), pas seulement l'intention délibérée : c'est elle que la
    /// boucle couplée traduit en commande.
    /// </para>
    /// </remarks>
    public IReadOnlyList<DecisionRecord> StepCoupled(
        ulong currentTick,
        IReadOnlyDictionary<string, ExchangeItemProfile>? exchangeItems = null)
    {
        _exchangeItems = exchangeItems is null
            ? new Dictionary<string, ExchangeItemProfile>(StringComparer.Ordinal)
            : new Dictionary<string, ExchangeItemProfile>(exchangeItems, StringComparer.Ordinal);
        NeedsProbe.SetTick(currentTick);
        List<Entity> ordered = _world.Entities
            .OrderBy(entity => entity.Id.Value)
            .ToList();

        var decisions = new List<DecisionRecord>(ordered.Count);
        foreach (Entity entity in ordered)
        {
            MindState mind = GetOrCreate(entity.Id.Value, entity);
            mind.Factors ??= new AgentFactors(entity.Traits);
            mind.DeliberatedThisTick = false;
            mind.InterruptedThisTick = false;
            mind.DecisionStateThisTick = DecisionState.None;
            // REV-46 : la trace de plan est celle du tick courant, jamais celle d'hier.
            mind.LastPlanTrace = null;

            mind.Needs.Advance(_options.Agents.Needs);
            // REV-126 : la courbe des besoins, une ligne par tick et par agent.
            NeedsProbe.Emit(currentTick, entity.Id.Value, mind.Needs, _options.Agents.Needs);

            GroupDecisionPreference? groupPreference = _groups.DecisionForMember(entity.Id.Value);
            DesireKind chosenKind = Deliberate(mind, entity, currentTick, groupPreference);

            // Une absence de décision n'est pas une commande : `Missing` et `None`
            // restent dehors (même règle que la trace d'observabilité).
            if (mind.LastDecisionRecord is { } record && !record.Missing && record.State != DecisionState.None)
            {
                decisions.Add(record with { Chosen = chosenKind });
            }
        }

        // Une seule décroissance par tick (REV-01 C1, corrigé en REV-39) : `StepSocialSystems`
        // applique déjà `Beliefs.Tick`, `Spatial.Tick` et `Trust.Tick`, exactement comme le chemin
        // local `Step`. Les appliquer aussi ici donnait 0,81 au lieu de 0,9 par tick.
        StepSocialSystems(currentTick, ordered, managePopulation: false);

        return decisions;
    }

    /// <summary>
    /// Applique la satisfaction d'une consommation <b>exécutée par le monde externe</b>
    /// (REV-76, 12 décembre 2026).
    /// </summary>
    /// <remarks>
    /// <para>
    /// En mode couplé, SYNE ne passe pas par <c>ActionExecutor</c> : c'est PRISM qui
    /// exécute <c>Consommer</c> et qui publie <c>item_consumed</c>. Sans cet appel, la
    /// faim et la soif montaient jusqu'à 100 et n'en redescendaient jamais, même quand
    /// l'hôte acceptait la commande : mesuré sur 2 000 ticks, 1 391 décisions <c>Eat</c>
    /// et zéro baisse de la faim (REV-76).
    /// </para>
    /// <para>
    /// Le montant vient du catalogue d'actions de SYNE (30 points par <c>Eat</c> ou
    /// <c>Drink</c> par défaut) : la satisfaction appartient à la cognition, pas au
    /// contenu de monde, et le pack ne peut donc pas la modifier.
    /// </para>
    /// </remarks>
    public void ApplyExternalConsumption(
        ulong entityId,
        DesireKind kind,
        ConsumptionProbeContext? probeContext = null)
    {
        if (kind is not (DesireKind.Eat or DesireKind.Drink) || !HasMind(entityId))
        {
            return;
        }

        MindState mind = MindOf(entityId);
        ActionDefinition definition = _catalog[kind];
        if (definition.EnergyCost > 0.0)
        {
            mind.Needs.ExertEnergy(definition.EnergyCost);
        }

        if (definition.EnergyRecovery > 0.0)
        {
            mind.Needs.RecoverEnergy(definition.EnergyRecovery);
        }

        if (kind == DesireKind.Eat)
        {
            double before = mind.Needs.Hunger;
            mind.Needs.RecoverHunger(definition.HungerRecovery);
            NeedsProbe.EmitRecovery(
                NeedsProbe.CurrentTick, entityId, "faim", definition.HungerRecovery, before, mind.Needs.Hunger);
            if (probeContext is not null)
            {
                ConsumptionProbe.RecordHungerDrop(
                    NeedsProbe.CurrentTick,
                    entityId,
                    "faim",
                    before,
                    mind.Needs.Hunger,
                    mind.CarriedCount("flatbread"),
                    probeContext);
            }
        }
        else
        {
            double before = mind.Needs.Thirst;
            mind.Needs.RecoverThirst(definition.ThirstRecovery);
            NeedsProbe.EmitRecovery(
                NeedsProbe.CurrentTick, entityId, "soif", definition.ThirstRecovery, before, mind.Needs.Thirst);
        }
    }
}
