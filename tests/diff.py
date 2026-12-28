import argparse
import json
from collections import Counter, defaultdict
from pathlib import Path


def read(path):
    cases = {}
    with path.open(encoding="utf8") as file:
        for raw in file:
            row = json.loads(raw)
            key = (row["language"], row["setup"], row["item"], row["prefix"])
            if key in cases:
                raise ValueError(f"Duplicate case in {path}: {key}")
            cases[key] = raw
    if not cases:
        raise ValueError(f"Empty recording: {path}")
    return cases


def index(lines):
    seen = Counter()
    result = {}
    for line in lines:
        name = f"{line['Mod']}/{line['Name']}"
        seen[name] += 1
        result[name if seen[name] == 1 else f"{name} #{seen[name]}"] = line
    return result


def changes(before, after):
    old, new = index(before), index(after)
    shared = old.keys() & new.keys()
    if [k for k in old if k in shared] != [k for k in new if k in shared]:
        yield "order", f"{list(old)} -> {list(new)}"
    for name in old | new:
        if name not in old:
            yield f"{name} added", repr(new[name])
        elif name not in new:
            yield f"{name} removed", repr(old[name])
        elif old[name] != new[name]:
            for field in old[name] | new[name]:
                a, b = old[name].get(field), new[name].get(field)
                if a != b or field not in old[name] or field not in new[name]:
                    yield f"{name} {field}", f"{a!r} -> {b!r}"


def compare(old, new, show_all):
    counts = Counter()
    examples = defaultdict(list)

    def add(group, example):
        counts[group] += 1
        if show_all or not examples[group]:
            examples[group].append(example)

    for key in sorted(old.keys() | new.keys()):
        if old.get(key) == new.get(key):
            continue
        label = " ".join(key)
        if key not in old or key not in new:
            add("case added" if key in new else "case removed", label)
            continue
        a, b = json.loads(old[key]), json.loads(new[key])
        for side in ("game", "mod"):
            for change, detail in changes(a[side], b[side]):
                add(f"{side} {change}", f"{label}  {detail}")
    for group in sorted(counts):
        print(f"{counts[group]:6}  {group}")
        for example in examples[group]:
            print(f"        {example}")
    print(f"{len(old)} -> {len(new)} cases, {len(counts)} change groups")
    return bool(counts)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Compare game and mod lines by named case")
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    parser.add_argument("--all", action="store_true", help="show every changed case in each group")
    args = parser.parse_args()
    raise SystemExit(compare(read(args.before), read(args.after), args.all))
