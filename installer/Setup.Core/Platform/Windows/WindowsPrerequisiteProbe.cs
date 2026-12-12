// SPDX-License-Identifier: GPL-3.0-or-later
namespace Setup.Core.Platform.Windows;

/// <summary>
/// Prérequis sous Windows. La distribution est autonome : l'installateur, le
/// Launcher, SYNE, l'hôte et le viewer sont publiés en autonomes, et ECHOS
/// embarque son interpréteur Python. Le contrôle porte donc sur l'interpréteur
/// livré, jamais sur un Python installé sur la machine.
/// </summary>
public sealed class WindowsPrerequisiteProbe : IPrerequisiteProbe
{
    public IReadOnlyList<string> Check(PrerequisiteContext context) => EchosRuntimeProbe.Check(context.Archives);
}
