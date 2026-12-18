// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Profil moteur effectif d'un run : la surcouche de configuration réellement remise au moteur, et le
//        document config.resolved.json qui en atteste.

using System.Text.Json;
using System.Text.Json.Nodes;
using Launcher.Domain;
using Launcher.Domain.Model;
using Launcher.Protocol;
using Launcher.Protocol.Model;

namespace Launcher.Application;

/// <summary>
/// Profil moteur effectif d'un run : la surcouche de configuration réellement remise
/// au moteur, et le document <c>config.resolved.json</c> qui en atteste.
///
/// <para>
/// Les deux sont produits ici, à partir du seul <see cref="RunSpec"/>, parce qu'ils
/// décrivent la même chose : si la surcouche écrite dans <c>launcher-config.json</c>
/// et le document archivé dans le paquet pouvaient diverger, le paquet cesserait
/// d'attester la configuration réellement appliquée — exactement ce que le contrat exige.
/// </para>
///
/// <para>
/// Ce type n'a pas qualité pour décrire les réglages internes du moteur : ceux-ci
/// appartiennent au composant (« le Launcher ne dégrade pas un
/// composant en écrivant à sa place »). Il enregistre la surcouche transmise et les
/// valeurs pilotées par le Launcher; l'expansion des défauts internes reste la
/// responsabilité de SYNE.
/// </para>
/// </summary>
public static class RunEngineProfile
{
    /// <summary>
    /// Fréquence de tick par défaut des runs batch — plancher
    /// appliqué quand la définition ne demande aucune cadence explicite.
    ///
    /// <para>
    /// Un run n'a pas d'observateur : rien ne justifie de le rejouer en temps réel.
    /// Or le moteur cadence ses ticks par <c>Task.Delay(1s / TicksPerSecond)</c>,
    /// d'où un plancher de <c>ticks / 10</c> secondes — 100 s pour le profil de
    /// référence à 1000 ticks.
    /// </para>
    ///
    /// <para>
    /// Mesuré sur ce moteur (200 ticks, graine 42) : 20,6 s à 10 ticks/s, 0,90 s à
    /// 1000, 0,64 s à 100 000. Au-delà de 1000 le gain est marginal — la résolution
    /// du timer plafonne le délai aux alentours de 1 ms — d'où ce plancher
    /// volontairement conservateur plutôt qu'un délai nul.
    /// </para>
    ///
    /// <para>
    /// La cadence ne change que le rythme : <c>stateChecksum</c> et le contenu
    /// scientifique de <c>stream.jsonl</c> sont identiques à ceux du temps réel, la
    /// seule ligne divergente étant la valeur recopiée dans l'enregistrement
    /// <c>world_initialized</c> (provenance, pas résultat).
    /// </para>
    /// </summary>
    public const int BatchTicksPerSecond = 1_000;

    /// <summary>
    /// Cadence effectivement transmise : celle demandée par la définition
    /// (<c>RunSpec.TicksPerSecond</c>), faute de quoi le plancher batch
    /// <see cref="BatchTicksPerSecond"/> — comportement historique des paquets
    /// créés avant l'introduction du réglage.
    /// </summary>
    public static int TicksPerSecondFor(RunSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        return spec.TicksPerSecond > 0 ? spec.TicksPerSecond : BatchTicksPerSecond;
    }

    /// <summary>
    /// La surcouche <c>launcher-config.json</c> remise au moteur. La configuration
    /// incluse dans la définition est complétée par les valeurs de pilotage détenues
    /// par le Launcher, puis fusionnée par le moteur sur ses défauts intégrés.
    /// </summary>
    public static JsonObject ConfigOverlay(RunSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        JsonObject overlay;
        if (spec.Config is { } config)
        {
            if (config.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("La surcouche de configuration de campagne doit être un objet JSON.");
            }

            overlay = JsonNode.Parse(config.GetRawText())?.AsObject()
                ?? throw new InvalidDataException("La surcouche de configuration de campagne est vide.");
        }
        else
        {
            overlay = new JsonObject();
        }

        JsonObject agents = GetSection(overlay, "agents");
        agents["initialCount"] = spec.AgentCount;
        JsonObject simulation = GetSection(overlay, "simulation");
        simulation["ticksPerSecond"] = TicksPerSecondFor(spec);
        return overlay;
    }

    private static JsonObject GetSection(JsonObject overlay, string name)
    {
        if (overlay.TryGetPropertyValue(name, out JsonNode? value))
        {
            return value as JsonObject
                ?? throw new InvalidDataException($"La section config.{name} doit être un objet JSON.");
        }

        var section = new JsonObject();
        overlay[name] = section;
        return section;
    }

    /// <summary>
    /// Le document <c>config.resolved.json</c> : ce que la campagne a demandé
    /// (<paramref name="definition"/>) et ce que le Launcher a effectivement transmis
    /// au moteur pour ce run.
    ///
    /// <para>
    /// Les valeurs de transport en sont volontairement absentes — port de contrôle,
    /// jeton de session, identifiant de corrélation, horodatages, chemins. Elles sont
    /// propres à une exécution et non à la configuration : les inscrire rendrait le
    /// document différent à chaque run, alors qu'un paquet scellé se compare octet pour
    /// octet.
    /// </para>
    /// </summary>
    public static string SerializeResolved(RunSpec spec, ExperimentDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(definition);
        return ContractJson.Serialize(new
        {
            schema = 1,
            campaign = definition,
            run = new
            {
                spec.ExperimentId,
                spec.RunId,
                spec.Attempt,
                spec.Simulation,
                spec.Seed,
                spec.Ticks,
                spec.AgentCount,
            },
            engine = new
            {
                component = "syne",
                profile = spec.Simulation,
                headless = true,
                autoStart = true,
                exportStream = true,
                prism = spec.World is null
                    ? null
                    : new
                    {
                        component = "prism-host",
                        coupled = true,
                        seed = spec.PrismWorldSeed ?? spec.World.Seed,
                        baseSeed = spec.World.Seed,
                        seedStrategy = spec.World.SeedStrategy.ToString().ToLowerInvariant(),
                        spec.World.ContentHash,
                        spec.World.PackId,
                        spec.World.PackVersion,
                    },
                // Identité analytique : SYNE l'écrit dans le flux exporté, ECHOS
                // l'enregistre sous cette clé. Elle est dérivée de l'identifiant de
                // campagne et du run, donc reproductible — contrairement au jeton.
                analyticsRunId = RunIdentity.For(spec.ExperimentId, spec.RunId),
                configOverlay = ConfigOverlay(spec),
            },
            // Contrat « plan de run » (lot 1) : la configuration résolue du run,
            // lisible dans le .livexp sans relire le code du Launcher.
            runPlan = BuildRunPlan(spec, definition),
        });
    }

    /// <summary>
    /// Plan de run résolu à partir d'une définition de campagne et d'un run. Les
    /// champs de premier niveau du plan sont ceux que la fenêtre « Plan de run »
    /// règle ; la surcouche SYNE libre reste portée par <c>configOverlay</c>.
    /// </summary>
    public static RunPlan BuildRunPlan(RunSpec spec, ExperimentDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(definition);

        JsonElement overlay = JsonSerializer.SerializeToElement(ConfigOverlay(spec));
        var plan = new RunPlan
        {
            Identity = new RunPlanIdentity
            {
                RunId = spec.RunId,
                Name = string.IsNullOrWhiteSpace(definition.Title) ? definition.Id : definition.Title,
                Notes = definition.Notes,
            },
            Population = new RunPlanPopulation
            {
                AgentCount = spec.AgentCount,
                Seed = spec.Seed,
            },
            Execution = new RunPlanExecution
            {
                Kind = RunPlanExecutionKinds.Bounded,
                RunCount = definition.RunCount,
                TicksPerRun = spec.Ticks,
                TicksPerSecond = TicksPerSecondFor(spec),
                FailurePolicy = CamelCase(definition.FailurePolicy.ToString()),
                MaxRetries = definition.MaxRetries,
                SeedStrategy = CamelCase(definition.SeedStrategy.ToString()),
                ExplicitSeeds = definition.ExplicitSeeds is null ? null : [.. definition.ExplicitSeeds],
            },
            Outputs = new RunPlanOutputs(),
            ConfigOverlay = overlay,
        };

        if (spec.World is { } world)
        {
            plan.World = new RunPlanWorld
            {
                Coupled = true,
                PackId = world.PackId ?? string.Empty,
                PackVersion = world.PackVersion ?? string.Empty,
                ContentHash = world.ContentHash,
                Seed = spec.PrismWorldSeed ?? world.Seed,
                SeedStrategy = CamelCase(world.SeedStrategy.ToString()),
            };
        }
        else
        {
            plan.World.Coupled = false;
        }

        return plan;
    }

    private static string CamelCase(string value) =>
        string.IsNullOrEmpty(value) ? value : char.ToLowerInvariant(value[0]) + value[1..];
}