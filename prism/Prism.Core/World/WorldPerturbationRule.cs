// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Prism.Core.World;

/// <summary>Nature d'une perturbation de monde planifiée par le pack de contenu.</summary>
public enum WorldPerturbationMode
{
    /// <summary>Pose un matériau sur toute l'aire et toute la plage verticale visées.</summary>
    Fill,

    /// <summary>Retire les surcharges de blocs de l'aire, éventuellement filtrées par matériau.</summary>
    Clear,
}

/// <summary>
/// Perturbation exogène planifiée : un événement daté, déterministe et borné qui modifie les
/// blocs d'une aire rectangulaire. Elle sert aux protocoles qui exigent une condition externe
/// (sécheresse, ouverture d'un corridor) sans que les agents ni SYNE n'en soient les auteurs.
/// </summary>
/// <param name="Id">Identifiant stable, unique dans le pack.</param>
/// <param name="Tick">Tick auquel la perturbation est appliquée, une seule fois.</param>
/// <param name="X">Colonne minimale de l'aire (incluse).</param>
/// <param name="Y">Ligne minimale de l'aire (incluse).</param>
/// <param name="Width">Largeur de l'aire en colonnes.</param>
/// <param name="Height">Hauteur de l'aire en lignes.</param>
/// <param name="MinZ">Altitude minimale visée (incluse).</param>
/// <param name="MaxZ">Altitude maximale visée (incluse).</param>
/// <param name="Mode">Remplir ou retirer des blocs.</param>
/// <param name="MaterialId">
/// Matériau posé en mode <see cref="WorldPerturbationMode.Fill"/>; filtre des surcharges retirées
/// en mode <see cref="WorldPerturbationMode.Clear"/>, ou <see langword="null"/> pour toutes les
/// retirer.
/// </param>
public sealed record WorldPerturbationRule(
    string Id,
    long Tick,
    int X,
    int Y,
    int Width,
    int Height,
    int MinZ,
    int MaxZ,
    WorldPerturbationMode Mode,
    ushort? MaterialId);
