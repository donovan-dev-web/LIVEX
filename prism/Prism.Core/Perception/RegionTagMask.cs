// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Prism.Core.Perception;

/// <summary>
/// Contrat du <b>masque de tags de région</b> (REV-79) : la correspondance entre un tag de
/// contenu et son bit dans les résumés de région perçus.
/// </summary>
/// <remarks>
/// <para>
/// Un résumé de région ne transporte pas de noms : il transporte un <c>uint</c> où chaque bit
/// dit « une ressource exposée de ce tag existe dans cette région ». Le bit d'un tag est son
/// <b>identifiant de registre</b>, et l'identifiant est l'<b>index du nom dans le registre trié
/// par ordinal</b> (règle de <c>StableIdRegistry</c>, contrat de contenu). Un client qui lit
/// les mêmes fichiers de contenu peut donc décoder le masque sans table supplémentaire — à
/// condition de ne pas réinventer la règle, d'où ces fonctions.
/// </para>
/// <para>
/// Exemple, pack minimal : les tags triés sont <c>container</c>, <c>crop</c>,
/// <c>drinkable</c>, … donc <c>drinkable</c> vaut l'identifiant 2 et le masque
/// <c>0b100</c>. Un masque de région qui contient ce bit contient de l'eau exposée.
/// </para>
/// <para>
/// Trente-deux tags au plus : le masque est un <c>uint</c>.
/// </para>
/// </remarks>
public static class RegionTagMask
{
    /// <summary>Nombre maximal de tags déclarables : un masque tient sur un <c>uint</c>.</summary>
    public const int MaximumTags = sizeof(uint) * 8;

    /// <summary>Bit d'un tag, à partir de son identifiant de registre.</summary>
    public static uint BitFor(ushort tagId)
    {
        if (tagId >= MaximumTags)
        {
            throw new ArgumentOutOfRangeException(
                nameof(tagId),
                $"A region tag mask holds {MaximumTags} tags; tag id {tagId} does not fit.");
        }

        return 1u << tagId;
    }

    /// <summary>
    /// Identifiant d'un tag dans un registre : l'index de son nom après tri ordinal. Un nom
    /// absent lève <see cref="KeyNotFoundException"/> (un tag inconnu est une erreur de
    /// contenu, pas un masque vide).
    /// </summary>
    public static ushort RegistryIdOf(string tag, IEnumerable<string> registeredTagNames)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);
        ArgumentNullException.ThrowIfNull(registeredTagNames);

        var sorted = registeredTagNames.ToArray();
        Array.Sort(sorted, StringComparer.Ordinal);
        var index = Array.IndexOf(sorted, tag);
        if (index < 0)
        {
            throw new KeyNotFoundException($"Tag '{tag}' is not registered in this content pack.");
        }

        return (ushort)index;
    }

    /// <summary>Bit d'un tag nommé, dans un registre donné.</summary>
    public static uint MaskOf(string tag, IEnumerable<string> registeredTagNames) =>
        BitFor(RegistryIdOf(tag, registeredTagNames));
}
