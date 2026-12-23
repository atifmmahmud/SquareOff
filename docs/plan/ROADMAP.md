# KickOff development roadmap

KickOff is the product name. SquareOff is the repo. Turn-based 5-a-side grid soccer, Unity 6 (6000.0.69f1), top-down 2D, Photon PUN 2, shipped as WebGL to https://albissus.ca/kickoff/.

This file is the spec. Status lives in GitHub Issues and Milestones (one issue per task, created by the lead at the start of each milestone). Rules of play live in `docs/design/RULES.md` once KO-007 lands. Process lives in `docs/process/WORKFLOW.md`.

## How to read a task

| Field | Meaning |
|---|---|
| ID | `KO-###`. Used in branch names, commits, PR titles and issues. |
| Area | DEV gameplay code, NET connectivity, DES game design, UI, UX, ART, AUD audio, WEB website and WebGL page, OPS repo/build/release, QA testing |
| Agent | Which subagent does the work (see `.claude/agents/`). `atif` means a human step. |
| Branch | `feature/KO-###-slug`, `chore/...`, `design/...`, `art/...`, `fix/...`. Always cut from `develop`, always PR back into `develop`. |
| Needs | Tasks that must be merged first. |
| Done when | Acceptance criteria the reviewer checks. |

Execution order comes from **Needs**, not from the ID number. A task's Needs must list every earlier task whose output it uses, including tools used to check its "Done when" (test and build scripts, RULES.md, STYLE.md, data types). A task may never rely on anything a task further down the graph creates. `scripts/check-roadmap.py` enforces this; see "Dependency rules" below.

Tasks marked **[atif]** need you at some point (Editor-only setup, account keys, sign-off). The lead stops and asks; it does not guess.

## Architecture the tasks assume

- `Assets/_Project/Scripts/Core` (asmdef `KickOff.Core`, `noEngineReferences: true`): pure C# rules. Board, Cell (a1 to f8), MatchState, TurnBatch, Rules, seeded RNG. All game logic lives here and is covered by EditMode tests.
- `KickOff.View`: sprites, animation, camera. Reads state, never decides rules. Animation is cosmetic.
- `KickOff.Input`: Unity Input System pointer actions (mouse and touch, so WebGL on phones works later).
- `KickOff.UI`: HUD, menus, popups (uGUI + TextMeshPro).
- `KickOff.App`: composition root (bootstrapper and controllers) that joins Core, View and Input; nothing else references it except the editor generators and tests.
- `KickOff.Net`: Photon. Sends and receives `TurnBatch`; feeds the same command path the hot-seat mode uses.
- `KickOff.Editor`: build script, scene/prefab generators. `KickOff.Tests.EditMode`: tests.
- Scenes are thin. A bootstrapper composes the match at runtime from prefabs and ScriptableObjects so agents rarely touch `.unity` YAML.
- Render pipeline: URP with the 2D Renderer (gives 2D lights for the v2 effects without a migration later).

## Milestone overview

| Release | Name | Ships to albissus.ca/kickoff as |
|---|---|---|
| v0.1.0 | Foundation and pipeline | Themed page with the board rendering. Proves branch → PR → release → site end to end. |
| v0.2.0 | Hot-seat playable | Full match, two players on one screen. |
| v0.3.0 | Online multiplayer | Two browsers, room codes, Photon. |
| v0.4.0 | Characters and team select | Six archetypes plus goalkeeper, any-five team builder. |
| v1.0.0 | Launch | Art, audio, onboarding, polish, final page. |
| later | v2 cards and animated character effects, v3 AI, v4 ML-Agents | Not tasked yet. |

---

## v0.1.0 Foundation and pipeline

| ID | Area | Task | Agent | Branch | Needs |
|---|---|---|---|---|---|
| KO-000 | OPS | Create `develop` from `main`, protect `main` and `develop` **[atif]** | lead + atif | none (repo settings) | |
| KO-001 | OPS | Commit the pending Unity 2022.3 → 6000.0.69f1 upgrade | lead + atif | `chore/KO-001-unity6-upgrade` | KO-000 |
| KO-002 | OPS | Repo hygiene: `.gitattributes` (LFS for art/audio, eol rules), UnityYAMLMerge, PR template, README | web-release | `chore/KO-002-repo-hygiene` | KO-001 |
| KO-004 | OPS | Batchmode scripts: `scripts/run-tests.ps1`, `scripts/build-webgl.ps1`, `BuildScript.BuildWebGL` (works on the project as it is today) | web-release | `chore/KO-004-build-scripts` | KO-002 |
| KO-003 | OPS | Project structure, asmdefs, Input System, URP 2D, EditMode test assembly, remove 3D physics prototype scripts to `_Legacy` | gameplay-dev | `chore/KO-003-project-structure` | KO-004 |
| KO-005 | WEB/UI | Unity WebGL template `Albissus-KickOff` (themed page, loader, fullscreen, mobile note) | web-release | `feature/KO-005-webgl-template` | KO-004 |
| KO-007 | DES | Lock open rules and write `docs/design/RULES.md` **[atif sign-off]** | ui-ux-designer | `design/KO-007-rules-spec` | KO-000 |
| KO-008 | ART | Style guide + placeholder sprite kit (pitch tiles, team discs, ball, highlights) | art-director | `art/KO-008-placeholder-kit` | KO-003 |
| KO-009 | DEV | `Cell` type: a1–f8 parse/format, byte encode/decode, neighbours, tests. Replaces `GridSquare` enum | gameplay-dev | `feature/KO-009-cell-type` | KO-003 |
| KO-010 | DEV | `Board` + `MatchState`: players, ball, possession, kickoff layout, goal cells from RULES.md | gameplay-dev | `feature/KO-010-board-state` | KO-007, KO-009 |
| KO-011 | DEV | View: render pitch and pieces from `MatchState`, ortho camera that fits any aspect ratio | gameplay-dev | `feature/KO-011-board-view` | KO-008, KO-010 |
| KO-012 | WEB | Site: KickOff card in "Our work" + `/kickoff/` page wired to the build. PR stays open until REL-0.1 Gate 2 **[atif]** | web-release | albissus repo `kickoff/KO-012-page` | KO-005, KO-011 |
| REL-0.1 | OPS | Release v0.1.0 (see WORKFLOW.md) | lead + atif | `chore/REL-0.1-version-bump` | all above |

Done when, per task:

- **KO-000**: `develop` exists on origin. Branch protection on `main` and `develop` requires a PR. Default branch for PRs is `develop`.
- **KO-001**: Atif opens the project once in 6000.0.69f1 and confirms it compiles. Everything under `Packages/`, `ProjectSettings/` and the TMP upgrade is committed. `Library/`, `Logs/`, `UserSettings/`, `obj/` stay untracked.
- **KO-002**: `.gitattributes` with LFS for `*.png *.psd *.wav *.ogg *.mp3 *.ttf`, `* text=auto`, `*.unity *.prefab *.asset merge=unityyamlmerge`. PR template present. README explains how to open, test, build.
- **KO-003**: Folder layout under `Assets/_Project/`. Six asmdefs as listed above with correct references. `com.unity.inputsystem` and URP installed, 2D Renderer asset assigned, Active Input Handling = Input System. Old scripts moved to `Assets/_Legacy/` and excluded from builds. `BuildScript.cs` moved into the `KickOff.Editor` asmdef. `scripts/run-tests.ps1` (from KO-004) passes and `scripts/build-webgl.ps1` still builds.
- **KO-004**: Runs before KO-003, on the project as it is, so every later task can compile, test and build through these scripts (overnight runs may only start Unity through them). `scripts/run-tests.ps1` compiles the project and runs EditMode tests headless (zero tests is a pass), exits non-zero on a compile error or failed test, and prints the log tail. `BuildScript.cs` sits in `Assets/_Project/Scripts/Editor/` (special Editor folder, no asmdef yet; KO-003 adds one). `scripts/build-webgl.ps1` builds to `Builds/WebGL/kickoff/` with Brotli compression, Decompression Fallback on (GitHub Pages sends no `Content-Encoding`), Data Caching on, product name KickOff, Unity's default page for now (KO-005 switches it to the themed one). Both scripts read `UNITY_EXE`.
- **KO-005**: Template matches `albissus.github.io/neuroviz/index.html` structure (header with `albissus / kickoff` crumb, stage, loader with progress bar, error banner, About section, footer). KickOff theme layered on Albissus tokens: see "KickOff page theme" below. Loader uses Unity template variables, not hard-coded file names. Works at 360 px width. `BuildScript` now builds with this template.
- **KO-007**: RULES.md answers each open question with one rule and an example: goal cell coordinates; whether contests trigger on pass-through cells or the landing cell only; out-of-bounds; goalkeeper movement zone; whether Save applies only in the goal zone; one required goalkeeper per team or not; match length (proposed default: 2 halves × 10 turns per side); kickoff positions; surrounded carrier turnover; tie handling; default stat values for the generic pieces used before archetypes exist (v0.2 and v0.3). Atif approves in the PR.
- **KO-008**: `docs/art/STYLE.md` (palette, team colours that are colour-blind safe, sizes in pixels per unit, import settings). Sprites in `Assets/_Project/Art/Placeholder/` generated from simple shapes, 100 PPU, point or bilinear filtering stated. IBM Plex Sans and Mono imported as TextMeshPro font assets (OFL licence noted in `docs/art/CREDITS.md`) so every UI task has the brand fonts.
- **KO-009**: `Cell.Parse("b4")`, `cell.ToString()`, `Cell.FromByte`, `ToByte` round-trip for all 48 cells. Invalid input throws. 100% test coverage of the type.
- **KO-010**: `MatchState` is a plain serialisable class, clone-able, with `ComputeHash()` (used later for desync checks). Every piece carries a `PlayerStats` with all six stats, filled from RULES.md defaults, so movement, marker, charge and contest tasks in v0.2 have real stats long before archetypes arrive in v0.4. Tests for kickoff layout and goal-cell lookup.
- **KO-011**: Pitch, goal cells, ten pieces and ball drawn from state. Camera keeps the whole pitch visible at 16:9, 4:3 and 9:16. No physics components in the scene.
- **KO-012**: The albissus site serves `main` live, so this PR is prepared and reviewed but merged only at REL-0.1 Gate 2. New `work-feature` article for KickOff under `#our-work` (below NeuroViz), with image, tag "Web game · Multiplayer", short copy and "Play KickOff" button. `/kickoff/` holds the build output. Page loads locally via `python -m http.server 4173` with no console errors.

---

## v0.2.0 Hot-seat playable

| ID | Area | Task | Agent | Needs |
|---|---|---|---|---|
| KO-013 | DEV | Movement rules: side and forward limits, occupancy, goal-cell restrictions, tests | gameplay-dev | KO-010 |
| KO-014 | DEV/UX | Select and move: pointer select, highlight valid cells, place and lock, moved state | gameplay-dev | KO-011, KO-013 |
| KO-015 | DEV | Turn state machine and `TurnBatch` command log (hot-seat uses the same path online will) | gameplay-dev | KO-013, KO-014 |
| KO-016 | DEV | Trajectory marker: spins around carrier, speed from Kick Accuracy, direction quantised to a byte | gameplay-dev | KO-014, KO-015 |
| KO-017 | DEV/UI | Charge kick: tap vs hold, bar ceiling from Shot Power, modulus cycle, power quantised to a byte | gameplay-dev | KO-016 |
| KO-018 | DEV | Kick resolution: direction + power → cell path (grid traversal), loose ball, out of bounds per RULES.md, tests | gameplay-dev | KO-015, KO-017 |
| KO-019 | DEV | Possession and contests: seeded weighted random on Strength, Save in goal zone, tests with fixed seeds | gameplay-dev | KO-018 |
| KO-020 | DEV | Goals, score, kickoff reset, halves, match end and result | gameplay-dev | KO-019 |
| KO-021 | DEV | Ball and piece animation: Vector2 lerp with SmoothStep, cosmetic only, never gates state | gameplay-dev | KO-018 |
| KO-022 | DEV | Surrounded carrier turnover edge case | gameplay-dev | KO-019 |
| KO-023 | UI | HUD: score, half and turn counter, whose turn, Finish Turn with confirm | ui-ux-designer | KO-015 |
| KO-024 | UI | Contest popup: shows probability split, then the winner | ui-ux-designer | KO-019 |
| KO-025 | UI | Power bar visuals: per-player ceiling, sweet-spot band near the top | ui-ux-designer | KO-017 |
| KO-026 | UI | Main menu: Play local, Play online (disabled), How to play | ui-ux-designer | KO-023 |
| KO-027 | UX | Feedback pass: hover, invalid move feedback, greyed moved pieces, ball carrier badge | ui-ux-designer | KO-014 |
| KO-028 | UX | How-to-play overlay and first-turn hints | ui-ux-designer | KO-026 |
| KO-029 | UX/QA | Hot-seat playtest script and session, tuning notes into RULES.md **[atif plays]** | ui-ux-designer + atif | KO-020 |
| KO-030 | ART | First art pass: pitch, ball, UI skin | art-director | KO-008 |
| KO-031 | QA | WebGL smoke test: Chrome, Firefox, Safari, Edge; load time and memory noted | web-release | KO-020 |
| KO-006 | OPS | Optional CI: GitHub Action running EditMode tests on PRs (GameCI). **Skipped by Atif on 2026-12-22: no Unity licence secret will be added.** Tests run through `scripts/run-tests.ps1` instead | web-release | KO-003, KO-004 |
| REL-0.2 | OPS | Release v0.2.0, site button becomes "Play (local beta)" | lead + atif | all above |

Done when (key criteria; the issue body carries the full list):

- Every rule in RULES.md that the milestone covers has at least one EditMode test.
- A full match can be played to a result in the WebGL build with mouse only.
- Undo does not exist anywhere. Pieces lock when placed.
- `TurnBatch` holds the whole turn (moves, optional kick with direction byte and power byte) and replaying a match's list of batches from the same seed reproduces the same final hash (test).
- The power bar and marker speed visibly differ between a high-stat and low-stat piece.
- **KO-006**: Workflow runs on `pull_request` to `develop`, caches `Library/`, reports test results. Skipped cleanly if the license secret is missing. (Task skipped, see its row; not required for REL-0.2.)

---

## v0.3.0 Online multiplayer

| ID | Area | Task | Agent | Needs |
|---|---|---|---|---|
| KO-032 | NET | Spike: import PUN 2 into Unity 6, connect from a deployed WebGL build over WSS **[atif: Photon App ID]** | netcode-dev | REL-0.2 |
| KO-033 | NET | Connect, create room with a 4-letter code, join by code, quick match | netcode-dev | KO-032 |
| KO-034 | NET | Room setup: match seed and sides in room properties, ready check, start | netcode-dev | KO-033 |
| KO-035 | NET | `TurnBatch` byte serialisation, send on Finish Turn, receive and apply through the hot-seat path | netcode-dev | KO-034 |
| KO-036 | NET | Desync guard: state hash after every turn, master snapshot resync on mismatch | netcode-dev | KO-035 |
| KO-037 | NET | Disconnect, rejoin within a window, forfeit after timeout, leave match | netcode-dev | KO-035 |
| KO-038 | NET/DES | Online turn timer (default proposed 60 s, auto Finish Turn) | netcode-dev | KO-035 |
| KO-039 | UI | Online screens: lobby, room code with copy button, waiting, opponent thinking, connection status, errors | ui-ux-designer | KO-033 |
| KO-040 | UX | Opponent turn replay: their moves animate one by one, then the kick, then the contest | ui-ux-designer | KO-035 |
| KO-041 | QA | Two-browser and two-device test matrix, throttled network test | netcode-dev | KO-037 |
| KO-042 | WEB | Page copy for online play, share-a-room instructions | web-release | KO-039 |
| REL-0.3 | OPS | Release v0.3.0 | lead + atif | all above |

Done when: two browsers on different networks finish a match with identical final hashes; closing one tab mid-match produces the defined rejoin/forfeit result; the Photon App ID is not committed in plain text to a public repo (Photon App IDs are client-side by nature, so this means it lives in `PhotonServerSettings` and Atif decides whether the repo is public).

---

## v0.4.0 Characters and team select

| ID | Area | Task | Agent | Needs |
|---|---|---|---|---|
| KO-043 | DES | Archetype stat sheet: ninja, pirate, samurai, sumo, monkey, bull, goalkeeper. Six stats each, balance targets **[atif sign-off]** | ui-ux-designer | REL-0.3 |
| KO-044 | DEV | `ArchetypeDefinition` ScriptableObjects that fill each piece's `PlayerStats` (replacing the RULES.md defaults) and drive visuals | gameplay-dev | KO-043 |
| KO-045 | DEV | Team builder model: any five, keeper rule per RULES.md, validation, tests | gameplay-dev | KO-044 |
| KO-046 | NET | Team selections synced in room properties before kickoff | netcode-dev | KO-045 |
| KO-047 | UI/UX | Team select screen (local and online) | ui-ux-designer | KO-045 |
| KO-048 | UI | Piece inspect card: stats on hover or long press | ui-ux-designer | KO-044 |
| KO-049 | ART | Character sprites for 7 archetypes, team-colour tint mask, idle bob **[atif approves look]** | art-director | KO-043 |
| REL-0.4 | OPS | Release v0.4.0 | lead + atif | all above |

---

## v1.0.0 Launch

| ID | Area | Task | Agent | Needs |
|---|---|---|---|---|
| KO-050 | ART | Final art pass: pitch, UI skin, icons, menu backgrounds | art-director | REL-0.4 |
| KO-051 | ART | Generic juice: kick trail, goal burst, contest clash (character-specific effects stay in v2) | art-director | KO-050 |
| KO-052 | AUD | SFX and music, volume settings, WebGL audio unlock on first input | art-director | REL-0.4 |
| KO-053 | UX | Guided tutorial match | ui-ux-designer | REL-0.4 |
| KO-054 | UX | Settings: audio, confirm-before-finish toggle, reduced motion | ui-ux-designer | KO-052 |
| KO-055 | UX | Accessibility: colour-blind-safe teams with shape cues, keyboard play path, readable text sizes | ui-ux-designer | KO-050 |
| KO-056 | OPS | WebGL size and performance: stripping, texture compression, budget under 20 MB compressed, 60 fps on a mid laptop | web-release | KO-050, KO-051, KO-052 |
| KO-057 | UX | Touch and portrait layout on phones | ui-ux-designer | KO-056 |
| KO-058 | QA | Full regression and release-candidate playtest **[atif]** | lead + atif | all above |
| KO-059 | WEB | Final KickOff page: screenshots, gameplay GIF, how to play, credits, Open Graph image | web-release | KO-058 |
| REL-1.0 | OPS | Release v1.0.0 | lead + atif | all above |

---

## Dependency rules

1. **Needs is the order.** The lead picks work by Needs, never by ID. IDs are names, not a sequence.
2. **Use only what already exists.** If a task's work or its "Done when" uses a script, document, type, asset or account, the task that creates it must be in its Needs (directly or through another task).
3. **Tools before the work that needs them.** Test and build scripts (KO-004), RULES.md (KO-007), STYLE.md and fonts (KO-008), `PlayerStats`/`MatchState` (KO-010), `TurnBatch` (KO-015) and the Photon spike (KO-032) are created before anything that uses them.
4. **Nothing goes live early.** Anything that publishes (merging into `main`, the albissus site) waits for its release gate.
5. **Checked by a script.** `python scripts/check-roadmap.py` fails on unknown IDs, cycles, a task needing a task in a later milestone, and any use of a known tool or artifact without its creator in the task's Needs. The lead runs it at the start of every milestone and whenever this file changes; the reviewer runs it on any PR that touches this file.
6. **Pre-flight before every task.** Before branching, the lead confirms on `develop` that every tool and file the task will use exists. If one is missing, the plan is wrong: do not start, report `KICKOFF-BLOCKED: roadmap dependency error, <task> needs <thing> from <task>`, and propose the Needs fix.

## KickOff page theme

Used by KO-005 (Unity WebGL template, so the build outputs a themed `index.html`) and KO-012 / KO-059 (site card and page).

- Shell: identical Albissus header, footer, IBM Plex Mono/Sans, `--ink #1c1c1c`, `--paper #fafaf8`, `--gold #f59e0b` for primary buttons and focus rings. Crumb reads `albissus / kickoff`.
- KickOff layer: `--pitch #0f5132` (deep pitch green) for the stage background, `--pitch-line rgba(250,250,248,0.18)` chalk lines, `--home #f59e0b` and `--away #38bdf8` team accents (these must match the in-game team colours from STYLE.md).
- Motif: a faint 6 × 8 chalk grid behind the stage title, with the two goal mouths drawn, built in CSS (no image).
- Loader: three Albissus dots that roll like a ball along a chalk line, progress bar in gold.
- About section: three cards (Move, Kick, Contest) and a controls list, same component classes as NeuroViz.
- Respects `prefers-reduced-motion`. Text contrast AA on the green.

## Release flow summary

Feature PRs squash-merge into `develop`. A release is a version-bump PR into `develop`, then a PR from `develop` into `main` titled `Release vX.Y.Z` (merge commit, no squash), a `vX.Y.Z` tag and GitHub Release with the WebGL zip, then a PR in the albissus repo that copies the build into `/kickoff/`. Full steps in `docs/process/WORKFLOW.md`.
