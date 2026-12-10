// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Console.Integration;
using Simulation.Core.Cognition;
using Xunit;

namespace Simulation.Console.Tests;

public sealed class PrismExchangeCommandMapperTests
{
    [Fact]
    public void Map_ResolvesContentKeysAndWritesTheAcceptedSettlement()
    {
        string root = Path.Combine(Path.GetTempPath(), "syne-prism-exchange-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "items"));
        File.WriteAllText(
            Path.Combine(root, "items", "items.json"),
            """[ { "id": "water_bucket", "tags": ["drinkable"] }, { "id": "wheat", "tags": ["edible"] } ]""");
        try
        {
            PrismItemCatalog catalog = PrismItemCatalog.Load(root);
            var offer = new ExchangeOffer(
                "syne-exchange:1:1:2",
                1,
                2,
                "water_bucket",
                1,
                ExchangeNeedKind.Hunger,
                1,
                101);
            var settlement = new ExchangeSettlement(offer, "wheat", 1, 3);

            var command = Assert.IsType<Prism.Contracts.CommandEnvelope>(
                PrismExchangeCommandMapper.Map(3, settlement, catalog));

            Assert.Equal("Echanger", command.Kind);
            Assert.Equal("syne:exchange:syne-exchange:1:1:2", command.CommandId);
            Assert.Equal(1UL, command.AgentId);
            Assert.Equal("water_bucket", command.Payload.GetProperty("offeredItem").GetString());
            Assert.Equal("wheat", command.Payload.GetProperty("requestedItem").GetString());
            Assert.Equal(2UL, command.Payload.GetProperty("recipientAgentId").GetUInt64());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Map_RefusesSettlementWhenAnItemIsMissingFromTheContentRegistry()
    {
        var offer = new ExchangeOffer(
            "syne-exchange:1:1:2",
            1,
            2,
            "unknown",
            1,
            ExchangeNeedKind.Hunger,
            1,
            101);
        var settlement = new ExchangeSettlement(offer, "wheat", 1, 3);

        Assert.Null(PrismExchangeCommandMapper.Map(3, settlement, PrismItemCatalog.Empty));
    }
}
