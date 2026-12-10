// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Prism.Content;

using System.Text.Json;
using Prism.Core.World;

/// <summary>
/// Compile la section optionnelle <c>perturbations</c> de <c>params.json</c> en règles
/// déterministes. Toute forme invalide est refusée explicitement : une perturbation mal
/// décrite changerait silencieusement le monde d'une campagne.
/// </summary>
public static class WorldPerturbationCompiler
{
    private static readonly HashSet<string> KnownProperties = new(StringComparer.Ordinal)
    {
        "id", "tick", "mode", "area", "z", "material",
    };

    public static IReadOnlyList<WorldPerturbationRule> Compile(CompiledContentPack pack)
    {
        ArgumentNullException.ThrowIfNull(pack);
        if (pack.Parameters is not { ValueKind: JsonValueKind.Object } parameters ||
            !parameters.TryGetProperty("perturbations", out var perturbations))
        {
            return [];
        }

        if (perturbations.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("World parameter 'perturbations' must be an array.");
        }

        var (worldWidth, worldHeight, verticalSize) = ReadWorldSize(parameters);
        var result = new List<WorldPerturbationRule>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var perturbation in perturbations.EnumerateArray())
        {
            if (perturbation.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("Each perturbation must be a JSON object.");
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in perturbation.EnumerateObject())
            {
                if (!seen.Add(property.Name))
                {
                    throw new InvalidDataException(
                        $"Perturbation contains duplicate property '{property.Name}'.");
                }

                if (!KnownProperties.Contains(property.Name))
                {
                    throw new InvalidDataException(
                        $"Perturbation contains unknown property '{property.Name}'.");
                }
            }

            if (!TryGetRequiredString(perturbation, "id", out var id) ||
                !TryGetRequiredInt64(perturbation, "tick", out var tick) ||
                !TryGetRequiredString(perturbation, "mode", out var modeName))
            {
                throw new InvalidDataException(
                    "Each perturbation must declare id, tick, mode and area.");
            }

            if (!ids.Add(id))
            {
                throw new InvalidDataException($"Perturbation id '{id}' is duplicated.");
            }

            if (tick < 0)
            {
                throw new InvalidDataException($"Perturbation '{id}' has a negative tick.");
            }

            var mode = modeName switch
            {
                "fill" => WorldPerturbationMode.Fill,
                "clear" => WorldPerturbationMode.Clear,
                _ => throw new InvalidDataException(
                    $"Perturbation '{id}' has an unknown mode '{modeName}' (expected 'fill' or 'clear')."),
            };

            var area = ReadIntegerArray(perturbation, "area", [0, 0, 0, 0], 4);
            if (area[0] < 0 ||
                area[1] < 0 ||
                area[2] <= 0 ||
                area[3] <= 0 ||
                area[0] > worldWidth - area[2] ||
                area[1] > worldHeight - area[3])
            {
                throw new InvalidDataException(
                    $"Perturbation '{id}' has an area outside the world bounds.");
            }

            var zRange = ReadIntegerArray(perturbation, "z", [0, verticalSize - 1], 2);
            if (zRange[0] < 0 ||
                zRange[1] < zRange[0] ||
                zRange[1] >= verticalSize)
            {
                throw new InvalidDataException(
                    $"Perturbation '{id}' has a vertical range outside the world bounds.");
            }

            ushort? materialId = null;
            if (perturbation.TryGetProperty("material", out var material))
            {
                if (material.ValueKind != JsonValueKind.String)
                {
                    throw new InvalidDataException(
                        $"Perturbation '{id}' must declare 'material' as a string.");
                }

                var materialKey = material.GetString() ?? string.Empty;
                if (!pack.Registries.Materials.TryGetId(materialKey, out var resolved))
                {
                    throw new InvalidDataException(
                        $"Perturbation '{id}' references unknown material '{materialKey}'.");
                }

                materialId = resolved;
            }

            if (mode == WorldPerturbationMode.Fill && materialId is null)
            {
                throw new InvalidDataException(
                    $"Perturbation '{id}' fills blocks and must declare 'material'.");
            }

            result.Add(new WorldPerturbationRule(
                id,
                tick,
                area[0],
                area[1],
                area[2],
                area[3],
                zRange[0],
                zRange[1],
                mode,
                materialId));
        }

        return result
            .OrderBy(static rule => rule.Tick)
            .ThenBy(static rule => rule.Id, StringComparer.Ordinal)
            .ToArray();
    }

    private static (int Width, int Height, int VerticalSize) ReadWorldSize(JsonElement parameters)
    {
        if (!parameters.TryGetProperty("world", out var world) ||
            world.ValueKind != JsonValueKind.Object)
        {
            return (96, 96, 64);
        }

        var size = ReadIntegerArray(world, "size", [96, 96, 64], 3);
        if (size[0] <= 0 || size[1] <= 0 || size[2] <= 0)
        {
            throw new InvalidDataException("World size must contain positive dimensions.");
        }

        return (size[0], size[1], size[2]);
    }

    private static int[] ReadIntegerArray(
        JsonElement parent,
        string propertyName,
        int[] fallback,
        int length)
    {
        if (!parent.TryGetProperty(propertyName, out var value))
        {
            return fallback;
        }

        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() != length)
        {
            throw new InvalidDataException(
                $"Perturbation parameter '{propertyName}' must contain {length} integers.");
        }

        var result = new int[length];
        var index = 0;
        foreach (var item in value.EnumerateArray())
        {
            if (!item.TryGetInt32(out result[index++]))
            {
                throw new InvalidDataException(
                    $"Perturbation parameter '{propertyName}' must contain only integers.");
            }
        }

        return result;
    }

    private static bool TryGetRequiredString(
        JsonElement parent,
        string propertyName,
        out string value)
    {
        value = string.Empty;
        if (!parent.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool TryGetRequiredInt64(
        JsonElement parent,
        string propertyName,
        out long value)
    {
        value = 0;
        return parent.TryGetProperty(propertyName, out var property) &&
               property.TryGetInt64(out value);
    }
}
