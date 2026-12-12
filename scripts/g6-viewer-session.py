#!/usr/bin/env python3
"""Session viewer G6 — chemin reproductible, captures par l'outil existant du viewer.

Une seule commande lance un hôte PRISM, un viewer vivant sur son flux de lecture,
un pilote couple SYNE qui tient la cadence demandee, et prend trois captures
d'ecran avec l'option `--screenshot` deja presente dans `prism/Prism.Viewer`
(aucun outil de capture nouveau n'est ajoute pour l'image).

Exemple (5 minutes, 20 ticks/s, 100 agents) :

    python scripts/g6-viewer-session.py --duration 300 --ticks-per-second 20 \
        --agents 100 --out docs/reviews/G6-session-2026-12-12

Ce script ne remplace pas la recette d'installation sur machine propre : il
prouve que la chaine tourne et il produit des images datees. Voir le rapport
REV-65 dans `docs/reviews/`.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import os
import re
import socket
import subprocess
import sys
import time
import urllib.error
import urllib.request
from datetime import datetime, timezone
from pathlib import Path

DEFAULT_CONTENT_DIR = "prism/content/minimal"
DEFAULT_PRODUCTION = "stone_pickaxe,chest,wooden_bucket,stone_hoe,furnace"
DEFAULT_TOKEN = "livex-g6-session-token"
CAPTURE_FRACTIONS = (0.02, 0.5, 0.95)
# Decalage dans la journee pour que les trois images ne montrent pas la meme lumiere.
CAPTURE_DAY_OFFSETS = (0, 100, 160)
# Une image de nuit est honnete mais illisible : on vise le jour du calendrier du
# monde (jour de 480 ticks par defaut, 20 ticks par heure).
DAYLIGHT_WINDOW = (170, 300)
# Le maillage du terrain est incremental (quatre regions par image) : une capture
# trop tot ne montre qu'une bande. 300 images laissent le monde se construire.
SETTLE_FRAMES = 300
DAY_LENGTH_TICKS = 480


def next_daylight_tick(tick: int) -> int:
    hour = tick % DAY_LENGTH_TICKS
    if DAYLIGHT_WINDOW[0] <= hour <= DAYLIGHT_WINDOW[1]:
        return tick
    return tick + (DAYLIGHT_WINDOW[0] - hour) % DAY_LENGTH_TICKS


def repo_root() -> Path:
    return Path(__file__).resolve().parent.parent


def now_iso() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def log(message: str) -> None:
    print(f"[{datetime.now().strftime('%H:%M:%S')}] {message}", flush=True)


def free_port() -> int:
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as probe:
        probe.bind(("127.0.0.1", 0))
        return probe.getsockname()[1]


def http_json(url: str, token: str | None = None, payload: dict | None = None,
              timeout_s: float = 10.0) -> dict:
    data = None if payload is None else json.dumps(payload).encode("utf-8")
    request = urllib.request.Request(url, data=data, method="POST" if payload is not None else "GET")
    request.add_header("Content-Type", "application/json")
    if token:
        request.add_header("X-LIVEX-Session-Token", token)
    with urllib.request.urlopen(request, timeout=timeout_s) as response:
        body = response.read().decode("utf-8")
    return json.loads(body) if body.strip() else {}


def wait_health(url: str, timeout_s: float) -> None:
    deadline = time.monotonic() + timeout_s
    while time.monotonic() < deadline:
        try:
            http_json(url, timeout_s=2.0)
            return
        except (urllib.error.URLError, urllib.error.HTTPError, OSError):
            time.sleep(0.25)
    raise RuntimeError(f"l'hote PRISM n'a pas repondu a {url} en {timeout_s:.0f} s")


def status_tick(url: str, token: str) -> int:
    payload = http_json(url, token)
    for key in ("lastCompletedTick", "LastCompletedTick", "last_completed_tick"):
        if key in payload:
            return int(payload[key])
    tick_keys = [key for key in payload if "tick" in key.lower()]
    if tick_keys:
        return int(payload[tick_keys[0]])
    return -1


def find_dll(repo: Path, project: str, name: str) -> Path:
    candidates = sorted(
        (repo / project / "bin" / "Release").glob(f"net*/{name}.dll"),
        key=lambda path: path.stat().st_mtime,
        reverse=True,
    )
    if not candidates:
        raise RuntimeError(f"{name}.dll introuvable : construire {project} en Release d'abord")
    return candidates[0]


def build(repo: Path, projects: list[str]) -> None:
    for project in projects:
        log(f"build {project} (Release)")
        result = subprocess.run(
            ["dotnet", "build", project, "-c", "Release", "--nologo", "-v", "q"],
            cwd=str(repo),
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
        )
        if result.returncode != 0:
            raise RuntimeError(f"build {project} echoue :\n{result.stdout[-3000:]}{result.stderr[-3000:]}")


def content_hash(repo: Path, host_dll: Path, content_dir: Path) -> str:
    result = subprocess.run(
        ["dotnet", str(host_dll), "--content-hash", str(content_dir)],
        cwd=str(repo),
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
    )
    if result.returncode != 0:
        raise RuntimeError(f"--content-hash echoue : {result.stdout}{result.stderr}")
    match = re.search(r"[0-9A-Fa-f]{64}", result.stdout)
    if match is None:
        raise RuntimeError(f"--content-hash n'a pas rendu d'empreinte : {result.stdout!r}")
    return match.group(0).upper()


def png_size(path: Path) -> tuple[int, int]:
    header = path.read_bytes()[:24]
    if header[:8] != b"\x89PNG\r\n\x1a\n":
        raise RuntimeError(f"{path} n'est pas un PNG")
    width = int.from_bytes(header[16:20], "big")
    height = int.from_bytes(header[20:24], "big")
    return width, height


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for block in iter(lambda: handle.read(1 << 20), b""):
            digest.update(block)
    return digest.hexdigest()


def take_capture(repo: Path, viewer_dll: Path, read_port: int, output: Path,
                 tick_target: int, timeout_s: float) -> dict:
    """Capture par l'option --screenshot du viewer, declenchee sur un tick du flux.

    `--screenshot-frames 3` rendait la main apres trois images, c'est-a-dire avant
    l'arrivee du premier instantane : l'image montrait le monde d'apercu. Le
    declencheur `--screenshot-when-tick` attend que le flux ait reellement avance, et
    le nombre d'images laisse au maillage incremental le temps de se construire.
    """
    before = time.monotonic()
    command = [
        "dotnet",
        str(viewer_dll),
        "--connect",
        f"ws://127.0.0.1:{read_port}/data/read",
        "--screenshot",
        str(output),
        "--screenshot-frames",
        str(SETTLE_FRAMES),
        "--screenshot-when-tick",
        str(tick_target),
    ]
    result = subprocess.run(
        command,
        cwd=str(repo),
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        timeout=timeout_s,
    )
    elapsed = round(time.monotonic() - before, 2)
    if result.returncode != 0 or not output.exists():
        raise RuntimeError(
            f"capture {output.name} echouee (code {result.returncode}) :\n"
            f"{result.stdout[-2000:]}{result.stderr[-2000:]}"
        )
    width, height = png_size(output)
    return {
        "file": output.name,
        "command": " ".join(command),
        "takenAt": now_iso(),
        "seconds": elapsed,
        "width": width,
        "height": height,
        "bytes": output.stat().st_size,
        "sha256": sha256(output),
        "stdout": result.stdout.strip(),
    }


def wait_tick(url: str, token: str, target: int, timeout_s: float) -> int:
    deadline = time.monotonic() + timeout_s
    last = -1
    while time.monotonic() < deadline:
        try:
            last = status_tick(url, token)
            if last >= target:
                return last
        except (urllib.error.URLError, OSError):
            pass
        time.sleep(0.2)
    raise RuntimeError(f"le monde n'a pas atteint le tick {target} (dernier vu : {last})")


def main() -> int:
    parser = argparse.ArgumentParser(description="Session viewer G6 avec captures datees.")
    parser.add_argument("--duration", type=float, default=300.0, help="duree reelle visee en secondes (defaut : 300)")
    parser.add_argument("--ticks-per-second", type=float, default=20.0, help="cadence du pilote couple (defaut : 20)")
    parser.add_argument("--agents", type=int, default=100, help="agents incarnes par SYNE (defaut : 100)")
    parser.add_argument("--seed", type=int, default=7, help="graine du monde (defaut : 7)")
    parser.add_argument("--content-dir", default=DEFAULT_CONTENT_DIR)
    parser.add_argument("--production", default=DEFAULT_PRODUCTION)
    parser.add_argument("--out", default="docs/reviews/G6-session-2026-12-12",
                        help="dossier des captures et du releve (relatif a la racine)")
    parser.add_argument("--token", default=DEFAULT_TOKEN)
    parser.add_argument("--no-build", action="store_true", help="ne pas construire les binaires Release")
    parser.add_argument("--keep-work", action="store_true", help="conserver le repertoire de travail")
    args = parser.parse_args()

    repo = repo_root()
    out_dir = (repo / args.out).resolve()
    out_dir.mkdir(parents=True, exist_ok=True)
    work_dir = out_dir / "work"
    log_dir = out_dir / "logs"
    work_dir.mkdir(exist_ok=True)
    log_dir.mkdir(exist_ok=True)

    ticks = max(1, round(args.duration * args.ticks_per_second))
    token = args.token
    projects = ["prism/Prism.Host/Prism.Host.csproj", "prism/Prism.Viewer/Prism.Viewer.csproj",
                "syne/Simulation.Console/Simulation.Console.csproj"]
    if not args.no_build:
        build(repo, projects)

    host_dll = find_dll(repo, "prism/Prism.Host", "prism-host")
    viewer_dll = find_dll(repo, "prism/Prism.Viewer", "Prism.Viewer")
    client_dll = find_dll(repo, "syne/Simulation.Console", "Simulation.Console")
    content_dir = (repo / args.content_dir).resolve()
    pack_hash = content_hash(repo, host_dll, content_dir)
    log(f"pack {args.content_dir} : contentHash {pack_hash}")

    control_port = free_port()
    read_port = free_port()
    while read_port == control_port:
        read_port = free_port()
    control_url = f"http://127.0.0.1:{control_port}"
    read_url = f"http://127.0.0.1:{read_port}"

    child_env = os.environ.copy()
    child_env.update({"LIVEX_SESSION_TOKEN": token, "PRISM_CHECKPOINT_ON_STOP": "0"})

    proof: dict = {
        "kind": "g6-viewer-session",
        "startedAt": now_iso(),
        "gitCommit": subprocess.run(["git", "rev-parse", "HEAD"], cwd=str(repo), capture_output=True,
                                    text=True).stdout.strip(),
        "contentDir": args.content_dir,
        "contentHash": pack_hash,
        "seed": args.seed,
        "agents": args.agents,
        "plannedTicks": ticks,
        "ticksPerSecond": args.ticks_per_second,
        "durationTargetSeconds": args.duration,
        "controls": {"controlPort": control_port, "readPort": read_port},
        "commands": {},
        "captures": [],
        "errors": [],
    }

    host_process = None
    viewer_process = None
    client_process = None
    viewer_started = None
    viewer_ended = None
    try:
        host_command = [
            "dotnet", str(host_dll),
            "--control-port", str(control_port),
            "--read-port", str(read_port),
            "--work-dir", str(work_dir / "host"),
            "--log-dir", str(log_dir),
            "--instance-id", "g6-session",
            "--correlation-id", "g6-viewer-session",
        ]
        proof["commands"]["host"] = " ".join(host_command)
        host_out = (log_dir / "host.out").open("w", encoding="utf-8")
        host_err = (log_dir / "host.err").open("w", encoding="utf-8")
        log(f"hote PRISM : controle {control_port}, flux {read_port}")
        host_process = subprocess.Popen(host_command, cwd=str(repo), env=child_env,
                                        stdout=host_out, stderr=host_err)
        wait_health(f"{control_url}/health/live", 120.0)

        client_command = [
            "dotnet", str(client_dll),
            "--prism-url", control_url,
            "--prism-agents", str(args.agents),
            "--prism-ticks", str(ticks),
            "--prism-seed", str(args.seed),
            "--prism-content-hash", pack_hash,
            "--prism-content-dir", str(content_dir),
            "--prism-ticks-per-second", str(args.ticks_per_second),
            "--production", args.production,
        ]
        proof["commands"]["driver"] = " ".join(client_command)
        client_out = (log_dir / "syne.out").open("w", encoding="utf-8")
        client_err = (log_dir / "syne.err").open("w", encoding="utf-8")
        log(f"pilote couple SYNE : {args.agents} agents, {ticks} ticks a {args.ticks_per_second} t/s")
        client_process = subprocess.Popen(client_command, cwd=str(repo), env=child_env,
                                          stdout=client_out, stderr=client_err)

        # Le monde doit exister avant que le viewer ne se branche : le pilote prepare et
        # demarre le monde au premier tick.
        wait_tick(f"{control_url}/control/status", token, 1, 180.0)

        viewer_command = [
            "dotnet", str(viewer_dll),
            "--connect", f"ws://127.0.0.1:{read_port}/data/read",
        ]
        proof["commands"]["viewer"] = " ".join(viewer_command)
        viewer_out = (log_dir / "viewer.out").open("w", encoding="utf-8")
        viewer_err = (log_dir / "viewer.err").open("w", encoding="utf-8")
        viewer_started = now_iso()
        viewer_process = subprocess.Popen(viewer_command, cwd=str(repo), env=child_env,
                                          stdout=viewer_out, stderr=viewer_err)
        log(f"viewer vivant (pid {viewer_process.pid})")

        for index, fraction in enumerate(CAPTURE_FRACTIONS, start=1):
            base = max(2, round(ticks * fraction))
            target = next_daylight_tick(base + CAPTURE_DAY_OFFSETS[index - 1])
            target = min(target, max(2, ticks - 1))
            tick_before = wait_tick(f"{control_url}/control/status", token, target, args.duration + 300.0)
            if viewer_process.poll() is not None:
                raise RuntimeError(
                    f"le viewer s'est arrete au tick {tick_before} (code {viewer_process.returncode})")
            log(f"capture {index}/3, demande au tick {tick_before}")
            # Le nom du fichier porte le tick lu a la fin de la capture : c'est celui
            # que l'image montre, pas celui de la demande.
            capture = take_capture(repo, viewer_dll, read_port, out_dir / f".capture-{index}.png",
                                   tick_before, 300.0)
            tick_after = status_tick(f"{control_url}/control/status", token)
            final_name = f"capture-0{index}-tick-{tick_after:05d}.png"
            (out_dir / capture["file"]).rename(out_dir / final_name)
            capture["file"] = final_name
            capture["tickRequestedAt"] = tick_before
            capture["tick"] = tick_after
            log(f"capture {index}/3 ecrite a {final_name}")
            proof["captures"].append(capture)

        log("attente de la fin du pilote couple")
        client_return = client_process.wait(timeout=args.duration + 900.0)
        client_stdout = (log_dir / "syne.out").read_text(encoding="utf-8", errors="replace")
        fingerprint = re.search(r"empreinte coupl\S*\s*:\s*([0-9a-f]+)", client_stdout)
        completed = re.search(r"(\d+)/(\d+) ticks OK", client_stdout)
        coupling = re.search(r"couplage effectif\s*:\s*(\d+)[^\n]*", client_stdout)
        proof["driver"] = {
            "exitCode": client_return,
            "ticksOk": completed.group(0) if completed else None,
            "fingerprint": fingerprint.group(1) if fingerprint else None,
            "coupling": coupling.group(0) if coupling else None,
            "stderrTail": (log_dir / "syne.err").read_text(encoding="utf-8", errors="replace")[-800:],
        }
        if client_return != 0:
            proof["errors"].append(f"le pilote couple est sorti avec le code {client_return}")
        if completed is None or completed.group(1) != completed.group(2):
            proof["errors"].append(f"run couple incomplet : {proof['driver']['ticksOk']}")

        final_tick = status_tick(f"{control_url}/control/status", token)
        proof["finalTick"] = final_tick
        proof["hostStatus"] = http_json(f"{control_url}/health/details", timeout_s=10.0)
        if final_tick + 1 < ticks:
            proof["errors"].append(f"l'hote s'est arrete au tick {final_tick} au lieu de {ticks - 1}")

        if viewer_process.poll() is not None:
            proof["errors"].append(f"le viewer a quitte en cours de session (code {viewer_process.returncode})")
    except Exception as exception:  # noqa: BLE001 — un echec doit produire un releve, pas une trace seule
        proof["errors"].append(str(exception))
        log(f"erreur : {exception}")
    finally:
        viewer_ended = now_iso()
        if client_process is not None and client_process.poll() is None:
            client_process.terminate()
            try:
                client_process.wait(timeout=20)
            except subprocess.TimeoutExpired:
                client_process.kill()
        if viewer_process is not None and viewer_process.poll() is None:
            viewer_process.terminate()
            try:
                viewer_process.wait(timeout=20)
            except subprocess.TimeoutExpired:
                viewer_process.kill()
        try:
            http_json(f"{control_url}/control/shutdown", token, {}, timeout_s=10.0)
        except Exception:  # noqa: BLE001 — l'arret propre est un confort, pas la preuve
            pass
        if host_process is not None:
            try:
                host_process.wait(timeout=30)
            except subprocess.TimeoutExpired:
                host_process.kill()
        if client_process is not None:
            proof["driverExitCode"] = client_process.returncode
        else:
            proof["driverExitCode"] = None
        proof["viewer"] = {
            "pid": viewer_process.pid if viewer_process else None,
            "startedAt": viewer_started,
            "stoppedAt": viewer_ended,
            "exitCode": viewer_process.returncode if viewer_process else None,
            "stderrTail": (log_dir / "viewer.err").read_text(encoding="utf-8", errors="replace")[-800:],
        }
        if viewer_started:
            started = datetime.fromisoformat(viewer_started)
            proof["viewer"]["wallSeconds"] = round(
                (datetime.now(timezone.utc) - started).total_seconds(), 1)
        proof["finishedAt"] = now_iso()
        proof["leftoverProcesses"] = [
            name for name, process in
            (("host", host_process), ("viewer", viewer_process), ("driver", client_process))
            if process is not None and process.poll() is None
        ]
        if proof["leftoverProcesses"]:
            proof["errors"].append(f"processus encore vivant : {proof['leftoverProcesses']}")

        proof_path = out_dir / "proof.json"
        proof_path.write_text(json.dumps(proof, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
        log(f"releve : {proof_path}")

    ok = not proof["errors"]
    log("SESSION OK" if ok else f"SESSION EN ECHEC : {proof['errors']}")
    if proof.get("captures"):
        log("captures : " + ", ".join(capture["file"] for capture in proof["captures"]))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
