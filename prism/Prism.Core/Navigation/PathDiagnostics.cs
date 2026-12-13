using Prism.Core.World;

namespace Prism.Core.Navigation;

/// <summary>
/// Trace de diagnostic d'une recherche qui échoue (REV-85). Elle ne juge rien, ne décide rien et
/// ne change aucun état : elle rejoue une fois la même recherche avec le budget du monde entier et
/// écrit ce que l'on ne peut pas déduire du refus — le nombre de nœuds développés, et surtout si la
/// cible est atteignable du tout.
/// </summary>
/// <remarks>
/// Sans ce chiffre, un refus <c>path_budget_exceeded</c> se lit de deux façons opposées : « le
/// plafond est trop court » ou « la cible est hors d'atteinte ». Élargir le budget dans le second
/// cas ne changerait rien et casserait des empreintes dorées pour rien (REV-83).
/// <para>
/// Désactivée par défaut : sans <c>PRISM_DEBUG_PATH=1</c>, <see cref="Record"/> rend la main
/// immédiatement. Le fichier de sortie est <c>LIVEX_DEBUG_PATH_FILE</c>. Le coût est celui d'une
/// recherche au budget du monde, une fois par couple (agent, cible) : c'est un outil de mesure, pas
/// un chemin de production.
/// </para>
/// </remarks>
public static class PathDiagnostics
{
    private static readonly object Gate = new();
    private static readonly HashSet<(ulong Agent, int X, int Y)> Seen = [];
    private static readonly bool Enabled =
        Environment.GetEnvironmentVariable("PRISM_DEBUG_PATH") == "1";

    /// <summary>Vrai quand la trace est demandée par l'environnement.</summary>
    public static bool IsEnabled => Enabled;

    /// <summary>
    /// Rejoue la recherche échouée au budget du monde et écrit une ligne : case de départ, cible,
    /// distance de Chebyshev, budget calculé, nœuds développés par l'essai refusé, puis l'issue de
    /// l'essai complet — atteinte ou non, nœuds développés, longueur du chemin.
    /// </summary>
    public static void Record(
        ulong agentId,
        int startX,
        int startY,
        BlockCoordinate target,
        int budget,
        int expandedByBudgetedSearch,
        MovementGraph movement)
    {
        if (!Enabled)
        {
            return;
        }

        string? file = Environment.GetEnvironmentVariable("LIVEX_DEBUG_PATH_FILE");
        if (string.IsNullOrWhiteSpace(file))
        {
            return;
        }

        lock (Gate)
        {
            if (!Seen.Add((agentId, target.X, target.Y)))
            {
                return;
            }
        }

        int maximum = Math.Max(1, checked(movement.World.Width * movement.World.Height));
        PathfindingResult full = AStarPathfinder.FindPath(
            movement,
            startX,
            startY,
            target.X,
            target.Y,
            maximum);

        int distance = Math.Max(Math.Abs(target.X - startX), Math.Abs(target.Y - startY));
        bool standable = movement.CanStandAt(target.X, target.Y, out int feetZ);

        string line = string.Join(
            ',',
            agentId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            startX.ToString(System.Globalization.CultureInfo.InvariantCulture),
            startY.ToString(System.Globalization.CultureInfo.InvariantCulture),
            target.X.ToString(System.Globalization.CultureInfo.InvariantCulture),
            target.Y.ToString(System.Globalization.CultureInfo.InvariantCulture),
            distance.ToString(System.Globalization.CultureInfo.InvariantCulture),
            budget.ToString(System.Globalization.CultureInfo.InvariantCulture),
            expandedByBudgetedSearch.ToString(System.Globalization.CultureInfo.InvariantCulture),
            full.Status.ToString(),
            full.ExpandedNodes.ToString(System.Globalization.CultureInfo.InvariantCulture),
            full.Path.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
            standable ? (feetZ).ToString(System.Globalization.CultureInfo.InvariantCulture) : "-1");

        lock (Gate)
        {
            try
            {
                string? directory = Path.GetDirectoryName(file);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                if (!File.Exists(file))
                {
                    File.AppendAllText(
                        file,
                        "agent,startX,startY,targetX,targetY,distance,budget,expanded,fullStatus,"
                        + "fullExpanded,fullPathLength,targetFeetZ" + Environment.NewLine);
                }

                File.AppendAllText(file, line + Environment.NewLine);
            }
            catch (IOException)
            {
                // Une trace qui ne s'écrit pas ne doit pas casser le monde simulé.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
