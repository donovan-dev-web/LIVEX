// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Core.Entities;

namespace Simulation.Core.Configuration;

public static class AgentTemplateCompiler
{
    public static EntityTemplate Compile(AgentSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(settings.TraitRanges);

        var defaults = EntityTemplate.DefaultA.TraitRanges;
        var ranges = new Dictionary<string, (double Min, double Max)>(StringComparer.Ordinal);

        foreach (string name in TraitSet.TraitNames)
        {
            if (settings.TraitRanges.TryGetValue(name, out TraitRangeSettings? configuredRange))
            {
                ArgumentNullException.ThrowIfNull(configuredRange);
                ranges[name] = (configuredRange.Min, configuredRange.Max);
            }
            else
            {
                ranges[name] = defaults[name];
            }
        }

        foreach (string configuredName in settings.TraitRanges.Keys)
        {
            if (!TraitSet.TraitNames.Contains(configuredName, StringComparer.Ordinal))
            {
                throw new ArgumentException($"Trait inconnu dans agents.traitRanges : \"{configuredName}\".", nameof(settings));
            }
        }

        return new EntityTemplate("Entité A", ranges);
    }
}
