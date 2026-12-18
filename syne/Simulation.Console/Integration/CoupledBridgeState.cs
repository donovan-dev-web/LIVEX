// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : État du pont couplé SYNE ↔ PRISM sauvegardé avec le checkpoint (preuve REV-12).

using Simulation.Core.Cognition;

namespace Simulation.Console.Integration;

/// <summary>
/// État mutable du pont couplé (write-back, production, inventaire observé, mémoires
/// de refus) au moment d'un checkpoint. Sans lui, une reprise recrée un pont neuf et
/// redemande des commandes déjà en vol : la trajectoire diverge du run continu.
/// </summary>
public sealed class CoupledBridgeSnapshot
{
    public int Schema { get; set; } = 1;
    public List<BridgeCarriedKeys> CarriedByKey { get; set; } = [];
    public List<BridgeCarriedItems> CarriedItems { get; set; } = [];
    public List<BridgeAgentCell> SelfFeet { get; set; } = [];
    public List<BridgeAgentCells> RecentCells { get; set; } = [];
    public List<BridgeAgentCell> StationCells { get; set; } = [];
    public List<BridgePlacementBlacklist> PlacementBlacklist { get; set; } = [];
    public List<BridgePendingProduction> PendingProduction { get; set; } = [];
    public List<string> ExchangeCommandsInFlight { get; set; } = [];
    public List<BridgePinnedSearch> PinnedSearch { get; set; } = [];
    public List<BridgeLastCommand> LastCommands { get; set; } = [];
    public List<BridgePendingMacro> PendingMacro { get; set; } = [];
    public List<BridgePendingMove> PendingMove { get; set; } = [];
    public List<BridgePendingConsumption> PendingConsumption { get; set; } = [];
    public FailureMemoryState? FailureMemory { get; set; }
    public List<BridgeApproachCooldown> ApproachCooldown { get; set; } = [];
    public List<BridgeSeedProbe> SeedProbes { get; set; } = [];
    public ProductionExecutiveState? Production { get; set; }
}

public sealed class BridgeCell
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Z { get; set; }
}

public sealed class BridgeCarriedKeys
{
    public ulong AgentId { get; set; }
    public List<BridgeCarriedKeyEntry> Entries { get; set; } = [];
}

public sealed class BridgeCarriedKeyEntry
{
    public string Item { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

public sealed class BridgeCarriedItems
{
    public ulong AgentId { get; set; }
    public List<ushort> ItemTypeIds { get; set; } = [];
}

public sealed class BridgeAgentCell
{
    public ulong AgentId { get; set; }
    public BridgeCell Cell { get; set; } = new();
}

public sealed class BridgeAgentCells
{
    public ulong AgentId { get; set; }
    public List<BridgeCell> Cells { get; set; } = [];
}

public sealed class BridgePlacementBlacklist
{
    public ulong AgentId { get; set; }
    public List<BridgeCell> Cells { get; set; } = [];
}

public sealed class BridgePendingProduction
{
    public string CommandId { get; set; } = string.Empty;
    public ulong AgentId { get; set; }
    public BridgeProductionCommand Command { get; set; } = new();
    public BridgeCell Cell { get; set; } = new();
}

public sealed class BridgeProductionCommand
{
    public string Kind { get; set; } = string.Empty;
    public string? Item { get; set; }
    public int Quantity { get; set; }
    public BridgeCell? Hint { get; set; }
    public string? RecipeId { get; set; }
    public string? StationItem { get; set; }
}

public sealed class BridgePinnedSearch
{
    public ulong AgentId { get; set; }
    public string Item { get; set; } = string.Empty;
    public BridgeCell Cell { get; set; } = new();
}

public sealed class BridgeLastCommand
{
    public ulong AgentId { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public long Tick { get; set; }
}

public sealed class BridgePendingMacro
{
    public ulong AgentId { get; set; }
    public string CommandId { get; set; } = string.Empty;
    public string? Label { get; set; }
    public BridgeCell? Hint { get; set; }
}

public sealed class BridgePendingMove
{
    public ulong AgentId { get; set; }
    public string CommandId { get; set; } = string.Empty;
    public long IssuedTick { get; set; }
    public string Payload { get; set; } = string.Empty;
}

public sealed class BridgePendingConsumption
{
    public string CommandId { get; set; } = string.Empty;
    public ulong AgentId { get; set; }
    public int Kind { get; set; }
}

public sealed class BridgeFailureMemoryEntry
{
    public ulong AgentId { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public long FailedAtTick { get; set; }
}

public sealed class BridgeApproachCooldown
{
    public ulong AgentId { get; set; }
    public BridgeCell Cell { get; set; } = new();
    public long UntilTick { get; set; }
}

public sealed class BridgeSeedProbe
{
    public string CommandId { get; set; } = string.Empty;
    public ulong AgentId { get; set; }
    public string Carried { get; set; } = string.Empty;
}

/// <summary>État sérialisable d'une étape du plan de production.</summary>
public sealed class ProductionStepState
{
    public string Kind { get; set; } = string.Empty;
    public string? Item { get; set; }
    public int Quantity { get; set; }
    public string? RecipeId { get; set; }
    public string? OutputItem { get; set; }
    public int OutputQuantity { get; set; }
    public string? Station { get; set; }
    public string? StationItem { get; set; }
}

/// <summary>État sérialisable d'un plan de production en cours pour un agent.</summary>
public sealed class ProductionRunState
{
    public ulong AgentId { get; set; }
    public string Goal { get; set; } = string.Empty;
    public bool Truncated { get; set; }
    public List<ProductionStepState> Steps { get; set; } = [];
    public int Index { get; set; }
    public string? PendingCommandId { get; set; }
    public long IssuedTick { get; set; }
    public string? LastReason { get; set; }
    public int Failures { get; set; }
    public long RetryAtTick { get; set; }
    public bool StationPlaced { get; set; }
    public string? StationItem { get; set; }
    public string? SearchItem { get; set; }
    public long LastStallTrace { get; set; }
    public long SearchUntilTick { get; set; }
    public int StepGathered { get; set; }
}

/// <summary>État complet de <see cref="PrismProductionExecutive"/> : plans en cours et compteurs.</summary>
public sealed class ProductionExecutiveState
{
    public List<ProductionRunState> Runs { get; set; } = [];
    public int CompletedRuns { get; set; }
    public int AbandonedRuns { get; set; }
    public List<string> UnsupportedGoals { get; set; } = [];
    public int StationMissingRefusals { get; set; }
    public int StaleFailures { get; set; }
    public int GatherMissOffApproach { get; set; }
    public int GatherMissUnperceived { get; set; }
    public List<BridgeCarriedKeyEntry> GathersCompleted { get; set; } = [];
    public int CraftsCompleted { get; set; }
    public List<string> CompletedGoals { get; set; } = [];
}

/// <summary>État sérialisable de <see cref="PrismCommandFailureMemory"/>.</summary>
public sealed class FailureMemoryState
{
    public int RetryAfterTicks { get; set; } = PrismCommandFailureMemory.DefaultRetryAfterTicks;
    public int FailureCount { get; set; }
    public List<BridgeFailureMemoryEntry> Entries { get; set; } = [];
    public List<BridgeCarriedKeyEntry> CountsByReason { get; set; } = [];
}

public static class CoupledBridgeMapping
{
    public static BridgeCell ToCell(PrismBlockPosition position) =>
        new() { X = position.X, Y = position.Y, Z = position.Z };

    public static PrismBlockPosition FromCell(BridgeCell cell) =>
        new(cell.X, cell.Y, cell.Z);

    public static BridgeProductionCommand ToCommand(ProductionCommand command) => command switch
    {
        GatherProductionCommand gather => new BridgeProductionCommand
        {
            Kind = "gather",
            Item = gather.Item,
            Quantity = gather.Quantity,
            Hint = gather.Hint is { } hint ? ToCell(hint) : null,
        },
        CraftProductionCommand craft => new BridgeProductionCommand
        {
            Kind = "craft",
            RecipeId = craft.RecipeId,
            StationItem = craft.StationItem,
        },
        PlaceProductionCommand place => new BridgeProductionCommand
        {
            Kind = "place",
            StationItem = place.StationItem,
        },
        _ => throw new InvalidOperationException($"Commande de production inconnue : {command.GetType().Name}."),
    };

    public static ProductionCommand FromCommand(BridgeProductionCommand command) => command.Kind switch
    {
        "gather" => new GatherProductionCommand(
            command.Item ?? throw new InvalidDataException("Commande de production « gather » sans objet."),
            command.Quantity,
            command.Hint is { } hint ? FromCell(hint) : null),
        "craft" => new CraftProductionCommand(
            command.RecipeId ?? throw new InvalidDataException("Commande de production « craft » sans recette."),
            command.StationItem),
        "place" => new PlaceProductionCommand(
            command.StationItem ?? throw new InvalidDataException("Commande de production « place » sans station.")),
        _ => throw new InvalidDataException($"Commande de production inconnue : « {command.Kind} »."),
    };
}
