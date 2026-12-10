using Prism.Core.Navigation;
using Prism.Core.World;

namespace Prism.Core.Tests;

/// <summary>
/// Champs de distance du lot L6 (PRISM-143) : guidage par classe construit sur le graphe de
/// mouvement (montee 1 / descente 3), rafraîchi au plus une fois par classe et par tick, et pas
/// d'un agent le long d'une arête réelle.
/// </summary>
public sealed class DistanceFieldGuidanceTests
{
    private const ushort Ground = 1;
    private const ushort Water = 2;

    [Fact]
    public void GuidanceFieldRespectsAscentRules()
    {
        // Falaise de deux blocs : la case (2,0) domine la case (1,0). Descendre de 2 est permis
        // (descente max 3), monter de 2 ne l'est pas (montée max 1).
        var world = CreateCliffWorld();
        var lifecycle = CreateLifecycle(world, DistanceFieldMode.Guidance);
        var sources = new[] { new BlockCoordinate(2, 0, 7) };

        var guidance = lifecycle.TryGetGuidanceField("stone", sources, tick: 1);

        Assert.NotNull(guidance);
        Assert.Equal(0, guidance!.Get(2, 0));
        // Injoignable : le champ ne doit pas proposer une montée de deux blocs.
        Assert.Equal(DistanceField.Unreachable, guidance.Get(1, 0));
        Assert.Null(guidance.NextStep(1, 0));

        // Le champ de rejet, lui, est optimiste (niveau colonne) : il ne sert qu'à écarter une
        // classe entièrement injoignable, jamais à guider. C'est ce qui justifie le champ séparé.
        var rejection = lifecycle.TryGetDistanceField("stone", sources);
        Assert.NotNull(rejection);
        Assert.NotEqual(DistanceField.Unreachable, rejection!.Get(1, 0));
    }

    [Fact]
    public void GuidanceFieldIsRebuiltAtMostOncePerTickPerClass()
    {
        var world = CreateFlatWorld(8, 8);
        var lifecycle = CreateLifecycle(world, DistanceFieldMode.Guidance);
        var sources = new[] { new BlockCoordinate(7, 7, 5) };

        Assert.NotNull(lifecycle.TryGetGuidanceField("stone", sources, tick: 3));
        Assert.NotNull(lifecycle.TryGetGuidanceField("stone", sources, tick: 3));
        Assert.Equal(1, lifecycle.DistanceFieldBuilds);

        // Même tick et monde inchangé : toujours pas de reconstruction.
        Assert.NotNull(lifecycle.TryGetGuidanceField("stone", sources, tick: 3));
        Assert.Equal(1, lifecycle.DistanceFieldBuilds);

        // Une écriture du monde dans le même tick ne le reconstruit pas (borne de coût)…
        world.SetSurfaceColumn(0, 0, new SurfaceColumn(5, Ground, 0, 0));
        Assert.NotNull(lifecycle.TryGetGuidanceField("stone", sources, tick: 3));
        Assert.Equal(1, lifecycle.DistanceFieldBuilds);

        // …mais le tick suivant, si.
        Assert.NotNull(lifecycle.TryGetGuidanceField("stone", sources, tick: 4));
        Assert.Equal(2, lifecycle.DistanceFieldBuilds);
    }

    [Fact]
    public void GuidanceFieldRebuildsWhenTheSourceSetChanges()
    {
        var world = CreateFlatWorld(8, 8);
        var lifecycle = CreateLifecycle(world, DistanceFieldMode.Guidance);

        var near = lifecycle.TryGetGuidanceField(
            "stone", [new BlockCoordinate(1, 0, 5)], tick: 1);
        Assert.Equal(6, near!.Get(7, 0));

        var far = lifecycle.TryGetGuidanceField(
            "stone", [new BlockCoordinate(7, 7, 5)], tick: 1);
        Assert.Equal(2, lifecycle.DistanceFieldBuilds);
        Assert.Equal(0, far!.Get(7, 7));
        // Huit voisins : distance de Chebyshev, pas de Manhattan.
        Assert.Equal(7, far.Get(0, 0));
    }

    [Fact]
    public void GuidanceIsOffOutsideTheMovementMode()
    {
        var world = CreateFlatWorld(8, 8);
        var sources = new[] { new BlockCoordinate(4, 4, 5) };

        var off = CreateLifecycle(world, DistanceFieldMode.Off);
        Assert.Null(off.TryGetGuidanceField("stone", sources, tick: 1));
        Assert.Null(off.TryGetDistanceField("stone", sources));

        var rejection = CreateLifecycle(world, DistanceFieldMode.Rejection);
        Assert.Null(rejection.TryGetGuidanceField("stone", sources, tick: 1));
        Assert.NotNull(rejection.TryGetDistanceField("stone", sources));
    }

    [Fact]
    public void TryStepToMovesExactlyOneEdge()
    {
        var world = CreateFlatWorld(8, 8);
        var lifecycle = CreateLifecycle(world, DistanceFieldMode.Guidance);
        lifecycle.Incarnate(1, AgentPosition.AtCell(0, 0, 5), new AgentBodyProfile());

        // REV-39 : une diagonale coûte 1 414 et un pas cardinal 1 000, donc un budget de 3 000
        // laisse les deux arêtes dans le même tick. Le test porte sur « une arête par appel ».
        lifecycle.MoveBudgetPerTick = 3000;
        lifecycle.BeginTick(0);

        Assert.True(lifecycle.TryStepTo(1, new BlockCoordinate(1, 0, 5), out var diagonalError), diagonalError);
        Assert.True(lifecycle.TryStepTo(1, new BlockCoordinate(2, 1, 5), out var cardinalError), cardinalError);

        Assert.True(lifecycle.TryGetAgent(1, out var agent));
        Assert.Equal(2, agent!.Position.CellX);
        Assert.Equal(1, agent.Position.CellY);
        Assert.Equal(5, agent.Position.FeetZ);
        Assert.Equal(2, lifecycle.GuidanceSteps);
    }

    [Fact]
    public void TryStepToRefusesACellThatIsNotANeighbour()
    {
        var world = CreateFlatWorld(8, 8);
        var lifecycle = CreateLifecycle(world, DistanceFieldMode.Guidance);
        lifecycle.Incarnate(1, AgentPosition.AtCell(0, 0, 5), new AgentBodyProfile());

        Assert.False(lifecycle.TryStepTo(1, new BlockCoordinate(3, 0, 5), out var error));
        Assert.Equal("step_blocked", error);

        Assert.True(lifecycle.TryGetAgent(1, out var agent));
        Assert.Equal(0, agent!.Position.CellX);
    }

    [Fact]
    public void GuidanceDescentReachesTheSourceWithoutAnySearch()
    {
        var world = CreateFlatWorld(12, 12);
        var lifecycle = CreateLifecycle(world, DistanceFieldMode.Guidance);
        lifecycle.Incarnate(1, AgentPosition.AtCell(0, 0, 5), new AgentBodyProfile());
        var sources = new[] { new BlockCoordinate(11, 11, 5) };

        // REV-39 : 2 000 par tick laisse passer une diagonale (1 414) à chaque tick.
        lifecycle.MoveBudgetPerTick = 2000;
        for (var tick = 1; tick <= 40; tick++)
        {
            lifecycle.BeginTick(tick);
            Assert.True(lifecycle.TryGetAgent(1, out var agent));
            var field = lifecycle.TryGetGuidanceField("stone", sources, tick);
            Assert.NotNull(field);
            if (field!.Get(agent!.Position.CellX, agent.Position.CellY) <= 1)
            {
                break;
            }

            var next = field.NextStep(agent.Position.CellX, agent.Position.CellY);
            Assert.NotNull(next);
            Assert.True(
                lifecycle.TryStepTo(1, new BlockCoordinate(next!.Value.x, next.Value.y, 5), out var error),
                error);
        }

        Assert.True(lifecycle.TryGetAgent(1, out var arrived));
        Assert.True(arrived!.Position.CellX >= 10 && arrived.Position.CellY >= 10);
        Assert.Equal(0, lifecycle.Pathfinding.Searches);
    }

    private static WorldGrid CreateFlatWorld(int width, int height)
    {
        var world = new WorldGrid(width, height, verticalSize: 16);
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            world.SetSurfaceColumn(x, y, new SurfaceColumn(4, Ground, 0, 0));
        }

        return world;
    }

    private static WorldGrid CreateCliffWorld()
    {
        var world = new WorldGrid(4, 1, verticalSize: 16);
        for (var x = 0; x < world.Width; x++)
        {
            world.SetSurfaceColumn(
                x, 0, new SurfaceColumn((byte)(x < 2 ? 4 : 6), Ground, 0, 0));
        }

        return world;
    }

    private static AgentLifecycleSystem CreateLifecycle(WorldGrid world, DistanceFieldMode mode) =>
        new(world, new MovementRules([Ground], [Water], maximumAscent: 1, maximumDescent: 3))
        {
            DistanceFields = mode,
        };
}
