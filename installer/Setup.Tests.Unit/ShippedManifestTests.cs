// SPDX-License-Identifier: GPL-3.0-or-later
using Setup.Core.Distribution;
using Setup.Core.Simulation;
using Xunit;

namespace Setup.Tests.Unit;

/// <summary>
/// Le manifeste livré (`installer/build/components.json`) est la source du préflight
/// et du monde de démonstration. Ces tests vérifient qu'il décrit bien les sept
/// composants réels, que ses versions concordent avec celles des composants, et
/// qu'une incohérence est bien signalée.
/// </summary>
public class ShippedManifestTests
{
    private static readonly string[] ExpectedIds =
    {
        "launcher", "syne", "echos", "prism-host", "prism-viewer", "prism-content", "resources",
    };

    [Fact]
    public void Le_Manifeste_Livre_Declare_Les_Sept_Composants()
    {
        var shipped = ShippedManifest.Load();

        Assert.Equal(ExpectedIds, shipped.Components.Select(c => c.Id));
        Assert.Equal("1.0.0", shipped.ProductVersion);
    }

    [Fact]
    public void Les_Versions_Du_Manifeste_Concordent_Avec_Les_Composants()
    {
        var shipped = ShippedManifest.Load();

        Assert.Empty(shipped.Validate(RepositoryRoot()));
    }

    [Fact]
    public void Les_Dependances_Declarees_Sont_Celles_Du_Produit()
    {
        var shipped = ShippedManifest.Load();

        Assert.Equal(new[] { "syne" }, shipped.Components.Single(c => c.Id == "echos").Requires);
        Assert.Equal(new[] { "prism-content" }, shipped.Components.Single(c => c.Id == "prism-host").Requires);
        Assert.Equal(
            new[] { "prism-host", "prism-content" },
            shipped.Components.Single(c => c.Id == "prism-viewer").Requires);
        Assert.Empty(shipped.Components.Single(c => c.Id == "launcher").Requires);
    }

    /// <summary>
    /// G6-01 : l'hôte PRISM est obligatoire, seul le viewer est facultatif, et le pack de
    /// contenu suit l'hôte. Le manifeste exprime la dépendance ; aucun code ne la suppose.
    /// </summary>
    [Fact]
    public void L_Hote_Prism_Est_Obligatoire_Et_Le_Pack_Suit_L_Hote()
    {
        var shipped = ShippedManifest.Load();

        Assert.True(shipped.Components.Single(c => c.Id == "prism-host").Mandatory);
        Assert.True(shipped.Components.Single(c => c.Id == "prism-content").Mandatory);
        Assert.False(shipped.Components.Single(c => c.Id == "prism-viewer").Mandatory);
        Assert.Contains("prism-content", shipped.Components.Single(c => c.Id == "prism-viewer").Requires);
    }

    [Fact]
    public void Une_Version_Incoherente_Fait_Echouer_La_Validation()
    {
        var json = File.ReadAllText(Path.Combine(RepositoryRoot(), "installer", "build", "components.json"));
        var broken = json.Replace("\"version\": \"0.32.0\"", "\"version\": \"0.32.1\"", StringComparison.Ordinal);

        Assert.NotEqual(json, broken);

        var issues = ShippedManifest.Parse(broken).Validate(RepositoryRoot());

        Assert.Contains(issues, issue => issue.Contains("syne", StringComparison.Ordinal));
        Assert.Contains(issues, issue => issue.Contains("0.32.1", StringComparison.Ordinal));
    }

    [Fact]
    public void Un_Decalage_De_Version_Prism_Fait_Echouer_La_Validation()
    {
        var json = File.ReadAllText(Path.Combine(RepositoryRoot(), "installer", "build", "components.json"));
        var broken = json.Replace("\"version\": \"2.0.0-preview.3\"", "\"version\": \"2.0.0-preview.4\"", StringComparison.Ordinal);

        Assert.NotEqual(json, broken);

        var issues = ShippedManifest.Parse(broken).Validate(RepositoryRoot());

        Assert.Contains(issues, issue => issue.Contains("prism-host", StringComparison.Ordinal));
        Assert.Contains(issues, issue => issue.Contains("2.0.0-preview.4", StringComparison.Ordinal));
    }

    [Fact]
    public void Une_Dependance_Absente_Fait_Echouer_La_Validation()
    {
        var json = File.ReadAllText(Path.Combine(RepositoryRoot(), "installer", "build", "components.json"));
        var broken = json.Replace(
            "\"requires\": [\"prism-content\"]",
            "\"requires\": [\"prism-absent\"]",
            StringComparison.Ordinal);

        Assert.NotEqual(json, broken);

        var issues = ShippedManifest.Parse(broken).Validate();

        Assert.Contains(issues, issue => issue.Contains("prism-absent", StringComparison.Ordinal));
    }

    [Fact]
    public void Le_Monde_De_Demonstration_Reprend_Les_Sept_Entrees()
    {
        var shipped = ShippedManifest.Load();
        var components = DemoWorld.CreateComponents();

        Assert.Equal(shipped.Components.Select(c => c.Id), components.Select(c => c.Id));
        Assert.Equal(shipped.Components.Select(c => c.Version), components.Select(c => c.Version));
        Assert.Equal(shipped.Components.Select(c => c.Requires), components.Select(c => c.Requires));
        Assert.Equal(shipped.Components.Select(c => c.Mandatory), components.Select(c => c.Mandatory));
    }

    /// <summary>Racine du dépôt, trouvée en remontant depuis les binaires de test.</summary>
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "installer", "build", "components.json")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Racine du dépôt introuvable depuis les binaires de test.");
    }
}
