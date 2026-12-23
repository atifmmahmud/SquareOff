# WebGL smoke test, v0.2 (Chrome only)

Task KO-031 (issue #48). Only the Chrome part was run. Edge, Firefox and Safari were not tested.

## Summary

The build loads, starts and plays in Chrome with no console errors and no uncaught exceptions. A full match (40 turns, mouse only) was played from the menu to the "Full time" screen. Selecting, moving, aiming, charging a kick, a tackle with the contest popup, the Finish Turn confirm, Help, half time and Back to menu were all exercised. A goal and the Start turn button were not reached (see "Not exercised").

Nothing is badly broken. The findings below are layout and page-copy problems, plus a version number that looks wrong.

| Browser | Result | Notes |
|---|---|---|
| Chrome 159.0.8154.113 (Windows 11, headless, throw-away profile) | Pass with findings | This report |
| Edge | not tested | Out of scope for this run |
| Firefox | not tested | Not installed on this machine |
| Safari | not tested | Cannot run on Windows |

## What was tested

- Date: 2026-12-22.
- Commit: `83fe71cf9ff49b216135f80d96f1ae3240fa9771` (develop at KO-030, #72). Built with `scripts/build-webgl.ps1` on this commit, clean tree.
- Machine: Windows 11 Home 10.0.26300, 32 GB RAM. Chrome 159.0.8154.113 started with `--headless=new --remote-debugging-port` and a fresh `--user-data-dir` (not the real profile), driven over the DevTools protocol with real `Input.dispatchMouseEvent` mouse events. Headless Chrome reports `Renderer: WebKit WebGL`, `OpenGL ES 3.0 (WebGL 2.0 (OpenGL ES 3.0 Chromium))`. The real GPU path was not checked.
- Server: `python -m http.server` from `Builds/WebGL/kickoff`. It sends no `Content-Encoding` header, as GitHub Pages does, so the build's Decompression Fallback is what ran. Chrome's console confirms it: "You can reduce startup time if you configure your web server to add `Content-Encoding: br`..." for the framework, data and wasm files.
- Build size on disk: 10 files, 10.3 MB (script output). Largest file: wasm, 7.6 MB. Nothing near the 100 MB GitHub limit.

| File | Bytes |
|---|---|
| Build/...wasm.unityweb | 7,624,390 |
| Build/...data.unityweb | 2,985,010 |
| Build/...framework.js.unityweb | 71,156 |
| Build/...loader.js | 117,365 |
| index.html | 12,021 |
| TemplateData (css, 2 png, ico, OFL txt) | 42,210 |

## Measurements (Chrome, 1280x800, one run each, local server)

| Measure | Value |
|---|---|
| Time from navigation to loader hidden, cache disabled | 3.0 s (4.9 s in an earlier headed run with Chrome's default settings) |
| Same, repeat load with cache enabled | 1.3 s (data file served from Unity cache after a 304) |
| Transfer, cache disabled | 10.9 MB over 15 requests (wasm 7.62, data 2.99, framework 0.07, loader 0.12, fonts and page ~0.1) |
| Transfer, repeat load | about 0 bytes (everything cached; data revalidated with a 304) |
| WebGL context | Created: WebGL 2.0 (OpenGL ES 3.0). Rendering worked |
| JS heap used (`performance.memory`) | 64.7 MB at the menu, 64.7 to 66.5 MB during play, 65.6 MB after a full 40-turn match. No growth trend seen |
| Failed network requests | None. The only response without a normal 200 was the 304 on the repeat load |
| Console errors, exceptions | None |

Note: `performance.memory` only counts the JS heap. The wasm linear memory (the Unity heap) is not in it, so real memory use is higher. It was not measured.

### Canvas size

| Viewport | Canvas (CSS px) | Page overflow |
|---|---|---|
| 360x640 | 303 x 540 | None (document scrollWidth 345) |
| 1280x800 | 1048 x 588 | Vertical scroll only |
| 1920x1080 | 1382 x 777 | Vertical scroll only |

### Console output

Warnings (6 per load, repeated each load), verbatim:

```
rendering WebGL: INVALID_ENUM: getInternalformatParameter: invalid internalformat
```

Messages logged as plain `console.log` but starting with "ERROR:", on each load:

```
ERROR: Shader
Hidden/CoreSRP/CoreCopy shader is not supported on this GPU (none of subshaders/fallbacks are suitable)
ERROR: Shader
Hidden/Universal/HDRDebugView shader is not supported on this GPU (none of subshaders/fallbacks are suitable)
```

These two shaders are URP editor and debug shaders. Nothing visible was missing from the game, so they are probably harmless, but they are noise to check in other browsers.

Other messages: the three "Content-Encoding: br" notes (expected with this server), `[UnityCache] ... successfully downloaded and stored in the browser cache`, the Unity engine start-up lines (engine 6000.0.69f1, PhysX single-threaded) and `RenderGraph is now enabled`.

## Findings

No finding stops the game from loading or playing. Ordered by how much a player would notice.

1. **The page text describes an old build.** The lede above the game says "In this preview you can play the gold team's first turn ... There are no interceptions, saves, goals or turn passing yet, so it can't be played as a match." The build is a full hot-seat match. The title pill also says "Early preview" and the side note in the help list says "(in this preview, gold pieces only)". Source: `Assets/WebGLTemplates/Albissus-KickOff/index.html` lines 62 to 63 and 124. Reproduce: load the page and read the header.
2. **The build reports version 1.5.0.** `ProjectSettings/ProjectSettings.asset` has `bundleVersion: 1.5.0`, and the built `index.html` contains `productVersion: "1.5.0"`. The template shows the version in the footer, so this is the number visitors will see for a v0.2.0 release. Reproduce: view the page source of the built `index.html`.
3. **360x640: the HUD covers the top of the pitch.** The score panel sits over the Away goal row (row 8), so the Away keeper is mostly hidden, and part of row 7 is under it (`img/chrome-360-match.png`). The bottom bar (Finish Turn, the confirm or the Full time result) sits right under row 1; it did not hide the Home keeper in the match view, but the taller Full time bar touches the bottom edge of the pitch. This is the risk listed in issue #63. Cells in the middle rows are not covered and were clickable.
4. **360x640: the contest popup covers about three pitch rows.** The "Tackle on c5" popup spans rows 6 to 8 at the top of the pitch, over the Away pieces, and its detail text is about 10 px high (`img/chrome-360-contest-popup.png`). It disappears by itself after about 3 s.
5. **1280x800: the game does not fit above the fold.** The game frame starts about 320 px down the page and is about 590 px tall, so a player must scroll to see the whole pitch. Mouse clicks work after scrolling. The page's sticky header also hides the top of the lede when scrolled (visible in every 1280 screenshot).
6. **1280x800: "Keep playing" is clipped.** In the Finish confirm, the label wraps to two lines and "playing" is cut off by the bottom of the button (`img/chrome-1280-finish-confirm.png`). It is fine at 360 and 1920.
7. **1280x800: the kick label can sit on a neighbouring piece.** "kick 2 / max 5" is drawn under the carrier and covered the next piece at b5 for a moment while charging (`img/chrome-1280-kick-charge.png`). It is readable, but it hides that piece.
8. **1280x800: contest popup covers rows 7 and 8** (the Away goal area) while it shows (`img/chrome-1280-contest-popup.png`). The contested cell in this test (a5) was not covered, but a contest in rows 7 or 8 would be.
9. **Help text is cut off with no scroll hint.** At 1280x800 each Help page shows about 6 lines and cuts the next line in half at the bottom (`img/chrome-1280-help.png`). The mouse wheel scrolls it, but nothing shows that it can scroll. At 360x640 the whole page fits.
10. **Minor, visual.** Pieces that have moved turn dark brown (gold team) or dark blue (Away) with a tick. Dark brown on the dark-green pitch has low contrast. This matches the design intent ("done"), so it is only a note.
11. **Build setting differs from the brief.** The built files have hashed names (`2133aa35...data.unityweb`). The build brief says "Name Files As Hashes off". The site works either way, so it only matters if that was a deliberate rule.
12. **Not reproduced, mentioned for honesty.** In the first headed Chrome window (the one the user could also see) the game started a match and moved pieces without any input from my script. This is probably the real mouse over that window. I killed that window and repeated everything in a headless window, where nothing happened without a scripted click. I did not confirm the cause.

Nothing was found for: dead input, a stuck turn, a crash, a blank canvas, a failed request.

## Exercised

Driven with mouse events at 1280x800 unless noted.

- Page load and loader hidden, with and without cache.
- Menu: Play local (works), Play online (disabled, "Coming in v0.3"), How to play (not clicked at the menu; Help in the match was).
- First-turn hint panel, "Got it" dismiss (hints show once per page load, as designed).
- Select a piece, valid-cell dots, move it, "done" tick.
- Ball carrier: tap twice to start the marker, press to lock, hold to charge, release to kick (bar label "kick 2 / max 5"). The ball moved to its new cell.
- Finish Turn, confirm popup, Finish and Keep playing buttons (Finish only clicked).
- Away turn: pickup of a loose ball by moving onto it.
- Tackle: moving next to the carrier showed the contest popup ("Tackle on a5", 50% against 50%, Strength 5 each, "Away held on to the ball"), which cleared by itself.
- Help overlay: open, Next to page 4, Close. Scroll with the mouse wheel.
- A full match to the end: 40 turns with Finish Turn only after the first moves, half time (Away kicks off, "Half 2, turn 1 of 10"), then "Full time: Draw, 0-0" with a Back to menu button, which returned to the menu. Play local worked again after that.
- At 360x640: menu, match, select and move, Finish confirm, Help, a tackle popup, Full time bar.
- At 1920x1080: menu and match with hint panel.

## Not exercised

- A goal and the Start turn button. A goal is not reachable on the kickoff turn and needs a timed aim on the spinning marker, which I could not do reliably with scripted clicks.
- The goalkeeper Save contest and the surrounded-carrier turnover.
- Touch input (only mouse was used), fullscreen button, keyboard, audio.
- Real GPU rendering, frame rate and the Unity (wasm) memory heap.
- Other browsers (see the table). The site on GitHub Pages was not tested either; this ran from a local server.
- The 360x640 and 1920x1080 sizes were checked with a browser size override, not on a real phone or monitor.

## Screenshots

| File | What it shows |
|---|---|
| `img/chrome-1280-menu.png` | Menu at 1280x800 |
| `img/chrome-1280-match-hint.png` | Match start with the first-turn hint |
| `img/chrome-1280-kick-charge.png` | Charging a kick (see finding 7) |
| `img/chrome-1280-finish-confirm.png` | Finish confirm (see finding 6) |
| `img/chrome-1280-contest-popup.png` | Tackle popup (see finding 8) |
| `img/chrome-1280-help.png` | Help page 1 (see finding 9) |
| `img/chrome-1280-full-time.png` | Full time result |
| `img/chrome-360-menu.png` | Menu at 360x640 |
| `img/chrome-360-match.png` | Match at 360x640 (see finding 3) |
| `img/chrome-360-finish-confirm.png` | Finish confirm at 360x640 (fits) |
| `img/chrome-360-contest-popup.png` | Tackle popup at 360x640 (see finding 4) |
| `img/chrome-360-help.png` | Help at 360x640 (fits) |
| `img/chrome-360-full-time.png` | Full time at 360x640 (HUD over row 8, result bar at the bottom edge) |
| `img/chrome-1920-menu.png` | Menu at 1920x1080 |
| `img/chrome-1920-match-hint.png` | Match at 1920x1080 (no overlaps seen) |

What the screenshots show, in short: 1280x800 and 1920x1080 have no overlaps over the pitch except the popup in finding 8. At 360x640 the pitch is a 303 x 540 canvas, the cells are about 47 px, and the HUD covers the Away goal row.
