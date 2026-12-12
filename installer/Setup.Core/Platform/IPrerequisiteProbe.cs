// SPDX-License-Identifier: GPL-3.0-or-later
namespace Setup.Core.Platform;

/// <summary>
/// Ce que la sonde de prérequis inspecte : les archives de charge utile de la
/// distribution. La distribution embarque ses interpréteurs ; la sonde vérifie
/// donc ce qui est livré, pas ce qui est installé sur la machine.
/// </summary>
public sealed record PrerequisiteContext(IReadOnlyList<string> Archives)
{
    public static PrerequisiteContext Empty { get; } = new(Array.Empty<string>());
}

/// <summary>
/// Contrôle des prérequis avant toute écriture. Une liste vide signifie que la
/// distribution porte tout ce dont elle a besoin ; un élément est un défaut
/// bloquant, affiché tel quel à l'utilisateur.
/// </summary>
public interface IPrerequisiteProbe
{
    IReadOnlyList<string> Check(PrerequisiteContext context);
}
