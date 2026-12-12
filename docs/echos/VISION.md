# VISION.md

**Composant** : ECHOS
**Statut** : [STABLE]
**Dernière mise à jour** : 17 septembre 2026
**Dépend de** : `../VISION.md` (racine), `../syne/API_CONTRACTS.md`
**Source Monographie** : §4.1

---

**Où en est ECHOS (12 décembre 2026).** ECHOS est un moteur sans interface (`adr/ADR-007-consoles-et-fenetre-analyse-natives.md`) : l'API REST locale est son seul contrat de sortie, et les fenêtres natives du Launcher l'affichent. Le socle d'ingestion et de comparaison est livré ; la mesure de certains protocoles reste bloquée faute de données ingérées (E2 et E3, reportées en V3). L'état courant est dans [`../governance/LIVEX-CURRENT-STATUS.md`](../governance/LIVEX-CURRENT-STATUS.md).

## Rôle fondamental

**ECHOS** — *Emergent Cognition & Holistic Observation System* — est **l'observatoire de LIVEX**. Il transforme l'exécution de SYNE en données compréhensibles : états, événements, métriques, graphes, historiques, comparaisons et outils de contrôle.

Principe comparable à un laboratoire : **l'instrument d'observation ne doit pas modifier le phénomène étudié** simplement parce qu'il le mesure.

## Les dix dimensions d'observation

Ces dimensions sont des directions d'observation, pas un inventaire de mesures disponibles. Les métriques réellement calculées, leur unité et leur provenance sont décrites dans [`METRICS_SPEC.md`](METRICS_SPEC.md) ; lire cette liste comme un programme de recherche.

1. **Diversité cognitive** — Distribution des croyances, comportements et décisions.
2. **Propagation de l'information** — Circulation des messages, rumeurs, dégradation.
3. **Structure des réseaux sociaux** — Évolution des relations de confiance.
4. **Convergence/divergence des objectifs** — Les entités partagent-elles des buts ?
5. **Formation et dissolution des groupes** — Dynamique des coalitions.
6. **Concentration des ressources et échanges** — Flux économiques.
7. **Territoires** — Apparition et stabilité de zones d'influence.
8. **Fréquence des conflits** — Structure et intensité des oppositions.
9. **Démographie** — Naissances, morts, survie, espérance de vie.
10. **Conservation du savoir** — Transmission et perte de connaissances.

## Ce qu'ECHOS ne doit PAS faire

- **Ne pas transformer un indicateur en vérité scientifique.** Un indice d'émergence, une centralité ou une entropie sont des *mesures particulières* d'un phénomène, et ne suffisent pas, isolément, à démontrer l'existence d'une intelligence ou d'une société.
- **Ne pas introduire de biais d'observation** : les catégories de mesure doivent être explicitement documentées.
- **Ne pas remplacer l'analyse humaine** : ECHOS produit des données et des outils, le chercheur interprète.

## Règle d'or

> **ECHOS ne doit jamais transformer une métrique en vérité scientifique.** Un indice d'émergence ou une valeur de centralité reste une mesure particulière d'un phénomène, jamais une preuve de l'existence d'une intelligence ou d'une société. (Monographie §4.10.3)

---

## Points restés ouverts dans ce document
- Aucun — les interdits et la règle d'or sont des contraintes fermes validées dans toute la documentation ECHOS.