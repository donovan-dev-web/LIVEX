import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import build_distribution as bd

def test_un_composant_externe_est_refuse(tmp_path, monkeypatch, capsys):
    """Le 12 décembre 2026, PRISM V1 et PRISM-LDK sont retirés : aucune archive externe."""
    staging = tmp_path / "staging"
    (staging / "setup").mkdir(parents=True)
    (staging / "setup" / "livex-setup").write_text("binaire", encoding="utf-8")

    components = tmp_path / "components.json"
    components.write_text(
        '{"version": "1.0.0", "components": [{"id": "externe", "version": "1.0.0", '
        '"external": "externe", "nameFr": "n", "nameEn": "n", "descriptionFr": "d", '
        '"descriptionEn": "d", "license": "GPL-3.0-or-later", "installRoot": "components/externe"}]}',
        encoding="utf-8",
    )
    monkeypatch.setattr(
        sys,
        "argv",
        [
            "build_distribution.py",
            "--rid", "linux-x64",
            "--staging", str(staging),
            "--components", str(components),
            "--setup-exe", str(staging / "setup" / "livex-setup"),
            "--output", str(tmp_path / "out"),
        ],
    )

    assert bd.main() == 1
    assert "composant externe" in capsys.readouterr().out
