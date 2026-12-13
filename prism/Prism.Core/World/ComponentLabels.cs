namespace Prism.Core.World;

/// <summary>
/// Étiquettes de composantes de marche (REV-113) : la <b>connexité est un fait du
/// terrain</b>, pas de la recherche. Deux cases praticables sont dans la même
/// composante ou pas, et cela ne dépend pas du nombre de nœuds qu'on consent à
/// visiter.
/// </summary>
/// <remarks>
/// <para>
/// Une recherche de chemin doit donc <b>soit trouver un chemin, soit prouver qu'il
/// n'y en a pas</b>. Le plafond de nœuds disait « je ne sais pas » ; l'étiquette dit
/// la vérité du terrain, en temps constant, et réserve la recherche réelle au cas
/// où elle peut aboutir.
/// </para>
/// <para>
/// Les étiquettes sont recalculées quand la grille change (révision), et seulement
/// alors : le terrain statique est étiqueté une fois.
/// </para>
/// </remarks>
public sealed class ComponentLabels
{
    private readonly int[] _labels;
    private readonly int[] _sizes;

    private ComponentLabels(int[] labels, int[] sizes, int componentCount, long revision)
    {
        _labels = labels;
        _sizes = sizes;
        ComponentCount = componentCount;
        Revision = revision;
    }

    /// <summary>Nombre de composantes trouvées.</summary>
    public int ComponentCount { get; }

    /// <summary>Révision de la grille au moment du calcul.</summary>
    public long Revision { get; }

    /// <summary>Taille de la composante d'une étiquette.</summary>
    public int SizeOf(int label) => label >= 0 && label < _sizes.Length ? _sizes[label] : 0;

    /// <summary>Vrai quand deux cases praticables sont dans la même composante.</summary>
    public bool SameComponent(int ax, int ay, int bx, int by)
    {
        int left = LabelOf(ax, ay);
        int right = LabelOf(bx, by);
        return left >= 0 && left == right;
    }

    /// <summary>Étiquette d'une case praticable, ou <c>-1</c>.</summary>
    public int LabelOf(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
        {
            return -1;
        }

        return _labels[(y * Width) + x];
    }

    /// <summary>Largeur de la grille étiquetée.</summary>
    public int Width { get; private init; }

    /// <summary>Hauteur de la grille étiquetée.</summary>
    public int Height { get; private init; }

    /// <summary>
    /// Étiquette le terrain : parcours en largeur des cases praticables, avec la
    /// règle de pas du monde (montée et descente bornées par <see cref="MovementRules"/>).
    /// Ordre déterministe : lignes puis colonnes.
    /// </summary>
    public static ComponentLabels Build(WorldGrid world, MovementGraph movement)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(movement);

        int width = world.Width;
        int height = world.Height;
        var labels = new int[checked(width * height)];
        Array.Fill(labels, -1);
        var sizes = new List<int>();
        var queue = new Queue<(int X, int Y, int Feet)>();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = (y * width) + x;
                if (labels[index] != -1 || !movement.CanStandAt(x, y, out int feet))
                {
                    continue;
                }

                int label = sizes.Count;
                int count = 0;
                queue.Enqueue((x, y, feet));
                labels[index] = label;
                while (queue.Count > 0)
                {
                    var cell = queue.Dequeue();
                    count++;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            if (dx == 0 && dy == 0)
                            {
                                continue;
                            }

                            int nx = cell.X + dx;
                            int ny = cell.Y + dy;
                            if ((uint)nx >= (uint)width || (uint)ny >= (uint)height)
                            {
                                continue;
                            }

                            int nIndex = (ny * width) + nx;
                            if (labels[nIndex] != -1 ||
                                !movement.CanStandAt(nx, ny, out int nFeet))
                            {
                                continue;
                            }

                            int delta = nFeet - cell.Feet;
                            if (delta > movement.Rules.MaximumAscent || delta < -movement.Rules.MaximumDescent)
                            {
                                continue;
                            }

                            labels[nIndex] = label;
                            queue.Enqueue((nx, ny, nFeet));
                        }
                    }
                }

                sizes.Add(count);
            }
        }

        return new ComponentLabels(labels, sizes.ToArray(), sizes.Count, world.Revision)
        {
            Width = width,
            Height = height,
        };
    }
}
