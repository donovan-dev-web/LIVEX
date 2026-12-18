// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Section de configuration (WorldSettings).

namespace Simulation.Core.Configuration;

/// <summary>
/// Section <c>world</c> de la configuration. Elle ne porte que des propriétés du
/// monde <b>observé</b> : la géométrie (grille, obstacles, gisements) appartient
/// à PRISM (SYNE-220 étape 3c, REV-45). Les clés <c>world.events</c>,
/// <c>world.obstacles</c>, <c>world.obstacleLayout</c> et <c>world.books</c> ont
/// été retirées le 12 décembre 2026 (REV-75) : aucune n'avait de fonction.
/// </summary>
public sealed class WorldSettings
{
    /// <summary>
    /// Mètres par unité SYNE — clé <b>informative</b>, jamais
    /// utilisée dans un calcul du moteur : elle est seulement transmise aux
    /// clients (PRISM : échelle k = 100 uu / unité, 1 unité = 1 m).
    /// Défaut 1,0 (unité = mètre) ; doit être &gt; 0.
    /// </summary>
    public double MetersPerUnit { get; set; } = 1.0;

    /// <summary>
    /// Cycle de saisons (SYNE-072) : objet <c>world.seasons</c> — l'ancien drapeau
    /// booléen homonyme (mort, jamais consommé) est remplacé par ce bloc actif.
    /// Voir <see cref="SeasonSettings"/>.
    /// </summary>
    public SeasonSettings Seasons { get; set; } = new();

    /// <summary>
    /// Zones de territoire (SYNE-073) :
    /// bloc <c>world.territories</c>. V0.1 : concept d'**observation** — la
    /// présence des entités dans une zone délimite le territoire effectif,
    /// suivi par la boucle et émis sans aucun comportement agentique.
    /// </summary>
    public TerritorySettings Territories { get; set; } = new();

    /// <summary>
    /// SYNE-220 étape 2 (bascule par profil) : quand vrai, SYNE ne génère
    /// plus de monde local et s'appuie sur un adaptateur externe (PRISM) via
    /// <see cref="Simulation.Core.World.PrismWorldAdapter"/>. Le monde local
    /// reste le défaut pour la compatibilité.
    /// </summary>
    public bool ExternalWorld { get; set; }

    /// <summary>
    /// Permutation des places d'apparition entre agents (option de campagne, REV-146).
    /// Quand vrai, le plan déterministe de <c>PrismWorldGrid.PlanSpawns</c> est permuté
    /// par un tirage xoshiro256** initialisé avec la graine de campagne (<c>--seed</c>
    /// ou <c>random.seed</c> ; jamais <c>--prism-seed</c>, qui est la graine fixe du
    /// monde PRISM). <b>Faux par défaut</b> : sans l'option, le moteur et l'affectation
    /// agent ↔ case restent inchangés.
    /// </summary>
    public bool ShuffleSpawnAssignment { get; set; }
}
