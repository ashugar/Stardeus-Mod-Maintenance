"""Offline Auto Factory package invariants for both supported loader orders."""
import argparse
from collections import defaultdict
from fractions import Fraction
from math import ceil
from pathlib import Path

from test_research_progression import read_json


def require(ok, what):
    if not ok:
        raise ValueError(what)


def converted(costs):
    # Core LegacyResearch Mode.Cost sums each destination before rounding up.
    totals = defaultdict(Fraction)
    replacements = {
        "DatoidSynthetic": ("DatoidTechHigh", Fraction(5, 6)),
        "DatoidEnergy": ("DatoidBasic", Fraction(4)),
    }
    for entry in costs:
        key = entry["TypeId"]
        target, factor = replacements.get(key, (key, 1))
        totals[target] += entry["StackSize"] * factor
    return {key: ceil(value) for key, value in totals.items()}


def validate(root):
    info = read_json(root / "ModInfo.json")
    require(info["Id"] == "AutoFactory" and info["DLLFiles"] == ["AutoFactory.dll"],
            "unexpected manifest or DLL list")
    require((root / "SteamWorkshopItemId").read_text(encoding="utf-8-sig").strip() == "3784267361",
            "Workshop identity changed")
    require(not (root / "Libraries/AutoFactory.dll").exists(), "stale root DLL")
    for version in ("0.15", "1.0"):
        order = ["CommonPre"] + (["1.0"] if version == "1.0" else [])
        order += ["0.15", "0.14", "0.13", "0.12", "0.11", "CommonPost", ""]
        for path in ("Libraries", "Definitions", "Patches", "Graphics", "Translations",
                     "Libraries/AutoFactory.dll"):
            # DLLFiles selects the file independently of the directory.
            selected = next((root / p / path for p in order if (root / p / path).exists()), None)
            branch = path.startswith("Libraries") or (version == "1.0" and path == "Definitions")
            expected = root / version / path if branch else root / path
            require(selected == expected, f"{version} {path} resolved to {selected}")
        libs = root / version / "Libraries"
        require(list(libs.rglob("*.dll")) == [libs / "AutoFactory.dll"], "unexpected library")
    base = root / "Definitions"
    current = root / "1.0/Definitions"
    files = {p.relative_to(base) for p in base.rglob("*.json")}
    require(len(files) == 6 and files == {p.relative_to(current) for p in current.rglob("*.json")},
            "incomplete definition override")
    for path in files:
        old, new = read_json(base / path), read_json(current / path)
        if path.parts[0] == "Research":
            expected = converted(old["Researchable"].pop("DatoidCosts"))
            costs = new["Researchable"].pop("DatoidCosts")
            require(len(costs) == len(expected) and
                    {c["TypeId"]: c["StackSize"] for c in costs} == expected,
                    f"converted costs changed for {path}")
        require(old == new, f"unexpected difference in {path}")
    print("PASS both file orders, Workshop identity, DLL selection and six definitions")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path, nargs="?", default=Path(__file__).resolve().parents[1])
    validate(parser.parse_args().root)
