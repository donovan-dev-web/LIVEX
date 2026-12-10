// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : CognitionPipeline - partie CoPrésence (REV-02, décision P2) : confiance
//        réciproque bornée entre agents proches, sans message.

namespace Simulation.Core.Cognition;

using Simulation.Core.Configuration;
using Simulation.Core.Entities;

public sealed partial class CognitionPipeline
{
    /// <summary>
    /// Applique le bonus de confiance par co-présence (REV-02, décision P2) sur les
    /// positions courantes du monde, <b>avant</b> la revue des groupes : celle-ci lit
    /// donc la confiance que la co-présence vient d'établir.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Déterminisme : paires parcourues dans l'ordre des identifiants (la liste reçue
    /// est déjà triée), aucun tirage aléatoire, aucune horloge. Le bonus ne retire
    /// jamais de confiance et ne supprime pas la décroissance du tick — il ne marque
    /// pas d'interaction, contrairement à une réception de message.
    /// </para>
    /// <para>
    /// Coût nul quand la section est éteinte : la fonction sort avant de construire
    /// la moindre paire, comme les autres mécanismes optionnels du projet.
    /// </para>
    /// </remarks>
    private void StepCoPresenceTrust(IReadOnlyList<Entity> ordered)
    {
        CoPresenceTrustSettings settings = _options.Groups.CoPresenceTrust;
        if (!settings.Enabled || settings.Radius <= 0.0 || settings.BonusPerTick <= 0.0)
        {
            return;
        }

        if (ordered.Count < 2)
        {
            return;
        }

        double ceiling = Math.Clamp(settings.Ceiling, 0.0, 1.0);
        if (ceiling <= 0.0)
        {
            return;
        }

        for (int i = 0; i < ordered.Count; i++)
        {
            Entity first = ordered[i];
            if (!_minds.TryGetValue(first.Id.Value, out MindState? firstMind))
            {
                continue;
            }

            for (int j = i + 1; j < ordered.Count; j++)
            {
                Entity second = ordered[j];
                if (!_minds.TryGetValue(second.Id.Value, out MindState? secondMind))
                {
                    continue;
                }

                if (first.Position.DistanceTo(second.Position) > settings.Radius)
                {
                    continue;
                }

                firstMind.Trust.Strengthen(second.Id.Value, settings.BonusPerTick, ceiling);
                secondMind.Trust.Strengthen(first.Id.Value, settings.BonusPerTick, ceiling);
            }
        }
    }
}
