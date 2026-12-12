using System.Text.Json;
using Prism.Contracts;

namespace Prism.Host.Ticking;

public interface IWorldCommandHandler
{
    string Kind { get; }

    /// <summary>
    /// Contract-level validation of the command payload, executed before <see cref="Execute"/>.
    /// Handlers that carry a documented payload schema override it; simple handlers accept any object.
    /// </summary>
    bool ValidatePayload(JsonElement payload, out string? detail)
    {
        detail = null;
        return true;
    }

    CommandExecutionResult Execute(CommandEnvelope command, WorldTickContext context);

    /// <summary>
    /// Resolves a command whose effect was deferred at scheduling time. Handlers that defer work
    /// override it; the default re-executes the command.
    /// </summary>
    CommandExecutionResult ResolveDeferred(CommandEnvelope command, WorldTickContext context) =>
        Execute(command, context);
}

public sealed record CommandExecutionResult(
    bool Succeeded,
    string? ErrorCode,
    JsonElement Payload,
    bool Deferred = false,
    // L'outil qui a réellement servi à cette exécution, quand elle en a employé un
    // (PRISM-147). Il ne passe pas par la charge utile : c'est un fait du monde, pas un
    // accusé de réception, et un client 1.1.0 n'a rien à en faire.
    ushort? ToolItemTypeId = null)
{
    public static CommandExecutionResult Success(JsonElement payload, ushort? toolItemTypeId = null) =>
        new(true, null, RequireObjectPayload(payload), ToolItemTypeId: toolItemTypeId);

    public static CommandExecutionResult Scheduled(JsonElement payload) =>
        new(true, null, RequireObjectPayload(payload), Deferred: true);

    public static CommandExecutionResult Failure(string errorCode, JsonElement? payload = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        using var emptyPayload = JsonDocument.Parse("{}");
        return new(false, errorCode, payload is { } value
            ? RequireObjectPayload(value)
            : emptyPayload.RootElement.Clone());
    }

    private static JsonElement RequireObjectPayload(JsonElement payload) =>
        payload.ValueKind == JsonValueKind.Object
            ? payload.Clone()
            : throw new ArgumentException("Command result payload must be a JSON object.", nameof(payload));
}
