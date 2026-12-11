# Daylight, the tiled ground and the game's interface: design

Date: 2026-12-11. Status: proposed, waiting for the student's approval.

## Why

The student played with the new models and found three things wrong:

- **The board is too dark.** Dusk was chosen on the idea that the magic would light the scene,
  but little in the game glows, so dusk just reads as dark. The game switches to **day**.
- **The interface looks like a program, not a game, and it is messy.** All of it is to be
  redone: the top bar, the build bar, the right panel and the hover tips.
- **The ground is a flat sheet.** It should be tiles you can see, since this is a tile game,
  with zones that change it across the map.

The aim is "as good as it can get". The look is left to the designer ("you're free to design").

## What the student decided

- Day, not dusk, all game long (no day-night cycle).
- Tiles are always visible.
- Zones change the ground across the map, and they **match the gameplay**: they come from what
  the map really holds, so they are as random as the map is.
- The interface looks like part of the world (stone, wood, parchment, gold), not a clean overlay.
- The build bar shows the real models.
- Glowing pieces light the tiles round them; routes, powered towers and this wave's entry
  points are lit too.
- The approaches: real tiles for the ground, interface frames rendered in Blender, and the
  lighting below ("your picks").

## Goals

1. A bright, warm daytime board on which every tile, deposit, wall tier, tower and route can be
   told apart at a glance.
2. Ground made of real low-poly tiles in the same style as the models, with zones read from
   the map.
3. An interface that looks like a game's: fewer things on screen at once, grouped, framed in
   the world's materials, with the models in the build bar.
4. Light that shows what matters: the glowing pieces, the routes, the powered towers, the
   entries.

## Non-goals

- No game rule changes. Everything here is view only (`Assets/Scripts`, `Tools/blender`, assets
  and scene settings). Nothing in `Assets/Thesis` changes, the replays and telemetry stay byte
  for byte the same, and the EditMode tests must still pass.
- No enemy models (enemies keep their present look; a separate job).
- No sound, no animation pass beyond what the interface needs to feel alive (a hover lift, a
  press).
- No day-night cycle, no weather.

## Anti-goals (a failure even if it works)

- **The board becomes harder to read.** Mood never wins over legibility: the study depends on
  players seeing tiles, deposits, routes and power. If a zone colour hides a route line or a
  deposit, the zone colour changes.
- **The interface hides something the player could do before.** Every action of today's HUD
  stays reachable.
- **The pieces stop matching.** Painted 2D art next to low-poly models, or a ground in another
  style, is the mismatch this work exists to remove.
- **Visual randomness touches the game's random numbers.** Zone patterns and tile variants use
  their own hash of the map seed and the tile (as `BoardArt.TileHash` does), never the
  simulation's streams (I1).

## Constraints

- Before the build freeze (I7). After it, nothing here may change.
- The study build is Windows, Mono (D5). The renderer is URP, `PC_Renderer` in **Forward+**
  already (rendering mode 2), so many small lights are allowed without a per-object limit.
- The interface is uGUI built in code (`DeckBar`, `HudOverlay`, `TowerShopPanel`,
  `DamagePanel`, `HudArt`; about 3,000 lines). It stays built in code; only its look and
  layout change, and its sprites now come from files.
- Every model and picture is made by a script in `Tools/blender`, so it can be made again.
- Keep the fallbacks: if a model or sprite is missing, the old primitive or code-drawn shape
  appears, as with the towers today.

## Approaches considered

**Ground.**
- **A. Real tiles (chosen).** Low-poly bevelled slabs made in Blender, a few variants per
  zone, merged into a few meshes when the map loads. The bevels show the grid; the ground
  matches the models.
- B. A texture painted from the map data on a flat plane: cheaper, but flat under 3D models,
  which is today's problem.
- C. A tileset from SpriteCook: richer, but painted 2D art beside low-poly models.

**Interface.**
- **A. Frames rendered in Blender (chosen).** Stone, wood, parchment and gold pieces modelled
  low-poly, rendered to images, nine-sliced; the build bar uses renders of the models. One tool
  and one style for everything, nothing to license.
- B. A SpriteCook UI kit: richer painted frames, but a sign-in, terms to check for the study
  build, and a likely painted-versus-3D mismatch.
- C. Keep drawing shapes in code, better: fastest, but it is what looks like a program now.

Every interface approach includes a new layout: the mess is mostly layout.

**Lighting.** One sensible way: a sun, sky ambient, small real lights on the glowing pieces, and
glowing markers on the ground for routes, power and entries (more lights for those would cost
frame time for nothing).

## The design

### 1. Daylight

- **Sun:** warm white `#FFF1D6`, intensity about 1.3, about 50° above the horizon, coming from
  the upper left behind the camera so the faces the camera sees are lit and shadows fall down
  and to the right. Soft shadows on; shadow distance fitted to the board.
- **Ambient:** a gradient (sky `#A9C8E8`, horizon `#C9C2B0`, ground `#6B6050`), so shadows are
  cool blue-grey, never black.
- **Post:** bloom down (intensity about 0.3, threshold about 1.1) so daylight does not wash out
  but the glowing pieces still bloom; neutral tonemapping; a little more saturation.
- **Beyond the board:** a ring about six tiles wide of darker grass with clumps of low-poly
  trees and rocks, fading into a haze colour, so the board sits in a world and not in a void.

### 2. The day palette

The shared colours were chosen for dusk and are too blue for day. They move to warm daylight
colours; **each tower's own colour stays as it is** (it names the tower), and the level-ring
colours stay.

| Use | Dusk (now) | Day |
|---|---|---|
| stone: top, face, shadow | `#7B8091` `#5D6170` `#474A57` | `#B9B4AA` `#9A958C` `#7D7870` |
| rock: light, mid, dark | `#4B5470` `#3A4159` `#2C3247` | `#8C8378` `#736B62` `#5C554E` |
| timber, iron, gold, obsidian, fire | unchanged | unchanged |

The palette lives in `Tools/blender/common.py`; changing it and running the export scripts
remakes every tower and board piece. The tower-art skill and the two art specs get a dated note
("day since 2026-12-11").

### 3. The ground

**Tiles.** Every board tile is a slab 2 units square and about 0.15 thick with a small bevel,
its top at today's ground height, so walls, towers and the hover marks sit where they sit now.
Slabs are a little under 2 units wide, so a thin dark seam runs between them: that seam is the
grid. Each zone has three or four variants (a slight tilt or height step, a chipped corner) and
a few scattered details (grass tufts, pebbles, flowers, veins) so a field of one zone does not
look stamped. Blender script `Tools/blender/env/ground.py`; exports to
`Assets/Resources/Environment/Ground_*.fbx`.

**Zones**, decided per tile in this order (first match wins), all from data the map holds:

| Zone | Where | Look |
|---|---|---|
| Edge road | the two-tile ring where nothing is built | packed earth and worn cobbles, a border you can see without the white line |
| Entry scorch | the entries of **this** wave, while it is planned and running | scorched, cracked tiles with an ember glow (see §4) |
| Quarry | within one tile of a deposit | dug earth with ore veins; more gold in the veins the richer the deposit (yield 2 to 4) |
| Scree | next to a rock | rubble and gravel, so ridges rise out of the ground |
| Core yard | within two tiles of the core, once it is placed | trodden earth and flagstones round the keep |
| Field | everything else | meadow, dry grass and bare dirt in patches, from a value noise of the map seed |

Ore is placed at random from the seed but its richness grows with distance from the middle
(`MapGenerator.PlaceClusters`), so the quarries show where the rich ore is wherever it lands.
The core is placed by the player anywhere, so the yard follows it rather than the middle.

**Building it.** A new view `GroundView` (in `Assets/Scripts`) reads the `MapData` when the map is
made, picks each tile's zone and variant, and merges the slabs into one mesh per zone
(32-bit indices; 2,304 tiles). The core yard and entry scorch are re-laid when the core is
placed and when a wave is planned. The flat ground plane stays as the fallback when the models
are missing. The white build-border line goes; the edge road replaces it.

### 4. Lights and markers

- **Real point lights**, no shadows, on: the brazier (orange), the frost tower (sky blue), the
  shard (teal), the pylon (lime, small), the keep (warm gold), each deposit (gold, small; off when
  it runs dry) and the entry scorch (ember). Range about one and a half tiles; bright enough to
  see by day. An unpowered tower's light dims with its glow, as its emission does now.
- **Routes:** today's magenta lines become glowing ribbons laid on the ground, a little wider,
  in each enemy kind's colour as now, with a slow flow along them toward the core.
- **Powered towers:** a faint lime rune circle on the tile of each powered tower; none on an
  unpowered one, so unpowered towers stand out. The power links keep their present meaning, drawn
  as thin glowing threads.
- **Entries:** the scorched tiles above, plus a glowing gate mark at the edge for each entry of
  this wave.

### 5. The interface

**The look: "the war table".** Parchment panels in wooden frames for information, stone plaques
for status, gold trim for the one thing to press next (Start wave). Each piece is a small
low-poly object in `Tools/blender/ui/`, rendered straight on with soft light onto a transparent
background and nine-sliced in Unity. The set:

- panel (parchment in a wood frame), plaque (stone), tab (wood), card (parchment, thin gold
  edge), slot (sunken wood), badge (round stone);
- button in four states (normal, hover, pressed, disabled) in two kinds (stone, gold-trimmed);
- bar frame and fills (red for the core, amber for the wave);
- icons modelled and rendered the same way: ore nugget, power rune, research scroll (tiers I to
  III), heart, pause, speed arrows (x1, x3, x6), sell coin, move hand, upgrade arrow, target
  eye, repair hammer;
- portraits: every tower, the pylon, the three walls and the collector, rendered at 256 pixels
  from the game's angle, for the build bar and the inspect pane.

Sprites go to `Assets/Resources/UI/`, with an import script setting the slice borders (as
`TowerModelImport` does for models). `HudArt` keeps drawing its shapes as the fallback.

**Fonts.** A carved serif for titles and numbers on plaques (Cinzel) and a round, easy text face
for everything else (Nunito), both under the SIL Open Font License, from Google Fonts. Downloading
them needs the student's OK at build time.

**The layout.** Fewer things on screen at once: what the phase cannot use is hidden, not greyed.

```
+--------------------------------------------------------------------------+
| [keep plaque: ♥♥♥♥♥♥♥♥♥♥  Wave 7 ▓▓▓▓░░]          [ore 42 | power 3/6 | II] |
|                                                    [next wave scroll:     |
|                                                     enemy chips + counts] |
|                                                                          |
|                            the board                                     |
|                                                                          |
| [inspect pane, only when                                                  |
|  something is selected]                                [x1 x3 x6] [ || ] |
|        [Walls | Economy | Towers | Upgrades]           [ START WAVE  ]   |
|        [card][card][card][card][card][card]                              |
+--------------------------------------------------------------------------+
```

- **Top left, the keep plaque:** core health as pips and the wave number; during a wave its
  progress.
- **Top right, the resource plank:** ore, power used and available, research tier. Under it in
  the build phase, the next wave as a parchment scroll of enemy chips with counts. The damage
  panel folds into this column (Tab, as now).
- **Bottom centre, the build bar:** wooden category tabs, then a row of cards, each a model
  portrait with its price in ore; one you cannot afford is dimmed. Hover shows its full card as
  a parchment tooltip. The wall and sell tools of today's right panel move into it.
- **Bottom left, the inspect pane:** appears only when a tower or collector is selected:
  portrait, level, target order, the three upgrade paths, gear slots, move and sell.
- **Bottom right:** Start wave as the one gold button; speed and pause as small stone buttons
  (pause only while a wave runs, as now).
- **Board tips:** a small parchment tag by the mouse.
- **The right panel goes:** its tools move to the build bar and its route key becomes a small
  legend button beside the resource plank.
- The study screens (`SessionStartScreen`, `StudySessionView`) use the same kit. The F9
  director overlay is a development tool and keeps its plain look.

**Feel.** Cards lift a little on hover and sink on press; panels slide in rather than pop; no
animation longer than a fifth of a second.

## Order of work

Each step ends in a render from the game camera at 1920 × 1080 shown to the student.

1. Daylight and the day palette (the largest change for the least work), models re-exported.
2. The ground: tiles, zones, details, the world beyond the edge.
3. Lights and markers.
4. The interface kit (frames, icons, portraits, fonts).
5. The new layout, every element moved to the kit.

## Checks

- EditMode tests pass; no file under `Assets/Thesis` changed.
- A game played through several waves: every action of today's HUD done from the new one.
- Legibility: every zone told apart from the others; every deposit found within a couple of
  seconds; route lines seen on every zone; an unpowered tower obvious; the three wall tiers told
  apart.
- Frame time with a late-game board (many towers and lights) no worse than today's by more
  than a few milliseconds at 1920 × 1080.
- `Docs/DEVLOG.md` gets an entry per step, in plain English.

## Left to the builder

- Exact intensities, ranges and colours above are starting points, tuned against renders.
- How many tile variants each zone needs to stop looking stamped.
- Canvas scaling and sizes in pixels for the new layout.
- Whether the route ribbons and rune circles are meshes or a ground decal.
