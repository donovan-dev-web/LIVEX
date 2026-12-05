// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Manifeste de composant.

using System.Text.Json.Serialization;

namespace Launcher.Protocol.Model;

/// <summary>
/// Manifeste de composant.
/// Seule source de vérité de l'orchestration : aucune donnée d'intégration codée en dur.
/// </summary>
public sealed class ComponentManifest
{
    /// <summary>Version de la structure du manifeste. Obligatoire, refusée si supérieure à la version connue.</summary>
    [JsonPropertyName("schema")]
    public int Schema { get; set; }

    /// <summary>Identifiant stable du composant (ex. « syne »).</summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>Nom affichable (ex. « SYNE »).</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Type fonctionnel : engine, analysis, immersion, utility.</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    /// <summary>Version du composant, semver.</summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    /// <summary>Exécutable, relatif à l'installation. Chaîne simple ou par plateforme (windows/linux).</summary>
    [JsonPropertyName("executable")]
    public JsonExecutable executable { get; set; } = new();

    /// <summary>Runtime requis : dotnet, natif, script.</summary>
    [JsonPropertyName("runtime")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Runtime { get; set; }

    /// <summary>Répertoire de travail relatif à l'installation.</summary>
    [JsonPropertyName("workingDirectory")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? WorkingDirectory { get; set; }

    /// <summary>Arguments de ligne de commande de base.</summary>
    [JsonPropertyName("arguments")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Arguments { get; set; }

    /// <summary>Points d'accès exposés, avec ports déclarés.</summary>
    [JsonPropertyName("endpoints")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, JsonEndpoint>? Endpoints { get; set; }

    /// <summary>Capacités déclarées, utilisées pour valider un profil.</summary>
    [JsonPropertyName("capabilities")]
    public List<string> Capabilities { get; set; } = new();

    /// <summary>Sonde de santé et fréquence.</summary>
    [JsonPropertyName("health")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonHealth? Health { get; set; }

    /// <summary>Délais de démarrage et d'arrêt, en millisecondes.</summary>
    [JsonPropertyName("timeouts")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonTimeouts? Timeouts { get; set; }

    /// <summary>Modes d'utilisation servis.</summary>
    [JsonPropertyName("contributesTo")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? ContributesTo { get; set; }

    /// <summary>Version majeure de compatibilité du contrat de contrôle annoncé par /info.</summary>
    [JsonPropertyName("protocolVersion")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? ProtocolVersion { get; set; }

    /// <summary>Composants requis par celui-ci, pour la complétion de profil.</summary>
    [JsonPropertyName("requires")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Requires { get; set; }

    /// <summary>
    /// Points d'accès d'autres composants que celui-ci consomme. Déclaré au
    /// manifeste, jamais codé en dur dans le Launcher : c'est ce qui permet à ECHOS
    /// de recevoir l'adresse réelle du flux de lecture de PRISM résolue pour la session
    /// (LAUNCHER-202), sans que le Launcher connaisse ni le nom du paramètre ni le port.
    /// </summary>
    [JsonPropertyName("consumes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, JsonConsume>? Consumes { get; set; }
}

/// <summary>
/// Consommation d'un point d'accès produit par un autre composant : de qui il vient
/// et sous quelle option de ligne de commande le consommateur reçoit son adresse.
/// </summary>
public sealed class JsonConsume
{
    /// <summary>Identifiant du composant producteur (celui du registre, ex. « prism »).</summary>
    [JsonPropertyName("from")]
    public string From { get; set; } = string.Empty;

    /// <summary>Option CLI qui reçoit l'URL résolue du point d'accès.</summary>
    [JsonPropertyName("launchArgument")]
    public string LaunchArgument { get; set; } = string.Empty;

    /// <summary>
    /// Consommation facultative : sans producteur démarré, le consommateur est lancé
    /// <b>sans</b> l'option plutôt que refusé (cas d'ECHOS, qui analyse une campagne
    /// SYNE seule et ne prend le flux PRISM que lorsqu'il existe). Faux par défaut :
    /// le contrat LAUNCHER-202 reste strict, une consommation non marquée exige son
    /// producteur.
    /// </summary>
    [JsonPropertyName("optional")]
    public bool Optional { get; set; }
}

/// <summary>Exécutable déclaré : chaîne simple, ou par plateforme.</summary>
public sealed class JsonExecutable
{
    [JsonPropertyName("windows")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Windows { get; set; }

    [JsonPropertyName("linux")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Linux { get; set; }

    /// <summary>Forme simple : un chemin unique, sans distinction de plateforme.</summary>
    [JsonPropertyName("path")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Path { get; set; }
}

/// <summary>Point d'accès déclaré dans un manifeste.</summary>
public sealed class JsonEndpoint
{
    /// <summary>Transport : http, websocket.</summary>
    [JsonPropertyName("transport")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Transport { get; set; }

    /// <summary>Port déclaré. Priorité au manifeste : honoré s'il est libre.</summary>
    [JsonPropertyName("port")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Port { get; set; }

    /// <summary>Booléen de déclaration (forme : « control »: true).</summary>
    [JsonPropertyName("enabled")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Enabled { get; set; }

    /// <summary>Option CLI qui reçoit le port résolu par le Launcher, si nécessaire.</summary>
    [JsonPropertyName("launchArgument")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LaunchArgument { get; set; }

    /// <summary>Chemin HTTP/WebSocket associé à l'endpoint.</summary>
    [JsonPropertyName("path")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Path { get; set; }
}

/// <summary>Sonde de santé déclarée.</summary>
public sealed class JsonHealth
{
    /// <summary>Type de sonde : http, fichier.</summary>
    [JsonPropertyName("probe")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Probe { get; set; }

    /// <summary>Chemin de la sonde (ex. /health/ready).</summary>
    [JsonPropertyName("path")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Path { get; set; }

    /// <summary>Intervalle de sondage en millisecondes.</summary>
    [JsonPropertyName("intervalMs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? IntervalMs { get; set; }
}

/// <summary>Délais déclarés.</summary>
public sealed class JsonTimeouts
{
    [JsonPropertyName("startupMs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? StartupMs { get; set; }

    [JsonPropertyName("shutdownMs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? ShutdownMs { get; set; }
}
