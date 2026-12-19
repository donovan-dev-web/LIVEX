using Prism.Bots;
using Prism.Content;
using Prism.Host.Hosting;

namespace Prism.Bots.Tests;

/// <summary>
/// Reduced golden campaign for PRISM-077/079: 3 seeds x 200 ticks x the three reference bots,
/// one agent per run, against the reference pack and the real host. The full campaign (3 seeds x
/// 5 000 ticks) stays a manual release gate; this one walks the same code path and pins the run
/// fingerprints, so any behavioural drift in the tick, the perception or the bots fails the build.
/// <para>
/// These are <b>byte-level</b> fingerprints (PRISM-107): they hash the serialized stream in the
/// order it was published, so a pure emission-order change moves them too. They stay the
/// contract and replay pin; a performance change is judged on the trajectory level instead
/// (see <see cref="TwoLevelFingerprintTests"/> and <c>docs/prism/TESTING.md</c> §3.1).
/// </para>
/// <para>
/// Re-pinning is never silent: a changed fingerprint means the run changed, so update
/// <c>docs/prism/ISSUES.md</c> (PRISM-077) with the reason before touching the constants below.
/// </para>
/// </summary>
public sealed class DeterministicCampaignTests
{
    /// <summary>Ticks of the reduced campaign; the full campaign uses 5 000.</summary>
    public const long GoldenTicks = 200;

    // 10 décembre 2026 (REV-39) : le budget de déplacement est dépensé par pas (1 000 cardinal,
    // 1 414 diagonal, divisé sur un chemin), donc un agent peut faire plusieurs pas par tick et
    // les trajectoires changent. Re-épinglage mesuré, pas deviné ; motif dans `ISSUES.md`.
    // 10 décembre 2026 (REV-42) : la recherche de chemin d'un déplacement est bornée par la
    // distance (64 nœuds par bloc + 1 024) au lieu du monde entier. Une exploration sans issue
    // ne tient plus le tick couplé à 3 000 ms, mais un bot qui visait une case lointaine
    // renonce plus tôt : les trois empreintes du bot `random` bougent, celles de `greedy` et
    // `planner` ne bougent pas. Motif et anciennes valeurs : `ISSUES.md` et `TESTING.md`.
    // 11 décembre 2026 (REV-43) : le pack minimal déclare `world.stoneOutcrops`, donc un
    // affleurement de pierre en surcharge près de la zone d'apparition. Le `contentHash` du
    // pack change (FEDF32C9…D85E), les trois empreintes de monde changent, et les neuf
    // empreintes dorées changent : cinq blocs de pierre neufs apparaissent dans le monde et
    // les bots les voient. Anciennes valeurs du 10 décembre 2026, dans l'ordre :
    // random d0f42a077f07c242 / bec4160225be9ba4 / 91b7301c26fe0e2f ;
    // greedy 172e14bab11e7e7e / 6896049703c9b10a / 0181f2dc0e0c3dc5 ;
    // planner ffde28674bbc6174 / 9ec59c6e8875c763 / 779321ec07449a5f.
    [Theory]
    // 12 décembre 2026 (REV-77) : une commande `Aller` différée rend `Scheduled` au lieu d'être
    // ré-exécutée (elle recalculait son A* à chaque tick) et le pack minimal porte
    // `initialResources` (REV-76). Les bots voient des galettes et marchent autrement ; ce sont
    // des empreintes octets. Re-mesurées sur deux passes identiques. Anciennes valeurs du
    // 11 décembre : random db708f16a8c13c00 / 17e061c5957c4bb6 / 1549928f8796ca93 ;
    // greedy seed 1 e6eb632196ef91ef.
    // 12 décembre 2026 (REV-79) : le pack minimal déclare `world.ponds` — une mare d'eau douce
    // tous les 32 blocs dans les zones habitables, en surcharge comme la mer. Le `contentHash`
    // change, le monde change (2 675 cellules d'eau pour la graine 7 au lieu de 201 au bord),
    // et les neuf empreintes octets bougent : les bots voient et traversent de l'eau.
    // Re-mesurées une fois, puis vérifiées sur deux passes identiques. Anciennes valeurs (REV-77) :
    // seed 1 random 50797c86939602a5 / greedy e399c3454576381b / planner f71b66e622462bb1 ;
    // seed 2 random 14a3f2d28db142d3 / greedy cc3a278e67606488 / planner 39d633039e9cae42 ;
    // seed 3 random 2449bd0903d2c23b / greedy b25bd87818c50ddd / planner b16d7e3fc378aa2f.
    // 12 décembre 2026 (REV-80) : les piles de départ sont posées **après** la sélection des
    // sites d'apparition et recentrées sur leur moyenne ; les bots croisent d'autres piles au
    // autre endroit. Empreintes octets re-mesurées une fois. Anciennes valeurs (REV-79) :
    // seed 1 random 600a02e79c377f1f / greedy 8df7fbe1f0e054f6 / planner 8b39f4469b551d70 ;
    // seed 2 random 57472af970ca3a4d / greedy f8abe6011e040876 / planner b4c6663e87844203 ;
    // seed 3 random ee5a45043613a2e0 / greedy 4e9800191f558466 / planner 490ff3a2a25dc6d8.
    // 13 décembre 2026 (REV-89) : la berge est un contact — la démarche se pose sur une case
    // adjacente à la cible quand il en existe une d'atteignable. Les bots, qui visent des cases
    // d'eau et des cases inatteignables, changent ; le run couplé SYNE ne change pas (empreinte
    // de la graine 23 identique à REV-86). Anciennes valeurs (REV-86) : seed 1
    // 21b9c067b923a507 ; seed 3 8446494395c40b8a.
    // 13 décembre 2026 (REV-86) : une cible hors de la composante de l'agent n'est plus une
    // impasse. L'hôte pose la marche sur la case atteignable la plus proche de la cible
    // (mesuré : 312 refus `path_budget_exceeded` → 0 sur la graine 23, repas 325 → 381), donc
    // les trajectoires des bots changent. Gain mesuré avant ré-épinglage. Anciennes valeurs
    // (REV-85) : seed 1 random 5bb85169fbe4892b ; seed 2 a8e88be023ebfbe1 ; seed 3 9cada23f74efcdd2.
    // 18 décembre 2026 (REV-39, passe de recalage résiduelle) : quatre empreintes étaient restées
    // périmées après REV-89. Cause isolée par worktree sur le commit et son parent : REV-109
    // (f536480, loi de cible et loi de niveau) déplace les quatre (valeurs intermédiaires :
    // seed 1 random 8776afeda7b72870 ; seed 2 random b5fe9e05530fbd2c ; seed 3 random
    // 320589a2aa49ab8e ; seed 2 planner 329acfe3fd6016c2), puis REV-113 (acfe407, loi de
    // connexité) déplace encore les trois `random` jusqu'aux valeurs ci-dessous. `greedy`
    // (3 graines) et `planner` (graines 1 et 3) ne bougent pas. Mesurées sur deux exécutions
    // identiques, Release Windows x64 ; causes et historique dans `DETERMINISM.md` et `TESTING.md`.
    // 18 décembre 2026 (REV-142 suite, décision du 18 décembre) : les mares garanties sont
    // réparties dans la composante de bordure (8 mares au lieu d'une à (0,0)). Un seul cas de
    // bots change : `random` graine 2 (ancienne valeur 46f6b6d83296b737), dont le site
    // d'apparition (8,229) est proche de la nouvelle mare (0,247) ; la perception 2D finit par
    // voir cette eau de bordure. Les huit autres empreintes ne bougent pas. Mesuré deux fois.
    // 19 décembre 2026 (lot 2, décision Donovan) : le pack minimal passe à 417 piles de
    // galettes (3 336 unités) et les ressources initiales sont filtrées sur les composantes
    // peuplées. Le contentHash et le monde changent, donc les neuf empreintes sont re-mesurées.
    // Anciennes valeurs : 98a5144e303a773d, 77a4cbdb9196ac4e, 674e6bc387d6fe30,
    // 76daccc187271d6f, 19e76a0785130115, 329acfe3fd6016c2, 48448921cb9e262d,
    // 2671392dae358ba3, 5a500512724e76c9.
    [InlineData(1UL, "random", "f1adf4bbe343cf1d")]
    // 9 novembre 2026 : le graphe de déplacement accepte la cellule d'un trou miné (PRISM-102),
    // une station se pose sur le sol de la colonne voisine et le bot outils ne perd plus la
    // chaîne sur `path_not_found`. Greedy et planner bougent, donc leurs empreintes bougent.
    [InlineData(1UL, "greedy", "a3d8b03c2639e683")]
    [InlineData(1UL, "planner", "fe7c18d0ad1d5c62")]
    [InlineData(2UL, "random", "77f0c0b7351c5189")]
    [InlineData(2UL, "greedy", "68c8a1b5f3087d38")]
    [InlineData(2UL, "planner", "56d2f5c5f4e634dc")]
    [InlineData(3UL, "random", "65ca7d50bae1b401")]
    [InlineData(3UL, "greedy", "f2f5e349890f46da")]
    [InlineData(3UL, "planner", "eda12ff8a5414bd8")]
    public void ReducedGoldenCampaignKeepsItsFingerprint(ulong seed, string bot, string expected)
    {
        var root = Path.Combine(BotRunnerTests.FindPrismRoot(), "content", "minimal");
        var compilation = new ContentPackCompiler().CompileDirectory(root);
        Assert.True(compilation.Succeeded, string.Join(Environment.NewLine, compilation.Errors));
        var pack = compilation.Pack!;
        var content = BotContentMap.FromContent(pack);

        var runtime = new PrismHostRuntime();
        runtime.Prepare(new PrepareWorldRequest(seed, pack.ContentHash, root));
        runtime.Start(new StartWorldRequest());

        var site = runtime.WorldSnapshot!.SpawnSites[0];
        var runner = new BotRunner(runtime, new Dictionary<ulong, IPrismBot>
        {
            [1] = CreateBot(bot, seed, content),
        });

        var result = runner.Run(
            0,
            [new BotSpawn(1, new BotCoordinate(site.X, site.Y, site.Z))],
            GoldenTicks);

        Assert.Equal(GoldenTicks - 1, result.LastTick);
        Assert.Equal(expected, result.FingerprintHex);
    }

    private static IPrismBot CreateBot(string name, ulong seed, BotContentMap content) => name switch
    {
        "random" => new RandomBot(seed, 1, content),
        "greedy" => new GreedyBot(content),
        "planner" => new PlannerBot(content, [("plank", 4)]),
        _ => throw new ArgumentOutOfRangeException(nameof(name), $"Unknown bot '{name}'."),
    };
}
