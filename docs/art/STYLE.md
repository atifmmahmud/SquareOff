# KickOff style guide

Flat, high-contrast top-down pieces on a deep green pitch. Menus and the web page use the Albissus brand (ink, paper, gold, IBM Plex); the pitch and pieces carry the KickOff look.

## Palette

| Name | Hex | Use |
|---|---|---|
| ink | `#1c1c1c` | outlines, text on light or team colours |
| paper | `#fafaf8` | ball, selection, text on the pitch |
| gold | `#f59e0b` | primary buttons and focus rings |
| **home** | `#f59e0b` | Home team (same value as gold, `--home` on the site) |
| **away** | `#38bdf8` | Away team (`--away` on the site) |
| pitch | `#0f5132` | pitch cells, camera background (`--pitch`) |
| pitch-alt | `#125b39` | every other cell |
| goal-mouth | `#0a3723` | goal cells |
| chalk | paper at 18% | lines (`--pitch-line`) |
| valid | `#bbf7d0` | legal destination |
| invalid | `#f87171` | illegal destination |

`--home`, `--away`, `--pitch` and `--pitch-line` in ROADMAP.md "KickOff page theme" must stay equal to the rows above.

## Team colours and colour blindness

Orange against blue stays distinct with red-green colour blindness. The two have almost the same brightness, so **colour is never the only cue**:

| Team | Colour | Shape |
|---|---|---|
| Home | home | circle |
| Away | away | rounded square |

The goalkeeper keeps its team's shape and colour and adds a target pattern: a broad ink ring and a paper dot. Anything else that names a team (HUD, popups) pairs the colour with the same shape or the team name.

Contrast on the pitch: home and away are both 4.4:1 on pitch and 3.8:1 on pitch-alt, and ink on either team colour is 7.9:1. Use ink, not paper, for text on a team colour.

Highlights differ by shape as well: selected is four corner brackets, valid is a dot, invalid is a cross.

## Units and sizes

- **100 pixels per unit.** One grid cell is 1 world unit, so a1 to f8 is a 6 x 8 unit pitch.
- The smallest supported screen is 360 CSS px wide, about 60 px a cell in portrait and less in a short landscape window. Keep every cue readable at 40 px a cell.
- Sprite pivots are centred.

| Sprite | Pixels | Notes |
|---|---|---|
| `spr_pitch_a`, `spr_pitch_b` | 100 x 100 | checker; use `a` where column + row (both from 0) is even. Mowing bands 25 px tall and one level of grain on the palette colour (mean unchanged), 2 px chalk on each edge at 22% |
| `spr_goal_home` | 100 x 100 | b1 to e1; net of diagonal cords 20 px apart with knots, a paper goal line and a gold bar on the bottom edge |
| `spr_goal_away` | 100 x 100 | b8 to e8; same net, blue bar on the top edge |
| `spr_piece_home`, `spr_piece_away` | 100 x 100 | token about 0.84 units across |
| `spr_piece_home_keeper`, `spr_piece_away_keeper` | 100 x 100 | goalkeeper |
| `spr_ball` | 48 x 48 | 0.44 units across; ink outline, paper body, shaded crescent low right, ink pentagon panels |
| `spr_highlight_selected`, `_valid`, `_invalid` | 100 x 100 | one cell |
| `spr_square` | 100 x 100 | white; scale and tint for lines (goal zone, halfway line) and fills |
| `spr_ui_panel` | 64 x 64 | 9-sliced, border 24: ink at 92% with a paper hairline edge |
| `spr_ui_button`, `_hover`, `_pressed`, `_disabled`, `_focus` | 64 x 64 | 9-sliced, border 24; see "UI skin" |

## UI skin (KO-030)

Runtime-built uGUI (HUD, popup, menu) uses `UiSkin` (`Scripts/UI/UiSkin.cs`): the panel and button sprites above, type Sliced with `pixelsPerUnitMultiplier` 0.5 so the 24 px corners are 48 reference units on the 1920 x 1080 canvas. Sprites are pre-coloured, so the Image colour stays white and the Button transition is Sprite Swap. If a sprite is missing the views keep their old flat colours.

| State | Look | Not colour alone because |
|---|---|---|
| normal | gold face, lit top edge, shaded bottom edge | baseline |
| hover | paper face with an inner gold ring | double edge |
| pressed | gold sunk in a thick ink frame, shadow on top | frame thickness |
| disabled | grey, diagonal hatch, dashed paper edge | hatch and dashes |
| focus (selected) | paper ring outside the ink edge | outer ring |

Text on buttons stays ink on gold, paper or focus gold (7:1 or better). Every label is ink, including on the disabled grey (about 3.2:1); the hatch and dashed edge, not the text, tell a disabled button apart. Panels and buttons are generated in `ArtKitGenerator.Pass1.cs`; change shapes there.

## Drawing the board (KO-011)

Load sprites by name from `Resources`; no scene or prefab reference is needed:

```csharp
Sprite ball = Resources.Load<Sprite>("Placeholder/spr_ball");
```

The files are in `Assets/_Project/Art/Placeholder/Resources/Placeholder/`.

| Sorting order | What |
|---|---|
| 0 | pitch and goal cells |
| 10 | chalk lines |
| 20 | valid and invalid highlights |
| 30 | pieces |
| 40 | selection brackets |
| 50 | ball |
| 60, 61 | aim marker: ink edge, then paper |
| 70, 71, 72 | power bar: ink back, paper fill, ink cell marks |

- The aim marker is an arrow built from `spr_square` (a shaft and a diamond tip), from the edge of the carrier's token to 0.85 units out, turned about the carrier (`BoardView`).
- The power bar is plain `spr_square` parts by the carrier, 0.22 units per cell of the ceiling, so a stronger kicker has a longer bar (`BoardView`; KO-025 polishes it).

- A carried ball sits at the carrier's position plus (0.28, -0.28), so the piece stays readable. A loose ball sits at the cell centre.
- Set the camera background to pitch, which hides any hairline between tiles.
- Chalk lines from `BoardView` are paper at 35% (KO-030, was 18%).
- Sprites are pre-coloured: leave the renderer colour white. A piece that has moved is greyed by tinting it (50% grey, `BoardView`), not with new sprites.

## Filtering, atlas and compression

- **Bilinear** filtering, no mipmaps, wrap Clamp, Full Rect mesh, sRGB.
- One atlas, `PlaceholderAtlas.spriteatlasv2`: max 2048, padding 4, no rotation, no tight packing.

| Platform | Setting |
|---|---|
| WebGL (the only shipped target) and Editor | default: Compressed, High Quality (BC7 or DXT, chosen by Unity) |
| Any later native target | add an override then; do not ship uncompressed |

Sprite source max size is 128. Larger final art may go to 512 per sprite, and every atlas stays at 2048 or below.

## Fonts

IBM Plex, imported as static TextMeshPro SDF assets (see `CREDITS.md`).

| Asset | Use |
|---|---|
| `IBMPlexSans-Regular SDF` | body text |
| `IBMPlexSans-SemiBold SDF` | headings and buttons |
| `IBMPlexMono-Regular SDF` | score, turn counter, cell names, crumb |

```csharp
TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts/IBMPlexSans-Regular SDF");
```

TMP's default font is still LiberationSans, so set the font on every text object. The assets hold printable ASCII, Latin-1, curly quotes, dashes, bullet, ellipsis, arrows and the minus sign. A new character means adding it to `ArtKitGenerator.CharacterSet`, deleting the SDF asset and regenerating (which gives the asset a new GUID unless its `.meta` is kept).

## Naming

`spr_` sprites, `vfx_` effects, `sfx_` sounds, `mus_` music, in lower snake case: `spr_piece_home_keeper`. Font assets keep the foundry's name.

## Regenerating the placeholders

Menu **KickOff > Art > Generate Placeholder Kit**, or in batchmode `-executeMethod KickOff.Editor.ArtKitGenerator.Generate`. The code is `Assets/_Project/Scripts/Editor/ArtKitGenerator.cs` and `ArtKitGenerator.Pass1.cs` (grass, net, UI skin): change shapes and colours there, not in the PNGs.

## Final art (later tasks)

Final character art replaces the piece sprites and is approved by Atif before it merges.

- 256 x 256 PNG with alpha, imported at 256 PPU so it still fills one cell; the character fits inside the team shape.
- Poses: idle (required); move, kick and keeper save (optional).
- Team tint: a greyscale base plus `_mask` PNG marking the areas that take the team colour. The team shape stays as a base under the character.
- Files: `Assets/_Project/Art/Characters/<name>/spr_<name>_<pose>.png`, stored through Git LFS.
- Original work or a licence that can be shown, recorded in `CREDITS.md`. No likeness of existing characters or brands.
