#!/usr/bin/env python3
# SPDX-FileCopyrightText: 2026 Donovan Chartrain
# SPDX-License-Identifier: GPL-3.0-or-later
"""Contrôle des règles de source unique de la documentation LIVEX.

Chaque règle correspond à une décision écrite du projet. Le script ne juge pas
le style : il empêche qu'une même vérité soit recopiée dans deux pages.

Règles :
  counters      Un compteur de tests s'écrit dans CHIFFRES-CANONIQUES.md § 3.
  contract      Une version du contrat s'écrit dans CONTRAT-VERSIONS.md.
  gates         Un statut de porte s'écrit dans PORTES-G0-G8.md.
  fingerprints  Une empreinte de 16 hexadécimaux vit dans un test, ou dans la
                table datée de DETERMINISM.md.
  lien          Un lien Markdown relatif doit résoudre.
  path          Un chemin de code cité entre accents graves doit exister.
  renvoi        `LIVEX-STATUS.md` n'existe plus : le renvoi est `ARCHIVES.md`.

Une page peut reprendre une valeur dérivée à une condition : elle porte un
renvoi vers l'autorité. Sans renvoi, l'écart est signalé.

Deux niveaux :
  - **bloquant** : l'écart est dans une page d'entrée ou de référence
    (`README.md`, `docs/*.md`, `docs/governance/*.md`, `docs/*/README.md`).
  - **dette** : l'écart est ailleurs. Il est listé, mais ne bloque pas.

Hors périmètre : pages datées, rapports de porte, journaux de version, archives,
revues, livre de protocole ECHOS, site. Une ligne datée est un relevé
historique : ses chiffres restent ceux de sa date.

Usage :
    python scripts/check_docs.py
    python scripts/check_docs.py --root .
"""

from __future__ import annotations

import argparse
import os
import re
import sys

SKIP_DIRS = {
    ".git", "node_modules", "site", "docs/reviews", "docs/archive",
    "docs/archives", "docs/governance/realignment", "docs/monographie",
    "docs/prism/archive", "bin", "obj",
}
SKIP_FILES = {"docs/echos/ANALYSIS_FOUNDATIONS.md", "docs/ARCHIVES.md"}

# Une exemption est une dette assumée : elle tient en une phrase.
ALLOW = {
    "counters": {
        "docs/prism/ISSUES.md": "journal daté : relevés conservés, avec renvoi en tête de section",
    },
    "contract": {
        "docs/prism/API_CONTRACTS-2.0.0.md": "le document du contrat décrit ses propres versions",
        "docs/prism/API_CONTRACTS.md": "le document du contrat décrit ses propres versions",
        "docs/governance/CHIFFRES-CANONIQUES.md": "§ 2 recopie la version, avec sa source",
    },
    "gates": {
        "docs/governance/PORTES-G0-G8.md": "le registre lui-même",
        "docs/prism/ROADMAP.md": "§ 4 définit le contenu attendu des portes, pas leur statut",
        "docs/governance/IMPLEMENTATION-PLAN-2026-11-15.md": "plan daté du 15 novembre",
        "docs/governance/LIVEX-CURRENT-STATUS.md": "état daté transversal, renvoie au registre",
    },
    "fingerprints": {
        "docs/prism/DETERMINISM.md": "table datée : historique des empreintes et de leurs causes",
    },
}

DANGLING_OK = {
    "docs/MODIFIER-LE-CODE.md": {"distribution.json", "prism-artifacts.json", "world.json"},
}

NORMATIVE = re.compile(
    r"^(README\.md|docs/README\.md|docs/[A-Z0-9-]+\.md|docs/governance/[A-Za-z0-9-]+\.md|docs/[a-z]+/README\.md)$"
)
DATE_IN_NAME = re.compile(r"20\d\d-\d\d(-\d\d)?")
REPORT_NAME = re.compile(r"(REPORT|PROCEDURE|CHANGELOG)\.md$")
DATED_LINE = re.compile(
    r"\b(20\d\d-\d\d-\d\d|\d{1,2}\s+(janvier|février|mars|avril|mai|juin|juillet|août|septembre|octobre|novembre|décembre)\s+20\d\d)"
)
LINK = re.compile(r"\[[^\]]*\]\(([^)\s]+)\)")
CODE_SPAN = re.compile(r"`([^`\n]+)`")
COUNTER = re.compile(
    r"\b(PRISM|SYNE|ECHOS|Launcher|Installateur|syne-mock)\b[^\n]{0,24}?\b\d{1,4}\s*/\s*\d{1,4}\b", re.I
)
CONTRACT = re.compile(r"contrat[^\n]{0,60}?`?[12]\.\d\.\d`?", re.I)
GATE_ON = re.compile(
    r"\bG([0-8])\b(?:\s*(?:est|:|-|—))?[^\n]{0,40}?"
    r"(franchie|franchies|ouverte|bloquante|à reconduire|reconduire|reportée|reportées)",
    re.I,
)
GATE_BEFORE = re.compile(r"(franchi(?:e|es)?|ouverte|bloquante|à reconduire|reportée)[^\n]{0,20}?\bG([0-8])\b", re.I)
HEX16 = re.compile(r"(?<![0-9A-Fa-f])[0-9A-Fa-f]{16}(?![0-9A-Fa-f])")
DEC19 = re.compile(r"(?<!\d)\d{19}(?!\d)")
CODE_EXT = (".cs", ".py", ".sln", ".csproj", ".json", ".ts", ".js", ".ps1", ".sh", ".yml", ".yaml")

AUTHORITY = {
    "counters": "CHIFFRES-CANONIQUES",
    "contract": "CONTRAT-VERSIONS",
    "gates": "PORTES-G0-G8",
    "fingerprints": "DETERMINISM.md",
}


def is_normative(rel: str) -> bool:
    """Page d'entrée ou de référence : un écart y bloque."""
    return bool(NORMATIVE.match(rel))


def is_dated(rel: str) -> bool:
    """Une page datée est un rapport : ses chiffres restent ceux de sa date."""
    return bool(DATE_IN_NAME.search(os.path.basename(rel)))


def pages(root: str):
    for base, dirs, files in os.walk(root):
        rel_base = os.path.relpath(base, root).replace("\\", "/")
        rel_base = "" if rel_base == "." else rel_base
        if rel_base and rel_base.split("/")[0] not in {"docs"}:
            continue
        dirs[:] = [
            d for d in dirs
            if not d.startswith(".")
            and (f"{rel_base}/{d}" if rel_base else d) not in SKIP_DIRS
        ]
        for name in files:
            if not name.endswith(".md"):
                continue
            rel = f"{rel_base}/{name}" if rel_base else name
            if rel in {"CHANGELOG.md"} or rel in SKIP_FILES or is_dated(rel) or REPORT_NAME.search(name):
                continue
            yield rel, os.path.join(base, name)


def resolves(root: str, doc: str, target: str) -> bool:
    local = os.path.normpath(os.path.join(root, os.path.dirname(doc), target))
    absolute = os.path.normpath(os.path.join(root, target))
    return os.path.exists(local) or os.path.exists(absolute)


def check(root: str):
    findings = []

    def add(rel, lineno, rule, message):
        findings.append((rel, lineno, rule, message, is_normative(rel)))

    for rel, path in pages(root):
        with open(path, encoding="utf-8", errors="replace") as handle:
            lines = handle.read().replace("\r\n", "\n").split("\n")

        has_dirs = {key: needle in "\n".join(lines) for key, needle in AUTHORITY.items()}

        for index, line in enumerate(lines, start=1):
            if line.lstrip().startswith("```"):
                continue
            dated_line = bool(DATED_LINE.search(line))

            if rel not in ALLOW["counters"] and not dated_line and not has_dirs["counters"] \
                    and COUNTER.search(line):
                add(rel, index, "counters", "compteur de tests recopié ; renvoyer à CHIFFRES-CANONIQUES.md § 3")
            if rel not in ALLOW["contract"] and not dated_line and not has_dirs["contract"] \
                    and CONTRACT.search(line):
                add(rel, index, "contract", "version du contrat écrite ici ; renvoyer à CONTRAT-VERSIONS.md")
            if rel not in ALLOW["gates"] and not has_dirs["gates"] \
                    and (GATE_ON.search(line) or GATE_BEFORE.search(line)) and "registre" not in line.lower():
                add(rel, index, "gates", "statut de porte écrit ici ; renvoyer à PORTES-G0-G8.md")
            if rel not in ALLOW["fingerprints"] and not dated_line and not has_dirs["fingerprints"] \
                    and (HEX16.search(line) or DEC19.search(line)) and "CHIFFRES-CANONIQUES" not in line:
                add(rel, index, "fingerprints", "empreinte dans une page vivante ; elle vit dans un test")
            if "LIVEX-STATUS.md" in line.replace("LIVEX-CURRENT-STATUS.md", "").replace("archive/LIVEX-STATUS.md", ""):
                add(rel, index, "renvoi", "LIVEX-STATUS.md n'existe plus ; renvoyer à ARCHIVES.md")

            for target in LINK.findall(line):
                if target.startswith(("http://", "https://", "mailto:", "#")):
                    continue
                path_part = target.split("#", 1)[0]
                if not path_part:
                    continue
                if path_part.rsplit("/", 1)[-1] in DANGLING_OK.get(rel, set()):
                    continue
                if not resolves(root, rel, path_part):
                    add(rel, index, "lien", f"cible absente : {target}")

            for span in CODE_SPAN.findall(line):
                text = span.strip()
                if " " in text or any(ch in text for ch in "<>*${}"):
                    continue
                text = re.split(r":\d", text)[0].rstrip(":")
                if not text.endswith(CODE_EXT):
                    continue
                # Un nom nu peut être relatif à un autre dossier : on ne juge que les chemins.
                if "/" in text and not resolves(root, rel, text):
                    add(rel, index, "path", f"chemin de code introuvable : {text}")

    return findings


def main() -> int:
    parser = argparse.ArgumentParser(description="Contrôle des règles de source unique de la documentation.")
    parser.add_argument("--root", default=".", help="racine du dépôt (défaut : .)")
    args = parser.parse_args()
    root = os.path.abspath(args.root)
    if not os.path.isdir(os.path.join(root, "docs")):
        print(f"racine invalide : {root}", file=sys.stderr)
        return 2

    findings = check(root)
    errors = sorted(f for f in findings if f[4])
    debts = sorted(f for f in findings if not f[4])

    for rel, lineno, rule, message, _ in errors:
        print(f"{rel}:{lineno}: {rule}: {message}")
    for rel, lineno, rule, message, _ in debts:
        print(f"{rel}:{lineno}: {rule}: dette : {message}")

    if errors:
        print(f"{len(errors)} écart(s) bloquant(s), {len(debts)} dette(s) signalée(s).", file=sys.stderr)
        return 1
    if debts:
        print(f"Aucun écart bloquant. {len(debts)} dette(s) signalée(s) hors pages normatives.")
    else:
        print("Aucun écart : une seule source par sujet.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
