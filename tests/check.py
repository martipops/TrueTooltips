"""Sanity checks for the frozen 1.4.4 baseline and diff."""
import json
import sys
from pathlib import Path

from diff import changes, read

cases = read(Path(sys.argv[1]))
base = [key for key in cases if key[1] == "base"]
assert sum(key[3] == "None" for key in base) == 5545
assert sum(key[3] != "None" for key in base) == 22621
assert len(cases) - len(base) == 22

for language in ("en-US", "zh-Hans"):
    cheap = json.loads(cases[language, "cheap", "Wood", "None"])
    assert any(line["Name"] == "Price" and line["Visible"] for line in cheap["game"])
    assert any(line["Name"] == "Price" and not line["Visible"] for line in cheap["mod"])
    bow = json.loads(cases[language, "arrows", "WoodenBow", "None"])
    assert any(line["Mod"] == "TrueTooltips" and line["Name"] == "AmmoLine" for line in bow["mod"])
    assert all(line["Mod"] == "Terraria" for line in bow["game"])

first, second = bow["game"][:2]
assert not list(changes([first], [first]))
assert dict(changes([first, second], [second, first])).keys() == {"order"}
edited = dict(first, Text="changed", Visible=False, Color=123)
assert dict(changes([first, first], [first, edited])).keys() == {
    "Terraria/ItemName #2 Text", "Terraria/ItemName #2 Visible", "Terraria/ItemName #2 Color"
}
print("Baseline and diff checks passed")
