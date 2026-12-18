# E2 — Commerce

**Statut** : profil et protocole préparés. **Tentative comportementale courte effectuée : offre et règlement `Echanger` non produits, blocage consigné (REV-147, 18 décembre 2026).** **Fixtures, seuils numériques, campagne et mesures : à faire.**

**Aucun run exécuté** : aucune mesure scientifique et aucune campagne n'ont eu lieu pour ce protocole ; les tests de préparation sont dans SYNE (REV-146, REV-147).

> **Mesure non réalisable en V2** — données absentes côté ECHOS — reportée en V3.

**Références** : REV-15, R1, R5, REV-08. **Phase** : préparation (phase 1); exécution réservée à la phase 2.

## 1. Hypothèse

Des agents dotés des mêmes règles, placés dans un monde où deux zones offrent des ressources
complémentaires, peuvent échanger spontanément et entretenir un flux mutuel **sans monnaie, sans
valeur d'échange programmée et sans règle « faire du commerce »**. Le mécanisme générique attendu
est celui déjà implémenté : les agents formulent une offre ciblée à partir de leur surplus et de
leur besoin le plus urgent, l'acceptation dépend de l'utilité propre du destinataire, puis le
règlement physique est appliqué par PRISM.

**Hypothèse nulle** : le flux observé n'est pas supérieur à celui du bras sans communication, ou
les échanges ne sont pas spatialement liés à la complémentarité des zones (ils seraient alors
produits par une autre cause, par exemple un brassage aléatoire).

## 2. Variables

| Variable | Bras expérimental | Bras de contrôle/ablation |
| :-- | :-- | :-- |
| Monde | Deux zones à ressources complémentaires (ouest : bois et nourriture; est : pierre, fer, charbon) | Même monde |
| Communication | `maxSendsPerTick = 2`, `maxReceivesPerTick = 2` | Émission et réception à zéro (`e2-trade-no-communication.json`) |
| Groupes | Actifs | Actifs |
| Monnaie / valeur d'échange | Aucune règle, aucun champ | Aucune |

**Pile complète (REV-146, 18 décembre 2026)** : la surcouche E2 active explicitement
`agents.actions.plans.enabled = true` et `agents.actions.inventory.enabled = true` (REV-51),
exigés par `TryCreateTradeOffer`, et `world.shuffleSpawnAssignment = true` (permutation des
places d'apparition tirée de la graine de campagne). Toutes les autres capacités de la référence
restent actives (`CoPresenceTrust`, `Commitment`, `Knowledge`, `Planner`, `Production`,
`Salience`, `Season`, `Territory`, `communication.relayEnabled`). Seule l'ablation sans
communication coupe une capacité : relais, envoi et réception à zéro.

Variables dépendantes : offres formulées, offres acceptées, échanges réglés, volume et sens des
flux, dépendance mutuelle, spécialisation par zone. Les agents ne reçoivent aucune consigne de
spécialisation : celle-ci doit venir de l'expérience (ressources rencontrées) et des traits.

## 3. Profils et versions

- Surcouche SYNE : `configs/simulation/experiments/e2-trade-specialized.json`.
- Ablation : `configs/simulation/experiments/e2-trade-no-communication.json`.
- Pack PRISM : `livex_e2_trade` version `0.1.0`, dossier `prism/content/e2-trade-specialized/`.
- `contentHash` mesuré le 10 décembre 2026 (recalage REV-39) :
  `CD592B43791F0BFE0404BF4CE04117883FB478425B531EC3003E742292CB36E8`.
  Les valeurs publiées avant le 10 décembre 2026 sont périmées : elles datent d'avant le recalage
  REV-39 et ne doivent plus être citées.
  Toute modification du pack change ce hash et exige de re-préenregistrer le protocole.
- Horizon : **50 000 ticks**, cinq graines : `4201, 4202, 4203, 4204, 4205` (stratégie `derived`,
  `baseSeed = 4201`, `runCount = 5`).
- Agents : **100** pour la campagne de découverte; une passe à **500** est prévue uniquement comme
  contrôle de charge, pas comme extension automatique du résultat.
- Monde : graine PRISM fixe par campagne (`seedStrategy = fixed`), par exemple `seed = 1201`.

## 4. Métriques et règle de décision

Sources : flux SYNE (`decision_made`, `message_sent`, `message_received`, `action_completed`),
flux PRISM (`action_completed` de kind `Echanger`, `entity_snapshot`), analyse ECHOS archivée dans
le paquet. Les noms de champs exacts doivent être confirmés par un run technique court (à faire).

| Métrique | Définition | Unité |
| :-- | :-- | :-- |
| `offers_made` | Messages d'offre d'échange émis par tick, agrégés par run | offres / run |
| `offers_accepted` | Offres acceptées par le destinataire | offres / run |
| `settlements` | Règlements `Echanger` terminés côté PRISM | échanges / run |
| `trade_volume` | Nombre total d'objets transférés par item | objets / run |
| `trade_flow_west_east` | Objets transférés d'ouest en est, et inversement | objets / run |
| `mutual_dependency` | Part des agents dont un besoin déclenché a été satisfait par un échange reçu | proportion |
| `zone_specialization` | Part des inventaires d'une zone composée des items de cette zone | proportion |
| `exchange_per_agent` | Échanges réglés divisés par le nombre d'agents vivants moyens | échanges / agent |

**Règle de décision (à préenregistrer)** : un run est positif si `settlements > 0`, si
`mutual_dependency` et `zone_specialization` atteignent leurs seuils, et si les échanges sont
concentrés entre zones complémentaires, selon des seuils **figés avant le premier run**. Ces
valeurs sont *à faire* : elles seront mesurées sur le bras de contrôle puis consignées dans le
fichier de préenregistrement; elles ne peuvent plus changer après observation. L'expérience est
positive si au moins une des cinq graines satisfait la règle. Aucun indice composite ECHOS n'est
utilisé seul.

## 5. Contrôles et ablations

1. **Ablation communication** : mêmes monde et profil, émission et réception à zéro. Sans canal,
   aucune offre ne peut être formulée : `settlements` doit rester à zéro. C'est le contrôle qui
   vérifie que le commerce observé dépend du mécanisme social et non d'un artefact.
2. **Contrôle de symétrie** (à faire) : un monde où les deux zones offrent les mêmes ressources
   doit faire chuter ou disparaître le flux directionnel. Il exige un pack de contrôle dédié.
3. **Contrôle de conservation** : l'audit de conservation PRISM doit rester vert sur chaque run;
   un échange ne crée ni ne détruit de matière.
4. **Contrôle d'absence de monnaie** : vérifier dans le pack et la surcouche qu'aucun item,
   recette ou champ ne code une monnaie ou une valeur d'échange.

## 6. Exclusions

Sont exclus du calcul : les ticks précédant le premier agent vivant, les runs dont l'empreinte
initiale diffère du profil gelé, les runs ayant subi une reprise non validée, et les observations
ECHOS en échec d'ingestion. Un run invalide est rapporté comme tel, jamais corrigé a posteriori.

## 7. Lancement (préparé, non exécuté)

```json
{
  "schema": 1,
  "id": "e2-commerce",
  "title": "E2 — Commerce",
  "profile": "analyse",
  "simulation": "reference",
  "runCount": 5,
  "ticks": 50000,
  "ticksPerSecond": 1000,
  "agentCount": 100,
  "seedStrategy": "derived",
  "baseSeed": 4201,
  "failurePolicy": "continue",
  "world": {
    "contentHash": "CD592B43791F0BFE0404BF4CE04117883FB478425B531EC3003E742292CB36E8",
    "seed": 1201,
    "seedStrategy": "fixed",
    "packId": "livex_e2_trade",
    "packVersion": "0.1.0"
  },
  "config": {
    "agents": {
      "actions": {
        "plans": { "enabled": true },
        "inventory": { "enabled": true }
      }
    },
    "communication": { "maxSendsPerTick": 2, "maxReceivesPerTick": 2 },
    "groups": { "enabled": true },
    "world": { "shuffleSpawnAssignment": true }
  }
}
```

L'ablation reprend la même définition avec `config.communication.maxSendsPerTick = 0`,
`config.communication.maxReceivesPerTick = 0`, `config.communication.relayEnabled = false` ;
`plans`, `inventory` et `world.shuffleSpawnAssignment` restent actifs.

## 8. Données et exports

Par run : `experiment.json`, `config.resolved.json`, `run.json`, `provenance.json`,
`stream.jsonl` SYNE, `data/prism/prism-read.jsonl` et son résumé, checkpoint PRISM de fin de run,
rapport ECHOS et fichiers agrégés. Le paquet `.livexp` scellé est l'unité d'archive.

## 9. Rejeu

Rejouer une graine positive sur la **même machine, même build, même profil, même seed et même
`contentHash`**. Comparer tick, commandes, événements, état cognitif et empreintes PRISM/SYNE au
run d'origine. Une divergence est attribuée au premier tick/champ divergent et archivée; aucune
généralisation avant confirmation indépendante.

## 10. À faire avant exécution

- [x] Activer explicitement `agents.actions.plans` et `agents.actions.inventory` dans les deux
      surcouches E2 (REV-51) et l'option de permutation `world.shuffleSpawnAssignment`.
      **Fait le 18 décembre 2026 (REV-146)** : test de configuration vert.
- [ ] Preuve comportementale d'une offre suivie d'un règlement `Echanger`.
      **Tentée le 18 décembre 2026 (REV-147)** : la chaîne n'apparaît pas ; constat chiffré au §11.
      Aucun code nouveau n'a été ajouté.
- [ ] Tests et fixtures synthétiques des compteurs d'offres, d'acceptations et de règlements.
- [ ] Confirmation des champs de métriques sur un run technique court.
- [ ] Seuils numériques de la règle de décision, figés dans un fichier de préenregistrement.
- [ ] Pack de contrôle à monde symétrique.
- [ ] Vérification du calcul de spécialisation et de dépendance mutuelle par ECHOS.
- [ ] Campagne et mesures (phase 2, autre agent).

## 11. Constat du 18 décembre 2026 (REV-147) : la chaîne offre → règlement n'apparaît pas

Tentative comportementale courte, sans nouveau code : surcouche E2 fusionnée sur la référence,
`StepCoupled` sur 1 000 ticks, deux agents neutres à 4 blocs (l'un dans le rayon de co-présence de
l'autre), observation mutuelle `entity` rafraîchie chaque tick, inventaires observés rafraîchis
chaque tick (agent 1 : 2 `water_bucket` ; agent 2 : 2 `flatbread`), profils d'échange du pack
(`water_bucket` satisfait la soif, `flatbread` satisfait la faim) ; incompréhension forcée à 0
pour le test. Aucun run PRISM couplé, aucune campagne.

Résultats mesurés :

- Faim déclenchée au tick 100, faim critique (> 85) au tick 171.
- Confiance maximale : 0,55 de 1 vers 2 et 0,60 de 2 vers 1 ; au-dessus de 0,5 seulement par
  fenêtres courtes autour des demandes d'aide (toutes les 120 ticks).
- Candidat `Trade` évalué 29 fois sur 1 984 décisions ; **0 fois meilleur** ; **0 offre créée**,
  **0 règlement** (`PendingExchangeSettlements` vide).
- Trace de délibération, tick 179, agent 1 : `SeekWater = 80,65`, `SeekFood = 63,74`,
  `Trade = 45,60` (deux candidats `Trade`, un par besoin actif) ; l'agent choisit `SeekWater`.
  Le meilleur score observé pour `Trade` est 45,602 quand le choix retenu atteint 80,651.

Ce qui bloque, précisément :

1. **L'arbitrage d'utilité** : `Trade` a un bénéfice `max(faim, soif) × 0,54`, un modificateur de
   personnalité neutre (1,0) et aucune urgence (`BodyNeeds.Drive(Trade) = 0`). En face,
   `SeekFood`/`SeekWater` ont `besoin × 0,60`, un modificateur `0,5 + greed` (1,5 pour le trait
   neutre, minimum 1,0 sur la plage par défaut 0,5–1,5) et l'urgence du besoin (jusqu'à +30 en
   état critique). `Trade` perd donc systématiquement face à la recherche du même besoin ; le
   candidat existe mais n'est jamais retenu, donc `TryCreateTradeOffer` n'est jamais appelé par la
   boucle couplée.
2. **La confiance** : le seuil strict `> 0,5` de `PlanLibrary.HasTrustedPeer` et de
   `TryCreateTradeOffer` n'est franchi que brièvement autour des demandes d'aide ; la co-présence
   plafonne à 0,5 exactement. Même sans ce point, le point 1 suffit : les mesures montrent `Trade`
   présent et perdant.

Ce qui fonctionne déjà, vérifié par les tests existants : `ExchangeNegotiationTests` produit une
offre puis un règlement quand une décision `Trade` est fabriquée et fournie à `TryCreateTradeOffer`,
et `PrismExchangeCommandMapperTests` traduit un règlement en commande `Echanger`. Le maillon
manquant est la **sélection du désir `Trade`** face aux désirs de besoin, pas la négociation ni le
règlement. Aucun changement de seuil ni de règle n'a été décidé ici (hors périmètre).
