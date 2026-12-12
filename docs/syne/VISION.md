# VISION.md

**Composant** : SYNE
**Statut** : [STABLE]
**Dernière mise à jour** : 15 novembre 2026
**Dépend de** : `../VISION.md` (racine), `../GLOSSARY.md`
**Source Monographie** : Partie 3 (SYNE : Le Moteur de Simulation), §2.3.1

---

## 1. Rôle de SYNE

SYNE (**Systems & Emergent Network Engine**) est le moteur .NET autonome de simulation et de décision. Dans la version historique V1, il possède la vérité de l'état du monde. Dans le couplage PRISM V2, PRISM détient l'état physique ; SYNE conserve la cognition et applique aux croyances les observations renvoyées par PRISM. L'extraction du monde est achevée : `Simulation.Core` ne contient plus de classes de monde et `PrismWorldAdapter` est l'unique implémentation de `IWorld`. PRISM V1 et son plugin Unreal PRISM-LDK (`PrismLdk`) restent l'architecture de la release 1.0.0 ; ils ont été retirés du projet le 12 décembre 2026.

Il fonctionne en **mode headless** (sans interface) et expose des snapshots globaux et des événements d'observabilité, ainsi qu'un contrôle HTTP. Le flux WebSocket précède les snapshots d'un événement `world_initialized` décrivant le monde préparé. Il sauvegarde/restaure son état avec une garantie de **déterminisme bit-à-bit**.

## 2. Principes fondateurs

1. **Le moteur ne dicte pas aux entités ce qu'elles doivent faire** — il fournit des structures (état, besoins, perception, mémoire, croyances, capacités, système de décision, actions). (Monographie §3.7.1)
2. **Indépendance du rendu et séparation V2** — SYNE n'a aucune dépendance graphique. En V1, PRISM/Unreal consommait ses contrats (retiré le 12 décembre 2026) ; en V2, PRISM est l'autorité du monde physique et échange observations et commandes avec SYNE.
3. **Déterminisme** — reproductibilité exacte à seed + config + version moteur identiques. (Monographie §3.6.2)
4. **Observabilité** — chaque décision produit une trace (DecisionRecord) ; le flux externe expose l'état global par tick et des événements horodatés/attribués.

## 3. Ce que SYNE n'est pas

- Ce n'est **pas** un moteur physique réaliste (entités logiques, sans collisions physiques — ADR-010).
- Ce n'est **pas** une IA d'apprentissage : la cognition est explicite, déterministe et inspectable.
- Ce n'est **pas** un moteur de rendu. En V1, le monde simulé est un plan 2D logique ; en V2, le monde physique appartient à PRISM et SYNE ne porte que la cognition.

## 4. Ambition V0.1

SYNE doit rester un instrument mesurable et rejouable :
- capacité de 50 → 1000 entités avec un budget de tick maîtrisé ;
- architecture BDI (boucle cognitive en 15 étapes) ;
- communication inter-entités par pulsations lumineuses ;
- persistance (JSON → SQLite) et reprise exacte ;
- la perception des entités reste locale/partielle, tandis que l'observabilité externe peut exposer des snapshots globaux du monde (`world_initialized`, puis `snapshot` par tick) ;
- ensembles de tests étendus, dont la couverture est publiée avec sa date.

## 5. Développement sans le moteur

Le service séparé `syne-mock`, qui simulait certains contrats et flux SYNE pour
développer PRISM-LDK (`PrismLdk`) sans lancer le moteur .NET, a été retiré le
12 décembre 2026 : il ne constituait ni l'implémentation de SYNE ni une référence
d'équivalence algorithmique. Pour développer PRISM seul, le remplaçant est le
projet `Prism.Bots` (voir `../prism/TESTING.md` §8) ; la validation de couplage
reste faite contre le moteur réel.

## 6. Références

- Architecture : `ARCHITECTURE.md`
- Modèle de données : `DATA_MODEL.md`
- Boucle de simulation : `SIMULATION_LOOP.md`
- Cognition : `COGNITIVE_ARCHITECTURE.md`
- Systèmes : `SYSTEMS_SPEC.md`

---

## Points restés ouverts dans ce document
- Aucun — vision du composant stabilisée ; les détails opérationnels jusqu'à `[OUVERT]` sont déportés vers les docs techniques du composant.
