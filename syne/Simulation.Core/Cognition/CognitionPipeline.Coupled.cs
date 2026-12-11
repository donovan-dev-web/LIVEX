// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : CognitionPipeline - partie couplée (P9) : délibération pilotée par les
//        observations externes, sans perception ni exécution locale.

namespace Simulation.Core.Cognition;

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
}
