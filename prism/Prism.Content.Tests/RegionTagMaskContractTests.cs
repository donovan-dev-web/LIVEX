// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Prism.Core.Perception;

namespace Prism.Content.Tests;

/// <summary>
/// Contrat du masque de tags de région (REV-79) : un client qui lit le pack peut décoder le
/// masque d'un résumé de région sans deviner la règle. Le bit d'un tag est son identifiant de
/// registre, c'est-à-dire l'index de son nom après tri ordinal.
/// </summary>
public sealed class RegionTagMaskContractTests
{
    [Fact]
    public void MinimalPack_DrinkableTag_IsPublishedWithItsBit()
    {
        var pack = CompileMinimalPack();
        var tagNames = pack.Tags.Select(tag => tag.Id).ToArray();

        var drinkableId = RegionTagMask.RegistryIdOf("drinkable", tagNames);
        var drinkableBit = RegionTagMask.MaskOf("drinkable", tagNames);

        // Relevé du 12 décembre 2026 : les tags du pack minimal triés par ordinal commencent par
        // container (0), crop (1), drinkable (2). Le bit du tag « buvable » est donc 0b100.
        Assert.Equal(2, drinkableId);
        Assert.Equal(0b100u, drinkableBit);
        Assert.Equal(drinkableId, pack.Registries.Tags.GetId("drinkable"));
    }

    [Fact]
    public void MaskOf_UnknownTag_Throws()
    {
        var pack = CompileMinimalPack();

        Assert.Throws<KeyNotFoundException>(
            () => RegionTagMask.MaskOf("not_a_tag", pack.Tags.Select(tag => tag.Id)));
    }

    [Fact]
    public void BitFor_ThirtyThirdTag_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RegionTagMask.BitFor(32));
    }

    private static CompiledContentPack CompileMinimalPack()
    {
        var root = Path.Combine(FindPrismRoot(), "content", "minimal");
        var compilation = new ContentPackCompiler().CompileDirectory(root);
        Assert.True(compilation.Succeeded, string.Join(Environment.NewLine, compilation.Errors));
        return compilation.Pack!;
    }

    private static string FindPrismRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Prism.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate Prism.sln from the content test output directory.");
    }
}
