# Session viewer G6 — captures du 12 décembre 2026

Ces images viennent d'une seule session réelle : hôte PRISM, viewer branché sur son flux de
lecture, pilote couplé SYNE, 100 agents, 6 000 ticks, monde `prism/content/minimal`
(256 × 256, `contentHash` `603EBB24…B16EE9E1`). La commande qui les produit est écrite dans
`../REV-65-PREUVE-G6-SESSION-AUTOMATISEE-2026-12-12.md`, et le relevé complet est dans
`proof.json`.

## Vue du monde (PRISM viewer)

| Fichier | Ce qu'on voit |
| :-- | :-- |
| `capture-01-tick-00215.png` | Vue du monde au tick 215, jour 0 (printanier) 10:38, plein soleil. Le viewer est en **MODE: LIVE CLIENT**, `SEED: 7`, `SIZE: 256 x 256`, `TICK: 215`, `AGENTS: 100`, `STATUS: WORLD READY 256x256`, `HASH: 0FD89B7C7893E2CF`. On voit la frange de sable et la bande d'arbres du monde, et les agents en points colorés près du bord. |
| `capture-02-tick-03209.png` | Même session au tick 3 209, jour 6 (été) 16:20, soleil bas (élévation 42 %). `HASH: 7B802A73F9D22D18`. Le monde n'a pas bougé de forme ; les agents ont changé de place, plusieurs sont visibles en jaune et en orange sur le sable. |
| `capture-03-tick-05969.png` | Fin de session, tick 5 969, jour 12 (hiver) 10:23. `AGENTS: 100` toujours, `HASH: UNAVAILABLE` parce que le checksum du monde est publié tous les 100 ticks et que le prochain tombe au tick 5 999, après la capture. C'est le seul champ absent, et il est absent pour cette raison, pas par erreur. |

Les trois images sont en **1280 × 800**, taille de la zone de rendu du viewer. Le panneau
du viewer (en haut à gauche) n'est pas ajouté après coup : il est dessiné par le viewer et
fait partie de la capture. Aucune image n'est retouchée.

## Interface du Launcher (analyse)

| Fichier | Ce qu'on voit |
| :-- | :-- |
| `launcher-analyse-ensemble.png` | Écran « Comportements » de la fenêtre d'analyse : courbes par tick, communautés, phénomènes détectés. |
| `launcher-analyse-agents.png` | Écran « Entités » : fiche détaillée d'une entité. |
| `launcher-analyse-monde.png` | Écran « Monde observé » : maillage du monde, gisements, réserves du tick, curseur de relecture. |

**Ces trois images ne sont pas une capture de session.** Elles viennent de
`launcher/tools/UiScreenshot`, qui rend la fenêtre en mode headless et l'alimente avec une
**source mémoire** (`StubFacade`) : le run affiché, `EXP-A-RUN-0001`, et le monde
« 250x250 » sont des données de démonstration, pas la session PRISM ci-dessus. Elles
montrent l'interface telle qu'elle se présente, rien de plus.
