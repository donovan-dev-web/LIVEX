// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Console.Integration;
using Simulation.Core.Cognition;
using Xunit;

namespace Simulation.Console.Tests;

public sealed class PrismConsumptionGateTests
{
    [Fact]
    public void EatMappedToObtenirObjet_IsNotRegisteredAsPendingConsumption()
    {
        Assert.False(PrismConsumptionGate.ShouldAwaitConsumption("ObtenirObjet", DesireKind.Eat));
    }

    [Theory]
    [InlineData("Aller", DesireKind.Eat)]
    [InlineData("ObtenirObjet", DesireKind.Drink)]
    [InlineData("Consommer", DesireKind.Rest)]
    public void OnlyARealConsommerCommand_IsAwaitingConsumption(string commandKind, DesireKind chosen)
    {
        Assert.False(PrismConsumptionGate.ShouldAwaitConsumption(commandKind, chosen));
    }

    [Theory]
    [InlineData(DesireKind.Eat)]
    [InlineData(DesireKind.Drink)]
    public void ARealConsommerCommand_IsAwaitingConsumption(DesireKind chosen)
    {
        Assert.True(PrismConsumptionGate.ShouldAwaitConsumption("Consommer", chosen));
    }

    [Fact]
    public void EatWithoutItemConsumed_DoesNotApplyExternalConsumption()
    {
        Assert.False(PrismConsumptionGate.ShouldApplyExternalConsumption(DesireKind.Eat, itemConsumed: false));
    }

    [Theory]
    [InlineData(DesireKind.Eat)]
    [InlineData(DesireKind.Drink)]
    public void ConfirmedItemConsumed_AppliesExternalConsumption(DesireKind chosen)
    {
        Assert.True(PrismConsumptionGate.ShouldApplyExternalConsumption(chosen, itemConsumed: true));
    }

    [Fact]
    public void DrinkKeepsItsExistingPathWithoutItemConsumed()
    {
        Assert.True(PrismConsumptionGate.ShouldApplyExternalConsumption(DesireKind.Drink, itemConsumed: false));
    }
}
