// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Core.Cognition;
using Simulation.Core.World;
using Xunit;

namespace Simulation.Core.Tests.Cognition;

/// <summary>
/// REV-99 : le récit mémorisé d'un fait de terrain porte son libellé en dernier
/// champ. Un souvenir écrit **avant** ce changement (cinq champs) doit encore
/// s'ouvrir : il ne porte simplement pas de libellé, donc il n'est pas
/// reconstruit — c'est la forme du fichier qui change, pas la loi de décision.
/// </summary>
public class TerrainMemoryTests
{
    [Fact]
    public void TerrainMemory_WithLabel_IsReadable()
    {
        Assert.True(KnowledgeBuilder.TryParseTerrainMemory(
            "parcel|12|5.00|6.00|0.800|parcel-5-6-52",
            out string kind,
            out string label,
            out Position position,
            out double confidence));

        Assert.Equal("parcel", kind);
        Assert.Equal("parcel-5-6-52", label);
        Assert.Equal(5.0, position.X);
        Assert.Equal(6.0, position.Y);
        Assert.Equal(0.8, confidence);
    }

    [Fact]
    public void TerrainMemory_FromBeforeTheChange_StillOpensWithoutLabel()
    {
        // Cinq champs : ancien récit. Lecture refusée proprement, aucune exception.
        Assert.False(KnowledgeBuilder.TryParseTerrainMemory(
            "parcel|12|5.00|6.00|0.800",
            out _,
            out _,
            out _,
            out _));
    }

    [Fact]
    public void TerrainMemory_OfANode_IsLeftToTheNodeParser()
    {
        Assert.False(KnowledgeBuilder.TryParseTerrainMemory(
            "node|resource-food-1|5.00|6.00|3.0|0.800",
            out _,
            out _,
            out _,
            out _));
    }
}
