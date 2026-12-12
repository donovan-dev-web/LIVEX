// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Section de configuration (CommunicationSettings).

namespace Simulation.Core.Configuration;

public sealed class CommunicationSettings
{
    /// <summary>Max d'envois par entité et par tick (5 ; calibration B1 : 1).</summary>
    public int MaxSendsPerTick { get; set; } = 1;

    /// <summary>Max de réceptions traitées par tick et par entité (3 ; calibration B1 : 1).</summary>
    public int MaxReceivesPerTick { get; set; } = 1;

    /// <summary>
    /// Partage d'une perception en pulsation <c>Information</c> (REV-02, décisions P1
    /// et P3 du 10 décembre 2026) : un agent perçoit un fait qu'il <b>ne croit pas
    /// encore</b> et le partage, une pulsation par tick au plus, dans le budget
    /// d'envoi commun <see cref="MaxSendsPerTick"/>. Partager un fait déjà cru
    /// n'apprend rien au pair et sature le canal : seule l'originalité d'un partage
    /// lui donne sa valeur.
    /// <para>
    /// <b>Faux par défaut</b> : l'activer change la trajectoire (des croyances
    /// viennent des pairs, donc des décisions et des positions), et cette activation
    /// par défaut appartient à la passe unique de recalage REV-39. Le mode couplé
    /// seul est concerné : la boucle locale émet déjà ses pulsations de perception.
    /// </para>
    /// </summary>
    public bool ShareObservedFacts { get; set; }

    /// <summary>Probabilité d'incompréhension d'un message reçu (0.05).</summary>
    public double IncomprehensionRate { get; set; } = 0.05;

    /// <summary>Décroissance de confiance inter-entités (0.9, valeurs relatives au trust).</summary>
    public double TrustDecay { get; set; } = 0.9;

    /// <summary>Portée effective de transmission d'une pulsation (50 u., valeur de référence REV-39).</summary>
    public int TransmissionRange { get; set; } = 50;

    /// <summary>
    /// Relais entité-à-entité actif (SYNE-050) — <b>vrai par défaut</b> depuis
    /// REV-73 (pile complète) ; <c>--disable relay</c> le retire. Les coûts
    /// énergétiques restent neutres : relayer ne coûte pas d'énergie par défaut.
    /// </summary>
    public bool RelayEnabled { get; set; } = true;

    /// <summary>Nombre maximal de sauts d'un message relayé (anti-boucle, borne de dégradation).</summary>
    public int MaxHops { get; set; } = 2;

    /// <summary>
    /// Coût énergétique d'émission — : <c>sendEnergyCost + payload × sendEnergyPayloadFactor</c>
    /// (0.5 + p×0.1 hérités ; **neutres depuis la calibration B1** : à ~0,2 envoi/agent/tick
    /// l'envoi coûtait ~0,12 énergie/tick, soit 4× le coût de déplacement recalibré).
    /// </summary>
    public double SendEnergyCost { get; set; } = 0;

    public double SendEnergyPayloadFactor { get; set; } = 0;

    /// <summary>Coût énergétique de réception — (neutre depuis la calibration B1).</summary>
    public double ReceiveEnergyCost { get; set; } = 0;

    public double ReceiveEnergyPayloadFactor { get; set; } = 0;

    /// <summary>Décroissance de confiance par relais — : <c>confidence × hopConfidenceDecay</c> (0.9, ≈ 10 %/hop).</summary>
    public double HopConfidenceDecay { get; set; } = 0.9;
}
