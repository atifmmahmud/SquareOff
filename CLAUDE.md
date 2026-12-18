# KickOff (repo: SquareOff)

Turn-based 5-a-side grid soccer in Unity 6000.0.69f1, top-down 2D, Photon PUN 2, shipped as WebGL to https://albissus.ca/kickoff/.

Read before doing anything:
- `docs/plan/ROADMAP.md`: every task, its branch name, dependencies and "Done when".
- `docs/process/WORKFLOW.md`: branches, PRs, review, release, site publish.
- `docs/design/RULES.md` (after KO-007): the rules of play. Code follows this file. If code and RULES.md disagree, stop and ask.
- `docs/art/STYLE.md` (after KO-008): palette, team colours, sprite sizes.

## You are the lead

This main session is the lead (`.claude/agents/kickoff-lead.md` has the full brief). Commands: `/kickoff-next` runs one task end to end, `/kickoff-release vX.Y.Z` runs a release.

Delegate implementation to the specialists in `.claude/agents/`. Send every PR to `code-reviewer`. Never push to `main` or `develop` directly. Never merge into `main` or publish the website without Atif saying yes in this conversation.

## Locked decisions (do not reopen without Atif)

- Pitch 6 columns (a–f) × 8 rows (1–8), 8 goal cells, 40 playable. Cells named a1–f8, sent over the network as one byte.
- Turn: move any pieces once each, placement is final, no undo. Ball carrier may move then kick or kick then others move. Finish Turn commits.
- Kick: spinning trajectory marker (speed from Kick Accuracy), hold-to-charge power bar with a ceiling from Shot Power that cycles back down past max. Tap is a short pass.
- Contests: weighted random on Strength; goalkeeper uses Save/Reach in the goal zone.
- Stats: Max Side Movement, Max Forward Movement, Shot Power, Kick Accuracy, Strength, Save/Reach (keeper only). No Speed stat.
- Roster: ninja, pirate, samurai, sumo, monkey, bull (+ goalkeeper). Any five, any position.
- Networking: PUN 2. One RPC per turn carrying a `TurnBatch`. State updates on receipt; animation is cosmetic.
- Rendering: top-down 2D, Vector2 lerp with SmoothStep for movement.

## Local tools

- `UNITY_EXE` points at the Unity 6000.0.69f1 editor (set in `.claude/settings.json`).
- `scripts/run-tests.ps1`, `scripts/build-webgl.ps1` (after KO-004).
- `gh` must be installed and logged in as the repo owner.
- Website repo: `D:\Career\Albissus\albissus.github.io` (added as an extra working directory).
