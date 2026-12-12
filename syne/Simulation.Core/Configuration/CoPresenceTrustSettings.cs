// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Section de configuration (CoPresenceTrustSettings) — confiance par co-présence (REV-02).

namespace Simulation.Core.Configuration;

/// <summary>
/// Confiance par co-présence (REV-02, décision P2 du 10 décembre 2026) : deux
/// agents présents dans le rayon gagnent une confiance réciproque bornée, une
/// fois par tick. La règle est <b>explicite et séparée</b> de la communication,
/// pour qu'une campagne puisse l'étudier sans effet caché.
/// <para>
/// <b>Vraie par défaut</b> depuis REV-73 (règle du projet : la pile complète est
/// la configuration de référence) ; <c>--disable co-presence</c> la retire. Les
/// valeurs de <see cref="Radius"/>, <see cref="BonusPerTick"/> et
/// <see cref="Ceiling"/> restent des <b>paramètres de campagne</b> : un protocole
/// (E1) peut les fixer et les dater, le défaut n'est qu'une activation sans
/// réglage.
/// </para>
/// <para>
/// Motif : sans cette règle, un profil qui coupe la communication
/// (<c>maxSendsPerTick = 0</c>) rend la confiance inatteignable — aucun message,
/// donc aucune interaction, donc aucun groupe. Le bras « groupe » d'E1 mesurerait
/// zéro par construction.
/// </para>
/// </summary>
public sealed class CoPresenceTrustSettings
{
    /// <summary>
    /// Active le bonus de co-présence. <b>Vrai par défaut</b> (pile complète) :
    /// le drapeau <c>--disable co-presence</c> le retire.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Distance horizontale maximale, en blocs. Au-delà, aucune confiance n'est
    /// établie : la co-présence reste une information locale.
    /// </summary>
    public double Radius { get; set; } = 6.0;

    /// <summary>
    /// Confiance ajoutée, en chaque sens, une fois par tick et par paire présente.
    /// Valeur choisie pour franchir le seuil de liaison (<c>groups.trustThreshold</c>,
    /// 0,3) malgré la décroissance en vigueur ; à revalider dans la passe REV-39,
    /// qui change cette décroissance.
    /// </summary>
    public double BonusPerTick { get; set; } = 0.08;

    /// <summary>
    /// Plafond du bonus de co-présence, dans [0, 1]. La co-présence ne peut pas
    /// porter seule une confiance maximale : une relation entretenue par un échange
    /// doit rester plus forte qu'un simple voisinage.
    /// </summary>
    public double Ceiling { get; set; } = 0.5;
}
