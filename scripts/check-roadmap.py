#!/usr/bin/env python3
"""Check docs/plan/ROADMAP.md for dependency mistakes.

Fails (exit 1) when:
  - a task's Needs names an unknown task
  - the Needs graph has a cycle
  - a task needs a task from a later milestone
  - a task uses a known tool or artifact (from its row or its "Done when")
    without the task that creates it in its Needs, directly or indirectly
  - a code task (DEV, NET, UI) cannot reach the test scripts

Run:  python scripts/check-roadmap.py [path/to/ROADMAP.md]
"""
import re
import sys
from pathlib import Path

ID = r"(?:KO-\d{3}|REL-\d+\.\d+)"

# keyword regex -> task that creates the thing
PROVIDERS = [
    (r"run-tests\.ps1|build-webgl\.ps1|BuildScript|batchmode|EditMode tests?|WebGL build", "KO-004"),
    (r"RULES\.md", "KO-007"),
    (r"STYLE\.md|IBM Plex|TextMeshPro font", "KO-008"),
    (r"Albissus-KickOff|WebGL template", "KO-005"),
    (r"\bCell\b|Cell\.Parse", "KO-009"),
    (r"PlayerStats|MatchState|ComputeHash", "KO-010"),
    (r"TurnBatch", "KO-015"),
    (r"Photon|\bPUN\b|room properties|\bRPC\b", "KO-032"),
    (r"ArchetypeDefinition", "KO-044"),
]
CODE_AREAS = ("DEV", "NET", "UI")
TEST_PROVIDER = "KO-004"


def parse(text):
    tasks, order, milestone = {}, [], -1
    table_ids = []
    for line in text.splitlines():
        if re.match(r"^## v\d", line):
            milestone += 1
            table_ids = []
            continue
        m = re.match(rf"^\|\s*({ID})\s*\|(.*)\|\s*$", line)
        if m and milestone >= 0:
            tid = m.group(1)
            cells = [c.strip() for c in m.group(2).split("|")]
            area, needs_cell = cells[0], cells[-1]
            if "all above" in needs_cell:
                needs = list(table_ids)
            else:
                needs = re.findall(ID, needs_cell)
            tasks[tid] = {"milestone": milestone, "area": area, "needs": needs, "text": line}
            order.append(tid)
            table_ids.append(tid)
            continue
        d = re.match(rf"^- \*\*({ID})\*\*:(.*)$", line)
        if d and d.group(1) in tasks:
            tasks[d.group(1)]["text"] += " " + d.group(2)
    return tasks, order


def closure(tasks, tid, seen=None):
    seen = set() if seen is None else seen
    for n in tasks.get(tid, {}).get("needs", []):
        if n not in seen:
            seen.add(n)
            closure(tasks, n, seen)
    return seen


def find_cycle(tasks):
    state = {}

    def visit(t, path):
        state[t] = 1
        for n in tasks.get(t, {}).get("needs", []):
            if state.get(n) == 1:
                return path + [n]
            if n in tasks and state.get(n) is None:
                c = visit(n, path + [n])
                if c:
                    return c
        state[t] = 2
        return None

    for t in tasks:
        if state.get(t) is None:
            c = visit(t, [t])
            if c:
                return c
    return None


def main():
    path = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parent.parent / "docs/plan/ROADMAP.md"
    tasks, order = parse(path.read_text(encoding="utf-8"))
    errors = []

    for t in order:
        for n in tasks[t]["needs"]:
            if n not in tasks:
                errors.append(f"{t} needs unknown task {n}")
            elif tasks[n]["milestone"] > tasks[t]["milestone"]:
                errors.append(f"{t} needs {n}, which is in a later milestone")

    cycle = find_cycle(tasks)
    if cycle:
        errors.append("dependency cycle: " + " -> ".join(cycle))
    else:
        for t in order:
            reach = closure(tasks, t)
            text = tasks[t]["text"]
            for pattern, provider in PROVIDERS:
                if provider == t or provider not in tasks:
                    continue
                hit = re.search(pattern, text)
                if hit and provider not in reach:
                    errors.append(f"{t} uses '{hit.group(0)}' but does not need {provider}, which creates it")
            if any(a in tasks[t]["area"] for a in CODE_AREAS) and t != TEST_PROVIDER and TEST_PROVIDER not in reach:
                errors.append(f"{t} is a code task but does not need {TEST_PROVIDER} (test scripts)")

    if errors:
        print(f"ROADMAP check FAILED ({len(errors)}):")
        for e in errors:
            print("  - " + e)
        sys.exit(1)
    print(f"ROADMAP check passed: {len(tasks)} tasks, no dependency problems.")


if __name__ == "__main__":
    main()
