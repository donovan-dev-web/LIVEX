# ADR-004 : Refonte de PRISM — monde voxel autoritaire, SYNE allégé

**Composant** : PRISM
**Statut** : [Accepted — géométrie précisée par ADR-011]
**Dernière mise à jour** : 1er novembre 2026
**Dépend de** : `../../syne/adr/ADR-001-separation.md`, `../../launcher/adr/ADR-002-modes-analyse-et-immersion-de-poids-egal.md`
**Source Monographie** : —

**Preuve d'application (12 décembre 2026)** : monde autoritaire dans `prism/Prism.Host/Ticking/WorldTickPhase.cs:3-16` (douze phases), déplacement dans `prism/Prism.Core/World/MovementGraph.cs`, hasard dans `prism/Prism.Core/Determinism/DeterministicRandom.cs:5`. La géométrie voxel est précisée par ADR-011 (colonnes 2.5D, Accepted).

---

## Contexte

Le monde physique est porté par SYNE : grille, obstacles disques, réserves globales, saisons, territoires, navigation A*, ligne de vue, perception géométrique (46 fichiers du moteur touchent au monde, d'après un relevé grossier de `Simulation.Core`). PRISM n'en rend qu'une représentation. Trois constats motivent la refonte :

1. Le monde logique est **pauvre** : deux besoins matériels satisfaits par des réserves globales, aucune matière à transformer ; la coopération n'a pas de raison structurelle.
2. SYNE cumule **cognition et monde**, alors que la cognition est son objet scientifique.
3. L'échelle et la cadence entre les deux composants (facteur `k`, TPS 6) ont créé une dette de calibrage qui n'existe que parce que le monde vit dans un composant qui ne le contrôle pas.

## Décision

**PRISM devient un composant autonome qui porte l'état du monde, l'espace, la matière et le temps physique, sous forme d'un monde voxel borné décrit par des données. SYNE ne gère plus que les agents (cognition, besoins, mémoire, relations).**

Éléments structurants :

- Les agents expriment des **intentions** (commandes, macro-actions) ; PRISM les exécute sur plusieurs ticks et renvoie **observations** et **événements** (ADR-008).
- PRISM est **headless par défaut** ; le rendu est un client de lecture (ADR-005).
- Le monde est une grille 256 × 256 × 64, chunks 16³, bloc de 1 m (ADR-006).
- PRISM garantit le déterminisme du monde par arithmétique entière et hasard à compteur (ADR-007).
- Les contenus (matériaux, objets, recettes, gabarits) sont des données (ADR-006, ADR-010).

## Conséquences

### Positives
- SYNE se recentre ; ses budgets de tick ne portent plus la géométrie.
- Plus d'échelle de conversion : un bloc = un mètre, un tick = un tick.
- Un monde riche rend la coopération testable par ablation.

### Négatives
- Rupture de contrat SYNE↔PRISM : SYNE `0.18.0`, contrat `0.6.0` ; ECHOS et Launcher à adapter.
- Les calibrages ADR-014/015/016 (survie, stabilité 2500 ticks) sont invalidés et à refaire.
- Un composant de plus à exécuter à chaque run (PRISM headless est requis, plus seulement en mode Immersion).

### Risques
- Coût du pathfinding 3D et du volume d'observations à 1 000 agents → repli 2.5D (ROADMAP §8, porte G1).
- La coopération peut ne **pas** émerger : le résultat négatif est publiable (VISION §5).

## Alternatives considérées

- **Garder une représentation sans autorité et enrichir le monde logique dans SYNE** : refusé, ne résout ni la pauvreté du monde ni la séparation des responsabilités.
- **Monde riche mais toujours dans SYNE** : refusé, aggrave la charge de SYNE et sa dette de calibrage.
- **Monde 2D enrichi sans voxel** : écarté comme choix principal, retenu comme **plan de repli** (grille 2.5D) car le modèle de contenu est indépendant de la géométrie.

## Validation / rejet

Validé au jalon G5 (run complet SYNE + PRISM sans classe de monde dans `Simulation.Core`). Réouvert si G1 échoue (budget de performance) ou si G7 réfute l'intérêt du scope.

---

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 1er novembre 2026 | Création | Refonte V2 |
