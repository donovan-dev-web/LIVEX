using System.Collections;
using Prism.Core.World;

namespace Prism.Core.Navigation;

/// <summary>
/// Mode d'exploitation des champs de distance (PRISM-143, lot L6). <c>Off</c> : rien.
/// <c>Rejection</c> : le champ de classe ne sert qu'a ecarter une cible dont la classe est
/// entierement injoignable, les trajectoires sont inchangees. <c>Guidance</c> : les agents
/// descendent en plus le champ sur le graphe de mouvement pour la partie longue du trajet,
/// ce qui change les itineraires (pas les cibles).
/// </summary>
public enum DistanceFieldMode
{
    Off,
    Rejection,
    Guidance,
}

/// <summary>
/// Champ de distance entier, multi-source, vers la cellule de surface la plus proche
/// satisfaisant un predicat (classe de cible). Un pas = une case adjacente praticable.
/// Valeur -1 = injoignable. 0 = source. (PRISM-143)
/// </summary>
/// <remarks>
/// <para>
/// Deterniniste par construction : les sources sont enfilees dans l'ordre canonique
/// (Z, puis Y, puis X) et le BFS explore les voisins dans l'ordre cardinal fixe
/// (est, nord, ouest, sud). Aucun atome, aucun tirage : l'ordre est independant du
/// timing et du nombre de workers.
/// </para>
/// <para>
/// Le cout est independant du nombre d'agents : une passe par classe et par
/// revision du monde, au lieu d'une recherche A* par agent et par replanification.
/// </para>
/// </remarks>
public sealed class DistanceField
{
    public const int Unreachable = -1;

    public int Width { get; }
    public int Height { get; }
    public int[] Distances { get; }

    public DistanceField(int width, int height)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        Width = width;
        Height = height;
        Distances = new int[checked(width * height)];
        Array.Fill(Distances, Unreachable);
    }

    public int IndexOf(int x, int y) => y * Width + x;

    public bool InBounds(int x, int y) =>
        (uint)x < (uint)Width && (uint)y < (uint)Height;

    public int Get(int x, int y) =>
        InBounds(x, y) ? Distances[IndexOf(x, y)] : Unreachable;

    public void Set(int x, int y, int value)
    {
        if (InBounds(x, y))
        {
            Distances[IndexOf(x, y)] = value;
        }
    }

    /// <summary>
    /// Calcule le champ par BFS multi-source. <paramref name="isSource"/> indique si la
    /// cellule de surface (x, y) est une source de la classe. <paramref name="isWalkable"/>
    /// indique si une cellule est praticable (pour la propagation). <paramref name="maxDistance"/>
    /// borne la propagation (0 = pas de borne).
    /// </summary>
    public static DistanceField Compute(
        int width,
        int height,
        Func<int, int, bool> isSource,
        Func<int, int, bool> isWalkable,
        int maxDistance = 0)
    {
        var field = new DistanceField(width, height);
        field.Recompute(isSource, isWalkable, maxDistance);
        return field;
    }

    /// <summary>
    /// Ordre canonique des huit voisins, identique a celui du graphe de mouvement : le
    /// departage d'un pas de descente ne depend ni de l'ordre d'iteration d'un dictionnaire
    /// ni du timing (ADR-007).
    /// </summary>
    private static readonly (int dx, int dy)[] NeighborOffsets =
    [
        (1, 0),
        (0, -1),
        (-1, 0),
        (0, 1),
        (-1, -1),
        (1, -1),
        (-1, 1),
        (1, 1),
    ];

    /// <summary>
    /// Recalcule le champ sur place, sans reallouer <see cref="Distances"/> : un champ
    /// reconstruit a chaque tick allouait 256 Kio par classe et par reconstruction, ce qui
    /// pesait sur la pression memoire du tick (PRISM-141).
    /// </summary>
    public void Recompute(
        Func<int, int, bool> isSource,
        Func<int, int, bool> isWalkable,
        int maxDistance = 0)
    {
        ArgumentNullException.ThrowIfNull(isSource);
        ArgumentNullException.ThrowIfNull(isWalkable);

        Array.Fill(Distances, Unreachable);
        var queue = new Queue<int>(Width * Height / 4 + 16);
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                if (isSource(x, y) && isWalkable(x, y))
                {
                    var idx = IndexOf(x, y);
                    Distances[idx] = 0;
                    queue.Enqueue(idx);
                }
            }
        }

        ReadOnlySpan<(int dx, int dy)> cardinal = [(1, 0), (0, -1), (-1, 0), (0, 1)];
        Propagate(queue, cardinal, isWalkable, maxDistance);
    }

    /// <summary>
    /// Recalcule le champ sur le <b>graphe de mouvement</b> : chaque pas est une arete reelle
    /// (montee, descente, coupe de coin), et non un voisinage cardinal symetrique. Le champ
    /// est construit a rebours depuis les sources, donc <see cref="NextStep"/> ne propose que
    /// des aretes qui existent : un agent guide par ce champ ne peut pas se bloquer.
    /// </summary>
    /// <param name="sources">Cases des sources ; les doublons sont sans effet.</param>
    /// <param name="canStep">Arete du graphe : (departX, departY, arriveeX, arriveeY).</param>
    /// <param name="maxDistance">Borne de propagation (0 = pas de borne).</param>
    public void RecomputeDirected(
        IEnumerable<(int X, int Y)> sources,
        Func<int, int, int, int, bool> canStep,
        int maxDistance = 0)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(canStep);

        Array.Fill(Distances, Unreachable);
        var queue = new Queue<int>(Width * Height / 4 + 16);
        foreach (var (x, y) in sources)
        {
            if (!InBounds(x, y) || Distances[IndexOf(x, y)] != Unreachable)
            {
                continue;
            }

            Distances[IndexOf(x, y)] = 0;
            queue.Enqueue(IndexOf(x, y));
        }

        PropagateDirected(queue, canStep, maxDistance);
    }

    /// <summary>
    /// Construit un champ dirige neuf (tests et usages hors du cache du cycle de vie).
    /// </summary>
    public static DistanceField ComputeDirected(
        int width,
        int height,
        IEnumerable<(int X, int Y)> sources,
        Func<int, int, int, int, bool> canStep,
        int maxDistance = 0)
    {
        var field = new DistanceField(width, height);
        field.RecomputeDirected(sources, canStep, maxDistance);
        return field;
    }

    private void Propagate(
        Queue<int> queue,
        ReadOnlySpan<(int dx, int dy)> neighbors,
        Func<int, int, bool> isWalkable,
        int maxDistance)
    {
        while (queue.Count > 0)
        {
            var idx = queue.Dequeue();
            var x = idx % Width;
            var y = idx / Width;
            var dist = Distances[idx];
            if (maxDistance > 0 && dist >= maxDistance)
            {
                continue;
            }

            foreach (var (dx, dy) in neighbors)
            {
                var nx = x + dx;
                var ny = y + dy;
                if (!InBounds(nx, ny))
                {
                    continue;
                }

                var nidx = IndexOf(nx, ny);
                if (Distances[nidx] != Unreachable || !isWalkable(nx, ny))
                {
                    continue;
                }

                Distances[nidx] = dist + 1;
                queue.Enqueue(nidx);
            }
        }
    }

    private void PropagateDirected(
        Queue<int> queue,
        Func<int, int, int, int, bool> canStep,
        int maxDistance)
    {
        while (queue.Count > 0)
        {
            var idx = queue.Dequeue();
            var x = idx % Width;
            var y = idx / Width;
            var dist = Distances[idx];
            if (maxDistance > 0 && dist >= maxDistance)
            {
                continue;
            }

            foreach (var (dx, dy) in NeighborOffsets)
            {
                var px = x + dx;
                var py = y + dy;
                if (!InBounds(px, py))
                {
                    continue;
                }

                var pidx = IndexOf(px, py);
                if (Distances[pidx] != Unreachable || !canStep(px, py, x, y))
                {
                    continue;
                }

                Distances[pidx] = dist + 1;
                queue.Enqueue(pidx);
            }
        }
    }

    /// <summary>
    /// Indique la prochaine case a emprunter pour se rapprocher d'une source, ou null si
    /// la cellule courante est une source (distance 0) ou injoignable.
    /// </summary>
    public (int x, int y)? NextStep(int fromX, int fromY)
    {
        if (!InBounds(fromX, fromY))
        {
            return null;
        }

        var current = Get(fromX, fromY);
        if (current <= 0)
        {
            return null;
        }

        (int x, int y)? best = null;
        var bestDist = current;
        ReadOnlySpan<(int dx, int dy)> neighbors = NeighborOffsets;
        foreach (var (dx, dy) in neighbors)
        {
            var nx = fromX + dx;
            var ny = fromY + dy;
            var d = Get(nx, ny);
            if (d >= 0 && d < bestDist)
            {
                bestDist = d;
                best = (nx, ny);
            }
        }

        return best;
    }

    /// <summary>Nombre de cellules atteignables (distance >= 0).</summary>
    public int ReachableCount
    {
        get
        {
            var count = 0;
            foreach (var d in Distances)
            {
                if (d >= 0)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
