// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Simulation.Core.Cognition;

public enum ExchangeNeedKind
{
    Hunger,
    Thirst,
}

public sealed record ExchangeItemProfile(
    string Item,
    bool SatisfiesHunger,
    bool SatisfiesThirst);

public sealed record ExchangeOffer(
    string OfferId,
    ulong ProposerId,
    ulong RecipientId,
    string OfferedItem,
    int OfferedQuantity,
    ExchangeNeedKind RequestedNeed,
    ulong CreatedTick,
    ulong ExpiryTick);

public sealed record ExchangeSettlement(
    ExchangeOffer Offer,
    string RequestedItem,
    int RequestedQuantity,
    ulong AcceptedTick);

public sealed record ProcessedExchangeOffer(string OfferId, ulong ExpiryTick);
