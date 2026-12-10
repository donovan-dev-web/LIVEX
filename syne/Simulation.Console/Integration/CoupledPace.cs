// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Cadence de tick d'un run couplé, réglable pendant le run.

namespace Simulation.Console.Integration;

/// <summary>
/// Cadence d'un run couplé, lisible par la boucle à chaque tick et modifiable par
/// la surface de contrôle (REV-13). Le changement prend effet à la frontière de
/// tick suivante : aucun tick en cours n'est interrompu et la cadence ne touche
/// ni l'ordre des décisions ni les empreintes.
/// </summary>
public sealed class CoupledPace
{
    /// <summary>Plafond accepté, aligné sur les autres cadences du produit.</summary>
    public const double MaximumTicksPerSecond = 1_000d;

    private double _ticksPerSecond;

    public CoupledPace(double ticksPerSecond)
    {
        if (!IsValid(ticksPerSecond))
        {
            throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));
        }

        _ticksPerSecond = ticksPerSecond;
    }

    /// <summary>0 signifie « aussi vite que possible », pas une pause.</summary>
    public double TicksPerSecond => Volatile.Read(ref _ticksPerSecond);

    public static bool IsValid(double ticksPerSecond) =>
        double.IsFinite(ticksPerSecond) &&
        ticksPerSecond >= 0d &&
        ticksPerSecond <= MaximumTicksPerSecond;

    /// <summary>Applique une cadence valide ; refuse sans rien changer sinon.</summary>
    public bool TrySet(double ticksPerSecond)
    {
        if (!IsValid(ticksPerSecond))
        {
            return false;
        }

        Volatile.Write(ref _ticksPerSecond, ticksPerSecond);
        return true;
    }
}
