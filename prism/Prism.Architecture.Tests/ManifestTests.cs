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

    [Fact]
    public void ResolvesSingleConnectForHostAndViewerModes()
    {
        // REV-22 : reproduit l'assemblage d'arguments du Launcher (arguments communs, arguments
        // du manifeste, puis endpoints déclarés et consommations) pour le mode Hôte (hôte seul)
        // et le mode Viewer (hôte + viewer). En mode Viewer, `--connect` n'apparaît qu'une fois,
        // suivi directement de l'URL du flux de lecture, sans argument intermédiaire ni port.
        var root = FindPrismRoot();
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "component.json")));
        using var viewer = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "viewer.component.json")));

        var hostArguments = ResolveArguments(host.RootElement, ["--headless", "--instance-id", "prism-host-1"], "127.0.0.1:8131", "ws://127.0.0.1:8132/data/read");
        Assert.DoesNotContain("--connect", hostArguments);

        var viewerArguments = ResolveArguments(viewer.RootElement, ["--headless", "--instance-id", "prism-viewer-1"], "127.0.0.1:8133", "ws://127.0.0.1:8132/data/read");
        var connectIndexes = viewerArguments
            .Select((argument, index) => (argument, index))
            .Where(static entry => entry.argument == "--connect")
            .Select(static entry => entry.index)
            .ToArray();
        Assert.Single(connectIndexes);
        var connectIndex = connectIndexes[0];
        Assert.Equal("ws://127.0.0.1:8132/data/read", viewerArguments[connectIndex + 1]);
        Assert.DoesNotContain("--connect", viewerArguments.Skip(connectIndex + 2));
        Assert.DoesNotContain(
            viewerArguments,
            argument => argument == "8132" || argument == "--read-port");
    }

    private static List<string> ResolveArguments(
        JsonElement manifest,
        IReadOnlyList<string> commonArguments,
        string controlUrl,
        string readStreamUrl)
    {
        var arguments = new List<string>(commonArguments);
        if (manifest.TryGetProperty("arguments", out var declared) && declared.ValueKind == JsonValueKind.Array)
        {
            arguments.AddRange(declared.EnumerateArray().Select(static item => item.GetString()!));
        }

        if (manifest.TryGetProperty("endpoints", out var endpoints) && endpoints.ValueKind == JsonValueKind.Object)
        {
            foreach (var endpoint in endpoints.EnumerateObject())
            {
                if (endpoint.Name == "control")
                {
                    continue;
                }

                if (endpoint.Value.TryGetProperty("launchArgument", out var launchArgument) &&
                    launchArgument.ValueKind == JsonValueKind.String)
                {
                    arguments.Add(launchArgument.GetString()!);
                    arguments.Add(endpoint.Name == "readStream" ? "8132" : "0");
                }
            }
        }

        if (manifest.TryGetProperty("consumes", out var consumes) && consumes.ValueKind == JsonValueKind.Object)
        {
            foreach (var consume in consumes.EnumerateObject())
            {
                if (consume.Value.TryGetProperty("launchArgument", out var launchArgument) &&
                    launchArgument.ValueKind == JsonValueKind.String)
                {
                    arguments.Add(launchArgument.GetString()!);
                    arguments.Add(consume.Name == "readStream" ? readStreamUrl : controlUrl);
                }
            }
        }

        return arguments;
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
