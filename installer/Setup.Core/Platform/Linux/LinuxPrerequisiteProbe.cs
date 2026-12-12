// SPDX-License-Identifier: GPL-3.0-or-later
namespace Setup.Core.Platform.Linux;

/// <summary>
/// Prérequis sous Linux. Le contrôle porte sur l'interpréteur livré dans
/// l'archive d'ECHOS. Tant que la distribution Linux n'embarque pas son
/// interpréteur, ce contrôle échoue : c'est voulu, un paquet qui demande un
/// python3 système n'est pas autonome.
/// </summary>
public sealed class LinuxPrerequisiteProbe : IPrerequisiteProbe
{
    public IReadOnlyList<string> Check(PrerequisiteContext context) => EchosRuntimeProbe.Check(context.Archives);
}
