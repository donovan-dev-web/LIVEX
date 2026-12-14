using System.Globalization;

namespace Prism.Core.World;

/// <summary>
/// Trace de substitution de corps (REV-123), en <b>lecture seule</b> : à chaque
/// fois qu'un ordre de déplacement en cours est remplacé ou annulé, une ligne
/// dit qui sort, qui entre, et ce qu'il restait à parcourir.
/// </summary>
/// <remarks>
/// Inerte hors <c>LIVEX_BODY_PROBE</c>. Elle ne décide rien : sans elle, un
/// agent qui s'éloigne de sa cible ne dit pas ce qui lui a pris le corps.
/// </remarks>
public static class BodyProbe
{
    private static readonly string? Path = Environment.GetEnvironmentVariable("LIVEX_BODY_PROBE");

    private static readonly object Gate = new();

    public static bool Enabled => !string.IsNullOrWhiteSpace(Path);

    /// <summary>Tick courant du monde, posé par l'hôte à chaque pas (lecture seule).</summary>
    public static long CurrentTick { get; private set; }

    /// <summary>L'hôte publie le tick du pas en cours : la trace le lit sans le deviner.</summary>
    public static void SetTick(long tick) => CurrentTick = tick;

    /// <summary>Une macro-action nommée prend le corps et annule la marche.</summary>
    public static void RecordSuperseded(
        ulong agentId,
        string outgoingCommandId,
        BlockCoordinate outgoingTarget,
        int stepsRemaining,
        string incomingCommand)
        => Write(
            CurrentTick,
            agentId,
            string.Concat("supersede:", incomingCommand),
            outgoingCommandId,
            outgoingTarget,
            stepsRemaining,
            incomingCommand,
            null);

    /// <summary>Un ordre de déplacement est remplacé par un autre.</summary>
    public static void RecordReplaced(
        long tick,
        ulong agentId,
        string outgoingCommandId,
        BlockCoordinate outgoingTarget,
        int stepsRemaining,
        string incomingCommandId,
        BlockCoordinate incomingTarget)
    {
        Write(
            tick,
            agentId,
            "remplace",
            outgoingCommandId,
            outgoingTarget,
            stepsRemaining,
            incomingCommandId,
            incomingTarget);
    }

    /// <summary>Un ordre de déplacement est annulé sans être remplacé au même instant.</summary>
    public static void RecordCancelled(
        long tick,
        ulong agentId,
        string outgoingCommandId,
        BlockCoordinate outgoingTarget,
        int stepsRemaining,
        string reason)
    {
        Write(
            tick,
            agentId,
            string.Concat("annule:", reason),
            outgoingCommandId,
            outgoingTarget,
            stepsRemaining,
            "-",
            null);
    }

    private static void Write(
        long tick,
        ulong agentId,
        string kind,
        string outgoingCommandId,
        BlockCoordinate outgoingTarget,
        int stepsRemaining,
        string incomingCommandId,
        BlockCoordinate? incomingTarget)
    {
        if (!Enabled)
        {
            return;
        }

        string target = string.Create(
            CultureInfo.InvariantCulture,
            $"{outgoingTarget.X},{outgoingTarget.Y},{outgoingTarget.Z}");
        string incoming = incomingTarget is { } cell
            ? string.Create(CultureInfo.InvariantCulture, $"{cell.X},{cell.Y},{cell.Z}")
            : "-";
        lock (Gate)
        {
            File.AppendAllText(
                Path!,
                string.Concat(
                    "BODY t=", tick.ToString(CultureInfo.InvariantCulture),
                    " a=", agentId.ToString(CultureInfo.InvariantCulture),
                    " kind=", kind,
                    " out=", outgoingCommandId,
                    " outTarget=", target,
                    " rest=", stepsRemaining.ToString(CultureInfo.InvariantCulture),
                    " in=", incomingCommandId,
                    " inTarget=", incoming,
                    Environment.NewLine));
        }
    }
}
