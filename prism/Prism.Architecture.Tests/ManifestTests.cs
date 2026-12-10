using System.Text.Json;

namespace Prism.Architecture.Tests;

/// <summary>
/// Le manifeste du viewer est lu par le Launcher : un endpoint déclaré deux fois produit une
/// commande ambiguë. REV-22 : le viewer consomme le flux de lecture de l'hôte, il ne le sert pas,
/// donc `--connect` ne doit apparaître qu'une fois.
/// </summary>
public sealed class ManifestTests
{
    [Fact]
    public void ViewerManifestDeclaresASingleConnectArgument()
    {
        var path = Path.Combine(FindPrismRoot(), "viewer.component.json");
        var text = File.ReadAllText(path);

        Assert.Equal(1, text.Split("--connect", StringSplitOptions.None).Length - 1);

        using var document = JsonDocument.Parse(text);
        JsonElement root = document.RootElement;
        Assert.False(root.GetProperty("endpoints").TryGetProperty("readStream", out _));
        Assert.Equal(
            "--connect",
            root.GetProperty("consumes")
                .GetProperty("readStream")
                .GetProperty("launchArgument")
                .GetString());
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

        throw new DirectoryNotFoundException("Could not locate Prism.sln from the test output directory.");
    }
}
