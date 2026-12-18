// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Validation nommée d'une surcouche de configuration (erreurs par champ, sans lancer de run).

using Simulation.Core.Configuration;
using Xunit;

namespace Simulation.Core.Tests.Configuration;

public sealed class ConfigValidationTests
{
    [Fact]
    public void A_valid_overlay_returns_resolved_options_and_no_error()
    {
        SimulationOptions baseOptions = SimulationProfiles.Reference();

        ConfigValidationResult result = ConfigValidation.ValidateOverlay(
            baseOptions,
            """{"agents":{"initialCount":7,"needs":{"hungerRate":0.02}},"simulation":{"ticksPerSecond":25}}""");

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.NotNull(result.Options);
        Assert.Equal(7, result.Options!.Agents.InitialCount);
        Assert.Equal(0.02, result.Options.Agents.Needs.HungerRate);
        Assert.Equal(25, result.Options.Simulation.TicksPerSecond);
        Assert.Equal(20_000, result.Options.Resources.Food.Initial);
    }

    [Fact]
    public void An_unknown_key_is_named_with_its_field()
    {
        ConfigValidationResult result = ConfigValidation.ValidateOverlay(
            ConfigLoader.LoadDefaults(),
            """{"communication":{"relayEnabeld":true}}""");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.Contains("communication.relayEnabeld", StringComparison.Ordinal)
            && error.Contains("clé inconnue", StringComparison.Ordinal));
    }

    [Fact]
    public void A_wrong_type_is_named_with_its_field()
    {
        ConfigValidationResult result = ConfigValidation.ValidateOverlay(
            ConfigLoader.LoadDefaults(),
            """{"agents":{"initialCount":"beaucoup"}}""");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.Contains("agents.initialCount", StringComparison.Ordinal)
            && error.Contains("type invalide", StringComparison.Ordinal));
    }

    [Fact]
    public void A_bound_error_is_named_with_its_field()
    {
        ConfigValidationResult result = ConfigValidation.ValidateOverlay(
            ConfigLoader.LoadDefaults(),
            """{"simulation":{"ticksPerSecond":0}}""");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.Contains("simulation.ticksPerSecond", StringComparison.Ordinal));
    }

    [Fact]
    public void Malformed_json_is_reported_as_invalid_config()
    {
        ConfigValidationResult result = ConfigValidation.ValidateOverlay(
            ConfigLoader.LoadDefaults(),
            "{ not json");

        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
        Assert.All(result.Errors, error => Assert.Contains("config", error, StringComparison.Ordinal));
    }

    [Fact]
    public void Empty_overlay_is_reported_as_invalid_config()
    {
        ConfigValidationResult result = ConfigValidation.ValidateOverlay(
            ConfigLoader.LoadDefaults(),
            "   ");

        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
    }
}
