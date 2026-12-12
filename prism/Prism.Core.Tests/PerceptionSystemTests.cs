using System.Text.Json;
using Prism.Core.Actions;
using Prism.Core.Perception;
using Prism.Core.World;

namespace Prism.Core.Tests;

public sealed class PerceptionSystemTests
{
    [Fact]
    public void PerceptionDoesNotRevealBuriedBlocksAndSummarizesExposedTags()
    {
        var world = CreateFlatWorld(3, 3);
        var buried = new BlockCoordinate(1, 1, 2);
        world.SetBlockOverride(buried, new BlockOverride(2, 0, false));
        var registry = new AgentRegistry();
        var observer = Incarnate(registry, world, 1, 1, 1);
        var system = new PerceptionSystem();

        var frame = system.Observe(
            observer,
            world,
            registry,
            new GroundItemStore(),
            CreateRules(),
            new PerceptionSettings(NearRadius: 0, MidRadiusRegions: 0, MaximumObservedPerAgent: 32));

        Assert.DoesNotContain(
            frame.Changes,
            change => change.Entry.Kind == PerceptionEntityKind.Block &&
                      change.Entry.X == buried.X &&
                      change.Entry.Y == buried.Y &&
                      change.Entry.Z == buried.Z);
        Assert.DoesNotContain(
            frame.Changes,
            change => change.Entry.Kind == PerceptionEntityKind.RegionSummary &&
                      change.Entry.TagMask == 2);
    }

    [Fact]
    public void PerceptionReportsAppearChangedAndDisappearExactlyOnce()
    {
        var world = CreateFlatWorld(3, 1);
        var registry = new AgentRegistry();
        var observer = Incarnate(registry, world, 0, 0, 1);
        var system = new PerceptionSystem();
        var groundItems = new GroundItemStore();
        var settings = new PerceptionSettings(NearRadius: 1, MidRadiusRegions: 0, MaximumObservedPerAgent: 32);

        var appeared = system.Observe(observer, world, registry, groundItems, CreateRules(), settings);
        Assert.Contains(appeared.Changes, change =>
            change.Change == PerceptionChangeKind.Appeared &&
            change.Entry.Kind == PerceptionEntityKind.Block);
        var restoredSystem = new PerceptionSystem();
        restoredSystem.RestoreState(system.CaptureState());
        Assert.Empty(restoredSystem.Observe(
            observer, world, registry, groundItems, CreateRules(), settings).Changes);

        var target = new BlockCoordinate(1, 0, 4);
        world.SetBlockOverride(target, new BlockOverride(2, 3, false));
        var changed = restoredSystem.Observe(observer, world, registry, groundItems, CreateRules(), settings);
        Assert.Contains(changed.Changes, change =>
            change.Change == PerceptionChangeKind.Changed &&
            change.Entry.Kind == PerceptionEntityKind.Block &&
            change.Entry.X == target.X &&
            change.Entry.State == 3);
        Assert.Contains(changed.Changes, change =>
            change.Change == PerceptionChangeKind.Appeared &&
            change.Entry.Kind == PerceptionEntityKind.RegionSummary &&
            change.Entry.TagMask == 2);

        world.SetBlockOverride(target, new BlockOverride(0, 0, true));
        var disappeared = restoredSystem.Observe(observer, world, registry, groundItems, CreateRules(), settings);
        Assert.Contains(disappeared.Changes, change =>
            change.Change == PerceptionChangeKind.Disappeared &&
            change.Entry.Kind == PerceptionEntityKind.Block &&
            change.Entry.X == target.X);
        Assert.Contains(disappeared.Changes, change =>
            change.Change == PerceptionChangeKind.Disappeared &&
            change.Entry.Kind == PerceptionEntityKind.RegionSummary);
        Assert.DoesNotContain(
            restoredSystem.Observe(observer, world, registry, groundItems, CreateRules(), settings).Changes,
            change => change.Change == PerceptionChangeKind.Disappeared);
    }

    [Fact]
    public void PerceptionHonorsObservationCapAndPrioritizesAgents()
    {
        var world = CreateFlatWorld(5, 5);
        var registry = new AgentRegistry();
        var observer = Incarnate(registry, world, 2, 2, 1);
        _ = Incarnate(registry, world, 3, 2, 2);
        var system = new PerceptionSystem();
        var settings = new PerceptionSettings(NearRadius: 2, MidRadiusRegions: 0, MaximumObservedPerAgent: 1);

        var frame = system.Observe(
            observer, world, registry, new GroundItemStore(), CreateRules(), settings);

        Assert.Single(frame.Changes);
        Assert.Equal(PerceptionEntityKind.Agent, frame.Changes[0].Entry.Kind);
        Assert.Equal(PerceptionChangeKind.Appeared, frame.Changes[0].Change);
        Assert.Single(frame.Self.Inventory);
    }

    [Fact]
    public void PerceptionDoesNotSeeThroughWaterOrAClosedSolidBlock()
    {
        var world = CreateFlatWorld(3, 3);
        var target = new BlockCoordinate(1, 1, 4);
        world.SetBlockOverride(
            new BlockCoordinate(1, 1, 5),
            new BlockOverride(1, 0, false));
        world.SetSurfaceColumn(2, 1, new SurfaceColumn(4, 3, 0, 0));
        var registry = new AgentRegistry();
        var observer = Incarnate(registry, world, 0, 0, 1);
        var rules = new PerceptionRules(
            new Dictionary<ushort, PerceptionMaterialRule>
            {
                [0] = new(Solid: false, Liquid: false, Perceivable: false, TagMask: 0),
                [1] = new(Solid: true, Liquid: false, Perceivable: true, TagMask: 0),
                [3] = new(Solid: false, Liquid: true, Perceivable: false, TagMask: 0),
            },
            airMaterialId: 0);

        var frame = new PerceptionSystem().Observe(
            observer,
            world,
            registry,
            new GroundItemStore(),
            rules,
            new PerceptionSettings(NearRadius: 2, MidRadiusRegions: 0, MaximumObservedPerAgent: 64));

        Assert.DoesNotContain(
            frame.Changes,
            change => change.Entry.Kind == PerceptionEntityKind.Block &&
                      change.Entry.X == target.X &&
                      change.Entry.Y == target.Y &&
                      change.Entry.Z == target.Z);
    }

    [Fact]
    public void NearbyConstructionSitesAppearChangeAndDisappearOnAbandon()
    {
        var world = CreateFlatWorld(16, 16);
        var registry = new AgentRegistry();
        var observer = Incarnate(registry, world, 0, 0, 1);
        var construction = new StructureConstructionSystem(world);
        var template = new StructureTemplateRule(
            "hut",
            1,
            1,
            1,
            [new StructureBlockRule(0, 0, 0, 1)],
            RequiresFlatGround: true,
            RequiresClearVolume: true,
            WorkTicks: 2,
            IntegrityThresholdPermille: 800);
        Assert.True(construction.CreateSite("hut-1", template, new BlockCoordinate(2, 2, 5)).Succeeded);
        Assert.True(construction.CreateSite("hut-far", template, new BlockCoordinate(14, 14, 5)).Succeeded);
        var system = new PerceptionSystem();
        var settings = new PerceptionSettings(NearRadius: 4, MidRadiusRegions: 0, MaximumObservedPerAgent: 64);
        var rules = CreateRules();

        var appeared = system.Observe(
            observer, world, registry, new GroundItemStore(), rules, settings, construction.Sites);

        var site = Assert.Single(
            appeared.Changes,
            change => change.Entry.Kind == PerceptionEntityKind.ConstructionSite);
        Assert.Equal(PerceptionChangeKind.Appeared, site.Change);
        Assert.Equal("hut-1", site.Entry.SiteId);
        Assert.Equal(new BlockCoordinate(2, 2, 5), new BlockCoordinate(site.Entry.X, site.Entry.Y, site.Entry.Z));
        Assert.Equal((byte)StructureConstructionState.Planned, site.Entry.State);
        Assert.Equal(2, site.Entry.WorkRequired);
        Assert.Equal(0, site.Entry.Quantity);
        Assert.DoesNotContain(appeared.Changes, change => change.Entry.SiteId == "hut-far");

        Assert.True(construction.ContributeWork("hut-1", "agent-1", 0).Succeeded);
        var changed = system.Observe(
            observer, world, registry, new GroundItemStore(), rules, settings, construction.Sites);
        var progress = Assert.Single(
            changed.Changes,
            change => change.Entry.Kind == PerceptionEntityKind.ConstructionSite);
        Assert.Equal(PerceptionChangeKind.Changed, progress.Change);
        Assert.Equal((byte)StructureConstructionState.InProgress, progress.Entry.State);
        Assert.Equal(1, progress.Entry.Quantity);

        Assert.True(construction.AbandonSite("hut-1").Succeeded);
        var disappeared = system.Observe(
            observer, world, registry, new GroundItemStore(), rules, settings, construction.Sites);
        var gone = Assert.Single(
            disappeared.Changes,
            change => change.Entry.Kind == PerceptionEntityKind.ConstructionSite);
        Assert.Equal(PerceptionChangeKind.Disappeared, gone.Change);
        Assert.Equal("hut-1", gone.Entry.SiteId);
    }

    [Fact]
    public void SelfObservationCarriesShelterStatusAndFatigueBonus()
    {
        var world = CreateFlatWorld(3, 3);
        var registry = new AgentRegistry();
        var observer = Incarnate(registry, world, 0, 0, 1);
        var frame = new PerceptionSystem().Observe(
            observer,
            world,
            registry,
            new GroundItemStore(),
            CreateRules(),
            new PerceptionSettings(NearRadius: 0, MidRadiusRegions: 0, MaximumObservedPerAgent: 8),
            null,
            new StructureUsage("shelter-1", StructureEffectConsumer.ShelterEffectType, 500));

        Assert.True(frame.Self.Sheltered);
        Assert.Equal("shelter-1", frame.Self.ShelterSiteId);
        Assert.Equal(500, frame.Self.FatigueRecoveryBonusPermille);
    }

    [Fact]
    public void SelfObservationPublishesOnPathNightAndMasteries()
    {
        var world = CreateFlatWorld(3, 3);
        var registry = new AgentRegistry();
        var observer = Incarnate(registry, world, 0, 0, 1);

        var frame = new PerceptionSystem().Observe(
            observer,
            world,
            registry,
            new GroundItemStore(),
            CreateRules(),
            new PerceptionSettings(NearRadius: 0, MidRadiusRegions: 0, MaximumObservedPerAgent: 8),
            onPath: true,
            night: true,
            masteries: [new AgentMasteryEntry(MasteryCategories.Mining, 25)]);

        Assert.True(frame.Self.OnPath);
        Assert.True(frame.Self.Night);
        var mastery = Assert.Single(frame.Self.Masteries!);
        Assert.Equal(MasteryCategories.Mining, mastery.Category);
        Assert.Equal(25, mastery.Permille);

        var json = JsonSerializer.Serialize(
            frame.Self, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Contains("\"onPath\":true", json, StringComparison.Ordinal);
        Assert.Contains("\"night\":true", json, StringComparison.Ordinal);
        Assert.Contains(
            "\"masteries\":[{\"category\":\"mine\",\"permille\":25}]",
            json,
            StringComparison.Ordinal);
    }

    [Fact]
    public void SelfObservationOmitsMasteriesOnlyWithoutAMasterySystem()
    {
        var world = CreateFlatWorld(3, 3);
        var registry = new AgentRegistry();
        var observer = Incarnate(registry, world, 0, 0, 1);
        var settings = new PerceptionSettings(
            NearRadius: 0, MidRadiusRegions: 0, MaximumObservedPerAgent: 8);
        var system = new PerceptionSystem();
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var unpublished = system.Observe(
            observer, world, registry, new GroundItemStore(), CreateRules(), settings);
        Assert.DoesNotContain(
            "\"masteries\"",
            JsonSerializer.Serialize(unpublished.Self, options),
            StringComparison.Ordinal);

        var published = system.Observe(
            observer,
            world,
            registry,
            new GroundItemStore(),
            CreateRules(),
            settings,
            masteries: []);
        Assert.Contains(
            "\"masteries\":[]",
            JsonSerializer.Serialize(published.Self, options),
            StringComparison.Ordinal);
    }

    [Fact]
    public void ObserveAgentsReadsOnPathFromTheMoveOrderAndMasteriesFromTheSnapshot()
    {
        var world = CreateFlatWorld(4, 1);
        var lifecycle = new AgentLifecycleSystem(
            world,
            new MovementRules(new HashSet<ushort> { 1 }, new HashSet<ushort>()),
            CreateRules(),
            new PerceptionSettings(NearRadius: 0, MidRadiusRegions: 0, MaximumObservedPerAgent: 8));
        lifecycle.Incarnate(7, AgentPosition.AtCell(0, 0, 5), new AgentBodyProfile());
        Assert.True(lifecycle.StartMoveOrder(
            7, "move-1", new BlockCoordinate(2, 0, 5), out _, out _));

        var walking = Assert.Single(lifecycle.ObserveAgents(
            tick: 0,
            night: true,
            masteries: [new MasteryLevelSnapshot(7, MasteryCategories.Mining, 25)]));
        Assert.True(walking.Frame.Self.OnPath);
        Assert.True(walking.Frame.Self.Night);
        Assert.Equal(
            new AgentMasteryEntry(MasteryCategories.Mining, 25),
            Assert.Single(walking.Frame.Self.Masteries!));

        Assert.True(lifecycle.CancelMoveOrder(7));
        var idle = Assert.Single(lifecycle.ObserveAgents(tick: 1));
        Assert.False(idle.Frame.Self.OnPath);
        Assert.False(idle.Frame.Self.Night);
        Assert.Null(idle.Frame.Self.Masteries);
    }

    [Fact]
    public void LastToolUseIsOmittedUntilAToolActionSucceedsAndThenPublished()
    {
        var world = CreateFlatWorld(4, 1);
        var lifecycle = new AgentLifecycleSystem(
            world,
            new MovementRules(new HashSet<ushort> { 1 }, new HashSet<ushort>()),
            CreateRules(),
            new PerceptionSettings(NearRadius: 0, MidRadiusRegions: 0, MaximumObservedPerAgent: 8));
        lifecycle.Incarnate(7, AgentPosition.AtCell(0, 0, 5), new AgentBodyProfile());
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var before = Assert.Single(lifecycle.ObserveAgents(tick: 0));
        Assert.Null(before.Frame.Self.LastToolUse);
        Assert.DoesNotContain(
            "\"lastToolUse\"",
            JsonSerializer.Serialize(before.Frame.Self, options),
            StringComparison.Ordinal);

        lifecycle.RecordSuccessfulToolUse(7, 12, 3);

        var after = Assert.Single(lifecycle.ObserveAgents(tick: 4));
        Assert.Equal(new LastToolUseObservation(12, 3), after.Frame.Self.LastToolUse);
        Assert.Contains(
            "\"lastToolUse\":{\"toolItemTypeId\":12,\"tick\":3}",
            JsonSerializer.Serialize(after.Frame.Self, options),
            StringComparison.Ordinal);

        // Le fait ne se périme pas tout seul : un tick qui passe ne change ni l'outil ni son tick,
        // et une réussite plus récente remplace la précédente — il n'y a pas d'historique.
        var later = Assert.Single(lifecycle.ObserveAgents(tick: 40));
        Assert.Equal(new LastToolUseObservation(12, 3), later.Frame.Self.LastToolUse);

        lifecycle.RecordSuccessfulToolUse(7, 14, 41);
        var replaced = Assert.Single(lifecycle.ObserveAgents(tick: 41));
        Assert.Equal(new LastToolUseObservation(14, 41), replaced.Frame.Self.LastToolUse);
    }

    [Fact]
    public void LastToolUseSurvivesACheckpoint()
    {
        var world = CreateFlatWorld(4, 1);
        var rules = new MovementRules(new HashSet<ushort> { 1 }, new HashSet<ushort>());
        var lifecycle = new AgentLifecycleSystem(world, rules);
        lifecycle.Incarnate(7, AgentPosition.AtCell(0, 0, 5), new AgentBodyProfile());
        lifecycle.RecordSuccessfulToolUse(7, 12, 42);

        var restored = new AgentLifecycleSystem(world, rules);
        restored.RestoreState(lifecycle.CaptureState());

        Assert.True(restored.TryGetAgent(7, out var agent));
        Assert.Equal(new LastToolUseObservation(12, 42), agent!.LastToolUse);
    }

    private static AgentBody Incarnate(AgentRegistry registry, WorldGrid world, int x, int y, ulong id)
    {
        var movement = new MovementGraph(
            world,
            new MovementRules(new HashSet<ushort> { 1, 2 }, new HashSet<ushort>()));
        var body = registry.Incarnate(
            id,
            AgentPosition.AtCell(x, y, 5),
            new AgentBodyProfile(),
            movement);
        Assert.True(body.Inventory.TryAdd(10, 1, 64, out var remaining));
        Assert.Equal(0, remaining);
        return body;
    }

    private static WorldGrid CreateFlatWorld(int width, int height)
    {
        var world = new WorldGrid(width, height, regionSize: 2, verticalSize: 16);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                world.SetSurfaceColumn(x, y, new SurfaceColumn(4, 1, 0, 0));
            }
        }

        return world;
    }

    private static PerceptionRules CreateRules() => new(
        new Dictionary<ushort, PerceptionMaterialRule>
        {
            [0] = new(Solid: false, Liquid: false, Perceivable: false, TagMask: 0),
            [1] = new(Solid: true, Liquid: false, Perceivable: true, TagMask: 0),
            [2] = new(Solid: true, Liquid: false, Perceivable: true, TagMask: 2),
        },
        airMaterialId: 0);
}
