// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Simulation.Core.Cognition;

using System.Text.Json;
using Simulation.Core.Communication;
using Simulation.Core.Entities;

public sealed partial class CognitionPipeline
{
    private static readonly JsonSerializerOptions ExchangeJsonOptions = new(JsonSerializerDefaults.Web);
    private IReadOnlyDictionary<string, ExchangeItemProfile> _exchangeItems =
        new Dictionary<string, ExchangeItemProfile>(StringComparer.Ordinal);

    public IReadOnlyList<ExchangeSettlement> PendingExchangeSettlements =>
        _minds
            .OrderBy(pair => pair.Key)
            .SelectMany(pair => pair.Value.PendingExchangeSettlements)
            .OrderBy(settlement => settlement.Offer.OfferId, StringComparer.Ordinal)
            .ToArray();

    public void CompleteExchangeSettlement(string offerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(offerId);
        foreach (MindState mind in _minds.Values)
        {
            mind.PendingExchangeSettlements.RemoveAll(
                settlement => string.Equals(settlement.Offer.OfferId, offerId, StringComparison.Ordinal));
        }
    }

    public bool TryCreateTradeOffer(DecisionRecord decision, ulong recipientId)
    {
        ArgumentNullException.ThrowIfNull(decision);
        if (decision.Chosen != DesireKind.Trade ||
            decision.Missing ||
            !_options.Agents.Actions.Plans.Enabled ||
            !_options.Agents.Actions.Inventory.Enabled ||
            decision.Target is not { TargetType: "entity" } target ||
            target.TargetId != recipientId ||
            decision.EntityId == recipientId ||
            !_minds.TryGetValue(decision.EntityId, out MindState? mind) ||
            mind.Trust.TrustWith(recipientId) <= 0.5 ||
            !_world.Entities.Any(entity => entity.Id.Value == recipientId))
        {
            return false;
        }

        ulong currentTick = decision.Tick;
        mind.PendingExchangeOffers.RemoveAll(offer => currentTick > offer.ExpiryTick);
        if (mind.PendingExchangeOffers.Count > 0)
        {
            return false;
        }

        ExchangeNeedKind? requestedNeed = MostUrgentNeed(mind);
        if (requestedNeed is null)
        {
            return false;
        }

        foreach ((string item, int quantity) in mind.Carried.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (quantity < 2 ||
                !_exchangeItems.ContainsKey(item))
            {
                continue;
            }

            ulong expiryTick = AddTicks(currentTick, Math.Max(1UL, _options.Agents.Actions.Commitments.ExpiryTicks));
            string offerId = string.Concat(
                "syne-exchange:",
                currentTick.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ":",
                decision.EntityId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ":",
                recipientId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            var offer = new ExchangeOffer(
                offerId,
                decision.EntityId,
                recipientId,
                item,
                1,
                requestedNeed.Value,
                currentTick,
                expiryTick);
            mind.PendingExchangeOffers.Add(offer);
            EnqueueExchangeMessage(
                mind,
                decision.EntityId,
                recipientId,
                currentTick,
                new ExchangeWireMessage(
                    1,
                    "offer",
                    offer.OfferId,
                    offer.ProposerId,
                    offer.RecipientId,
                    offer.OfferedItem,
                    offer.OfferedQuantity,
                    offer.RequestedNeed,
                    null,
                    0,
                    offer.ExpiryTick));
            return true;
        }

        return false;
    }

    private ExchangeNeedKind? MostUrgentNeed(MindState mind)
    {
        bool hungry = mind.Needs.IsTriggered(DesireKind.SeekFood, _options.Agents.Needs);
        bool thirsty = mind.Needs.IsTriggered(DesireKind.SeekWater, _options.Agents.Needs);
        if (!hungry && !thirsty)
        {
            return null;
        }

        if (hungry && (!thirsty || mind.Needs.Hunger >= mind.Needs.Thirst))
        {
            return ExchangeNeedKind.Hunger;
        }

        return ExchangeNeedKind.Thirst;
    }

    private static bool Satisfies(ExchangeItemProfile profile, ExchangeNeedKind need) =>
        need == ExchangeNeedKind.Hunger ? profile.SatisfiesHunger : profile.SatisfiesThirst;

    private static ulong AddTicks(ulong tick, ulong duration) =>
        ulong.MaxValue - tick < duration ? ulong.MaxValue : tick + duration;

    private void ProcessExchangeMessages(ulong currentTick, IReadOnlyList<Entity> ordered)
    {
        if (_exchangeItems.Count == 0 ||
            !_options.Agents.Actions.Plans.Enabled ||
            !_options.Agents.Actions.Inventory.Enabled)
        {
            return;
        }

        foreach (Entity entity in ordered)
        {
            MindState mind = _minds[entity.Id.Value];
            mind.PendingExchangeOffers.RemoveAll(offer => currentTick > offer.ExpiryTick);
            mind.ProcessedExchangeOffers.RemoveAll(offer => currentTick > offer.ExpiryTick);

            foreach ((Message message, bool understood) in mind.Communication.ReceivedThisTick())
            {
                if (!understood || message.Type != MessageType.Trading)
                {
                    continue;
                }

                ExchangeWireMessage? wire = ParseExchangeMessage(message.Payload);
                if (wire is null)
                {
                    continue;
                }

                if (wire.Action == "offer")
                {
                    ProcessIncomingOffer(mind, entity.Id.Value, message, wire, currentTick);
                }
                else if (wire.Action is "accept" or "decline")
                {
                    ProcessIncomingResponse(mind, entity.Id.Value, message, wire, currentTick);
                }
            }
        }
    }

    private void ProcessIncomingOffer(
        MindState mind,
        ulong receiverId,
        Message message,
        ExchangeWireMessage wire,
        ulong currentTick)
    {
        if (wire.ProposerId != message.SenderId ||
            wire.RecipientId != receiverId ||
            message.TargetId != receiverId ||
            string.IsNullOrWhiteSpace(wire.OfferId) ||
            wire.OfferId.Length > 128 ||
            string.IsNullOrWhiteSpace(wire.OfferedItem) ||
            wire.OfferedItem.Length > 256 ||
            wire.OfferedQuantity != 1 ||
            wire.RequestedNeed is null ||
            !Enum.IsDefined(wire.RequestedNeed.Value) ||
            wire.ExpiryTick < currentTick)
        {
            return;
        }

        if (mind.ProcessedExchangeOffers.Any(
                processed => string.Equals(processed.OfferId, wire.OfferId, StringComparison.Ordinal)))
        {
            return;
        }

        mind.ProcessedExchangeOffers.Add(new ProcessedExchangeOffer(wire.OfferId, wire.ExpiryTick));
        bool useful = _exchangeItems.TryGetValue(wire.OfferedItem, out ExchangeItemProfile? offeredProfile)
            && offeredProfile is not null
            && (mind.Needs.IsTriggered(DesireKind.SeekFood, _options.Agents.Needs) && offeredProfile.SatisfiesHunger ||
                mind.Needs.IsTriggered(DesireKind.SeekWater, _options.Agents.Needs) && offeredProfile.SatisfiesThirst);
        string? requestedItem = null;
        if (useful)
        {
            requestedItem = mind.Carried
                .Where(pair => pair.Value >= 2 &&
                    !string.Equals(pair.Key, wire.OfferedItem, StringComparison.Ordinal) &&
                    _exchangeItems.TryGetValue(pair.Key, out ExchangeItemProfile? profile) &&
                    profile is not null &&
                    Satisfies(profile, wire.RequestedNeed.Value))
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => pair.Key)
                .FirstOrDefault();
        }

        bool accepted = requestedItem is not null;
        EnqueueExchangeMessage(
            mind,
            receiverId,
            message.SenderId,
            currentTick,
            new ExchangeWireMessage(
                1,
                accepted ? "accept" : "decline",
                wire.OfferId,
                wire.ProposerId,
                wire.RecipientId,
                wire.OfferedItem,
                wire.OfferedQuantity,
                wire.RequestedNeed,
                requestedItem,
                accepted ? 1 : 0,
                wire.ExpiryTick));
    }

    private void ProcessIncomingResponse(
        MindState mind,
        ulong proposerId,
        Message message,
        ExchangeWireMessage wire,
        ulong currentTick)
    {
        int pendingIndex = mind.PendingExchangeOffers.FindIndex(
            offer => string.Equals(offer.OfferId, wire.OfferId, StringComparison.Ordinal));
        if (pendingIndex < 0)
        {
            return;
        }

        ExchangeOffer offer = mind.PendingExchangeOffers[pendingIndex];
        if (message.TargetId != proposerId ||
            message.SenderId != offer.RecipientId ||
            wire.ProposerId != proposerId ||
            wire.RecipientId != offer.RecipientId ||
            currentTick > offer.ExpiryTick ||
            wire.ExpiryTick != offer.ExpiryTick ||
            wire.OfferedItem != offer.OfferedItem ||
            wire.OfferedQuantity != offer.OfferedQuantity ||
            wire.RequestedNeed != offer.RequestedNeed)
        {
            return;
        }

        mind.PendingExchangeOffers.RemoveAt(pendingIndex);
        if (wire.Action != "accept" ||
            string.IsNullOrWhiteSpace(wire.RequestedItem) ||
            wire.RequestedItem.Length > 256 ||
            wire.RequestedQuantity != 1 ||
            string.Equals(wire.RequestedItem, offer.OfferedItem, StringComparison.Ordinal) ||
            !_exchangeItems.TryGetValue(wire.RequestedItem, out ExchangeItemProfile? requestedProfile) ||
            requestedProfile is null ||
            !Satisfies(requestedProfile, offer.RequestedNeed) ||
            mind.CarriedCount(offer.OfferedItem) < offer.OfferedQuantity ||
            !HasUnmetNeed(mind, offer.RequestedNeed))
        {
            return;
        }

        mind.PendingExchangeSettlements.Add(new ExchangeSettlement(
            offer,
            wire.RequestedItem,
            wire.RequestedQuantity,
            currentTick));
    }

    private bool HasUnmetNeed(MindState mind, ExchangeNeedKind need) =>
        mind.Needs.IsTriggered(
            need == ExchangeNeedKind.Hunger ? DesireKind.SeekFood : DesireKind.SeekWater,
            _options.Agents.Needs);

    private void EnqueueExchangeMessage(
        MindState mind,
        ulong senderId,
        ulong targetId,
        ulong currentTick,
        ExchangeWireMessage payload)
    {
        string json = JsonSerializer.Serialize(payload, ExchangeJsonOptions);
        int sequence = unchecked((int)(Simulation.Core.Prng.Fnv1a64.HashUtf8(payload.OfferId) & 0x3FFFFFFFUL)) + 1_000_000;
        Message message = CommunicationSystem.CreateMessage(
            senderId,
            targetId,
            MessageType.Trading,
            json,
            currentTick,
            sequence);
        mind.Communication.Enqueue(message, _options.Communication.MaxSendsPerTick);
    }

    private static ExchangeWireMessage? ParseExchangeMessage(string payload)
    {
        if (payload.Length is 0 or > 4096)
        {
            return null;
        }

        try
        {
            ExchangeWireMessage? wire = JsonSerializer.Deserialize<ExchangeWireMessage>(payload, ExchangeJsonOptions);
            return wire is
                {
                    Version: 1,
                    Action: "offer" or "accept" or "decline",
                } &&
                !string.IsNullOrWhiteSpace(wire.OfferId) &&
                wire.OfferId.Length <= 128 &&
                !string.IsNullOrWhiteSpace(wire.OfferedItem) &&
                wire.OfferedItem.Length <= 256
                ? wire
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record ExchangeWireMessage(
        int Version,
        string Action,
        string OfferId,
        ulong ProposerId,
        ulong RecipientId,
        string OfferedItem,
        int OfferedQuantity,
        ExchangeNeedKind? RequestedNeed,
        string? RequestedItem,
        int RequestedQuantity,
        ulong ExpiryTick);
}
