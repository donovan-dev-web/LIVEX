// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Désir agricole (REV-92) : cultiver une parcelle crue, avec une graine portée.

using Simulation.Core.World;

namespace Simulation.Core.Cognition;

/// <summary>
/// Agriculture (REV-92) : un désir <b>instrumental</b> — la terre et la graine
/// sont des connaissances, la culture est une capacité offerte.
/// </summary>
/// <remarks>
/// <para>
/// <b>Ce que ce fichier ne fait pas.</b> Il n'écrit aucune règle du type « si la
/// faim dépasse X, planter ». Il rend un candidat quand deux faits sont vrais :
/// l'agent <b>porte une graine</b> (inventaire observé) et il <b>croit une
/// parcelle</b> (sol nu ou terre labourée perçu). La faim n'entre pas ici : elle
/// entre dans l'utilité, comme pour toutes les actions.
/// </para>
/// <para>
/// <b>Pourquoi la graine est exigée.</b> Le monde refuse <c>Cultiver</c> sans
/// graine en main (<c>item_missing</c>) : proposer une action que le monde
/// refusera serait une croyance fausse. La graine est donc une précondition de
/// la capacité, pas une consigne de comportement.
/// </para>
/// <para>
/// <b>Le nom de la graine.</b> Le pack minimal nomme la graine <c>wheat_seed</c>
/// (objet de contenu). Ce nom est une donnée de contenu, pas une règle : il est
/// isolé ici, et la question ouverte du rapport est de le lire du pack plutôt
/// que de le nommer dans le cœur.
/// </para>
/// </remarks>
public static class AgriculturalDesires
{
    /// <summary>Objet de contenu semé par la macro <c>Cultiver</c> du pack minimal.</summary>
    public const string SeedItemKey = "wheat_seed";

    /// <summary>
    /// Outil que la macro <c>Cultiver</c> exige pour labourer (REV-105). Cet objet
    /// n'est <b>jamais donné</b> : il est un but de production, dérivé du graphe de
    /// recettes (<c>craft_workbench</c> → <c>make_handle</c> + <c>make_stone_head</c> →
    /// <c>craft_stone_hoe</c>). Le nom est une donnée de contenu, isolée ici.
    /// </summary>
    public const string ToolItemKey = "stone_hoe";

    /// <summary>Vrai si l'agent porte l'outil de labour (inventaire observé).</summary>
    public static bool CarriesTool(MindState mind)
    {
        ArgumentNullException.ThrowIfNull(mind);
        return mind.CarriedCount(ToolItemKey) > 0;
    }

    /// <summary>
    /// Capacité effective de l'étape agricole : obtenir la graine si elle n'est
    /// pas portée, sinon semer exige la graine <b>et</b> la houe (REV-105). Sans
    /// cette garde, l'hystérésis conservait l'intention `Cultivate` après l'entrée
    /// en possession de la graine et lançait `Cultiver` sans houe, refusé en
    /// `tool_missing` en boucle.
    /// </summary>
    public static bool CanAct(MindState mind, CognitionKnowledge? knowledge)
    {
        ArgumentNullException.ThrowIfNull(mind);
        if (mind.CarriedCount(SeedItemKey) > 0)
        {
            return CarriesTool(mind) && knowledge?.Parcel is not null;
        }

        return knowledge?.SeedSource is not null;
    }

    /// <summary>
    /// Prochaine étape de l'intention agricole, ou <c>null</c> si la capacité
    /// n'est pas disponible : aucune parcelle crue, et aucune graine ni source de
    /// graine crue. Aucune autre condition.
    /// </summary>
    /// <remarks>
    /// <para>
    /// REV-93 : l'intention reste la même (cultiver), mais elle a maintenant deux
    /// entrées. Si l'agent <b>porte</b> une graine, la cible est la parcelle et le
    /// pont émet <c>Cultiver</c>. Sinon, si l'agent <b>croit</b> un bloc qui rend
    /// une graine, la cible est ce bloc : la graine est un <b>moyen</b>, pas une
    /// consigne. Une fois la graine en main, l'étape suivante se déduit de l'état
    /// du monde, pas d'une règle de comportement.
    /// </para>
    /// <para>
    /// <b>Pourquoi la parcelle reste exigée.</b> Sans parcelle crue, une graine ne
    /// mène à rien : le désir serait une impasse. Exiger les deux garde la
    /// croyance honnête (on ne cherche une graine que pour semer quelque part).
    /// </para>
    /// </remarks>
    public static GoalTarget? Evaluate(MindState mind, CognitionKnowledge? knowledge)
    {
        ArgumentNullException.ThrowIfNull(mind);

        // REV-99 : la précondition est « une graine est disponible » — portée,
        // ou source de graine crue (à portée de la connaissance, pas forcément
        // de la perception du tick). La parcelle se vérifie au moment de choisir
        // la cible de `Cultiver`, pas à l'entrée du désir.
        if (mind.CarriedCount(SeedItemKey) > 0)
        {
            return knowledge?.Parcel;
        }

        return knowledge?.SeedSource;
    }
}
