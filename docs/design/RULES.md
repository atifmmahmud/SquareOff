# KickOff rules of play

This file is the single source of truth for play. Code follows it. If code and this file disagree, stop and ask.

## Needs Atif

Each row is a design call that the locked decisions leave open. The recommended default is already written into the rules below, so approving the PR approves this column.

| # | Question | Recommended default (in force) | Other options and their trade-off | Rule |
|---|---|---|---|---|
| 1 | Where are the 8 goal cells? | b1–e1 and b8–e8, inside the grid; corners a1, f1, a8, f8 stay playable | A goal row outside the grid: needs more than 48 cells and breaks the a1–f8 bytes | 1.2 |
| 2 | Movement shape | Rectangle: side and forward limits apply independently | Sum of both (diamond): less diagonal reach. Straight lines only: easier to read, much slower play | 3.2 |
| 3 | Do contests happen on pass-through cells or only the landing cell? | Every cell the ball enters | Landing only: long passes are never cut out, so defenders cannot screen | 6.3 |
| 4 | What starts a tackle? | A piece ends its move next to the opposing carrier | Moving onto the carrier's cell: clearer intent, but needs a push-back rule | 7.1 |
| 5 | Keeper movement zone, and where Save applies | Keeper stays in own rows 1–2 (or 7–8); Save applies only in the goal zone (b1–e2 or b7–e8) | Keeper confined to the goal zone: simpler, but Keeper Strength is never used. Keeper roams freely: more tactics, open goals | 4 |
| 6 | Is a keeper required? | Yes, exactly one, plus four outfield pieces; outfield duplicates allowed | No keeper required: any five literally, but keeperless teams make goals and Save/Reach unpredictable | 2.1 |
| 7 | Out of bounds | Ball stops in the last cell inside the pitch | Bounce off the wall: fun wall passes, harder to aim and preview. Throw-in: punishes wild kicks, adds a restart state | 6.4 |
| 8 | Match length | 2 halves x 10 turns per side | 8 per side: shorter, more draws. First to 3 goals: no fixed length | 9.1 |
| 9 | Tie | The match is a draw | Golden goal: a winner, unbounded length. Shootout: a winner, a new mode to build | 9.4 |
| 10 | Stopping a kickoff goal | No kick on a kickoff turn may reach the opposing goal | No restriction: a turn-one shot scores often. Formation wall only: cannot block every angle | 8.3 |
| 11 | Who restarts after an own goal? | Turns alternate within a half, so the team that did not just play restarts (half time still gives Away the kickoff) | Conceding team restarts: matches soccer, but gives two turns in a row and uneven turn counts | 9.3 |
| 12 | Surrounded carrier | 3 or more adjacent opponents when the carrier's team finishes its turn | All 8 neighbours: almost never happens. 2 or more: turnovers dominate | 7.3 |
| 13 | Contest odds | Attacker stat against holder stat, in direct proportion | Squared stats: favours the stronger piece more. Interceptor at half odds: passing becomes safer | 7.4 |
| 14 | Keeper reach | One cell around the keeper | Two cells: one keeper covers the whole goal mouth from c or d | 6.3 |
| 15 | May a piece that wins a tackle kick in the same turn? | Yes, if its team has not kicked yet | No kick until the next turn: tackling is weaker and the opponents get a turn to tackle back | 7.1 |
| 16 | Where does the power bar start? | At the tap distance (2 cells), after the 0.2 s tap window | From zero: simpler bar, but a slightly long tap becomes a 1-cell kick | 5.2 |

## 1. Pitch

### 1.1 Cells and orientation

The pitch is 6 columns (a–f, left to right) by 8 rows (1–8, bottom to top), and Home attacks toward row 8 while Away attacks toward row 1.

- Home (the gold team) defends row 1. Away defends row 8. Ends never swap, so one screen reads the same way all match.
- A cell's byte is `(row - 1) * 6 + column`, with a = 0 and f = 5.
- A **step** is a move to any of the 8 surrounding cells. Two cells are **adjacent** if they are one step apart.
- Example: a1 = byte 0, f1 = 5, a2 = 6, c4 = 20, f8 = 47. d5 is adjacent to c4; c6 is not.

```
      a    b    c    d    e    f
 8  [  ] [GG] [GG] [GG] [GG] [  ]   Away goal
 7  [  ] [zz] [zz] [zz] [zz] [  ]
 6  [  ] [  ] [  ] [  ] [  ] [  ]
 5  [  ] [  ] [  ] [  ] [  ] [  ]
 4  [  ] [  ] [  ] [  ] [  ] [  ]
 3  [  ] [  ] [  ] [  ] [  ] [  ]
 2  [  ] [zz] [zz] [zz] [zz] [  ]
 1  [  ] [GG] [GG] [GG] [GG] [  ]   Home goal
      GG = goal cell   GG + zz = goal zone
```

### 1.2 Goal cells

Home's goal is b1, c1, d1, e1 and Away's goal is b8, c8, d8, e8.

- There are 48 cells: 8 goal cells and 40 playable cells (48 - 8 = 40). The 40 are rows 2–7 (36 cells) and the corners a1, f1, a8, f8.
- "Playable" means not a goal cell: outfield pieces of either team may stand there. Goalkeepers are limited to their own end rows (4.1) and are the only pieces that may stand in their own goal cells.
- Example: a Home outfield piece may stand on a1 or c2, but never on c1 or c8.

### 1.3 Goal zone

A team's goal zone is its 4 goal cells plus the 4 cells directly in front.

- Home's zone is b1–e1 and b2–e2. Away's zone is b7–e7 and b8–e8.
- Example: a Home keeper on d2 is in the goal zone; on a2 it is not.

## 2. Teams and pieces

### 2.1 Team

Each team has five pieces: exactly one goalkeeper and four outfield pieces.

- Outfield pieces take **kickoff slots** 1–4 (see 8.2). From v0.4, any outfield archetype may fill any slot and may be picked more than once.
- Example: ninja, ninja, sumo, bull and a goalkeeper is a legal team. Five outfield pieces is not.

### 2.2 Occupancy

A cell holds at most one piece.

- The ball is either carried by one piece or loose on an empty cell.
- Example: with a piece on c4, no other piece may move to c4.

### 2.3 Stats

| Stat | Scale | What it does |
|---|---|---|
| Max Side Movement | 1–3 cells | Largest column change in one move |
| Max Forward Movement | 1–3 cells | Largest row change in one move, forward or backward |
| Shot Power | 1–10 | Ceiling of the kick bar |
| Kick Accuracy | 1–10 | Higher means the aim marker spins more slowly |
| Strength | 1–10 | Contests |
| Save/Reach | 1–10, keeper only (0 for outfield) | Keeper's contests inside own goal zone |

Default values for the generic pieces in v0.2 and v0.3:

| Piece | Side | Forward | Shot Power | Kick Accuracy | Strength | Save/Reach | Identity |
|---|---|---|---|---|---|---|---|
| Outfield | 1 | 2 | 5 | 5 | 5 | 0 | All-rounder that advances faster than it shifts across |
| Goalkeeper | 2 | 1 | 7 | 3 | 5 | 7 | Covers the goal sideways, kicks long and less accurately |

The keeper's Shot Power and Kick Accuracy differ from the outfield values so that the bar and marker differences can be seen before archetypes exist.

- Example: the outfield bar tops out at 5 cells and the keeper's at 6; the outfield marker takes 2.0 s per circle and the keeper's 1.6 s.

## 3. Turns and movement

### 3.1 A turn

On its turn a team may move each of its pieces at most once and make at most one kick, in any order, then presses Finish Turn.

- Every action takes effect immediately and is final. There is no undo.
- Contests are rolled at the moment they are triggered, so later actions in the same turn can react to the result.
- A turn with no actions is legal.
- The carrier may move then kick, or kick and leave the other pieces to move. A piece that has kicked cannot move later in that turn.
- A piece that receives a pass may still move (with the ball) if it has not moved yet, but the team cannot kick twice.
- Example: c4 passes to c6. The c4 piece is now fixed for the turn. The c6 piece, unmoved, may dribble to c7 but may not kick.
- Online only: when the turn timer (60 s, KO-038) runs out, Finish Turn happens with the actions already taken, and a kick still being charged is dropped. Hot-seat has no timer.

### 3.2 Movement

A piece moves to any empty, legal cell whose column differs by at most Max Side Movement and whose row differs by at most Max Forward Movement.

- Only the destination matters: pieces jump over pieces and the loose ball.
- A move must change cell. Selecting a piece and putting it back does not use its move.
- A carrier takes the ball with it.
- Example: an outfield piece (Side 1, Forward 2) on c4 may reach b2–b6, c2, c3, c5, c6 and d2–d6, if empty. It may not reach e4 or c7.
- Example: a Home outfield piece on c2 may not move to c1, a goal cell.

### 3.3 Picking up a loose ball

A piece that ends its move on the loose ball takes it, with no contest.

- Jumping over the ball does not pick it up.
- The new carrier may kick if its team has not kicked this turn.
- Example: the ball is loose on c5. A piece moves from c3 to c5, takes the ball, and may then kick. Moving from c4 to c6 leaves the ball on c5.

## 4. Goalkeeper

### 4.1 Movement zone

A goalkeeper may only stand in its own two end rows: a1–f2 for Home, a7–f8 for Away.

- Its own goal cells are included. Its normal movement limits apply.
- Example: the Home keeper on c1 (Side 2, Forward 1) may reach a1, b1, d1, e1 and a2–e2, if empty. It may not reach c3.

### 4.2 Where Save applies

A keeper standing in its own goal zone uses Save/Reach in every contest; anywhere else it uses Strength.

- This covers saves, tackles it makes and tackles made on it.
- Example: a Home keeper tackled on c2 defends with Save 7. The same keeper tackled on a2 defends with Strength 5.

## 5. Kicking: aim and power

### 5.1 Aim

A marker circles the carrier, and pressing the pointer locks its direction as one byte (0–255).

- Byte 0 points toward row 8, 64 toward column f, 128 toward row 1, 192 toward column a. These are pitch directions, the same for both teams. The angle is `byte * 360 / 256` degrees, clockwise.
- One full circle takes `1.0 + 0.2 * KickAccuracy` seconds. It turns clockwise.
- Example: Kick Accuracy 5 gives 2.0 s per circle. Pressing as the marker points at column f gives byte 64.
- To aim, tap your ball carrier twice: the first tap selects it and shows its move cells, the second starts the marker at byte 0. The next press, anywhere, locks the direction. There is no Kick button.
- A carrier that has already moved can still be tapped twice to aim. There is no aiming if the team does not have the ball or has already kicked.
- Example: the carrier moves from c4 to c6, is tapped once (selected, no move cells) and tapped again (the marker starts).

### 5.2 Power

A press released before 0.2 s is a **tap** (short pass); holding for 0.2 s or longer charges a bar that starts at the tap distance, rises to the piece's ceiling, falls back to zero and repeats until release.

- Ceiling in cells: `C = 2 + (ShotPower + 1) / 2`, integer division. Shot Power 1 gives 3, 5 gives 5, 7 gives 6, 10 gives 7.
- The bar does not move during the tap window. At 0.2 s it appears at 2 cells and moves at 5 cells per second in both directions.
- With `t` the hold time in seconds (`t >= 0.2`): `x = (2 + 5 * (t - 0.2)) mod (2 * C)`, then `barCells = x` if `x <= C`, else `2 * C - x`.
- Starting at 2 means a release just after the tap window never travels less than a tap. A 1-cell kick needs holding until the bar has come back down.
- Once pressed, releasing kicks. A legal kick cannot be cancelled.
- A tap sends power byte 0. A charged release sends `p = clamp(floor(255 * barCells / C + 0.5), 1, 255)`.
- Distance in cells: `d = 2` if `p = 0`, otherwise `d = (p * C + 254) / 255`, integer division.
- If the press is interrupted (the game loses focus or the touch is cancelled), no kick happens: the charge is dropped, the direction stays locked and the next press charges from the start. (Provisional, awaiting Atif.)
  - Example: the direction is locked at byte 64 and the player switches tabs while charging. On return the direction is still 64, and the next press charges again.
- Any highlighted band near the top of the bar is decoration and changes nothing.
- Example: with C = 5, a tap travels 2 cells. Holding 0.6 s puts the bar at 4 (`p = 204`, 4 cells), 0.8 s at 5 (`p = 255`, 5 cells) and 1.6 s back down at 1 (`p = 51`, 1 cell).

## 6. Kicking: ball flight

### 6.1 Path

The path is a list of d cells in which every cell is one step further along the longer axis of the aim, with the other axis rounded to the nearest cell.

So that both clients agree, the only floating-point step is rounding `dx` and `dy` (no byte gives a value near a .5 boundary); everything after it is integer arithmetic:

```
dx = round(1000 * sin(byte * PI / 128))     // columns
dy = round(1000 * cos(byte * PI / 128))     // rows
major = max(|dx|, |dy|)
for i in 1..d:
    column = startColumn + sign(dx) * ((2 * i * |dx| + major) / (2 * major))
    row    = startRow    + sign(dy) * ((2 * i * |dy| + major) / (2 * major))
```

The kicker's own cell is not part of the path. Diagonal kicks count steps, so they cover more ground than straight ones.

- Example: carrier on c4, byte 0, distance 3: path c5, c6, c7.
- Example: carrier on b4, byte 32 (45 degrees), distance 3: path c5, d6, e7.
- Example: carrier on c4, byte 13 (about 18 degrees), distance 3: path c5, d6, d7.

### 6.2 Illegal kicks

A kick is illegal if its first cell is off the pitch, or if it breaks the kickoff restriction in 8.3.

- The aim preview shows it as illegal. On release nothing happens and the marker starts circling again; the team's kick is not used.
- Example: a carrier on f4 aiming at byte 64 has no cell to the right, so the kick is illegal.

### 6.3 Resolving the path

The ball enters the path cells in order, and each cell is checked as below until something stops the ball.

1. **Save.** The opposing keeper gets one save contest per kick, at the first cell that is inside its goal zone and is its own cell or adjacent to it, provided the keeper is itself standing in that zone. If the keeper wins, it takes the ball into its own cell and the kick ends. (Skip this when the ball lands on the keeper outside a goal cell: step 3 hands it over.)
2. **Goal cell.** Entering a goal cell ends the kick. If the kicker's own keeper stands on that cell, it takes the ball. Otherwise it is a goal for the team attacking that end.
3. **Landing cell** (the last cell). A piece there, from either team, takes the ball with no contest. An empty cell leaves the ball loose.
4. **Pass-through cell.** An opposing piece there gets an interception contest. If it wins, it takes the ball and the kick ends. Teammates are passed through, and so is a keeper in its own goal zone (its chance is the save in step 1).

Examples (contest odds use default stats):

- Interception: c4 kicks north, distance 3, with an Away outfield piece on c6. At c6 it contests, Strength 5 against 5. If it loses, the ball goes on to c7.
- Landing: the same kick with distance 2 ends on c6, so the Away piece takes the ball with no contest.
- Save: d5 kicks north, distance 3, Away keeper on d8. d6 is outside the keeper's reach. d7 is in the zone and adjacent to d8, so the keeper saves with 7 against 5 and, if successful, holds the ball on d8.
- Goal past the keeper: e6 kicks north, distance 2, keeper on c8. e7 and e8 are two columns from the keeper, so e8 is a goal.
- One attempt only: if the keeper on d8 loses at d7, a ball that goes on into d8 is a goal.
- Own goal and back pass: Home on c3 kicks south, distance 2 (c2, c1). If the Home keeper is on c1 it takes the ball. Otherwise it is a goal for Away. A Home keeper on d1 gets no save against its own team's kick.

### 6.4 Out of bounds

A ball that would leave the pitch stops in the last cell inside it, which becomes the landing cell.

- There are no throw-ins or corners.
- Example: carrier on d5, byte 64, distance 4: path e5, f5. f5 is the landing cell.

## 7. Possession and contests

### 7.1 Tackle

When a piece ends its move adjacent to the opposing carrier, it must contest for the ball at once.

- If the mover wins, the ball passes to it. Neither piece moves.
- The winner may kick in the same turn if its team has not kicked yet: it is a carrier that moved and then kicks. It cannot move again, and a team that has already kicked gets no second kick.
- Each such move gets one tackle, so several pieces can tackle in one turn until one succeeds.
- A carrier moving next to opponents triggers nothing, and a piece that stays still does not tackle. A piece already adjacent can tackle by moving to another adjacent cell.
- Example: Away's carrier is on d5. A Home piece moves from b4 to c4, which is adjacent to d5, and contests Strength 5 against 5. If it wins and Home has not kicked this turn, it may kick from c4.

### 7.2 Other ways to gain the ball

Possession changes only through pickup (3.3), tackle (7.1), save, interception or landing (6.3), the surrounded turnover (7.3) and kickoff (8.1).

- Example: an Away piece standing next to a loose ball does not own it until it moves onto it or the ball lands on it.

### 7.3 Surrounded carrier

If, when the carrier's team finishes its turn, 3 or more opponents are adjacent to the carrier, the ball passes to one of them with no roll.

- It goes to the adjacent opponent with the highest stat, measured as in 7.4: Save/Reach for a keeper standing in its own goal zone, Strength for every other piece. Ties go to the lowest cell byte.
- This is checked only at that moment, so the carrier's team always has a turn to move or pass out. It is not checked on a turn that ended with a goal.
- A turnover on turn 20 happens, and is then cleared by the half-time reset (9.2). A turnover on turn 40 happens, but the match is over and the score cannot change.
- Example: Home's carrier is on c5 with Away outfield pieces on b6, c6 and d4. Home presses Finish Turn without moving or kicking, and the ball goes to d4 (byte 21, lower than b6 = 31 and c6 = 32).
- Example: Home's carrier is on c7 with the Away keeper on c8 and Away outfield pieces on b6 and d6. Home finishes its turn, and the ball goes to the keeper: it is in its own goal zone, so it counts Save/Reach 7 against 5 for the others.

### 7.4 Contest odds

The piece trying to take the ball wins with probability `A / (A + B)`, where A is its stat and B is the other piece's stat.

| Contest | A | B |
|---|---|---|
| Tackle | Tackler | Carrier |
| Interception | Interceptor | Kicker |
| Save | Keeper | Kicker |

The stat is Strength, or Save/Reach for a keeper in its own goal zone (4.2). A kicking keeper in its own zone therefore uses Save/Reach as B.

- The roll uses a seeded xorshift whose state `x` is an unsigned 32-bit integer (C# `uint`) held in the match state: `x ^= x << 13; x ^= x >> 17; x ^= x << 5`, with seed 0 replaced by 1. The new `x` gives `roll = x % (A + B)`, and the taker wins if `roll < A`. One contest uses one roll. The state is never reset during a match.
- Example: a keeper with Save 7 against a kicker with Strength 5 saves when `roll` is 0–6 out of 0–11 (58%).

## 8. Kickoff

### 8.1 Who kicks off

Home kicks off the first half, Away kicks off the second, and after a goal during a half the team that did not just play kicks off.

- The team kicking off has the ball and takes the turn.
- Half time overrides the goal restart: Away kicks off the second half whoever scored or played last, so Away takes both turn 20 and turn 21.
- Example: Home scores on turn 7. Away takes turn 8 from its kickoff positions.

### 8.2 Positions

At every kickoff all pieces and the ball return to these cells.

| Piece | Home kicking off | Home defending | Away kicking off | Away defending |
|---|---|---|---|---|
| Goalkeeper | c1 | c1 | d8 | d8 |
| Slot 1 | b3 | b3 | e6 | e6 |
| Slot 2 | e3 | e3 | b6 | b6 |
| Slot 3 | d3 | c2 | c6 | d7 |
| Slot 4 | c4 (ball) | d2 | d5 (ball) | c7 |

Away's cells are Home's rotated half a turn (a becomes f, row r becomes 9 - r).

- No defending piece starts adjacent to the kickoff carrier.
- Example: at the first kickoff Home's slot 4 carries the ball on c4 while Away stands on d8, e6, b6, d7 and c7.

### 8.3 No goal from the kickoff turn

On a kickoff turn, a kick whose path includes an opposing goal cell is illegal.

The first turn after any kickoff is a kickoff turn. Without this, the kickoff team could move and shoot before the defence has had a turn.

- The check uses the path only, whether or not someone might stop the ball first.
- Example: on a kickoff turn the carrier moves to c6 and aims north with distance 2 (c7, c8). The kick is illegal. Distance 1 (c7) is legal.

## 9. Match

### 9.1 Length

A match is two halves of 20 turns each, 10 per team, with turns alternating within each half.

- Home takes the odd turns in the first half (1–19); Away takes the odd turns in the second (21–39). The only place a team plays twice in a row is half time (Away, turns 20 and 21).
- Example: the HUD reads "Half 1, turn 10 of 10" for Away on match turn 20.

### 9.2 Half time and full time

When a half's 20th turn finishes, play stops where it is: after turn 20 everything resets for Away's kickoff, and after turn 40 the match ends.

- Nothing carries over except the score and the random state. A ball in flight always resolves before the half ends.
- Example: a goal on turn 20 counts, then half time starts.

### 9.3 Goals

A goal is scored only by a kick that enters a goal cell (6.3), and it ends the turn immediately.

- Remaining moves are forfeited, Finish Turn is applied automatically, and the next turn is a kickoff (8).
- After a goal the next turn waits for a Start turn button, pressed by the team that kicks off, so the players can see the goal and the new kickoff before play continues. Until it is pressed, no piece can be selected and Finish Turn is unavailable. Start turn changes no match state, so it is not part of a `TurnBatch`.
- Carrying the ball never scores: outfield pieces cannot enter goal cells, and a keeper moving in its own goal cells with the ball concedes nothing.
- A ball entering a goal cell from any side counts, including along the goal line from a corner.
- Own goals count for the other team. Turns still alternate within the half, so the team that benefited kicks off (after turn 20, Away kicks off regardless).
- Example: the Home keeper on b1 kicks east, byte 64, distance 1, into c1. The keeper is no longer on a cell the ball enters, so it is an Away goal.
- Example: a carrier on a8 kicks east, byte 64, distance 1, into b8. With no keeper in reach it is a Home goal.

### 9.4 Result

The team with more goals wins, and equal scores are a draw.

- Example: 2–2 after turn 40 is a draw, with no extra time.
