# Chapitre 7. PRISM : simuler le monde, puis le représenter

> **Édition datée du 4 novembre 2026.** Ce livre est figé par édition : il décrit le projet
> à cette date. La documentation du dépôt fait foi pour l'état courant. La prochaine édition
> est prévue à la livraison de la V2. Les corrections de l'édition en cours passent par
> [`../REGISTRE-EDITION-2.md`](../REGISTRE-EDITION-2.md).

PRISM a changé de fonction entre les deux versions de LIVEX. En V1, PRISM est
un projet Unreal et son plugin PRISM-LDK reçoit les données du moteur SYNE pour
les représenter. En V2, PRISM désigne une simulation .NET headless qui porte
l'état physique du monde : terrain, matière, temps, déplacement, actions et
structures. Cette transformation déplace une frontière fondamentale. La
scène ne porte plus le monde ; le monde simulé existe sans scène.

Ce chapitre décrit PRISM V2 tel qu'il est implémenté au 15 novembre 2026. Il
distingue la base fonctionnelle, le couplage actuel avec SYNE et les preuves
encore attendues. Les anciens chapitres Unreal sont conservés comme description
historique de PRISM V1 et sont balisés comme tels.

## Comment lire ce chapitre

1. [PRISM V2 : le monde et sa simulation](05-prism-v2.md)
2. [Le plugin PRISM-LDK de V1](02-plugin-ldk.md), repère historique
3. [L'échelle et le transport Unreal de V1](03-echelle-cadence-et-transport.md), repère historique
4. [Le flux et le rendu Unreal de V1](04-flux-de-donnees-et-rendu.md), repère historique

## La frontière V2

```mermaid
flowchart LR
    S["SYNE : cognition"] -->|"commandes par tick"| P["PRISM : monde physique autoritaire"]
    P -->|"observations et événements"| S
    P -->|"flux de lecture"| E["ECHOS : stockage et analyse"]
    P -->|"flux de lecture"| V["Viewer : rendu facultatif"]
```

SYNE reste l'horloge maîtresse et décide des actes cognitifs. PRISM applique les
commandes au monde, avance ses systèmes et renvoie ce que l'agent peut
observer. ECHOS et le viewer lisent les sorties de PRISM ; ils ne décident pas
à sa place. Le viewer V2 est optionnel : livré en P11, il consomme le flux de lecture en
direct et porte le plan de contrôle (Play/Pause/Stop/Quit relayés à l'hôte).

## Ce qui est et ce qui n'est pas établi

> **Instantané daté du 4 novembre 2026.** Les compteurs ci-dessous sont
> historiques ; au 15 novembre 2026, la suite PRISM compte **525/525** tests ; R2 et R3 sont
> franchies (G5). Voir le [statut transversal](../../governance/LIVEX-CURRENT-STATUS.md).

Le host, les actions physiques, la génération déterministe, les chaînes
d'outils et d'agriculture, les structures et les points de reprise ont des
tests fonctionnels. Le contrat SYNE↔PRISM `1.0.0` est gelé. Le relevé local du
4 novembre compte 403 tests PRISM réussis. La boucle couplée SYNE/PRISM et
l'application des observations aux croyances sont implémentées ; le transport
a été exercé sur 1 000 ticks.

Cela ne suffisait pas, au 4 novembre, à déclarer l'intégration complète. Depuis,
le run R2 couplé de 5 000 ticks est reproductible sur trois hôtes et la reprise
commune est bit-identique ; R3 (100 agents × 5 000 ticks) est également produite
et reproductible. Le viewer est livré (P11, 15 novembre 2026 : modes
client/embarqué/rejeu, atlas, entités live, inspecteur et sept calques,
interventions journalisées). G2 est franchie le 29 novembre 2026 (empreinte de
monde `WorldGenVersion 2` épinglée sur trois graines, rapport daté
[`G2-REPORT.md`](../../prism/G2-REPORT.md), identité Windows/Linux rejouée par
la CI). Restent les mesures de rendu (B8) et la validation graphique Linux. ECHOS ingère
désormais le flux PRISM en production (`POST /ingest/prism`, analyse et
métriques) et les cinq chaînes sont jouées de bout en bout par des bots (G4). La performance mesurée
après optimisation est un résultat local, pas une porte de viabilité franchie.

Les résultats expérimentaux disponibles restent bornés : le contraste de
quête spatiale a été confirmé dans le protocole préenregistré ; le cycle
homéostatique social n'a pas été confirmé ; l'émergence générale n'est pas
établie. Un monde plus riche et des interactions fonctionnelles ne remplacent
pas les expériences de validation.
