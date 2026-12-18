// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Core.Cognition;

namespace Simulation.Console.Integration;

/// <summary>
/// Composantes de marche du monde PRISM, calculées par SYNE à partir de la grille
/// qu'il possède déjà (REV-131) : <see cref="PrismWorldGrid.TryFeetZ"/> donne les
/// colonnes praticables, et la règle de pas est celle du monde — huit voisins,
/// montée 1, descente 3, un pas diagonal refusé si l'un des deux cardinaux ne se
/// franchit pas (`MovementGraph.TryGetNeighbor`). Aucun changement de contrat
/// SYNE↔PRISM : la donnée est déjà publiée dans l'instantané de monde.
/// </summary>
public sealed class PrismWalkableMap : IReachabilityKnowledge
{
    /// <summary>Montée maximale d'un pas, comme <c>MovementRules.MaximumAscent</c>.</summary>
    private const int MaximumAscent = 1;

    /// <summary>Descente maximale d'un pas, comme <c>MovementRules.MaximumDescent</c>.</summary>
    private const int MaximumDescent = 3;

    private const int NotStandable = int.MinValue;

    private readonly int _width;
    private readonly int _height;
    private readonly int[] _labels;
    private readonly int[] _feet;

    private PrismWalkableMap(int width, int height, int[] labels, int[] feet, int componentCount, int standableColumns)
    {
        _width = width;
        _height = height;
        _labels = labels;
        _feet = feet;
        ComponentCount = componentCount;
        StandableColumns = standableColumns;
    }

    /// <summary>Nombre de composantes de marche trouvées.</summary>
    public int ComponentCount { get; }

    /// <summary>Nombre de colonnes praticables (une case de pieds par colonne).</summary>
    public int StandableColumns { get; }

    /// <summary>Étiquette le terrain praticable de la grille. Déterministe : lignes puis colonnes.</summary>
    public static PrismWalkableMap Build(PrismWorldGrid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        int width = grid.Width;
        int height = grid.Height;
        int size = checked(width * height);
        var labels = new int[size];
        Array.Fill(labels, -1);
        var feet = new int[size];
        Array.Fill(feet, NotStandable);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (grid.TryFeetZ(x, y, out int feetZ))
                {
                    feet[(y * width) + x] = feetZ;
                }
            }
        }

        var queue = new Queue<int>();
        int components = 0;
        int standable = 0;
        for (int start = 0; start < size; start++)
        {
            if (labels[start] != -1 || feet[start] == NotStandable)
            {
                continue;
            }

            int label = components++;
            int count = 0;
            labels[start] = label;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                count++;
                int x = current % width;
                int y = current / width;
                int fromFeet = feet[current];
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0)
                        {
                            continue;
                        }

                        int nx = x + dx;
                        int ny = y + dy;
                        if ((uint)nx >= (uint)width || (uint)ny >= (uint)height)
                        {
                            continue;
                        }

                        int next = (ny * width) + nx;
                        if (labels[next] != -1 || feet[next] == NotStandable)
                        {
                            continue;
                        }

                        int delta = feet[next] - fromFeet;
                        if (delta > MaximumAscent || delta < -MaximumDescent)
                        {
                            continue;
                        }

                        // Pas diagonal (coupe de coin) : les deux cardinaux doivent se franchir
                        // depuis la case de départ, même règle que MovementGraph.TryGetNeighbor.
                        if (dx != 0 && dy != 0 &&
                            (!Steppable(feet, width, height, x + dx, y, fromFeet) ||
                             !Steppable(feet, width, height, x, y + dy, fromFeet)))
                        {
                            continue;
                        }

                        labels[next] = label;
                        queue.Enqueue(next);
                    }
                }
            }

            standable += count;
        }

        return new PrismWalkableMap(width, height, labels, feet, components, standable);
    }

    /// <inheritdoc />
    public bool CanReach(int fromX, int fromY, int toX, int toY)
    {
        if ((uint)fromX >= (uint)_width || (uint)fromY >= (uint)_height ||
            (uint)toX >= (uint)_width || (uint)toY >= (uint)_height)
        {
            return false;
        }

        int from = _labels[(fromY * _width) + fromX];
        int to = _labels[(toY * _width) + toX];
        return from >= 0 && from == to;
    }

    private static bool Steppable(int[] feet, int width, int height, int x, int y, int fromFeet)
    {
        if ((uint)x >= (uint)width || (uint)y >= (uint)height)
        {
            return false;
        }

        int feetZ = feet[(y * width) + x];
        if (feetZ == NotStandable)
        {
            return false;
        }

        int delta = feetZ - fromFeet;
        return delta <= MaximumAscent && delta >= -MaximumDescent;
    }
}
