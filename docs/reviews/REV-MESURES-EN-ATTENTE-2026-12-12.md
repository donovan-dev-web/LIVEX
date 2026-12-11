# Mesures en attente de la revue — REV-05, REV-07, REV-09 (12 décembre 2026)

Trois points de revue qui demandent une **mesure**, pas une décision. Aucun code de comportement
modifié. Le relevé machine complet est publié avec ce rapport :
`docs/prism/benchmarks/B9-coupled-tick-2026-12-11-v1.json` (harnais PRISM-106, le seul harnais
canonique du projet pour ce sujet).

**Provenance du relevé** (inscrite dans le JSON par le harnais) : commit `72b131a`, branche
`review/projet-v2`, arbre propre, .NET `10.0.405`, Windows x64, 12 processeurs, Python 3.12.10,
graine 7, `contentHash` `603EBB241CDED427…B16EE9E1`, pack `prism/content/minimal`, priorité haute
pour les processus mesurés. Protocole : 3 exécutions par scénario, 1 chauffe jetée, tick 0 et
dernier tick exclus, médiane et p95 par phase, erreur-type relative des médianes de run comme
métrique de reproductibilité (seuil 10 %).

**Une commande a suffi** : `python scripts/prism-coupled-benchmark.py --no-build --content-hash
603EBB241CDED4271F72507563708A5036EC1343E29CC61B0F3C8510B16EE9E1` — durée totale 466,3 s.

## 1. REV-05 — débit end-to-end à 100 et 500 agents

### Demande (mot pour mot du backlog)

« Harnais mesure séparément SYNE, tick PRISM, échange et round-trip ; résultats 100/500 avec
warm-up, au moins trois runs, médiane/p95/variance et provenance ; aucun seuil fixe de ticks/s ;
comparer aux références historiques sans les traiter comme des portes ; empreintes comparées à la
baseline ; G1 à 1 000 reste rapportée séparément. Réutiliser PRISM-106 et les optimisations
existantes sans doublonner leurs tickets. »

### Ce qui existait déjà

Le harnais `scripts/prism-coupled-benchmark.py` (PRISM-106) fait exactement cela : il construit ou
réutilise les binaires Release, lance l'hôte et le client couplé, relève par tick côté hôte
(`PRISM_BENCHMARK_JSON`) et côté client (`SYNE_COUPLED_PROFILE_JSON`), puis agrège en médiane et p95
par phase, avec provenance, empreintes et contrôle de variance. Il ne manquait que l'exécution.

### Mesure

Séparation des périmètres, telle que le harnais la publie :

| Périmètre | Ce qu'il couvre | Où il se lit |
| :-- | :-- | :-- |
| phasage hôte | perception, pathfinding, macros, écritures du tick PRISM | `scenarios[].phases` |
| round-trip | l'aller-retour perçu par le client (commit + réponse d'un tick) | `scenarios[].roundTrip` |
| SYNE | `decide` et `apply` (décision, puis application des observations) | `scenarios[].client` |
| tick total | somme côté hôte, par tick mesuré | `scenarios[].phases.total` |

### Résultats — 100 agents × 25 ticks (3 runs, 23 ticks mesurés par run)

| Phase | Médiane | p95 | Erreur-type | Verdict |
| :-- | --: | --: | --: | :-- |
| perception | 19,099 ms | 29,435 ms | 5,79 % | reproductible |
| pathfinding | 0,268 ms | 7,359 ms | **14,07 %** | **non concluant** |
| macros | 2,868 ms | 25,867 ms | 10,12 % | **limite (au-dessus du seuil)** |
| écritures | 0,264 ms | — | — | reproductible |
| tick total hôte | **31,196 ms** | 602,379 ms | 4,05 % | reproductible (médiane) |
| round-trip client | 48,206 ms | 661,215 ms | 5,58 % | reproductible (médiane) |
| SYNE `decide` | 8,993 ms | — | 38,61 % | **non concluant** |
| SYNE `apply` | 18,513 ms | — | 19,73 % | **non concluant** |

Empreinte des trois runs : **`a9bfc78c7f13a6dd`**, identique 3/3.

### Résultats — 500 agents × 10 ticks (3 runs, 8 ticks mesurés par run)

| Phase | Médiane | p95 | Erreur-type | Verdict |
| :-- | --: | --: | --: | :-- |
| perception | 89,403 ms | 173,106 ms | 1,94 % | reproductible |
| pathfinding | 2,085 ms | 12,843 ms | 7,37 % | reproductible |
| macros | 20,662 ms | 30,416 ms | 1,45 % | reproductible |
| tick total hôte | **961,642 ms** | 2 138,688 ms | **7,37 %** | reproductible |
| round-trip client | 1 389,069 ms | 2 667,739 ms | 3,81 % | reproductible |
| SYNE `decide` | 36,858 ms | — | 4,86 % | reproductible |
| SYNE `apply` | 94,011 ms | — | 7,68 % | reproductible |

Empreinte des trois runs : **`cc012044c081b15d`**, identique 3/3.

### Résultats — G1 à 1 000 agents × 8 ticks (rapporté séparément, hors porte)

Tick total hôte **394,438 ms** (médiane, p95 4 112,276 ms) contre un budget de **250 ms** :
**dépassement de 57,8 %** du budget (erreur-type 1,45 %, donc le dépassement n'est pas du bruit).
Perception **185,453 ms** contre un budget de 35 ms (**+429,9 %** du budget) ; pathfinding
3,244 ms pour un budget de 90 ms (sous le budget) ; écritures 3,232 ms ; macros 33,287 ms.
Empreinte **`276b0534a390b724`**, identique 3/3.

### Conclusion REV-05 : **non satisfait au sens de la reproductibilité, mesure produite**

- La **mesure demandée existe** : 100 et 500 agents, warm-up, trois runs, médiane/p95/variance,
  provenance, empreintes. G1 à 1 000 est rapporté séparément.
- Le **critère de reproductibilité du harnais échoue** : erreur-type de 14,07 % sur le pathfinding à
  100 agents, au-dessus du seuil de 10 % que PRISM-106 s'est fixé. Le harnais conclut lui-même
  « relevé publié mais non acceptable ».
- Donc : **non concluant sur le pathfinding et sur les phases SYNE à 100 agents** ; concluant sur le
  tick total (4,05 %), la perception (5,79 %), les écritures, et sur l'ensemble du scénario 500
  agents (7,37 % au pire).
- Aucun seuil de ticks/s n'est promis ni utilisé : le budget du projet (50 ms/tick à 100 agents) se
  lit sur le tick total hôte, et il est **tenu** en médiane (31,196 ms, −37,6 % du budget) sur cette
  machine. À 1 000 agents, le budget de tick total est **dépassé** (394,438 ms pour 250 ms), et
  c'est rapporté séparément : G1 n'est pas une porte de cette revue.

### Anomalie constatée (à traiter en ticket, pas cette nuit)

Le scénario **500 agents est plus lent (961,6 ms) que le scénario 1 000 agents (394,4 ms)**. Les
deux scénarios ne sont pas comparables terme à terme (le plan d'incarnation distribue les agents
différemment selon la population, et la perception dépend de la densité locale, pas du nombre), mais
l'inversion est suffisamment nette pour ne pas être passée sous silence. **Constat, chiffré,
non expliqué** : ticket de diagnostic à ouvrir. Je n'ai rien corrigé.

### Anomalie de provenance (défaut du harnais) — **réparée le 12 décembre 2026**

Le relevé publié ci-dessus a été produit avec `--content-hash 603EBB241CDED427…B16EE9E1` passé à la
main, parce que le harnais portait en dur un hash **périmé** (`4001351F…`) et échouait par défaut en
`409 content_hash_mismatch`. C'était un défaut de provenance, pas de mesure.

**Réparation** (script de mesure uniquement, aucun code de PRISM, de SYNE ni de simulation) : le
harnais lit désormais le hash **à la source canonique**, celle que le code et les tests lisent déjà —
`prism-host --content-hash <dir>`, qui compile le pack avec `ContentPackCompiler` et imprime
`Pack.ContentHash`, exactement la valeur que l'hôte compare dans `/control/prepare`. Aucune valeur en
double dans le script. Une valeur explicite reste acceptée pour rejouer un relevé historique, et le
JSON publie `contentHashSource` pour dire laquelle des deux voies a servi. Si la lecture échoue
(dossier absent, binaire absent, compilation refusée, sortie sans hash), le harnais **s'arrête** avec
un message explicite : aucune valeur par défaut.

**Preuve** : exécution par défaut, sans `--content-hash`, 100 agents × 25 ticks, 3 runs + 1 chauffe,
graine 7, `--no-build` — relevé
`docs/prism/benchmarks/B9-provenance-check-2026-12-12-v1.json`, `contentHashSource` =
`prism-host --content-hash (pack compile a la demande)`, `contentHash` `603EBB24…B16EE9E1`.
Empreinte **`a9bfc78c7f13a6dd` sur 3/3 runs, identique au relevé B9 publié**. Le relevé B9 n'a pas été
réécrit.

Ce run de contrôle porte la variance de la machine au moment où il tourne (macros 12,97 %,
erreur-type max 13,0 %) : le harnais l'a donc déclaré « relevé publié mais non acceptable », comme il
doit. Il prouve la **provenance** et l'**égalité d'empreinte**, pas un niveau de performance — c'est
le relevé complet du jour qui porte les chiffres.

## 2. REV-07 — déterminisme local du couplage

### Demande

« Même build, machine, seed, configuration et état initial produisent des empreintes identiques ;
campagnes Windows prioritaires et Linux supportées ; aucune égalité bit-à-bit intermachine exigée,
mais toute divergence est attribuée au premier tick/champ et archivée. »

### Mesure

Trois familles de runs identiques, même build, même machine :

| Profil | Exécutions | Empreinte | Divergence |
| :-- | --: | :-- | :-- |
| 100 agents × 25 ticks (harnais, 3 runs de mesure + 1 chauffe) | 4 | `a9bfc78c7f13a6dd` | aucune |
| 500 agents × 10 ticks (harnais) | 4 | `cc012044c081b15d` | aucune |
| 1 000 agents × 8 ticks (harnais) | 4 | `276b0534a390b724` | aucune |
| 100 agents × 500 ticks, `full.json` (runs de la revue, 11 décembre) | 4 | `a9726c172c197cf7` | aucune |
| 20 agents × 30 ticks, `full.json` (REV-44) | 3 | `06dea8b34ece425e` | aucune |
| 20 agents × 40 ticks, `full.json` (REV-46/47) | 3 | `8f093e3e202fc937` | aucune |

### Conclusion REV-07 : **satisfait pour la plateforme mesurée (Windows)**

- Même build, machine, graine, configuration et état initial → **empreintes identiques, 4/4 et 3/3
  sur six profils distincts**.
- **Aucune divergence à attribuer** : il n'y a rien à archiver, et c'est le résultat attendu.
- Linux reste **non mesuré** : je n'ai pas d'hôte Linux cette nuit, et la revue n'exige aucune
  égalité intermachine comme porte. À mesurer lors d'une campagne Linux ; le point reste ouvert pour
  cette plateforme uniquement.

## 3. REV-09 — réconcilier métriques, périmètres et rapports de performance

### Demande

« Écart entre round-trip R3 et B9 expliqué par mesures instrumentées comparables ; budgets attachés
au bon périmètre ; les rapports historiques sont conservés comme tels et la baseline courante nomme
son protocole ; les mesures avec variance trop élevée sont qualifiées non concluantes. »

### Ce que disent les rapports historiques (conservés tels quels)

- **R3** (`docs/prism/G5-R3-REPORT.md`, §« Note de vérification ») : aller-retour hôte **8,4 ms**,
  signalé par ses auteurs comme non rapproché du banc B9 ; coût propre à SYNE **30,5 ms/tick** ;
  run de production **157,7 ms/tick**.
- **B9** (14 et 15 novembre, cité dans `docs/governance/LIVEX-CURRENT-STATUS.md` et
  `PRISM-CHECKUP-2026-11-15.md`) : ≈ **357 ms** à 100 agents le 14, **431,5 ms** à 100 agents le 15.
  Erreur-type publiée : total 5,15 %, ApplyWrites 5,49 %, perception 14,78 % **déclarée non
  concluante**. Les JSON de ces relevés ne sont **pas présents** dans `docs/prism/benchmarks/` au
  moment de cette mesure : seuls les chiffres publiés dans les rapports restent disponibles.

### Mesure comparable du jour (même machine, même graine, 100 agents)

| Périmètre mesuré aujourd'hui | Médiane | Ce que c'est |
| :-- | --: | :-- |
| SYNE `decide` (client) | **8,993 ms** | décision des 100 agents, hors réseau |
| tick hôte total (serveur) | **31,196 ms** | le tick PRISM complet, mesuré côté hôte |
| round-trip client | **48,206 ms** | ce que le client attend pour un tick (commit + réponse) |

### Réconciliation

1. **Les trois chiffres historiques ne mesurent pas la même chose.** 8,4 ms (R3) est du même ordre
   que la **décision SYNE seule** mesurée aujourd'hui (8,993 ms) — pas le tick hôte (31,196 ms) ni
   l'aller-retour (48,206 ms). L'étiquette « aller-retour hôte » de R3 est donc **très
   probablement une erreur de périmètre** : le chiffre correspond à la phase de décision côté
   client. C'est une hypothèse étayée par une mesure comparable, pas une certitude : les auteurs de
   R3 doivent la confirmer.
2. **Les 357 / 431,5 ms de B9 sont un tick hôte complet sous charge de bots**, avant les
   optimisations du 10 novembre (620 → 84 ms à 100 agents immobiles). Aujourd'hui, le même périmètre
   (tick hôte complet) vaut **31,196 ms** en médiane sur la même machine. L'écart est donc expliqué
   par le périmètre (aller-retour vs tick hôte), la charge (bots B9 vs commandes de production
   couplées) et la date (optimisations livrées).
3. **Budgets attachés au bon périmètre** : le budget de 50 ms/tick à 100 agents se lit sur le
   **tick total hôte** (31,196 ms → tenu, 4,05 % d'erreur-type) ; le budget de 35 ms de perception à
   1 000 agents se lit sur la **phase perception** de l'hôte (185,453 ms → dépassé) ; le budget de
   pathfinding 90 ms à 1 000 agents est tenu (3,244 ms). Aucun budget n'est appliqué au round-trip ni
   au `decide` de SYNE, qui n'en ont pas.
4. **Variance trop élevée = non concluant** : appliqué tel quel. À 100 agents, pathfinding (14,07 %)
   et les deux phases SYNE (38,61 % et 19,73 %) sont déclarés **non concluants en relatif** ; la
   perception de B9 du 15 novembre reste non concluante comme ses auteurs l'avaient écrit. Les phases
   sous 10 % sont concluantes.
   **Le pathfinding n'est pas un risque pour autant** (lecture demandée par le propriétaire le
   12 décembre 2026) : 0,268 ms de médiane contre un budget de 50 ms sur le tick total, soit 0,5 % du
   budget. La métrique de ce poste reste la **médiane** — le p95 ne sert pas à sauver un poste ; on
   écrit que la phase est **concluante en absolu** et **non concluante en relatif**, parce que la
   variance d'une valeur aussi petite est du bruit d'horloge, inexploitable en pourcentage. La
   conclusion utile se lit ainsi : le poste existe, il est mesuré, il ne pèse pas.
5. **La baseline courante nomme son protocole** : le JSON du jour porte le schéma
   `livex.prism.coupled-tick-benchmark.v1`, la graine, l'empreinte de contenu, la liste des
   productions, le nombre de runs et de chauffes, les ticks exclus, la définition de la variance et
   la métrique de reproductibilité. Un relevé postérieur peut être comparé sans deviner son
   protocole.

### Conclusion REV-09 : **partiellement satisfait**

- Périmètres nommés et mesurés le même jour : **fait**.
- Budgets attachés au bon périmètre : **fait**.
- Mesures à variance trop élevée qualifiées non concluantes : **fait**.
- Rapports historiques conservés : **fait** (aucun chiffre historique réécrit).
- **Reste ouvert** : la confirmation par les auteurs de R3 que les 8,4 ms sont la décision SYNE et
  non l'aller-retour. Tant que ce n'est pas confirmé, l'écart est **expliqué par hypothèse étayée**,
  pas clos.

## 4. Décisions prises cette nuit, et questions qui appartiennent au propriétaire

Décisions :

1. **Un seul harnais** : PRISM-106, réutilisé tel quel, sans écrire de harnais parallèle.
2. Paramètres **repris** de la revue et non inventés : graine 7, pack `minimal`, `contentHash` du
   jour, 3 runs, 1 chauffe, ticks exclus comme le protocole le prescrit. Le `contentHash` a dû être
   passé à la main parce que le défaut du harnais est périmé — c'est constaté, pas choisi.
3. **Aucune correction de code** : les deux anomalies (500 plus lent que 1 000 ; `contentHash`
   périmé dans le harnais) sont décrites et chiffrées, renvoyées à des tickets.
4. Le JSON du relevé est **commité** (`docs/prism/benchmarks/`), comme la convention PRISM-106 le
   prévoit : c'est la preuve de la mesure, avec sa provenance.
5. **Provenance réparée plutôt que documentée** : le harnais lit le `contentHash` à la source
   canonique (`prism-host --content-hash`), pas dans une constante. Un relevé par défaut est
   désormais reproductible par un tiers, sans retouche.
6. **L'anomalie 500 / 1 000 devient le ticket REV-57** (diagnostic seulement, aucune correction) :
   un scénario plus petit deux fois plus lent est un signal, pas un artefact de présentation.
7. **Le relevé B9 publié n'est pas réécrit** : le run de contrôle est un fichier séparé, daté, et
   nommé pour ce qu'il prouve. La valeur du jour n'a pas changé (`603EBB24…`), donc aucune note de
   changement de valeur n'était nécessaire ; la note de provenance est celle du champ
   `contentHashSource`.
8. **Métrique du pathfinding à 100 agents : la médiane reste la métrique.** Pas de passage au p95.
   Le poste est concluant en absolu, non concluant en relatif.

Réponses du propriétaire (12 décembre 2026), consignées ici et dans le backlog :

1. **Anomalie 500 / 1 000** : ticket de diagnostic, avec les chiffres et les deux hypothèses (plans
   d'incarnation différents, perception dépendante de la densité locale). Pas de note « scénarios non
   comparables ». Ticket seulement → **REV-57**.
2. **R3** : la question est posée **par le propriétaire**, pas par la revue. Consigne exacte :
   « les 8,4 ms de R3 désignent-ils la décision SYNE seule ? » Jusqu'à la réponse, REV-09 reste
   **partiellement satisfait**.
3. **Linux** : **hors périmètre de cette revue**. REV-07 est satisfait sur Windows avec des empreintes
   identiques ; la portée Linux va dans le ticket de mesure, pas dans la clôture.
4. **Pathfinding** : médiane conservée ; concluant en absolu (0,268 ms, négligeable devant 50 ms),
   non concluant en relatif (bruit d'horloge sur une valeur aussi petite).

Questions qui restent ouvertes, pour le propriétaire :

1. **R3** : « les 8,4 ms désignent-ils la décision SYNE seule ? » — à poser aux auteurs de R3.
2. **REV-57** : après diagnostic, la cause de l'inversion 500 / 1 000 est-elle un défaut à corriger
   ou un plan d'incarnation à documenter ?
3. **Linux** : quelle campagne, et dans quel ticket de mesure, porte la portée Linux de REV-07 ?
