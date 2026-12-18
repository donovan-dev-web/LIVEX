using System.Text.Json;
using Prism.Content;
using Prism.Contracts;
using Prism.Host.Hosting;
using Prism.Host.Persistence;

if (args.Length == 1 && args[0] is "--info" or "--version")
{
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        id = "prism-host",
        version = "2.0.0-preview.1",
        protocolVersion = ProtocolVersion.Current.Major,
    }, ProtocolJson.Options));
    return;
}

if (args.Length == 2 && args[0] == "--content-hash")
{
    // Le hash du pack est requis par `/control/prepare` : l'imprimer évite de le recopier
    // d'un rapport de benchmark ou de le deviner après une modification du contenu.
    var compilation = new Prism.Content.ContentPackCompiler().CompileDirectory(args[1]);
    if (!compilation.Succeeded)
    {
        foreach (var error in compilation.Errors)
        {
            Console.Error.WriteLine($"{error.Code}: {error.Path}: {error.Message}");
        }

        Environment.ExitCode = 3;
        return;
    }

    Console.WriteLine(compilation.Pack!.ContentHash);
    return;
}

if (args.Length == 2 && args[0] == "--list-packs")
{
    // Catalogue des packs installés et de leur contentHash, sans lancer de monde.
    // Le Launcher s'en sert pour le sélecteur de packs et pour vérifier qu'un pack
    // n'a pas changé entre deux reprises.
    IReadOnlyList<ContentPackSummary> packs;
    try
    {
        packs = ContentPackCatalog.List(args[1]);
    }
    catch (DirectoryNotFoundException exception)
    {
        Console.Error.WriteLine(exception.Message);
        Environment.ExitCode = 2;
        return;
    }

    Console.WriteLine(JsonSerializer.Serialize(new
    {
        schema = "livex.prism.packs.v1",
        packs = packs.Select(pack => new
        {
            id = pack.Id,
            version = pack.Version,
            directory = pack.Directory,
            contentHash = pack.ContentHash,
            valid = pack.Valid,
            errors = pack.Errors.Select(error => new
            {
                code = error.Code,
                path = error.Path,
                message = error.Message,
            }).ToArray(),
        }).ToArray(),
    }, new JsonSerializerOptions { WriteIndented = false }));
    return;
}

// Sonde de bloc (REV-110), en LECTURE SEULE : charge le pack, génère le monde
// avec la graine, et répond pour des coordonnées. Elle ne tick pas, n'écrit rien,
// et ne décide rien : c'est un instrument de lecture du monde réel.
// Usage : --block <contenu> <graine> <x,y,z> [<x,y,z> ...]
if (args.Length >= 4 && args[0] == "--block")
{
    var blockCompilation = new Prism.Content.ContentPackCompiler().CompileDirectory(args[1]);
    if (!blockCompilation.Succeeded)
    {
        foreach (var error in blockCompilation.Errors)
        {
            Console.Error.WriteLine($"{error.Code}: {error.Path}: {error.Message}");
        }

        Environment.ExitCode = 3;
        return;
    }

    if (!ulong.TryParse(args[2], out ulong blockSeed))
    {
        Console.Error.WriteLine("A valid seed is required.");
        Environment.ExitCode = 2;
        return;
    }

    var blockPack = blockCompilation.Pack!;
    var blockWorld = Prism.Core.World.WorldGenerator.Generate(
        blockSeed,
        Prism.Content.WorldGenerationConfigCompiler.Compile(blockPack));
    var blockMovement = new Prism.Core.World.MovementGraph(
        blockWorld.Grid,
        Prism.Content.MovementRuleRuntimeCompiler.Compile(blockPack));

    foreach (var spec in args.Skip(3))
    {
        var parts = spec.Split(',');
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], out int bx) ||
            !int.TryParse(parts[1], out int by) ||
            !int.TryParse(parts[2], out int bz))
        {
            Console.Error.WriteLine($"Invalid coordinate: {spec}");
            Environment.ExitCode = 2;
            return;
        }

        string material;
        if (blockWorld.Grid.TryGetBlockOverride(new Prism.Core.World.BlockCoordinate(bx, by, bz), out var over))
        {
            material = over.IsAir ? "air(override)" : $"{blockPack.Registries.Materials.GetKey(over.MaterialId)}(override)";
        }
        else if (!blockWorld.Grid.TryGetSurfaceColumn(bx, by, out var column))
        {
            material = "hors-monde";
        }
        else if (bz > column.SurfaceZ)
        {
            material = "air";
        }
        else if (bz == column.SurfaceZ)
        {
            material = blockPack.Registries.Materials.GetKey(column.MaterialId);
        }
        else
        {
            material = $"sous-sol(surface z={column.SurfaceZ})";
        }

        bool standable = blockMovement.CanStandAt(bx, by, out int feetZ);
        Console.WriteLine($"block {bx},{by},{bz} = {material} | surfaceZ={(blockWorld.Grid.TryGetSurfaceColumn(bx, by, out var c2) ? c2.SurfaceZ.ToString() : "-")} | CanStandAt={standable} feetZ={(standable ? feetZ.ToString() : "-")}");
    }

    return;
}

// Sonde de repartition des blocs (REV-120), en LECTURE SEULE : compte les surcharges
// par materiau et les colonnes dont la surface porte un materiau donne. Ne tick pas,
// n'ecrit rien. Usage : --count <contenu> <graine> <materiau>
if (args.Length == 4 && args[0] == "--count")
{
    var countCompilation = new Prism.Content.ContentPackCompiler().CompileDirectory(args[1]);
    if (!countCompilation.Succeeded || !ulong.TryParse(args[2], out ulong countSeed))
    {
        Console.Error.WriteLine("Contenu invalide ou graine invalide.");
        Environment.ExitCode = 2;
        return;
    }

    string wanted = args[3];
    var countPack = countCompilation.Pack!;
    var countWorld = Prism.Core.World.WorldGenerator.Generate(
        countSeed,
        Prism.Content.WorldGenerationConfigCompiler.Compile(countPack));
    ushort wantedId = countPack.Registries.Materials.GetId(wanted);

    var byMaterial = new SortedDictionary<string, int>(StringComparer.Ordinal);
    var firstAt = new SortedDictionary<string, string>(StringComparer.Ordinal);
    int wantedOverrides = 0;
    foreach (var entry in countWorld.Grid.EnumerateOverrides())
    {
        if (entry.Value.IsAir)
        {
            continue;
        }

        string key = countPack.Registries.Materials.GetKey(entry.Value.MaterialId);
        byMaterial[key] = byMaterial.GetValueOrDefault(key) + 1;
        firstAt.TryAdd(key, $"{entry.Key.X},{entry.Key.Y},{entry.Key.Z}");
        if (entry.Value.MaterialId == wantedId)
        {
            wantedOverrides++;
        }
    }

    int columns = 0;
    string firstColumn = "-";
    for (int y = 0; y < countWorld.Grid.Height; y++)
    {
        for (int x = 0; x < countWorld.Grid.Width; x++)
        {
            if (!countWorld.Grid.TryGetSurfaceColumn(x, y, out var column) || column.MaterialId != wantedId)
            {
                continue;
            }

            columns++;
            if (columns == 1)
            {
                firstColumn = $"{x},{y},{column.SurfaceZ}";
            }
        }
    }

    Console.WriteLine($"monde {countWorld.Grid.Width}x{countWorld.Grid.Height}x{countWorld.Grid.VerticalSize}");
    Console.WriteLine($"surcharges de '{wanted}' = {wantedOverrides}");
    Console.WriteLine($"colonnes de surface '{wanted}' = {columns} (premier : {firstColumn})");
    foreach (var entry in byMaterial)
    {
        Console.WriteLine($"  surcharge {entry.Key} = {entry.Value} (premier : {firstAt[entry.Key]})");
    }

    return;
}

// Sonde de chemin (REV-110), en LECTURE SEULE : dit si une marche existe entre
// deux cases, avec le budget du monde. Usage : --path <contenu> <graine> <x0,y0> <x1,y1>
if (args.Length == 5 && args[0] == "--path")
{
    var pathCompilation = new Prism.Content.ContentPackCompiler().CompileDirectory(args[1]);
    if (!pathCompilation.Succeeded || !ulong.TryParse(args[2], out ulong pathSeed))
    {
        Console.Error.WriteLine("Contenu invalide ou graine invalide.");
        Environment.ExitCode = 2;
        return;
    }

    var pathPack = pathCompilation.Pack!;
    var pathWorld = Prism.Core.World.WorldGenerator.Generate(
        pathSeed,
        Prism.Content.WorldGenerationConfigCompiler.Compile(pathPack));
    var pathGraph = new Prism.Core.World.MovementGraph(
        pathWorld.Grid,
        Prism.Content.MovementRuleRuntimeCompiler.Compile(pathPack));
    var from = args[3].Split(',');
    var to = args[4].Split(',');
    var result = Prism.Core.Navigation.AStarPathfinder.FindPath(
        pathGraph,
        int.Parse(from[0]),
        int.Parse(from[1]),
        int.Parse(to[0]),
        int.Parse(to[1]),
        6000);
    Console.WriteLine($"path {args[3]} -> {args[4]} = {result.Status} steps={result.Path.Count} expanded={result.ExpandedNodes}");
    return;
}

// Sonde de peuplement (REV-111), en LECTURE SEULE : pour chaque site de
// peuplement d'une graine, dit la taille de sa composante de marche (3D), si
// une eau est en contact d'une case de la composante, et si une nourriture y
// est en contact. Usage : --spawn <contenu> <graine>
if (args.Length == 3 && args[0] == "--spawn")
{
    var spawnCompilation = new Prism.Content.ContentPackCompiler().CompileDirectory(args[1]);
    if (!spawnCompilation.Succeeded || !ulong.TryParse(args[2], out ulong spawnSeed))
    {
        Console.Error.WriteLine("Contenu invalide ou graine invalide.");
        Environment.ExitCode = 2;
        return;
    }

    var spawnPack = spawnCompilation.Pack!;
    var spawnWorld = Prism.Core.World.WorldGenerator.Generate(
        spawnSeed,
        Prism.Content.WorldGenerationConfigCompiler.Compile(spawnPack));
    var spawnGraph = new Prism.Core.World.MovementGraph(
        spawnWorld.Grid,
        Prism.Content.MovementRuleRuntimeCompiler.Compile(spawnPack));

    ushort waterId = spawnPack.Registries.Materials.GetId("water");
    var foodPositions = new HashSet<(int, int, int)>();
    foreach (var item in spawnWorld.InitialGroundItems)
    {
        foodPositions.Add((item.Position.X, item.Position.Y, item.Position.Z));
    }

    var grid = spawnWorld.Grid;
    foreach (var site in spawnWorld.SpawnSites)
    {
        if (!spawnGraph.CanStandAt(site.X, site.Y, out int startFeet))
        {
            Console.WriteLine($"spawn {site.X},{site.Y} = non franchissable");
            continue;
        }

        var seen = new HashSet<(int, int, int)>();
        var queue = new Queue<(int X, int Y, int Feet)>();
        queue.Enqueue((site.X, site.Y, startFeet));
        seen.Add((site.X, site.Y, startFeet));
        bool water = false;
        bool food = false;
        while (queue.Count > 0)
        {
            var cell = queue.Dequeue();
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        var bx = cell.X + dx;
                        var by = cell.Y + dy;
                        var bz = cell.Feet + dz;
                        if (grid.TryGetBlockOverride(new Prism.Core.World.BlockCoordinate(bx, by, bz), out var over))
                        {
                            if (!over.IsAir && over.MaterialId == waterId)
                            {
                                water = true;
                            }
                        }
                        else if (grid.TryGetSurfaceColumn(bx, by, out var col) &&
                                 bz == col.SurfaceZ && col.MaterialId == waterId)
                        {
                            water = true;
                        }

                        if (foodPositions.Contains((bx, by, bz)))
                        {
                            food = true;
                        }
                    }
                }
            }

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0)
                    {
                        continue;
                    }

                    int nx = cell.X + dx;
                    int ny = cell.Y + dy;
                    if (!spawnGraph.CanStandAt(nx, ny, out int nfeet) || Math.Abs(nfeet - cell.Feet) > 1)
                    {
                        continue;
                    }

                    if (seen.Add((nx, ny, nfeet)))
                    {
                        queue.Enqueue((nx, ny, nfeet));
                    }
                }
            }
        }

        Console.WriteLine(
            $"spawn {site.X},{site.Y},{startFeet} composante={seen.Count} eau_contact={(water ? "oui" : "non")} nourriture_contact={(food ? "oui" : "non")}");
    }

    return;
}

// Sonde de falaises (REV-112), en LECTURE SEULE : compte les paires de cases
// voisines dont les pieds diffèrent de 2 niveaux ou plus, et la distribution des
// écarts. Usage : --cliffs <contenu> <graine>
if (args.Length == 3 && args[0] == "--cliffs")
{
    var cliffCompilation = new Prism.Content.ContentPackCompiler().CompileDirectory(args[1]);
    if (!cliffCompilation.Succeeded || !ulong.TryParse(args[2], out ulong cliffSeed))
    {
        Console.Error.WriteLine("Contenu invalide ou graine invalide.");
        Environment.ExitCode = 2;
        return;
    }

    var cliffPack = cliffCompilation.Pack!;
    var cliffWorld = Prism.Core.World.WorldGenerator.Generate(
        cliffSeed,
        Prism.Content.WorldGenerationConfigCompiler.Compile(cliffPack));
    var cliffGraph = new Prism.Core.World.MovementGraph(
        cliffWorld.Grid,
        Prism.Content.MovementRuleRuntimeCompiler.Compile(cliffPack));

    var histogram = new SortedDictionary<int, int>();
    int pairs = 0;
    for (int y = 0; y < cliffWorld.Grid.Height; y++)
    {
        for (int x = 0; x < cliffWorld.Grid.Width; x++)
        {
            if (!cliffGraph.CanStandAt(x, y, out int feet))
            {
                continue;
            }

            foreach (var (dx, dy) in new[] { (1, 0), (0, 1) })
            {
                int nx = x + dx;
                int ny = y + dy;
                if (!cliffGraph.CanStandAt(nx, ny, out int nfeet))
                {
                    continue;
                }

                int gap = Math.Abs(nfeet - feet);
                if (gap < 2)
                {
                    continue;
                }

                pairs++;
                histogram[gap] = histogram.GetValueOrDefault(gap) + 1;
            }
        }
    }

    Console.WriteLine($"falaises (|dz| >= 2) = {pairs}");
    foreach (var entry in histogram)
    {
        Console.WriteLine($"  |dz|={entry.Key} : {entry.Value}");
    }

    return;
}

if (args.Length == 1 && args[0] is "--help" or "-h")
{
    Console.WriteLine("PRISM headless host");
    Console.WriteLine("  --control-port <1-65535>  Local HTTP and WebSocket port");
    Console.WriteLine("  --content-hash <dir>      Compile a content pack and print its contentHash");
    Console.WriteLine("  --list-packs <dir>        List installed packs and their contentHash as JSON");
    Console.WriteLine("  --content <dir>           Content pack compiled by --autostart");
    Console.WriteLine("  --seed <n>                World seed for --autostart (default: 12345)");
    Console.WriteLine("  --autostart               Prepare and start the world at launch");
    Console.WriteLine("  --prepare                 Prepare the world at launch, stay ready (no tick)");
    Console.WriteLine("  --ticks-per-second <n>    Advance ticks automatically (0 = lockstep, default)");
    Console.WriteLine("  --read-port <1-65535>     Optional read-stream WebSocket port");
    Console.WriteLine("  --work-dir <path>         Instance data and checkpoint directory");
    Console.WriteLine("  --checkpoint-dir <path>   Stable checkpoint store (defaults to --work-dir)");
    Console.WriteLine("  --checkpoint-enabled <bool>  Enable periodic automatic checkpoints (default: true)");
    Console.WriteLine("  --checkpoint-interval <n>    Ticks between automatic checkpoints, 1..10000000 (default: 500)");
    Console.WriteLine("  --checkpoint-retain <n>      Automatic checkpoints kept per run, 1..1000 (default: 3)");
    Console.WriteLine("  --checkpoint-on-stop <bool>  Save a checkpoint when the host stops (default: true; env PRISM_CHECKPOINT_ON_STOP=0 also disables)");
    Console.WriteLine("  --instance-id <id>        Supervised instance identifier");
    Console.WriteLine("  --log-dir <path>          Component log directory");
    Console.WriteLine("  --correlation-id <id>     Operation correlation identifier");
    Console.WriteLine("  --info                    Print component identity and exit");
    return;
}

var values = new Dictionary<string, string>(StringComparer.Ordinal);
var headless = false;
var autostart = false;
var prepareOnly = false;
for (var index = 0; index < args.Length; index++)
{
    if (args[index] is "--headless" or "--autostart" or "--prepare")
    {
        headless |= args[index] == "--headless";
        autostart |= args[index] == "--autostart";
        prepareOnly |= args[index] == "--prepare";
        continue;
    }

    if (args[index] is not ("--control-port" or "--read-port" or "--work-dir" or "--checkpoint-dir" or "--instance-id"
            or "--log-dir" or "--correlation-id" or "--content" or "--seed" or "--ticks-per-second"
            or "--checkpoint-enabled" or "--checkpoint-interval" or "--checkpoint-retain"
            or "--checkpoint-on-stop")
        || index + 1 >= args.Length ||
        !values.TryAdd(args[index], args[index + 1]))
    {
        Console.Error.WriteLine($"Unknown, duplicate, or incomplete argument: {args[index]}");
        Environment.ExitCode = 2;
        return;
    }

    index++;
}

if (!values.TryGetValue("--control-port", out var portValue) ||
    !int.TryParse(portValue, out var port) ||
    port is < 1 or > 65535)
{
    Console.Error.WriteLine("A valid --control-port <1-65535> is required.");
    Environment.ExitCode = 2;
    return;
}

int? readPort = null;
if (values.TryGetValue("--read-port", out var readPortValue))
{
    if (!int.TryParse(readPortValue, out var parsedReadPort) ||
        parsedReadPort is < 1 or > 65535 ||
        parsedReadPort == port)
    {
        Console.Error.WriteLine("A valid --read-port distinct from --control-port is required.");
        Environment.ExitCode = 2;
        return;
    }

    readPort = parsedReadPort;
}

if (headless)
{
    foreach (var required in new[] { "--instance-id", "--log-dir", "--correlation-id", "--work-dir" })
    {
        if (!values.ContainsKey(required))
        {
            Console.Error.WriteLine($"Supervised headless launch requires {required}.");
            Environment.ExitCode = 2;
            return;
        }
    }
}

WorldCheckpointStore? checkpointStore = null;
string? fullWorkDirectory = null;
if (values.TryGetValue("--work-dir", out var workDirectory))
{
    fullWorkDirectory = Path.GetFullPath(workDirectory);
    Directory.CreateDirectory(fullWorkDirectory);
}

if (values.TryGetValue("--checkpoint-dir", out var explicitCheckpointDirectory) ||
    fullWorkDirectory is not null)
{
    var checkpointDirectory = explicitCheckpointDirectory is not null
        ? Path.GetFullPath(explicitCheckpointDirectory)
        : fullWorkDirectory!;
    Directory.CreateDirectory(checkpointDirectory);
    checkpointStore = new WorldCheckpointStore(Path.Combine(checkpointDirectory, "world.sqlite"));
}

if (values.TryGetValue("--log-dir", out var logDirectory))
{
    Directory.CreateDirectory(Path.GetFullPath(logDirectory));
}

if (values.TryGetValue("--correlation-id", out var correlationId))
{
    Environment.SetEnvironmentVariable("LIVEX_CORRELATION_ID", correlationId);
}

// Le checkpoint d'arrêt sérialise l'état complet du monde dans une chaîne JSON :
// à 1 000 agents, elle dépasse la limite de 125 Mo de System.Text.Json et le
// dernier tick part en HTTP 400. C'est un artefact de mesure (un run réel le paie
// une fois, à l'arrêt), pas un coût de tick : un relevé de performance peut le
// désactiver avec PRISM_CHECKPOINT_ON_STOP=0. Défaut inchangé.
bool checkpointOnStop = Environment.GetEnvironmentVariable("PRISM_CHECKPOINT_ON_STOP") != "0";

static bool TryParseSwitch(string value, out bool result)
{
    switch (value.Trim().ToLowerInvariant())
    {
        case "1":
        case "true":
        case "on":
        case "yes":
            result = true;
            return true;
        case "0":
        case "false":
        case "off":
        case "no":
            result = false;
            return true;
        default:
            result = false;
            return false;
    }
}

bool automaticCheckpointingEnabled = true;
if (values.TryGetValue("--checkpoint-enabled", out var checkpointEnabledValue))
{
    if (!TryParseSwitch(checkpointEnabledValue, out automaticCheckpointingEnabled))
    {
        Console.Error.WriteLine("A valid boolean is required for --checkpoint-enabled (true/false).");
        Environment.ExitCode = 2;
        return;
    }
}

long automaticCheckpointIntervalTicks = 500;
if (values.TryGetValue("--checkpoint-interval", out var checkpointIntervalValue))
{
    if (!long.TryParse(checkpointIntervalValue, System.Globalization.NumberStyles.Integer,
            System.Globalization.CultureInfo.InvariantCulture, out automaticCheckpointIntervalTicks)
        || automaticCheckpointIntervalTicks is < 1 or > 10_000_000)
    {
        Console.Error.WriteLine("A valid --checkpoint-interval in 1..10000000 is required.");
        Environment.ExitCode = 2;
        return;
    }
}

int automaticCheckpointsToKeep = 3;
if (values.TryGetValue("--checkpoint-retain", out var checkpointRetainValue))
{
    if (!int.TryParse(checkpointRetainValue, System.Globalization.NumberStyles.Integer,
            System.Globalization.CultureInfo.InvariantCulture, out automaticCheckpointsToKeep)
        || automaticCheckpointsToKeep is < 1 or > 1000)
    {
        Console.Error.WriteLine("A valid --checkpoint-retain in 1..1000 is required.");
        Environment.ExitCode = 2;
        return;
    }
}

if (values.TryGetValue("--checkpoint-on-stop", out var checkpointOnStopValue))
{
    if (!TryParseSwitch(checkpointOnStopValue, out checkpointOnStop))
    {
        Console.Error.WriteLine("A valid boolean is required for --checkpoint-on-stop (true/false).");
        Environment.ExitCode = 2;
        return;
    }
}

var runtime = new PrismHostRuntime(
    checkpointStore: checkpointStore,
    automaticCheckpointIntervalTicks: automaticCheckpointIntervalTicks,
    automaticCheckpointsToKeep: automaticCheckpointsToKeep,
    checkpointOnStop: checkpointOnStop,
    automaticCheckpointingEnabled: automaticCheckpointingEnabled);

// Lancement autonome (Launcher, démonstration) : le pack est compilé ici, donc le
// contentHash ne peut pas diverger de celui du dossier. Sans --autostart, le host
// reste en lockstep et attend /control/prepare, comme pour les runs couplés.
double ticksPerSecond = 0;
if (values.TryGetValue("--ticks-per-second", out var tpsValue)
    && (!double.TryParse(tpsValue, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out ticksPerSecond) || ticksPerSecond < 0))
{
    Console.Error.WriteLine("A valid --ticks-per-second >= 0 is required.");
    Environment.ExitCode = 2;
    return;
}

if (autostart || prepareOnly)
{
    ulong seed = 12345;
    if (values.TryGetValue("--seed", out var seedValue)
        && !ulong.TryParse(seedValue, out seed))
    {
        Console.Error.WriteLine("A valid --seed is required.");
        Environment.ExitCode = 2;
        return;
    }

    // Le Launcher lance l'hôte depuis le répertoire de session : un chemin
    // relatif au manifeste ne désignerait pas l'installation. On résout donc le
    // pack installé (LIVEX_INSTALL_ROOT/content/minimal) avant les emplacements
    // de développement, et --content reste prioritaire quand il est fourni.
    string contentDirectory;
    if (values.GetValueOrDefault("--content") is { } explicitContent)
    {
        contentDirectory = Path.GetFullPath(explicitContent);
    }
    else
    {
        var candidates = new[]
        {
            Environment.GetEnvironmentVariable("LIVEX_INSTALL_ROOT") is { } installRoot
                ? Path.Combine(installRoot, "content", "minimal")
                : null,
            Path.Combine(AppContext.BaseDirectory, "content", "minimal"),
            Path.Combine(AppContext.BaseDirectory, "..", "content", "minimal"),
        };
        contentDirectory = Path.GetFullPath(
            candidates.FirstOrDefault(candidate =>
                candidate is not null && File.Exists(Path.Combine(candidate, "pack.json")))
            ?? Path.Combine(AppContext.BaseDirectory, "content", "minimal"));
    }

    var compilation = new ContentPackCompiler().CompileDirectory(contentDirectory);
    if (!compilation.Succeeded)
    {
        foreach (var error in compilation.Errors)
        {
            Console.Error.WriteLine($"{error.Code}: {error.Path}: {error.Message}");
        }

        Environment.ExitCode = 3;
        return;
    }

    try
    {
        runtime.Prepare(new PrepareWorldRequest(seed, compilation.Pack!.ContentHash, contentDirectory));
        if (autostart)
        {
            runtime.Start(new StartWorldRequest());
        }
    }
    catch (Exception exception) when (exception is HostLifecycleException or InvalidDataException)
    {
        Console.Error.WriteLine($"autostart: {exception.Message}");
        Environment.ExitCode = 3;
        return;
    }
}

var app = PrismHostServer.Build(
    port,
    runtime,
    Environment.GetEnvironmentVariable("LIVEX_SESSION_TOKEN"),
    readPort);

// Horloge optionnelle : chaque tick est demandé au runtime, donc un client en
// lecture seule voit le monde avancer sans piloter quoi que ce soit. En mode
// couplé (SYNE envoie /data/tick), laisser 0 pour ne pas doubler les pas.
using var clockCancellation = new CancellationTokenSource();
app.Lifetime.ApplicationStopping.Register(clockCancellation.Cancel);
app.Lifetime.ApplicationStopping.Register(() =>
{
    // Arrêt propre de l'hôte (fermeture du Launcher ou fin de session) : le
    // checkpoint d'arrêt par défaut est écrit s'il n'a pas déjà été pris.
    try
    {
        runtime.Stop();
    }
    catch (HostLifecycleException)
    {
        // Hôte déjà arrêté (Stop du viewer) ou jamais démarré : rien à sauvegarder.
    }
    catch (Exception exception) when (exception is InvalidOperationException or IOException)
    {
        Console.Error.WriteLine($"prism-host : checkpoint d'arrêt non écrit : {exception.Message}");
    }
});
if (ticksPerSecond > 0)
{
    var interval = TimeSpan.FromSeconds(1d / ticksPerSecond);
    _ = Task.Run(async () =>
    {
        using var timer = new PeriodicTimer(interval);
        try
        {
            while (await timer.WaitForNextTickAsync(clockCancellation.Token))
            {
                try
                {
                    runtime.Step(new TickRequest(
                        ProtocolVersion.Current.ToString(),
                        runtime.Status.LastCompletedTick + 1,
                        []));
                }
                catch (Exception exception) when (exception is HostLifecycleException or InvalidOperationException)
                {
                    // Pause, arrêt ou tick concurrent : l'horloge attend le prochain battement.
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    });
}

await app.RunAsync();
