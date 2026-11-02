"""Compare saved observations only. Never recompute combat, spawning, or rewards."""
import argparse
import json
from pathlib import Path


def compare(left, right):
    def read(root, name):
        return json.loads((root / name).read_text(encoding="utf-8-sig"))

    a, b = read(left, "result.json"), read(right, "result.json")
    same_version = (a["gameVersion"], a["rulesVersion"]) == (b["gameVersion"], b["rulesVersion"])
    actions_equal = read(left, "actions.json") == read(right, "actions.json")
    ae, be = read(left, "events.json")["entries"], read(right, "events.json")["entries"]
    first = next((i for i, (x, y) in enumerate(zip(ae, be)) if x != y), None)
    if first is None and len(ae) != len(be):
        first = min(len(ae), len(be))
    equal = same_version and actions_equal and first is None and a["coreDigest"] == b["coreDigest"]
    return {"match": equal, "sameVersion": same_version, "actionsEqual": actions_equal,
            "firstDifferentEventIndex": first, "eventCounts": [len(ae), len(be)],
            "terminations": [a["termination"], b["termination"]],
            "digests": [a["coreDigest"], b["coreDigest"]]}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("left", type=Path)
    parser.add_argument("right", type=Path)
    args = parser.parse_args()
    result = compare(args.left, args.right)
    print(json.dumps(result, ensure_ascii=False, indent=2))
    raise SystemExit(0 if result["match"] else 1)
