# ARCHIVES — Documents conservés pour l'historique

**Dernière mise à jour** : 12 décembre 2026

Les documents ci-dessous ne décrivent pas l'état courant du projet. Ils sont gardés parce qu'ils disent d'où viennent des décisions encore visibles dans le code et dans les documents de référence.

Règle de méthode : cet index est la seule porte d'entrée vers l'historique. Un document archivé ne porte aucun bandeau qui explique son statut ; c'est cette table qui le fait, une fois pour tous. Aucun document de référence ne renvoie directement à un fichier de `archive/`.

| Chemin | Date | Pourquoi il est conservé |
| :-- | :-- | :-- |
| `docs/monographie/archive/LIVEX-Monographie_SnapV0-1.md` | photographie V0.1 | Vision et spécifications de la période de conception initiale, avant PRISM V2. Le PDF de cette version reste la référence du livre daté. |
| `docs/prism/archive/PRISM_SYNTHESIS.md` | 15 novembre 2026 | Synthèse de PRISM V2, fusionnée dans `docs/prism/README.md` § « En une page ». Garde le détail de l'état P0–P11 au 15 novembre. |
| `docs/governance/archive/LIVEX-STATUS.md` | 31 octobre 2026 | Relevé figé de la release 1.0.0 (`livex-v1.0.0`) : compteurs de tests, inventaire Tokei, versions et contrats. Il ne décrit pas PRISM V2 ; l'état courant est dans `docs/governance/LIVEX-CURRENT-STATUS.md`. |
| `docs/governance/archive/PLAN-REFONTE-DOCUMENTATION-2026-10-08.md` | 8 octobre 2026 | Plan de réorganisation documentaire, exécuté en partie. Il décrit une arborescence non retenue ; il explique plusieurs déplacements de documents. |
| `docs/website/archive/LIVEX_Strategie_de_communication.md` | 10 octobre 2026 | Première stratégie de communication. La version active est `docs/governance/LIVEX_Strategie_de_communication_v1.md`. |
| `docs/website/archive/REVIEW-2026-10-21.md` | 21 octobre 2026 | Revue du site vitrine à cette date. Elle ne décrit pas le site actuel. |
| `docs/installer/archive/Spécification fonctionnelle et technique de l’installateur.md` | version 0.2, sans date | Spécification de l'installateur fondée sur Qt Installer Framework. La technologie retenue est .NET (`installer/Setup.App`) ; ce texte garde les principes fonctionnels qui ont survécu au changement de technologie. |
| `docs/experiments/archive/experiences-scientifiques-livex.txt` | sans date, antérieur à octobre 2026 | Notes d'expériences d'origine. Elles ont été remplacées par `docs/experiments/`. |

## Archiver un document

1. Déplacer le fichier dans le dossier `archive/` de son composant.
2. Ajouter une ligne dans la table ci-dessus : chemin, date, raison de conservation.
3. Corriger les renvois vivants vers la cible active, jamais vers le fichier archivé.
4. Ne pas ajouter de bandeau dans le fichier déplacé.
