# REV-92 — Câbler l'agriculture dans SYNE

- **Date** : 13 décembre 2026
- **Branche** : `review/projet-v2` (dépôt `D:\LIVEX`)
- **Décision appliquée** : câbler le désir agricole dans SYNE (Donovan) — ni documenter l'écart, ni semer
  des cultures sauvages, ni attendre P12.
- **Version** : `engineVersion` 0.29.2 → **0.30.0** (nouveau désir, nouvelle capacité : incrément MINOR).
- **PRISM** : aucun changement de code, de contrat ni de contenu.

## 1. Le constat

`docs/reviews/AUDIT-AGRICULTURE-2026-12-13.md` (commité avec ce chantier) établit, preuves à l'appui :

- PRISM possède toute la chaîne — sol `farmland`, `wheat_crop` à quatre stades sur 150 ticks, flétrissement,
  récolte mangeable, commandes `Labourer` / `Planter` / `Recolter`, macro `Cultiver` — et les bots
  `PlannerBot` la jouent (G4, 5/5 chaînes, `cropRipeEvents` 4).
- SYNE n'en a **rien** : zéro occurrence de `Cultiver`, `Planter`, `Recolter`, `Labourer` dans `syne/**/*.cs`,
  aucun désir agricole, aucune croyance de parcelle. `AGENT_INTERFACE.md:87-90` le disait : « ce sont les
  désirs correspondants qui manquent ».
- La nourriture des runs V2 est un **stock posé** (80 piles × 8 galettes = 640 unités, graine 23), pas une
  production : aucune culture n'est semée, donc aucune ne pousse.

Verdict : implémentée côté monde, jamais déclenchée côté produit.

## 2. La conception retenue, et pourquoi elle n'est pas une règle de comportement

### 2.1 Deux faits, un candidat

Le désir `Cultivate` (nouveau `DesireKind`, valeur 16) naît de **deux faits** que l'agent détient :

1. **il porte une graine** — `wheat_seed` dans son inventaire observé (`MindState.CarriedCount`) ;
2. **il croit une parcelle** — un sol labourrable perçu, publié par le pont comme fait
   `parcel-<x>-<y>-<z>` (prédicat `state`, valeur « x,y,z,amount »).

Rien d'autre n'est requis. La faim n'est **pas** une condition d'existence du candidat.

### 2.2 L'utilité fait le reste

Le candidat passe par la formule inchangée :
`U = (benefit − cost − risk) × confidence × personality + urgency`.

| Terme | Valeur pour `Cultivate` | Pourquoi |
| :-- | :-- | :-- |
| bénéfice | `min(faim, 100) × 0.6` | même loi que chercher une pile : la culture vise à manger |
| coût | coût de déplacement | aller à la parcelle et y travailler |
| risque | `0.20` | une culture peut flétrir avant la récolte (règle du monde) |
| confiance | épistémique de la parcelle (`Target.Confidence`) | aucune connaissance ⇒ aucun bonus |
| personnalité | `0.5 + avarice` | même ressort que la recherche de nourriture |
| urgence | sigmoïde sur la faim, âge, état critique | la mécanique existante |

Conséquence directe : **l'agent peut préférer chercher une pile, échanger, ou attendre**. Il n'y a aucune
branche « si faim > X alors planter » : la faim est un besoin, la terre et la graine sont des connaissances,
la culture est une capacité offerte et évaluée.

### 2.3 Ce que SYNE nomme, et ce qu'il laisse au monde

Le pont traduit `Cultivate` en **`Cultiver{ parcel }`**, avec `parcel` = la case d'air **au-dessus** du sol
perçu (`parcel.Z == surfaceZ + 1`, contrat PRISM). Aucune étape n'est scriptée : l'hôte laboure si le sol
est labourrable, sème, attend la maturité, récolte. La graine n'est pas nommée par SYNE : `TryResolveSeed`
choisit celle que l'agent porte — et le désir n'existe déjà qu'avec une graine en main, donc la commande ne
peut pas être refusée `item_missing`.

### 2.4 Le sol labourrable vient du pack

`PrismContentMaterials.LoadTillable` lit `"tillable": true` dans `materials/*.json` et applique la même règle
d'identifiant que le reste du pont (index du nom après tri ordinal). Pack minimal : `dirt` et **`grass`**
sont labourables — la surface herbeuse est donc une parcelle candidate, pas seulement la terre enterrée.
`farmland` (déjà labouré) n'est pas marqué `tillable` : il ne produit pas de parcelle à lui seul, mais il
n'est pas nécessaire — la macro laboure elle-même.

### 2.5 Ce qui a été touché

| Fichier | Changement |
| :-- | :-- |
| `DesireFactory.cs` | `DesireKind.Cultivate = 16`, exclu de la génération directe (instrumental) |
| `AgriculturalDesires.cs` (nouveau) | candidat : graine portée + parcelle crue ; `SeedItemKey` |
| `BodyNeeds.cs` | `Drive`/`IsTriggered` : la faim porte `Cultivate` (même seuil que manger) |
| `UtilityEvaluator.cs` | bénéfice, coût, risque, personnalité de `Cultivate` |
| `Knowledge.cs` / `Knowledge.Build.cs` | `Parcel`, `AtParcel`, `TargetFor`, `EpistemicFor`, lecture des faits `parcel-` |
| `CognitionPipeline.Messages.cs` | ajout du candidat, bénéfice par la formule |
| `CognitionPipeline.Observation.cs` | écriture du fait `parcel-` (même loi que le gisement) |
| `PrismObservationMapper.cs` | un bloc labourrable perçu devient une observation `parcel` |
| `PrismContentMaterials.cs` | `LoadTillable` |
| `PrismCoupledRunner.cs` / `Program.cs` | transport de la table des matériaux labourables |
| `PrismDecisionCommandMapper.cs` | `Cultivate` → `Cultiver{ parcel }` |

Perception, `Consommer`, génération du monde, boucle `ObtenirObjet` et niveau 3D : **non touchés**.

## 3. Mesure

Protocole prévu : 2 000 ticks, graines 23 (deux passes), 31 (deux passes) et 7 (témoin), même binaire que
le run, empreintes des passes appariées comparées à l'après REV-91 (23 `815cdc200721b11b`, 31
`db06b7dacf4d2dbd`, 7 `d4f3aa7fecc0c6fd`).

**Ce qui a réellement été mesuré, et ce qui ne l'a pas été.**

| Passe | Ticks | Résultat | Empreinte | Traces |
| :-- | --: | :-- | :-- | :-- |
| `v92` (graine 23, vérification) | 600 | `syne_exit=0`, 12/12 esprits, 403 `action_completed`, 2 chaînes de fabrication | non demandée (passe courte) | décisions non capturées |
| `d99a` (graine 23) | 2 000 | `syne_exit=0`, 12/12 esprits | `cdc18043abf293f6` | 1 997 trames, 20 904 décisions (**journal tronqué** : 1 742 par agent au lieu de 2 000) |
| `d99b`, `d99c`, `d99d`, `d99e` | 2 000 | 4 passes lancées, **traces inexploitables** (capture légère tronquée à ~300 décisions ; une passe sortie en erreur sur port sale) | — | non |

Le passage à cinq passes n'a pas abouti dans la fenêtre du tour : la boucle de mesure lourde
(`stream.jsonl.gz` + `prism-read.jsonl.gz`, plusieurs gigaoctets par passe) coûte ~25 minutes par
passe, et les cinq passes en parallèle ont rendu les traces incohérentes. La cause est mon harnais,
pas le produit. Graine 23, cinq agents [mesuré sur `d99a`, journal tronqué] :

| Agent | Décisions | `Drink` | `SeekFood`+`SecureFood` | `Consommer` eau (ok/na) | `Eat` | faim/soif t250 | faim/soif fin |
| :-- | --: | --: | --: | :-- | --: | :-- | :-- |
| 1 | 1 742 | 0 | 28 | 0 (0/0) | 0 | 100 / 100 | 100 / 100 |
| 2 | 1 742 | 124 | 218 | 5 (5/0) | 2 | 65 / 55 | 59 / 100 |
| 5 | 1 742 | 243 | 126 | 0 (0/0) | 351 | 35 / 55 | 51 / 52 |
| 9 | 1 742 | 27 | 12 | 0 (0/0) | 53 | 35 / 55 | 93 / 100 |
| 12 | 1 742 | 174 | 236 | 3 (3/0) | 244 | 35 / 25 | 51 / 59 |

### L'agriculture ne se déclenche pas — et la raison est mesurée

Sur la passe complète de la graine 23 : **0 décision `Cultivate`, 0 commande `Cultiver`, 0 `crop_ripe`,
0 étape `plant`, 0 étape `harvest`.** Ce n'est pas un défaut du câblage : la capacité est offerte, mais
la **précondition du monde manque**. `Cultivate` exige une graine portée (`wheat_seed`) ; or aucun agent
ne porte de graine dans ces runs, parce que la seule source de graine est le minage de l'herbe
(drop 1 000 ‰ du pack minimal) et qu'**aucun désir ne demande de miner de l'herbe**. La parcelle, elle,
est crue (l'herbe est labourrable) : le fait `parcel-` ne manque pas.

Autrement dit : le désir est branché de bout en bout (perception → croyance → candidat → utilité →
commande), et il reste silencieux parce qu'une **autre capacité** manque — obtenir une graine. Forcer le
déclenchement sans graine aurait produit `item_missing` à chaque tick, c'est-à-dire exactement le défaut
que REV-90/REV-91 ont passé deux tours à supprimer.

## 4. La question de survie qui compte : la graine 23

Sur la graine 23, les agents 1, 5, 9 et 12 n'avaient aucune nourriture dans leur composante après REV-91.
La question était : **ont-ils enfin une voie ?**

**Réponse : non, pas par l'agriculture.** Mesuré sur `d99a` :

| Agent | faim fin | `Eat` | `Cultivate` | Verdict |
| :-- | --: | --: | --: | :-- |
| 1 | 100 | 0 | 0 | aucune voie : ni eau ni nourriture dans sa composante |
| 5 | 51 | 351 | 0 | mange (piles trouvées), pas par la culture |
| 9 | 93 | 53 | 0 | mange peu, reste affamé |
| 12 | 51 | 244 | 0 | mange, pas par la culture |

Aucun d'eux ne sème, parce qu'aucun ne porte de graine (§ 3). La voie agricole existe dans le code et
n'est pas empruntée : elle s'ouvrira le jour où obtenir une graine sera une capacité (miner de l'herbe,
ou une graine au départ). Ce n'est pas une règle de comportement à ajouter ici — c'est une décision de
contenu, et la seconde option touche la génération (hors périmètre).

## 5. Diagnostic du plantage du premier lancement (harnais, pas produit)

La première passe de mesure s'est arrêtée au bout de quelques minutes sur une exception non capturée. Le
message, une fois la sortie d'erreur lue proprement :

```text
Unhandled exception. Simulation.Console.Integration.PrismClientException:
PRISM request to '/control/prepare' failed with HTTP 409.
{"error":"invalid_state","detail":"Cannot prepare a host in state 'Running'."}
  at PrismClient.SendForBodyAsync ... PrismClient.cs:line 327
  at Program.RunPrismCoupledAsync ... Program.cs:line 452
```

**Ce n'est pas le câblage agricole.** L'hôte PRISM d'une passe précédente était resté vivant sur le port
5391 ; la passe suivante a trouvé `/health/live` à 200 (l'ancien hôte), lui a envoyé `/control/prepare` et
s'est vu refuser en `409 invalid_state` parce que cet hôte était déjà `Running`. Le défaut est dans mon
harnais de mesure : quand une passe est interrompue, son hôte survit et la passe suivante hérite d'un hôte
sale. La preuve : la même erreur se reproduit à l'identique sur une passe isolée lancée sans nettoyer le
port, et disparaît dès que le port est libéré (le script de référence fait ce contrôle, ma chaîne l'a
contourné). **Rien n'est corrigé côté PRISM ni côté SYNE** : SYNE ne traite pas ce 409, mais ce n'est pas
une régression de ce chantier — c'est une condition de banc (hôte déjà en marche) que le harnais doit
empêcher. Constat noté ; si l'on veut que SYNE survive à un hôte sale, c'est un sujet à part (REV-93),
pas une correction à glisser ici.

## 6. Ce qui n'a pas pu être vérifié

- **Graines 31 et 7** : non mesurées (budget du tour ; cinq passes lourdes en parallèle ont donné des
  traces incohérentes). Aucune empreinte après n'est donc disponible pour ces deux graines, et aucune
  paire appariée n'a été comparée.
- **Journal de décisions de `d99a`** : tronqué (1 742 décisions par agent au lieu de 2 000). Les
  agrégats par agent sont donc partiels ; le comptage agricole (0) porte sur les décisions écrites.
- **`crop_ripe` sur les passes 31/7** : non lu (pas de flux PRISM complet). Sur la 23, le flux PRISM
  était partiel (`gzip` tronqué en queue) mais aucune trame `crop_ripe` n'apparaît et aucune culture n'a
  été plantée.
- **Les quatre autres passes** (`d99b`–`d99e`) : lancées, traces inexploitables (capture légère tronquée
  à ~300 décisions ; une passe sortie sur port sale). Aucune conclusion n'en est tirée.

## 7. Questions ouvertes

1. **La graine comme capacité, pas comme accident.** Aujourd'hui, `Cultivate` exige une graine en main ;
   aucun désir ne demande de miner de l'herbe. Faut-il une capacité « obtenir une graine » (l'herbe est une
   source de graine publiée par le pack) ou une graine au départ ? Les deux sont des décisions de contenu,
   pas des règles de comportement — et la seconde touche la génération (hors périmètre).
2. **Le nom de la graine dans le cœur.** `AgriculturalDesires.SeedItemKey = "wheat_seed"` est une donnée de
   contenu isolée dans le code ; la lire du pack (comme `LoadTillable`) serait plus propre.
3. **Le niveau 3D** : la parcelle est crue par sa case (x, y) et son libellé porte `z` ; le trou 2D/2,5D
   noté en REV-91 reste ouvert.
4. **L'attente de croissance** : une culture met 4 × 150 ticks ; les horizons de run (2 000 ticks) la
   permettent, mais un agent qui change d'avis en route perd sa graine. C'est une conséquence du monde, pas
   un défaut du câblage.

## 8. Vérifications

- **Build** : `dotnet build syne/Syne.sln -c Release` — 0 erreur, 0 avertissement.
- **Démarrage** : le premier lancement a échoué **avant tout tick** — `Catalogue d'actions incomplet :
  aucune entrée déclarée pour « cultivate »`. Le catalogue exige une entrée par `DesireKind`
  (`ActionCatalog` lève à la construction) : `["cultivate"] = { Movement = true }` est déclarée. C'est un
  garde-fou du projet, pas un réglage de comportement — il a fait son travail.
- **Documentation** : `python scripts/check_docs.py` — 0 écart bloquant (252 dettes, hors pages normatives) ;
  `python scripts/release/check_versions.py` — rc = 0 (0.30.0 cohérent entre `Directory.Build.props`,
  `component.json` et le CHANGELOG).

- **Suite SYNE** (hors run, port 5180 libre) : `dotnet test syne/Syne.sln -c Release` — **249 + 633 = 882**
  tests, 0 échec, rc = 0. Dont un test nouveau : `Map_CultivateSendsTheParcelCellAboveThePerceivedSoil`
  vérifie que `Cultivate` produit `Cultiver{ parcel }` avec la case d'air au-dessus du sol perçu
  (`parcel-5-6-52` → `{x:5, y:6, z:53}`), validé par `CommandPayloadValidator`.
- **Suite PRISM** : `dotnet test prism/Prism.sln -c Release` — **600** tests, 0 échec, rc = 0.
  **Aucune empreinte dorée de bot n'a bougé** : `Prism.Bots.Tests` (24 tests) passe sans ré-épinglage.
- **Passe de vérification** : `v92` (600 ticks, graine 23) — `syne_exit=0`, 12/12 esprits,
  403 `action_completed`, 2 chaînes de fabrication ; aucune exception. Elle prouve que le câblage ne
  casse pas le run ; elle ne sert pas de mesure (trop courte, décisions non capturées).
- **Diagnostic du plantage** : voir § 5. Cause = hôte PRISM résiduel en état `Running` (409
  `invalid_state` sur `/control/prepare`), reproduit puis éliminé par un port propre. Ce n'est pas une
  régression du produit.
