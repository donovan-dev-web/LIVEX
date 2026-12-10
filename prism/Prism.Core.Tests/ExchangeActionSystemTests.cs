using Prism.Core.Actions;
using Prism.Core.World;

namespace Prism.Core.Tests;

public sealed class ExchangeActionSystemTests
{
    [Fact]
    public void ExchangeMovesBothItemsAtomically()
    {
        var (proposer, recipient) = CreateAgents();
        Assert.True(proposer.Inventory.TryAdd(10, 4, 10, out _));
        Assert.True(recipient.Inventory.TryAdd(11, 3, 10, out _));

        ExchangeActionResult result = ExchangeActionSystem.Exchange(
            proposer, recipient, CreateRules(), 10, 2, 11, 1);

        Assert.True(result.Succeeded);
        Assert.Equal(2, proposer.Inventory.Count(10));
        Assert.Equal(1, proposer.Inventory.Count(11));
        Assert.Equal(2, recipient.Inventory.Count(11));
        Assert.Equal(2, recipient.Inventory.Count(10));
    }

    [Fact]
    public void ExchangeFailureLeavesBothInventoriesUnchanged()
    {
        var (proposer, recipient) = CreateAgents(recipientSlots: 1);
        Assert.True(proposer.Inventory.TryAdd(10, 4, 10, out _));
        Assert.True(recipient.Inventory.TryAdd(11, 3, 10, out _));
        var beforeProposer = proposer.Inventory.Snapshot().ToArray();
        var beforeRecipient = recipient.Inventory.Snapshot().ToArray();

        ExchangeActionResult missing = ExchangeActionSystem.Exchange(
            proposer, recipient, CreateRules(), 10, 2, 12, 1);
        ExchangeActionResult refused = ExchangeActionSystem.Exchange(
            proposer, recipient, CreateRules(), 10, 2, 11, 1, recipientPerceived: false);

        Assert.Equal("item_missing", missing.ErrorCode);
        Assert.Equal("not_perceived", refused.ErrorCode);
        Assert.Equal(beforeProposer, proposer.Inventory.Snapshot());
        Assert.Equal(beforeRecipient, recipient.Inventory.Snapshot());
    }

    [Fact]
    public void ExchangeRejectsSameItemAndUnknownItem()
    {
        var (proposer, recipient) = CreateAgents();
        Assert.True(proposer.Inventory.TryAdd(10, 1, 10, out _));
        Assert.True(recipient.Inventory.TryAdd(10, 1, 10, out _));

        ExchangeActionResult same = ExchangeActionSystem.Exchange(
            proposer, recipient, CreateRules(), 10, 1, 10, 1);
        ExchangeActionResult unknown = ExchangeActionSystem.Exchange(
            proposer, recipient, CreateRules(), 10, 1, 99, 1);

        Assert.Equal("same_item", same.ErrorCode);
        Assert.Equal("unknown_item", unknown.ErrorCode);
        Assert.Equal(1, proposer.Inventory.Count(10));
        Assert.Equal(1, recipient.Inventory.Count(10));
    }

    [Fact]
    public void ExchangeCapacityFailureDoesNotCommitEitherSide()
    {
        var (proposer, recipient) = CreateAgents(recipientSlots: 1);
        Assert.True(proposer.Inventory.TryAdd(12, 20, 10, out _));
        Assert.True(recipient.Inventory.TryAdd(11, 1, 1, out _));
        var beforeProposer = proposer.Inventory.Snapshot().ToArray();
        var beforeRecipient = recipient.Inventory.Snapshot().ToArray();

        ExchangeActionResult result = ExchangeActionSystem.Exchange(
            proposer, recipient, CreateRules(), 12, 20, 11, 1);

        Assert.Equal("capacity_reached", result.ErrorCode);
        Assert.Equal(beforeProposer, proposer.Inventory.Snapshot());
        Assert.Equal(beforeRecipient, recipient.Inventory.Snapshot());
    }

    private static (AgentBody Proposer, AgentBody Recipient) CreateAgents(int recipientSlots = 4)
    {
        var world = new WorldGrid(4, 1, verticalSize: 16);
        for (int x = 0; x < world.Width; x++)
        {
            world.SetSurfaceColumn(x, 0, new SurfaceColumn(4, 1, 0, 0));
        }

        var movement = new MovementGraph(world, new MovementRules([1], []));
        var agents = new AgentRegistry();
        return (
            agents.Incarnate(1, AgentPosition.AtCell(0, 0, 5), new(CarrySlots: 4), movement),
            agents.Incarnate(2, AgentPosition.AtCell(1, 0, 5), new(CarrySlots: recipientSlots), movement));
    }

    private static BlockActionRules CreateRules() =>
        new(
            [],
            [
                new ActionItemRule(10, 10, ToolTier: 0),
                new ActionItemRule(11, 10, ToolTier: 0),
                new ActionItemRule(12, 10, ToolTier: 0),
            ]);
}
