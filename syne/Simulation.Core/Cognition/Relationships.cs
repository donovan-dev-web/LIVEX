// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Rapport inter-entités (table « relationships ») : niveau de confiance 0-1 envers chaque pair connu.

using Simulation.Core.Configuration;

namespace Simulation.Core.Cognition;

/// <summary>
/// Rapport inter-entités
/// — table « relationships » : niveau de confiance 0-1 envers
/// chaque pair connu.
///
/// <list type="bullet">
/// <item><b>Décroissance</b> : en l'absence d'interaction dans la tickée, la
///  confiance est multipliée par <c>decayFactor</c> (défaut 0.9, trustDecay) ;</item>
/// <item><b>Vérité constatée</b> : la confiance augmente (bonus de véracité) ;</item>
/// <item><b>Mensonge constaté</b> : la confiance est pénalisée (pénalité de tromperie).</item>
/// </list>
///
/// Déterminisme : toutes les opérations sont commutatives et les itérations
/// s'effectuent sur des listes triées par identifiant de pair.
/// </summary>
public sealed class Relationships
{
    private readonly Dictionary<ulong, double> _byPeer = new();
    private readonly HashSet<ulong> _interactedThisCycle = new();

    public Relationships()
    {
    }

    public Relationships(TrustSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Settings = settings;
    }

    /// <summary>Configuration de confiance (table des réglages).</summary>
    public TrustSettings Settings { get; } = new();

    public int Count => _byPeer.Count;

    /// <summary>Confiance envers le pair <paramref name="peerId"/> (0.0 si inconnu).</summary>
    public double TrustWith(ulong peerId) => _byPeer.TryGetValue(peerId, out double trust) ? trust : 0.0;

    /// <summary>L'entité a-t-elle une relation établie avec ce pair ?</summary>
    public bool Knows(ulong peerId) => _byPeer.ContainsKey(peerId);

    /// <summary>
    /// Interaction : première rencontre → confiance initiale ; relation connue →
    /// renforcement (bonus de véracité, plafonné à 1.0) puis marquage pour la
    /// tickée courante (pas de décroissance ce tick).
    /// </summary>
    public double Interact(ulong peerId)
    {
        double updated;
        if (Knows(peerId))
        {
            updated = Math.Min(1.0, _byPeer[peerId] + Settings.TruthBonus);
        }
        else
        {
            updated = Settings.InitialTrust;
        }

        _byPeer[peerId] = updated;
        _interactedThisCycle.Add(peerId);
        return updated;
    }

    /// <summary>
    /// Mensonge constaté : pénalité appliquée,
    /// plancher 0.0. Le pair reste marqué comme « interagi » ce cycle : une
    /// tromperie constitue bien une interaction.
    /// </summary>
    public double ObserveDeception(ulong peerId) => Penalize(peerId, Settings.LiePenalty);

    /// <summary>
    /// Renforce la confiance envers un pair <b>sans marquer d'interaction</b> :
    /// support de la confiance par co-présence (REV-02, décision P2), où le simple
    /// voisinage n'est pas un échange. Le bonus ne retire jamais de confiance, ne
    /// dépasse jamais <paramref name="ceiling"/> et laisse la décroissance du tick
    /// s'appliquer normalement.
    /// </summary>
    /// <returns>La confiance retenue après l'opération.</returns>
    public double Strengthen(ulong peerId, double amount, double ceiling)
    {
        if (amount <= 0.0)
        {
            return TrustWith(peerId);
        }

        double current = TrustWith(peerId);
        double updated = Math.Min(current + amount, Math.Clamp(ceiling, 0.0, 1.0));
        if (updated <= current)
        {
            return current;
        }

        _byPeer[peerId] = updated;
        return updated;
    }

    /// <summary>
    /// Pénalité générique de confiance (plancher 0.0) — support de
    /// <see cref="ObserveDeception"/> et des ruptures d'engagement (D5 :
    /// <c>agents.trust.commitmentPenalty</c>). Le pair est marqué « interagi ».
    /// </summary>
    public double Penalize(ulong peerId, double amount)
    {
        double updated = Math.Max(0.0, TrustWith(peerId) - amount);
        _byPeer[peerId] = updated;
        _interactedThisCycle.Add(peerId);
        return updated;
    }

    /// <summary>
    /// Récompense générique de confiance (plafond 1.0) — engagement tenu (D5 :
    /// <c>agents.trust.commitmentBonus</c>). Le pair est marqué « interagi ».
    /// </summary>
    public double Reward(ulong peerId, double amount)
    {
        double updated = Math.Min(1.0, TrustWith(peerId) + amount);
        _byPeer[peerId] = updated;
        _interactedThisCycle.Add(peerId);
        return updated;
    }

    /// <summary>
    /// Fin de tickée : décroissance <c>trust × decayFactor</c> de chaque relation
    /// sans interaction à ce cycle, puis remise à zéro du marqueur de cycle.
    /// </summary>
    public void Tick()
    {
        foreach (ulong peer in SortedPeers())
        {
            if (_interactedThisCycle.Contains(peer))
            {
                continue;
            }

            _byPeer[peer] = Math.Max(0.0, _byPeer[peer] * Settings.DecayFactorPerTick);
        }

        _interactedThisCycle.Clear();
    }

    /// <summary>Relations (pair, confiance) triées par identifiant de pair — ordre d'émission stable.</summary>
    public IReadOnlyList<(ulong PeerId, double Trust)> Snapshot()
    {
        var result = new List<(ulong PeerId, double Trust)>(_byPeer.Count);
        foreach (ulong peer in SortedPeers())
        {
            result.Add((peer, _byPeer[peer]));
        }

        return result;
    }

    /// <summary>Restauration des relations établies (persistance bit-à-bit).</summary>
    internal void RestoreState(IEnumerable<(ulong PeerId, double Trust)> relations)
    {
        ArgumentNullException.ThrowIfNull(relations);
        _byPeer.Clear();
        foreach ((ulong peerId, double trust) in relations)
        {
            _byPeer[peerId] = trust;
        }
    }

    private List<ulong> SortedPeers()
    {
        var peers = new List<ulong>(_byPeer.Keys);
        peers.Sort();
        return peers;
    }
}
