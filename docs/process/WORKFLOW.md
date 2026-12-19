# KickOff workflow

How work moves from a roadmap task to albissus.ca/kickoff. Agents follow this exactly. Atif can follow it by hand too.

## Roles

| Who | Does | Never does |
|---|---|---|
| Lead (main Claude Code session, `kickoff-lead`) | Picks tasks, creates issues and branches, hands work to a specialist, runs checks, opens PRs, sends PRs to the reviewer, merges approved feature PRs, runs releases up to the human gate | Writes large features itself, merges to `main`, publishes the site without Atif's go |
| Specialists (`gameplay-dev`, `netcode-dev`, `ui-ux-designer`, `art-director`, `web-release`) | Implement one task on the branch they are given, write tests, run checks, commit | Switch branches, push, open or merge PRs |
| Reviewer (`code-reviewer`) | Reviews one PR against its task's "Done when", RULES.md, the architecture rules and WebGL limits. Returns APPROVED or CHANGES REQUESTED with file:line findings | Edits code |
| Atif | Repo settings, Photon App ID, Unity license, Editor-only steps, design and art sign-off, approves every release and every site publish | |

Subagents cannot start other subagents in Claude Code, which is why the lead is the main session and not a subagent.

## Branches

```
main      ●─────────────────────────●──────────────── tagged v0.1.0, v0.2.0 ...
           \                       / (merge commit, "Release vX.Y.Z")
develop     ●───●───●───●───●───●─●
                 \ /     \ /     \
feature/KO-###    ●       ●       ● (squash-merged)
```

- `main`: only release merges. Every commit on `main` is a tagged release.
- `develop`: integration. Every feature lands here by PR.
- Task branches: `feature/KO-###-slug`, `chore/`, `design/`, `art/`, `fix/`. One task per branch. Cut from the latest `develop`.
- Hotfix (rare): `fix/KO-###-slug` from `main`, PR into `main` as a patch release, then merge `main` back into `develop`.
- Website repo (`albissus/albissus.github.io`): branch `kickoff/vX.Y.Z` from its `main`, PR into its `main`. GitHub Pages serves `main`.

## Commits

Conventional Commits with the task ID: `feat(KO-014): lock piece on placement`. Types: feat, fix, refactor, test, docs, chore, art, design, build.

## Task loop

1. **Start of milestone.** Lead runs `python scripts/check-roadmap.py` and stops if it fails. Then it creates a GitHub Milestone `vX.Y.Z` and one issue per task from ROADMAP.md (title `KO-### Title`, body = the table row plus its "Done when", labels = area, `atif` label if a human step is involved).
2. **Pick.** Next open issue in the current milestone whose "Needs" are all merged. Order comes from Needs, never from the ID number. Tasks with no dependency on each other may run in parallel in separate git worktrees.
3. **Pre-flight.** On `develop`, confirm every script, document, type and asset the task will use (including whatever its "Done when" uses to check the work) already exists. If something is missing, the roadmap is wrong: do not branch or start. Report which task should create it and propose the Needs fix to ROADMAP.md (a `chore/` PR that must pass `check-roadmap.py`).
4. **Branch.** `git switch develop && git pull --ff-only && git switch -c feature/KO-###-slug`.
5. **Human step first.** If the task has `[atif]`, the lead tells Atif exactly what to do and waits.
6. **Build.** Lead hands the specialist: task ID, issue body, branch name, relevant RULES.md sections. Specialist implements, adds tests, runs `scripts/run-tests.ps1` (Unity must be closed for batchmode; otherwise Atif runs Test Runner and reports), commits.
7. **Self-check.** Lead runs tests again and, for anything visual or build-related, `scripts/build-webgl.ps1`.
8. **PR.** `git push -u origin HEAD` then `gh pr create --base develop --title "KO-### Title" --body-file` using `.github/pull_request_template.md`, with `Closes #<issue>`.
9. **Review.** Lead starts `code-reviewer` with the PR number. The reviewer reads `gh pr diff`, the issue, RULES.md, runs tests, and posts its verdict with `gh pr review <n> --comment` (GitHub does not let an account approve its own PR, so the verdict is a comment that starts with `APPROVED` or `CHANGES REQUESTED`).
10. **Fix loop.** On CHANGES REQUESTED the same specialist fixes on the same branch, lead pushes, reviewer re-reviews. After three rounds without approval the lead stops and asks Atif.
11. **Merge.** On APPROVED with tests passing: `gh pr merge <n> --squash --delete-branch`, then `git switch develop && git pull --ff-only && git fetch --prune`. PRs labelled `atif` (scene changes, design sign-off, art sign-off) wait for Atif to merge.
12. **Branch cleanup.** Only `main` and `develop` live long. GitHub deletes merged head branches automatically (repo setting), and the overnight runner deletes local branches whose remote is gone. Never delete `main` or `develop`.

## Unattended mode

`scripts/auto/kickoff-auto.ps1` runs every night from 1:00 AM. It starts the lead headless once per task, one task after another, until 7:15 AM (last start), a nightly cap, a blocker or a usage limit. At the end it writes `_kickoff-auto/reports/night-YYYY-MM-DD.md`, which a scheduled cloud task turns into Atif's morning report. Nobody can answer questions in these runs, so:

1. Do exactly one task per invocation, then stop. The runner starts the next one.
2. Pick the next open issue whose "Needs" are merged and that has no `[atif]` step and no `atif` label. If none qualifies, end with `KICKOFF-IDLE: <what Atif needs to do to unblock>`.
   Do the pre-flight check before branching. A missing tool or file ends the run with `KICKOFF-BLOCKED: roadmap dependency error, <task> needs <thing> from <task>`, before any branch, PR or usage is spent on the task.
3. Never run a release, never merge into `main`, never touch the albissus.github.io repo, never merge a PR labelled `atif`.
4. If anything needs Atif partway (Unity lock, a rule RULES.md does not cover, a third failed review, missing key), push the branch, leave the PR open with a comment explaining what is needed, and end with `KICKOFF-BLOCKED: <one sentence>`.
5. On success (reviewer APPROVED, tests pass, squash-merged into `develop`) end with `KICKOFF-DONE: KO-### merged as PR #n`.
6. Always finish on a clean `develop` (`git switch develop && git pull --ff-only`), or the next run will skip.

A `KICKOFF-BLOCKED` or `KICKOFF-IDLE` result writes `_kickoff-auto/BLOCKED.txt` and ends the night. No further nights run until Atif deletes that file, so the runner never spends usage on the same blocker twice. `_kickoff-auto/` is kept out of git through `.git/info/exclude`.

## Release (develop → main → site)

Run with `/kickoff-release vX.Y.Z`. The lead stops at the two human gates.

1. **Milestone audit.** All milestone issues closed. Reviewer runs a milestone audit on `develop` (tests, build, every "Done when" ticked).
2. **Version bump PR into develop.** Branch `chore/REL-X.Y-version-bump`: `PlayerSettings.bundleVersion = X.Y.Z`, `CHANGELOG.md` entry generated from merged PR titles. Normal review loop.
3. **Release PR.** `gh pr create --base main --head develop --title "Release vX.Y.Z"` with the changelog as body. Reviewer gives a release review.
4. **Gate 1, Atif approves the release.** Then `gh pr merge <n> --merge` (merge commit, keeps the history readable on `main`).
5. **Tag and build.** `git switch main && git pull`, `git tag -a vX.Y.Z -m "KickOff vX.Y.Z"`, `git push origin vX.Y.Z`. Build WebGL from the tag with `scripts/build-webgl.ps1`. Zip `Builds/WebGL/kickoff/` as `KickOff-vX.Y.Z-webgl.zip`.
6. **GitHub Release.** `gh release create vX.Y.Z KickOff-vX.Y.Z-webgl.zip --title "KickOff vX.Y.Z" --notes-file` (changelog section). Pre-1.0 releases get `--prerelease`.
7. **Site PR.** In `D:\Career\Albissus\albissus.github.io`: branch `kickoff/vX.Y.Z` from `main`; replace `kickoff/` with the new build (index.html comes from the template, so no hand edits); update the KickOff card in `index.html` (button label, version tag, image if changed); serve with `python -m http.server 4173` and check the page loads the game with no console errors. PR into the site's `main`. Reviewer checks links, paths, file sizes (each file under 100 MB, GitHub's hard limit), and that NeuroViz still loads.
8. **Gate 2, Atif approves the publish.** Merge. Wait for the Pages deploy, then open https://albissus.ca/kickoff/ and play one turn.
9. **Close.** Close the milestone. Note anything learned in RULES.md or this file through a normal PR.

## Unity specifics agents must respect

- Always commit `.meta` files with their assets. Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`, `Builds/`.
- Do not hand-edit `.unity` or `.prefab` YAML beyond trivial field changes. Prefer runtime composition, ScriptableObjects, or an Editor generator method run with `-executeMethod`.
- Batchmode fails if the Editor has the project open. If it is open, ask Atif to close it or to run the test/build himself.
- WebGL: no threads, no `System.IO` file writes, no synchronous web requests, audio starts only after a user gesture, PUN 2 must use WSS.
- Game logic stays in `KickOff.Core` with no `UnityEngine` reference. If a rule needs Unity, the design is wrong.
