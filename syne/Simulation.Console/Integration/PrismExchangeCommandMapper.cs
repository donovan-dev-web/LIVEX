// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text.Json;
using Prism.Contracts;
using Simulation.Core.Cognition;

namespace Simulation.Console.Integration;

public static class PrismExchangeCommandMapper
{
    public static CommandEnvelope? Map(long tick, ExchangeSettlement settlement, PrismItemCatalog items)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        ArgumentNullException.ThrowIfNull(settlement);
        ArgumentNullException.ThrowIfNull(items);
        ExchangeOffer offer = settlement.Offer;
        if (!items.TryGetId(offer.OfferedItem, out _) ||
            !items.TryGetId(settlement.RequestedItem, out _))
        {
            return null;
        }

        JsonElement payload = JsonSerializer.SerializeToElement(
            new
            {
                offerId = offer.OfferId,
                recipientAgentId = offer.RecipientId,
                offeredItem = offer.OfferedItem,
                offeredQuantity = offer.OfferedQuantity,
                requestedItem = settlement.RequestedItem,
                requestedQuantity = settlement.RequestedQuantity,
            },
            ProtocolJson.Options);
        return new CommandEnvelope(
            ProtocolVersion.Current.ToString(),
            tick,
            string.Concat("syne:exchange:", offer.OfferId),
            offer.ProposerId,
            "Echanger",
            payload);
    }
}
