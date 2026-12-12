// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Règle du projet — la pile complète est la référence : la production est
//        active sans drapeau, et les drapeaux ne font que la retirer.

using Simulation.Core.Configuration;
using Xunit;

namespace Simulation.Console.Tests;

/// <summary>
/// La production est une capacité de la pile par défaut. Sans drapeau, elle est
/// active et porte l'objectif de référence ; <c>--no-production</c> la retire ;
/// <c>--production</c> remplace les objectifs.
/// </summary>
public sealed class ProductionDefaultTests
{
    [Fact]
    public void SansDrapeau_LaProduction_EstActive_AvecLObjectifDeReference()
    {
        SimulationOptions options = Program.ResolveOptions(CliOptions.Parse([]));

        Assert.True(options.Agents.Desires.Production.Enabled);
        Assert.Equal(["stone_pickaxe"], options.Agents.Desires.Production.Goals);
    }

    [Fact]
    public void NoProduction_RetireLaCapacite_EtVideSesObjectifs()
    {
        SimulationOptions options = Program.ResolveOptions(CliOptions.Parse(["--no-production"]));

        Assert.False(options.Agents.Desires.Production.Enabled);
        Assert.Empty(options.Agents.Desires.Production.Goals);
    }

    [Fact]
    public void Production_ChoisitLesObjectifs_SansChangerLeDrapeau()
    {
        SimulationOptions options = Program.ResolveOptions(
            CliOptions.Parse(["--production", "chest,wooden_bucket"]));

        Assert.True(options.Agents.Desires.Production.Enabled);
        Assert.Equal(["chest", "wooden_bucket"], options.Agents.Desires.Production.Goals);
    }

    [Fact]
    public void LaConfigurationParDefaut_PasseLeValidateur()
    {
        // Une section active sans objectif est refusée : l'objectif par défaut
        // existe donc pour que la pile par défaut soit valide telle quelle.
        IReadOnlyList<string> errors = SimulationOptionsValidator.Validate(ConfigLoader.LoadDefaults());

        Assert.DoesNotContain(errors, error => error.Contains("production", StringComparison.Ordinal));
    }
}
