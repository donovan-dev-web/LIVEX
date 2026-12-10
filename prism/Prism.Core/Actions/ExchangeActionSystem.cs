using Prism.Core.World;

namespace Prism.Core.Actions;

public sealed record ExchangeActionResult(bool Succeeded, string? ErrorCode)
{
    public static ExchangeActionResult Failure(string errorCode) => new(false, errorCode);

    public static ExchangeActionResult Success() => new(true, null);
}

public static class ExchangeActionSystem
{
    public static ExchangeActionResult Exchange(
        AgentBody proposer,
        AgentBody recipient,
        BlockActionRules rules,
        ushort offeredItemTypeId,
        int offeredQuantity,
        ushort requestedItemTypeId,
        int requestedQuantity,
        int maximumDistance = 3,
        bool recipientPerceived = true)
    {
        ArgumentNullException.ThrowIfNull(proposer);
        ArgumentNullException.ThrowIfNull(recipient);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(offeredQuantity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(requestedQuantity);
        ArgumentOutOfRangeException.ThrowIfNegative(maximumDistance);

        if (proposer.AgentId == recipient.AgentId)
        {
            return ExchangeActionResult.Failure("refused");
        }

        if (!recipientPerceived)
        {
            return ExchangeActionResult.Failure("not_perceived");
        }

        long dx = (long)proposer.Position.CellX - recipient.Position.CellX;
        long dy = (long)proposer.Position.CellY - recipient.Position.CellY;
        if (dx * dx + dy * dy > (long)maximumDistance * maximumDistance)
        {
            return ExchangeActionResult.Failure("too_far");
        }

        if (!rules.TryGetItem(offeredItemTypeId, out _) ||
            !rules.TryGetItem(requestedItemTypeId, out _))
        {
            return ExchangeActionResult.Failure("unknown_item");
        }

        if (offeredItemTypeId == requestedItemTypeId)
        {
            return ExchangeActionResult.Failure("same_item");
        }

        if (proposer.Inventory.Count(offeredItemTypeId) < offeredQuantity ||
            recipient.Inventory.Count(requestedItemTypeId) < requestedQuantity)
        {
            return ExchangeActionResult.Failure("item_missing");
        }

        return AgentInventory.TryExchange(
            proposer.Inventory,
            offeredItemTypeId,
            offeredQuantity,
            recipient.Inventory,
            requestedItemTypeId,
            requestedQuantity)
            ? ExchangeActionResult.Success()
            : ExchangeActionResult.Failure("capacity_reached");
    }
}
