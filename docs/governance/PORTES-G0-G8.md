# Portes de décision G0 à G8

**Objet** : registre unique des portes de décision de PRISM V2.
**Dépend de** : [`../prism/ROADMAP.md`](../prism/ROADMAP.md) (définition et ordre des phases), [`../prism/TESTING.md`](../prism/TESTING.md) §5 (critères de viabilité lus par G7), [`LIVEX-CURRENT-STATUS.md`](LIVEX-CURRENT-STATUS.md) (état daté).
**Règle** : une porte, un critère, une preuve, un statut. Une porte sans critère écrit ne se franchit pas : elle se ferme par une décision.

Ce registre ne recopie aucune valeur de mesure. Il dit **où** lire la preuve et **où** lire le statut. Les valeurs changent ; les chemins restent.

---

## 1. Trois échelles de portes, à ne pas confondre

**Ce registre est la seule autorité sur le statut d'une porte.** Un plan, un rapport de composant ou une page d'état date une preuve ; il ne prononce pas le statut. Quand deux pages se contredisent, c'est celle-ci qui tranche.

Le mot « porte » ne désigne pas la même chose partout. Toujours écrire l'échelle :

| Échelle | Lettres | Où elle vit | Ce qu'elle décide |
| :-- | :-- | :-- | :-- |
| **PRISM V2** | G0…G8 | [`../prism/ROADMAP.md`](../prism/ROADMAP.md) §4 | Le passage d'une phase de la refonte à la suivante |
| **Launcher** | L0…L7, puis P1…P5 | [`../launcher/ROADMAP.md`](../launcher/ROADMAP.md) | Le travail propre du Launcher, puis ses dépendances externes |
| **ECHOS** | jalons U1…U7, ph4…ph7 | [`../echos/ROADMAP.md`](../echos/ROADMAP.md) | La livraison des briques d'analyse |

Décision du propriétaire : **G0 à G8 sont les portes du projet PRISM**, celles de `docs/prism/ROADMAP.md`. L'échelle du Launcher s'écrit désormais **L0 à L7**. Correspondance, même numéro, deux décisions :

| PRISM | Launcher | Sujet commun |
| :-- | :-- | :-- |
| G0 | L0 | socle de conception |
| G1 | L1 | paquet et transport |
| G2 | L2 | orchestration, monde reproductible |
| G3 | L3 | campagnes et contrat |
| G4 | L4 | interface et chaînes réelles |
| G5 | L5 | session complète, SYNE allégé |
| G6 | L6 | livraison et diagnostic |
| G7 | L7 | expérience et mode Immersion |
| G8 | — | livraison de la V2 |

Écrire « G5 » seul reste interdit : toujours « porte PRISM G5 » ou « porte Launcher L5 ». Ce registre ne couvre que l'échelle PRISM.

---

## 2. Synthèse

| Porte | Décide | Critère écrit ? | Preuve | Statut lisible où | Propriétaire | Critère relu le |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| **G0** | Ouvrir le chantier V2 | Oui | **Rapport de porte disparu** — à reconstituer | `ROADMAP.md` §4 ; porte **à reconduire** | propriétaire du projet | 12 décembre 2026 |
| **G1** | Tenue du modèle et du transport | Oui, avec réserve | `benchmarks/`, `PERF-P9-PROFILE.md`, `L6-REPORT.md` | `ROADMAP.md` §1 et §4, `PERFORMANCE.md` §2 | propriétaire du projet | 12 décembre 2026 |
| **G2** | Monde reproductible et jouable | Oui | `G2-REPORT.md`, tests de génération, matrice CI | `ROADMAP.md` §4 | propriétaire du projet | 12 décembre 2026 |
| **G3** | Contrat tenu par une vraie cognition | Oui | `G3-CONTRACT-REPORT.md` | `ROADMAP.md` §4 | propriétaire du projet | 12 décembre 2026 |
| **G4** | Chaînes de production réelles | Oui | `G4-R1-REPORT.md` | `ROADMAP.md` §4 | propriétaire du projet | 12 décembre 2026 |
| **G5** | SYNE allégé et capable | Oui | `G5-R3-REPORT.md`, `G5-R3-PROCEDURE.md` | `ROADMAP.md` §4 | propriétaire du projet | 12 décembre 2026 |
| **G6** | Pile orchestrée et observable | Oui | Session automatisée datée : [`REV-65`](../reviews/REV-65-PREUVE-G6-SESSION-AUTOMATISEE-2026-12-12.md) (12 décembre 2026) ; recette sur machine propre : **à produire** | `ROADMAP.md` §4 ; **bloquante** | propriétaire du projet | 12 décembre 2026 |
| **G7** | Le monde sert l'hypothèse | Oui, via `TESTING.md` §5 | Rapport expérimental : **inexistant** | **non exécutable** : protocoles non exécutables | propriétaire du projet | 12 décembre 2026 |
| **G8** | Livraison possible | Oui | Recette de livraison : **inexistante** | **non exécutable** : dépend de G6 et G7 | propriétaire du projet | 12 décembre 2026 |

---

## 3. Les portes, une par une

### G0 — La conception est-elle assez cohérente pour démarrer ?

- **Décide** : l'ouverture du chantier V2. Sans elle, la refonte n'a pas de cadre stable.
- **Critère écrit** : revue croisée terminée, ADR de la refonte relus, solution, CI et analyseur d'architecture en place (`ROADMAP.md` §4).
- **Preuve** : [`../prism/adr/`](../prism/adr/) (ADR de la refonte), la solution .NET, le travail `prism-dotnet` de la CI, l'analyseur d'architecture.
- **Statut** : `ROADMAP.md` §4, tableau « État des portes ».
- **Ouvert** : la revue croisée n'est archivée nulle part comme rapport de porte. On sait qu'elle a eu lieu, pas ce qu'elle a relevé.
- **Décision du propriétaire** : ne pas fabriquer de preuve. La porte est **à reconduire** ; le registre dit que sa preuve a disparu.

### G1 — Le modèle 2.5D et le transport tiennent-ils les budgets ?

- **Décide** : soit on continue sur le modèle retenu, soit on lance une itération d'optimisation ciblée, soit on révise le budget par décision.
- **Critère écrit** : benchmarks de la phase mesurés, budget de [`../prism/PERFORMANCE.md`](../prism/PERFORMANCE.md) §1 atteint à la charge de référence, tick complet tenu à la charge haute, mesures de transport sur des messages réalistes, spike de rendu sur les deux systèmes (`ROADMAP.md` §4).
- **Preuve** : [`../prism/benchmarks/`](../prism/benchmarks/) (relevés versionnés), [`../prism/PERF-P9-PROFILE.md`](../prism/PERF-P9-PROFILE.md) (profil du tick), [`../prism/L6-REPORT.md`](../prism/L6-REPORT.md) (levier mesuré puis retiré).
- **Statut** : `ROADMAP.md` §1 et ligne de suivi P1 ; `PERFORMANCE.md` §2. La porte est ouverte et **déclarée non bloquante** pour l'implémentation fonctionnelle.
- **Ouvert** : le critère de budget n'est pas atteint au dernier relevé. Le levier de navigation a été mesuré puis écarté, et le prochain profil doit viser la perception et les macros (`L6-REPORT.md`).
- **Trou assumé** : il n'existe **aucun critère de clôture** si le budget est révisé par décision. Le registre l'écrit tel quel ; un critère se révise par décision, il ne s'invente pas. Aucun critère de clôture n'est écrit pour le cas « budget révisé ».

### G2 — Le monde généré est-il reproductible et jouable ?

- **Décide** : la génération est tenue pour fiable, et le contenu peut s'appuyer dessus.
- **Critère écrit** : mondes dorés épinglés sur des graines choisies, empreintes identiques entre systèmes, contrôles de jouabilité au vert, visualiseur de debug montrant le monde (`ROADMAP.md` §4).
- **Preuve** : [`../prism/G2-REPORT.md`](../prism/G2-REPORT.md) (rapport daté, empreintes de `WorldGenVersion 2`), tests de génération, matrice de CI.
- **Statut** : `ROADMAP.md` §4.
- **Ouvert** : les extensions de génération sont hors périmètre V2 ; aucune ne rouvre la porte.

### G3 — Le contrat tient-il avec une vraie cognition ?

- **Décide** : le contrat est gelé, et les chantiers du monde, de la cognition et du rendu peuvent avancer en parallèle.
- **Critère écrit** : contrat gelé, tests de contrat sur chaque liaison, reprise bit-à-bit, run couplé reproductible, aucun flottant dans le noyau (`ROADMAP.md` §4).
- **Preuve** : [`../prism/G3-CONTRACT-REPORT.md`](../prism/G3-CONTRACT-REPORT.md), [`../prism/API_CONTRACTS.md`](../prism/API_CONTRACTS.md).
- **Statut** : `ROADMAP.md` §4.
- **Ouvert** : tout changement de contrat après le gel est une version, pas une retouche.

### G4 — Les chaînes de production existent-elles vraiment ?

- **Décide** : le contenu porte des chaînes complètes, jouables sans intervention.
- **Critère écrit** : toutes les chaînes prévues jouées par les bots, audit de conservation au vert, graphe amorçable à la main (`ROADMAP.md` §4).
- **Preuve** : [`../prism/G4-R1-REPORT.md`](../prism/G4-R1-REPORT.md) (run outillé et empreinte reproduite).
- **Statut** : `ROADMAP.md` §4.
- **Ouvert** : les chaînes sont jouées par des bots, pas encore par la cognition SYNE complète ; c'est l'objet de G5.

### G5 — SYNE est-il allégé et capable ?

- **Décide** : SYNE ne porte plus le monde et sait encore agir dedans. C'est la porte qui autorise la suite de l'intégration.
- **Critère écrit** : noyau sans classe de monde, agents accomplissant les chaînes sans plan scripté, run reproductible, budget propre à SYNE tenu (`ROADMAP.md` §4).
- **Preuve** : [`../prism/G5-R3-REPORT.md`](../prism/G5-R3-REPORT.md), et [`../prism/G5-R3-PROCEDURE.md`](../prism/G5-R3-PROCEDURE.md) pour refaire la mesure.
- **Statut** : `ROADMAP.md` §4.
- **Ouvert** : le coût de l'hôte reste hors de cette porte. Il est suivi par G1 et par `PERFORMANCE.md` §2. Confondre les deux fait croire que G5 couvre la performance du tick complet.

### G6 — La pile est-elle orchestrée et observable ?

- **Décide** : la pile complète se lance, s'observe et s'installe. C'est la porte de l'usage réel, hors développement.
- **Critère écrit** : session du Launcher avec les composants, ECHOS ingérant le flux PRISM, manifestes valides, installateur installant l'hôte (`ROADMAP.md` §4).
- **Preuve** : manifestes (fichier `prism/viewer.component.json` du dépôt, dossier [`../launcher/`](../launcher/)), travail d'installation ([`../installer/`](../installer/)), et **preuve datée de session automatisée** : [`REV-65`](../reviews/REV-65-PREUVE-G6-SESSION-AUTOMATISEE-2026-12-12.md) (12 décembre 2026 — hôte PRISM, viewer vivant et pilote couplé SYNE sur 6 000 ticks, trois captures, aucun processus restant).
- **Statut** : `ROADMAP.md` §4. Le socle est décrit comme livré, la preuve de session automatisée existe ; la porte reste ouverte faute de recette d'installation sur machine propre. La preuve REV-65 ne couvre ni le lancement par le Launcher, ni l'ingestion ECHOS, ni une installation réelle.
- **Ouvert** : recette d'installation sur machine propre, lancement réel par le Launcher et ingestion ECHOS dans la même session. Ces points recoupent G8 et l'installateur.

### G7 — Le monde sert-il l'hypothèse ?

- **Décide** : la V2 apporte ou non une réponse publiable à la question du projet. Un résultat négatif compte comme réponse.
- **Critère écrit** : critères de viabilité de [`../prism/TESTING.md`](../prism/TESTING.md) §5 lus sur des graines épinglées, ablations exécutées, rapport expérimental pérenne publié (`ROADMAP.md` §4).
- **Preuve** : **inexistante**. Les protocoles de [`../experiments/`](../experiments/) sont écrits mais non exécutables en l'état.
- **Statut** : `ROADMAP.md` §4. Porte reportée après l'implémentation complète, par décision du propriétaire.
- **Ouvert** : tout. La porte dépend de la phase de calibrage et de protocoles exécutables.

### G8 — Peut-on livrer ?

- **Décide** : la publication de la version. C'est la seule porte qui engage l'utilisateur final.
- **Critère écrit** : suites au vert, couverture à la cible, notices tierces, documentation migrée, version précédente archivée, candidate installée sur machine propre sous les deux systèmes (`ROADMAP.md` §4).
- **Preuve** : **inexistante**. À produire au moment de la candidate.
- **Statut** : `ROADMAP.md` §4 ; état daté dans [`LIVEX-CURRENT-STATUS.md`](LIVEX-CURRENT-STATUS.md).
- **Ouvert** : tout. La porte est reportée.

---

## 3bis. Où vit une empreinte, et quand un rapport est remplacé

Une empreinte est une valeur épinglée. Elle vit dans un test, jamais dans une page de récit.

| Nature | Fichier de vérité |
| :-- | :-- |
| Empreinte de monde, pack minimal | `prism/Prism.Content.Tests/WorldV2FingerprintTests.cs:17-19` |
| Empreinte de monde, graines synthétiques `WorldGenVersion 1` | `prism/Prism.Core.Tests/DeterministicCoreTests.cs` |
| Empreinte de campagne, niveau octets | `prism/Prism.Bots.Tests/DeterministicCampaignTests.cs`, `prism/Prism.Bots.Tests/R1CampaignTests.cs` |
| Empreinte couplée SYNE↔PRISM | `syne/Simulation.Console.Tests/CoupledFingerprintTests.cs` |
| Historique des valeurs et de leurs causes | `../prism/DETERMINISM.md`, table datée |

Trois règles :

1. **Une empreinte nouvelle s'écrit dans le test et dans `DETERMINISM.md`**, avec sa date et sa cause. Nulle part ailleurs.
2. **Un rapport daté se remplace, il ne se réécrit pas.** Si les valeurs d'un rapport de porte ne valent plus, un nouveau rapport daté est créé — par exemple [`../prism/G2-RECALAGE-2026-12-12.md`](../prism/G2-RECALAGE-2026-12-12.md) — et l'ancien reçoit un pointeur en tête. Ses chiffres restent ceux de sa date.
3. **Un recalage sans cause écrite est un effacement.** Re-épingler une dorée sans dire quel changement l'a déplacée vide le garde-fou de son sens.

**La règle en une phrase, pour trancher les autres pages.** Toucher au pack `prism/content/minimal`, y compris son `params.json`, change le `contentHash` et **oblige** à recaler les trois empreintes de monde épinglées dans `prism/Prism.Content.Tests/WorldV2FingerprintTests.cs` ; toucher à un autre pack ne touche pas ces trois-là. Un rapport daté ne se réécrit jamais : un nouveau rapport le remplace et l'ancien reçoit un pointeur. [`../MODIFIER-LE-CODE.md`](../MODIFIER-LE-CODE.md) recette R6 applique cette règle ; aucune autre page ne la reformule.

Ce qui ne se fait jamais : modifier un chiffre dans un rapport daté, recopier une empreinte dans une page qui n'est pas le test ou `DETERMINISM.md`, recaler une dorée pour faire passer une suite rouge sans nommer la cause.

## 4. Sources

- [`../prism/ROADMAP.md`](../prism/ROADMAP.md) — phases, critères, état des portes, risques.
- [`../prism/TESTING.md`](../prism/TESTING.md) §5 — critères de viabilité lus par G7.
- [`../prism/PERFORMANCE.md`](../prism/PERFORMANCE.md) — budgets lus par G1.
- [`../prism/G2-REPORT.md`](../prism/G2-REPORT.md), [`../prism/G3-CONTRACT-REPORT.md`](../prism/G3-CONTRACT-REPORT.md), [`../prism/G4-R1-REPORT.md`](../prism/G4-R1-REPORT.md), [`../prism/G5-R3-REPORT.md`](../prism/G5-R3-REPORT.md), [`../prism/L6-REPORT.md`](../prism/L6-REPORT.md) — preuves de porte.
- [`../launcher/ROADMAP.md`](../launcher/ROADMAP.md) — autre échelle, mêmes lettres.
- [`LIVEX-CURRENT-STATUS.md`](LIVEX-CURRENT-STATUS.md) — état daté, à préférer à tout relevé antérieur.
- [`PRISM-CHECKUP-2026-11-15.md`](PRISM-CHECKUP-2026-11-15.md) — relevé antérieur. Il dit encore G2 « quasi franchie » et G6 « ouverte » pour d'autres raisons : il ne fait plus foi.

## 5. Ce qui manque

- **Aucun rapport de porte pour G0** : la revue croisée n'est pas archivée.
- **Aucun critère de clôture pour G1 si le budget est révisé** : le ROADMAP prévoit une révision par décision, sans dire ce qui clôt la porte ensuite.
- **Recette d'installation sur machine propre pour G6** : la preuve de session automatisée existe (`REV-65`, 12 décembre 2026), mais elle ne couvre ni l'installation sur machine propre, ni le lancement par le Launcher, ni l'ingestion ECHOS.
- **Aucune preuve pour G7 et G8** : les portes sont reportées, et leurs protocoles ne sont pas exécutables.
- ~~Aucun propriétaire ni date de révision par porte~~ : **traité le 12 décembre 2026**. Le propriétaire est le propriétaire du projet, qui prononce le franchissement. La colonne « Critère relu le » du § 2 porte la date de la dernière relecture du critère.
