// SPDX-License-Identifier: GPL-3.0-or-later
using System.Security.Cryptography;
using System.Text;
using Setup.Core.Distribution;
using Setup.Core.Lifecycle;

namespace Setup.Core.Simulation;

/// <summary>
/// Monde fictif : manifeste, inventaire et installation existante de
/// démonstration. Aucune URL réelle, aucun fichier lu, aucun accès réseau.
/// Il sert à dérouler l'assistant de bout en bout (installation, maintenance,
/// désinstallation) pour vérifier les écrans et les flux.
/// </summary>
public static class DemoWorld
{
    public const string Product = "LIVEX";
    public const string Version = "0.2.0-demo";
    public const string InstalledVersion = "0.1.0";

    /// <summary>Commande d'association des fichiers de paquet de campagne.</summary>
    public const string PackageExtension = ".livexp";

    public static DistributionManifest CreateManifest(DemoScenario scenario = DemoScenario.FreshInstall)
    {
        var components = CreateComponents(scenario);
        var files = components
            .Where(c => c.Acquisition.Kind == "payload")
            .SelectMany(c => c.Files)
            .ToArray();

        return new DistributionManifest(
            Schema: 1,
            Product: Product,
            Version: Version,
            Channel: "demo",
            Profile: "core",
            Platform: OperatingSystem.IsWindows() ? "win-x64" : "linux-x64",
            ReleasedAt: new DateTimeOffset(2026, 10, 29, 0, 0, 0, TimeSpan.Zero),
            Components: components,
            Files: files,
            Signature: null);
    }

    /// <summary>
    /// Installation existante utilisée par le scénario <see cref="DemoScenario.ExistingInstall"/>
    /// et par l'écran de désinstallation.
    /// </summary>
    public static InstallationRecord CreateExistingInstallation(string installDir, string dataRoot, string workspaceDir) =>
        new(Product, InstalledVersion, installDir, dataRoot, workspaceDir,
            new DateTimeOffset(2026, 9, 17, 10, 30, 0, TimeSpan.Zero));

    /// <summary>
    /// Inventaire fictif d'une installation de démonstration. Les chemins sont
    /// relatifs au répertoire logiciel, comme dans le fichier réel.
    /// </summary>
    public static IReadOnlyList<FileEntry> CreateInventory()
    {
        var manifest = CreateManifest();
        var files = manifest.Files.ToList();
        files.Add(File("assets/livex.ico", 428_614));
        files.Add(File("assets/livex.svg", 11_875));
        files.Add(File("assets/livexp.ico", 262_144));
        files.Add(File("assets/livexp.svg", 12_554));
        files.Add(File("LICENSE", 35_149));
        files.Add(File("NOTICE", 1_024));
        files.Add(File("VERSION", 32));
        return files.DistinctBy(f => f.Path, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    /// <summary>
    /// Composants proposés à la sélection, dans l'ordre d'affichage. Les identifiants,
    /// les versions, les dépendances et les libellés viennent du manifeste livré
    /// (`installer/build/components.json`, embarqué) : seule la charge utile est
    /// fictive, parce que le monde de démonstration n'installe rien.
    /// </summary>
    public static IReadOnlyList<ComponentDescriptor> CreateComponents(DemoScenario scenario = DemoScenario.FreshInstall)
    {
        _ = scenario;
        return ShippedManifest.Load().Components
            .Select(component => new ComponentDescriptor(
                component.Id,
                component.Version,
                component.Mandatory,
                component.NameFr,
                component.NameEn,
                component.DescriptionFr,
                component.DescriptionEn,
                component.License,
                component.Requires,
                DemoFiles(component.Id),
                Payload(),
                component.InstallRoot))
            .ToArray();
    }

    /// <summary>Charge utile fictive, par composant. Aucun fichier n'est lu.</summary>
    private static IReadOnlyList<FileEntry> DemoFiles(string componentId) => componentId switch
    {
        "launcher" =>
        [
            File("livex-launcher.exe", 12_845_056),
            File("Launcher.Core.dll", 3_145_728),
            File("Launcher.Infrastructure.dll", 896_512),
        ],
        "syne" =>
        [
            File("components/syne/Simulation.Console.exe", 18_350_080),
            File("components/syne/Simulation.Core.dll", 5_242_880),
            File("components/syne/component.json", 1_284),
        ],
        "echos" =>
        [
            File("components/echos/echos-launcher.cmd", 2_048),
            File("components/echos/component.json", 1_536),
            File("components/echos/runtime/python.exe", 8_912_896),
        ],
        "prism-host" =>
        [
            File("components/prism-host/bin/prism-host.exe", 21_233_664),
            File("components/prism-host/component.json", 1_536),
        ],
        "prism-viewer" =>
        [
            File("components/prism-viewer/bin/Prism.Viewer.exe", 18_874_368),
            File("components/prism-viewer/component.json", 1_792),
        ],
        "prism-content" =>
        [
            File("components/prism-content/pack.json", 8_192),
            File("components/prism-content/recipes.json", 24_576),
        ],
        "resources" =>
        [
            File("assets/livex.ico", 428_614),
            File("assets/livex.svg", 11_875),
            File("assets/livexp.ico", 262_144),
            File("assets/livexp.svg", 12_554),
            File("LICENSE", 35_149),
            File("NOTICE", 1_024),
        ],
        _ => [],
    };

    /// <summary>Identifiants sélectionnés par défaut : les composants obligatoires, comme le produit.</summary>
    public static IReadOnlyList<string> DefaultSelection(DemoScenario scenario = DemoScenario.FreshInstall)
    {
        var ids = CreateComponents(scenario)
            .Where(c => c.Mandatory)
            .Select(c => c.Id)
            .ToList();
        return ids;
    }

    private static AcquisitionDescriptor Payload() => new("payload", null, null, null, null, null, null, null);


    private static FileEntry File(string path, long size) => new(path, size, Hash(path));

    /// <summary>Empreinte déterministe et fictive, stable entre deux exécutions.</summary>
    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("LIVEX-DEMO:" + value))).ToLowerInvariant();
}
