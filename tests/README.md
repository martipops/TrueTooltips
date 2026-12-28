# Freeze a tooltip baseline

Use the same tModLoader 1.4.4 installation for both recordings. The recorder looks in the default Steam library on Linux and Windows. For other locations, set `TML` to the folder containing `tModLoader.dll`. On Windows, use `py -3` in place of `python3` if needed.

From the repo root, record the baseline before changing any mod code.

```sh
python3 tests/record.py v1
```

Use a new name for each run. The recorder refuses to overwrite a file. Keep the ignored `.local/v1.jsonl` when switching branches or copy it locally to the next worktree. Run these checks on the baseline and repeat the recording after editing the mod.

```sh
python3 -B tests/check.py .local/v1.jsonl
python3 tests/record.py v2
python3 tests/diff.py .local/v1.jsonl .local/v2.jsonl
```

The diff shows counts and one example per change. Add `--all` for every case. Exit 0 means no line changes. Exit 1 with a summary means differences. Check game changes first for a different loader or setup. An added line does not count as moving every following line. Repeated names are matched by occurrence.

## What gets recorded

The scripts use the Python 3.9+ standard library. Each run stages a temporary server-compatible copy of the current sources with a fresh home, saves and empty Workshop folder. If symlinks are unavailable, the recorder temporarily copies the Libraries and Content folders. The server exits during recipe setup. The shipped mod stays client-only.

Each JSON line holds one case. Match by language, setup, original item name and prefix name. Numeric `id` is the requested ID and `type` is what the game created. On 2026.10.3.1 there are 5,545 base IDs including 25 that become air (empty lists) and six redirects. Another 22,621 pairs pass CanApplyPrefix and apply successfully. That does not guarantee a natural roll.

English covers the full sweep. Eleven focused setups run in both English and Simplified Chinese. See `Examples` in Recorder.cs.in. The game list includes tML's built-in lines. Two alphabetically ordered GlobalItem hooks bracket True Tooltips before hidden lines disappear. Keep new tooltip hooks between ABefore and ZAfter. Shops use the game's price path and stop before rendering. Arrays preserve order. Color is the packed override or null for game coloring. Modifier flags and embedded color tags are retained. Pulse is fixed at full brightness.

To check text pulse, record once with `TT_PULSE_OFF=190` and once with `TT_PULSE_OFF=255`. Both disable the setting, vary the cursor brightness and add a Defender Medal price in each language. The two recordings should be identical.

## Changes to review in v2

| Line | Wanted change | Reason |
| --- | --- | --- |
| Damage, knockback, velocity | Include firing effects independently of ammo line visibility | Quivers and conversions can change the shot |
| Speed | Count shots, show a range for accelerating weapons, keep vanilla for uncertain cases | An animation can contain multiple attacks |
| Price | Preserve cheap stacks and special currencies, distinguish buy and sell | v1 hides a ten-copper sale without replacing it |
| WingTime | Show seconds | The current number counts ticks |
| Localized stats | Format whole translations | Slicing assumes English spacing |

The diff never suppresses these changes automatically. This records displayed claims, not actual firing or purchase outcomes.

## Check in a client

- Inspect final colors, pulse, fonts, icons, spacing, controller focus and screen edges at several UI scales.
- Check real shop screens, happiness, buyback and special currencies. The fixtures only set a shop index, discount and item values.
- Check live buffs, multiplayer inventories, other mods' hooks and settings after reload. The server uses default config and synthetic players.
