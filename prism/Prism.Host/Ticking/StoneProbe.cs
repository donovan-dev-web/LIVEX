// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using System.Text;
using Prism.Content;
using Prism.Core.Actions;
using Prism.Core.Content;
using Prism.Core.World;

namespace Prism.Host.Ticking;

/// <summary>
/// Sonde temporaire de diagnostic (REV-43, reprise du 11 décembre 2026).
/// </summary>
/// <remarks>
/// <para>
/// Elle ne change rien : elle lit et elle écrit une ligne dans un fichier, quand la
/// variable d'environnement <c>LIVEX_STONE_PROBE</c> donne un chemin. Sans elle, chaque
/// appel rend immédiatement.
/// </para>
/// <para>
/// Objet : départager les deux hypothèses du rapport d'état. L'indice d'une récolte est la
/// <b>case d'approche</b> — une case vide où l'agent doit se tenir —, donc la sonde regarde
/// aussi les quatre cases de côté à la hauteur de l'indice, celles où le bloc visé peut se
/// trouver, et dit pour chacune son matériau et sa présence dans la vue de l'agent.
/// </para>
/// </remarks>
internal static class StoneProbe
{
    private static readonly string? Path = Environment.GetEnvironmentVariable("LIVEX_STONE_PROBE");
    private static readonly object Gate = new();

    private static readonly (int Dx, int Dy, string Name)[] Sides =
    [
        (0, -1, "N"),
        (-1, 0, "W"),
        (1, 0, "E"),
        (0, 1, "S"),
    ];

    /// <summary>Vrai quand un chemin de journal a été fourni.</summary>
    public static bool Enabled => !string.IsNullOrWhiteSpace(Path);

    /// <summary>Écrit une ligne pour un dispatch d'<c>ObtenirObjet</c>.</summary>
    public static void RecordObtain(
        long tick,
        ulong agentId,
        AgentBody agent,
        ObtainObjectRequest request,
        IReadOnlyList<PerceivedMacroSource> sources,
        MacroActionResult result,
        WorldGrid world,
        CompiledContentPack content,
        AgentLifecycleSystem lifecycle)
    {
        if (!Enabled)
        {
            return;
        }

        string item = request.ItemTypeId is { } itemId
            ? content.Registries.Items.GetKey(itemId)
            : string.Concat("tag:", request.TagId);

        int perceived = request.ItemTypeId is { } wanted
            ? sources.Count(source => source.ItemTypeId == wanted)
            : 0;

        string hintCell = "none";
        string surface = "none";
        string sides = "none";
        string views = "none";
        string above = "none";
        string below = "none";
        long distance = -1;
        if (request.Hint is { } hint)
        {
            // La position d'un agent est un encodage en milli-blocs : la case des pieds
            // est sa partie entière divisée par 1 000.
            long feetX = (long)Math.Floor(agent.Position.X / 1000.0);
            long feetY = (long)Math.Floor(agent.Position.Y / 1000.0);
            long feetZ = (long)Math.Floor(agent.Position.Z / 1000.0);
            distance = Math.Abs(hint.X - feetX) + Math.Abs(hint.Y - feetY) + Math.Abs(hint.Z - feetZ);

            hintCell = string.Create(CultureInfo.InvariantCulture, $"{hint.X},{hint.Y},{hint.Z}");
            if (world.TryGetSurfaceColumn(hint.X, hint.Y, out SurfaceColumn column))
            {
                surface = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{content.Registries.Materials.GetKey(column.MaterialId)}@{column.SurfaceZ}");
            }

            var mats = new StringBuilder();
            var seen = new StringBuilder();
            foreach ((int dx, int dy, string name) in Sides)
            {
                int x = hint.X + dx;
                int y = hint.Y + dy;
                mats.Append(name).Append('=').Append(MaterialAt(world, content, x, y, hint.Z)).Append(' ');
                seen.Append(lifecycle.HasPerceivedBlock(agentId, new BlockCoordinate(x, y, hint.Z)) ? '1' : '0');
            }

            sides = mats.ToString().TrimEnd();
            views = seen.ToString();
            above = MaterialAt(world, content, hint.X, hint.Y, hint.Z + 1);
            below = MaterialAt(world, content, hint.X, hint.Y, hint.Z - 1);
        }

        var line = new StringBuilder(200);
        line.Append("P tick=").Append(tick.ToString(CultureInfo.InvariantCulture));
        line.Append(" agent=").Append(agentId.ToString(CultureInfo.InvariantCulture));
        line.Append(" item=").Append(item);
        line.Append(" qty=").Append(request.Quantity.ToString(CultureInfo.InvariantCulture));
        line.Append(" pos=").Append(string.Create(
            CultureInfo.InvariantCulture,
            $"{agent.Position.X / 1000.0:F3},{agent.Position.Y / 1000.0:F3},{agent.Position.Z / 1000.0:F3}"));
        line.Append(" hint=").Append(hintCell);
        line.Append(" dist=").Append(distance.ToString(CultureInfo.InvariantCulture));
        line.Append(" surf=").Append(surface);
        line.Append(" side=").Append(sides);
        line.Append(" view=").Append(views);
        line.Append(" up=").Append(above);
        line.Append(" down=").Append(below);
        line.Append(" perceived=").Append(perceived.ToString(CultureInfo.InvariantCulture));
        line.Append(" result=").Append(result.Succeeded ? "ok" : result.ErrorCode ?? "failed");
        Write(line.ToString());
    }

    /// <summary>
    /// Matériau d'une case, tel que la perception le résoudrait : surcharge explicite
    /// d'abord, sinon la matière de surface quand la case est à son altitude, sinon
    /// « air » au-dessus et « buried » en dessous.
    /// </summary>
    private static string MaterialAt(WorldGrid world, CompiledContentPack content, int x, int y, int z)
    {
        if (z < 0 || z >= world.VerticalSize || !world.TryGetSurfaceColumn(x, y, out SurfaceColumn column))
        {
            return "out";
        }

        if (world.TryGetBlockOverride(new BlockCoordinate(x, y, z), out BlockOverride block))
        {
            return block.IsAir ? "air" : content.Registries.Materials.GetKey(block.MaterialId);
        }

        if (z == column.SurfaceZ)
        {
            return content.Registries.Materials.GetKey(column.MaterialId);
        }

        return z > column.SurfaceZ ? "air" : "buried";
    }

    /// <summary>Ajoute une ligne au journal de sonde, sans jamais lever.</summary>
    public static void Write(string line)
    {
        if (Path is null)
        {
            return;
        }

        try
        {
            lock (Gate)
            {
                File.AppendAllText(Path, string.Concat(line, Environment.NewLine));
            }
        }
        catch (IOException)
        {
            // Une sonde ne doit pas casser un run.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
