# VISION.md

**Composant** : LIVEX (général)
**Statut** : [DOCUMENT DE CADRAGE]
**Dernière mise à jour** : 4 novembre 2026
**Dépend de** : —
**Source Monographie** : Partie 1 (Préface & Fondements), Partie 2 (Présentation du Projet)

---

> **Document de cadrage.** Ce texte dit la direction du projet : son idée, ses objectifs
> et la vision à venir. Il a le droit d'affirmer un cap et de parler au futur. Il ne
> rapporte pas de résultat : les faits, les versions et les chiffres sont dans le
> [`README.md`](../../README.md) et le [statut transversal](../governance/LIVEX-CURRENT-STATUS.md).

## 1. Ce qu'est LIVEX

LIVEX — **Living Intelligent Virtual Ecosystem eXperience** — est une plateforme de simulation multi-agents à émergence, persistante, observable et rejouable, construite sur trois modules complémentaires :

| Module | Nom complet | Rôle |
| :-- | :-- | :-- |
| **SYNE** | Systems & Emergent Network Engine | Moteur autonome V1 ; en couplage V2, cognition et décisions des agents |
| **ECHOS** | Emergent Cognition & Holistic Observation System | Système d'observation, d'analyse et de pilotage |
| **PRISM** | Perceptual Rendering & Interactive Simulation Module | En V1, rendu Unreal (retiré le 12 décembre 2026) ; en V2, monde physique .NET headless livré (P2–P11), viewer livré le 15 novembre 2026 |

LIVEX propose une **troisième voie** entre deux extrêmes :
- scripter des comportements prédéfinis, ou
- déléguer la cognition à un réseau de neurones.

À la place, le projet construit un moteur où des entités autonomes — dotées de besoins, de mémoire, de croyances et de capacités d'action — interagissent dans un environnement persistant et partiellement observable. Les structures collectives (regroupements, flux d'échange, spécialisations, conflits) **ne sont pas programmées : elles émergent** (Monographie §1.1).

### Portée de l'émergence étudiée

LIVEX cible l'**émergence collective dite faible** : des motifs observables à l'échelle d'un groupe apparaissent à partir d'interactions locales et de règles explicites, sans qu'un scénario prescrive leur forme collective. Les causes doivent rester traçables dans le modèle et les observations ; le terme ne signifie ni conscience ni autonomie mystérieuse.

L'apprentissage ou l'amélioration d'un agent pris individuellement n'est pas l'objet de recherche de LIVEX. Les croyances, la mémoire ou une maîtrise peuvent évoluer selon des mécanismes explicitement définis ; une telle évolution d'état individuel n'est pas en soi une émergence collective.

## 2. Le problème adressé

Les simulations multi-agents classiques sont soit **émergentes mais imprécises** (simulations à base de règles simples), soit **précises mais scriptées** (déterminées par avance). LIVEX cherche une voie intermédiaire : un terrain d'expérimentation où la complexité sociale et cognitive émerge de mécanismes explicites, reproductibles et observables (Monographie §1.2).

Trois exigences dominantes structurent le projet :

1. **Déterminisme** : deux exécutions identiques produisent exactement la même trajectoire (reproductibilité bit-à-bit).
2. **Observabilité** : rien de ce qui se passe dans le monde n'est opaque ; tout est traçable (perceptions, décisions, actions, communications).
3. **Indépendance du rendu** : la vérité du monde appartient au moteur ; la visualisation n'est jamais la source de vérité.

## 3. Les piliers de conception

1. **Autonomie des entités** — le moteur fournit des structures (état, besoins, perception, mémoire, croyances), jamais de script de conduite (Monographie §1.4).
2. **À la source de la cognition** — architecture BDI (croyances, désirs, intentions) pour chaque entité.
3. **Observabilité partielle** — une entité ne connaît qu'une partie du monde ; l'information imparfaite est un moteur de diversité comportementale, d'erreur et d'exploration.
4. **Émergence collective par contraintes** — mémoire dégradée, communication non confidentielle, énergie comme monnaie d'action : les motifs de groupe naissent des contraintes et interactions locales, pas d'un scénario collectif. L'apprentissage individuel n'est pas la cible.
5. **Déterminisme scientifique** — grâce à un PRNG reproductible (xoshiro256\*\*) et une persistance de l'état complet, LIVEX fournit un dispositif d'expérimentation ; il ne prouve pas l'émergence.
6. **Séparation versionnée** — en V1, SYNE porte le monde et PRISM le représente ; dans le couplage V2, PRISM porte l'état physique et SYNE la cognition. Le rendu reste indépendant de l'avancement du monde.

**LIVEX** (*Living Intelligent Virtual Ecosystem eXperience*) réunit SYNE,
ECHOS, PRISM et le Launcher. **PRISM V1** était le projet Unreal de la release
1.0.0 ; il intégrait **PRISM-LDK** (*LIVEX Development Kit*), le plugin qui
exposait les contrats SYNE à Blueprint. Cet ensemble a été **retiré le
12 décembre 2026**. **PRISM V2** est une simulation .NET
headless distincte. Son host détient le monde physique ; SYNE conserve la
cognition et reçoit les observations PRISM. La boucle couplée est reproductible
(R2, 5 000 ticks) et l'extraction du monde SYNE est achevée. Le viewer V2 est
facultatif et son lancement live reste à raccorder.

Le module `syne-mock`, un serveur Node.js de développement pour les contrats V1,
a été retiré le 12 décembre 2026. Les campagnes PRISM V2 utilisent `Prism.Bots`,
et la validation de couplage utilise SYNE réel.

## 4. L'ambition scientifique et culturelle

LIVEX est à la fois :
- un **outil scientifique** : comparer des trajectoires contrôlées, tester l'effet d'un paramètre, reconstruire des chaînes causales ;
- une **œuvre contemplative** : observer un monde qui vit, qui se groupe, qui échange, qui meurt ;
- une **plateforme d'expérimentation philosophique** : qu'est-ce qui rend un système « vivant » ou « intelligent » ? (Monographie §2.1, §2.9).

**Avertissement méthodologique** (Monographie §2.1.2, §4.4.1) : LIVEX ne prétend pas démontrer l'existence d'une intelligence ou d'une société. Un indice d'émergence est une **mesure particulière**, jamais une preuve.

## 5. La direction

Le prototype a montré que les principes tiennent : un moteur déterministe, des composants séparés, des comportements non scriptés qu'on observe. Ce précédent ne prouve rien à lui seul ; il autorise la suite.

La suite du projet **vise** trois choses :

- **rendre la pile installable et pilotable** : un utilisateur installe, lance une session, observe un monde, sans reconstruire l'environnement ;
- **rendre les campagnes rejouables** : une campagne se partage, se rejoue et se compare ;
- **rendre les expériences exécutables** : les protocoles publiés deviennent des expériences qu'on peut lancer et publier, y compris quand le résultat est nul.

La vision long terme est décrite dans `../governance/ROADMAP.md` ; le vocabulaire est fixé dans `GLOSSARY.md`. L'état réel, lui, se lit dans le [statut transversal](../governance/LIVEX-CURRENT-STATUS.md).

## 6. Contraintes assumées

LIVEX assume ses limites (détaillées dans la Monographie, Partie 8 et dans la documentation de chaque composant) :
- pas de simulation physique morphologique réaliste (entités logiques, pouvant se chevaucher) ;
- pas d'IA d'apprentissage — la cognition reste explicite et inspectable ;
- pas d'objectif de « jeu » ou de « réalisme graphique » avant la maturité.

---

## Points restés ouverts dans ce document
- Aucun — vision stabilisée. Les nuances de ce que LIVEX prétend démontrer (indice d'émergence) restent un sujet de discussion scientifique permanent, mais le cadrage méthodologique est ferme.
