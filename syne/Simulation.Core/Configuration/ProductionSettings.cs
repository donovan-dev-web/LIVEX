// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Section de configuration (ProductionSettings) — désir de production (SYNE-223).

namespace Simulation.Core.Configuration;

/// <summary>
/// Désir de <b>production</b> (SYNE-223, étape 4) : au lieu de ne viser que des
/// besoins physiologiques, l'agent poursuit un <b>objet à fabriquer</b> et laisse
/// la décomposition recette → sous-recettes → prélèvements au planificateur.
/// </summary>
/// <remarks>
/// <para>
/// La section est <b>activée par défaut</b> (règle du projet : la pile complète
/// est la configuration de référence, tous les modules allumés). Les drapeaux
/// servent à <b>retirer</b> une capacité pour tester une procédure précise :
/// <c>--no-production</c> désactive la production, <c>--production &lt;objets&gt;</c>
/// choisit les objectifs.
/// </para>
/// <para>
/// Tant qu'elle n'est pas câblée à un exécutif de production, la section est
/// inerte : elle ne change aucune trajectoire locale. En mode couplé PRISM, elle
/// allume l'exécutif de production du pack de contenu.
/// </para>
/// <para>
/// Un objectif est un <b>identifiant d'objet</b> du pack de contenu (par exemple
/// <c>stone_pickaxe</c> ou <c>chest</c>) — jamais une suite d'étapes. Le plan est
/// dérivé des recettes connues : c'est un but, pas un script.
/// </para>
/// <para>
/// Quand plusieurs objectifs sont déclarés, ils sont répartis
/// <b>déterministement</b> entre les esprits (identifiant d'entité modulo le
/// nombre d'objectifs), comme les chaînes de la campagne R1 : un run peut ainsi
/// exercer plusieurs chaînes sans qu'un agent reçoive un plan écrit.
/// </para>
/// </remarks>
public sealed class ProductionSettings
{
    /// <summary>Active le désir de production (vrai par défaut : la pile complète est la référence).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Objets visés, en identifiants de contenu. Un objectif par défaut
    /// (<c>stone_pickaxe</c>, l'objectif des campagnes R1) pour que la production
    /// tourne sans configuration ; le validateur refuse une section active sans
    /// objectif, et <c>--no-production</c> vide la liste en désactivant.
    /// </summary>
    public List<string> Goals { get; set; } = ["stone_pickaxe"];

    /// <summary>
    /// Bénéfice d'utilité de l'objectif, du même ordre que les désirs
    /// instrumentaux (plafond 60). Calibré à 110 (REV-134/REV-135, décision de
    /// Donovan) pour que `Produce` (0,51 × 110 = 56,1 aligné) passe devant
    /// l'exploration oisive ; les besoins critiques priment par leur urgence
    /// (REV-135).
    /// </summary>
    public double Benefit { get; set; } = 110.0;

    /// <summary>
    /// Borne de nœuds du graphe de recettes déplié. Une recette cyclique ou un
    /// pack trop profond s'arrête proprement au lieu de faire exploser le plan.
    /// </summary>
    public int MaxPlanNodes { get; set; } = 128;

    /// <summary>
    /// Délai minimal avant de redemander une étape refusée par l'hôte (ticks).
    /// Un refus est un fait : la même commande n'est pas renvoyée aussitôt.
    /// </summary>
    public int RetryTicks { get; set; } = 30;
}
