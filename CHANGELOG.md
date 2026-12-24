# Changelog

## v0.2.0 (2026-12-23)

Hot-seat playable: a full 40-turn match for two players on one screen. v1.5.0 was a temporary test release, so numbering continues from 0.2.0.

### In the game
- Possession contests: weighted random on Strength, with Save/Reach for a keeper in its own goal zone (KO-019).
- Goals, score, kickoff reset, two halves and the match result (KO-020). After a goal the next turn waits for a Start turn button.
- Surrounded ball carrier loses the ball to the strongest adjacent opponent (KO-022).
- HUD with score, half and turn counter, whose turn, and Finish Turn with a confirm (KO-023).
- Contest popup showing the odds, then the winner (KO-024).
- Power bar with a per-player ceiling and a sweet-spot band (KO-025).
- Ball and piece animation, cosmetic only (KO-021).
- Main menu: Play local, Play online (disabled until v0.3), How to play (KO-026).
- Hover, refused-press cues, done and ball-carrier badges (KO-027).
- How-to-play overlay and first-turn hints (KO-028).
- First art pass: pitch, ball and UI skin (KO-030).
- A pass reminder line and a blinking ball whenever the team to play can still kick (#78).
- Smaller, flatter prompts in one box at the top; the contest popup moves to the top too (#78).
- Web page text now describes the hot-seat match.

### Not yet
- No online play (v0.3.0) and no character stats (v0.4.0).
- Known layout issues at 360x640 and 1280x800 (#74, #63).
- Tested in Chrome only (KO-031); Edge, Firefox and Safari not yet checked.

### Under the hood
- Optional CI (KO-006) skipped: tests run with `scripts/run-tests.ps1`.
- Rules 7.3 and 9.3 updated for keeper contests, turn 20 and 40 turnovers and the Start turn button.

## v1.5.0 (2026-12-18)

First tagged release: an early preview. It is not a playable match yet.

### In the game
- The pitch, goals, both teams and the ball (KO-011), with placeholder art and IBM Plex fonts (KO-008).
- Select and move the gold pieces (KO-013, KO-014).
- Aim, tap or hold, and kick the ball (KO-016, KO-017, KO-018).

### Not yet
- No Finish Turn button, so only the gold team can act.
- No contests, saves, goals or score.

### Under the hood
- Rules of play (KO-007), `Cell`, board and match state (KO-009, KO-010), turn batches and replay (KO-015).
- Unity 6 upgrade, project structure, build scripts (KO-001 to KO-004).
- Themed web page (KO-005, KO-012), with build files named by content hash and Tab left to the page.
- Optional CI moved to v0.2.0 (KO-006).
