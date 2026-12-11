# Environment art: design

> **2026-12-11: day, not dusk** (the student: the board was too dark, and too little glows for
> dusk to work). The shared stone and rock colours are now warm daytime ones, the tower colours
> are unchanged. See `2026-12-11-daylight-ground-ui-design.md`.

Date: 2026-12-10. Follows `2026-12-10-tower-art-direction-design.md`, whose look (medieval with
magic, dusk, stylized low-poly, flat colours, made by scripts in `Tools/blender`) carries over
unchanged. The rules for a modelling session stay in `.claude/skills/tower-art/SKILL.md`.

## Intent

The towers are modelled; the board they stand on is still coloured cubes. The rest of the board
should match the towers before the pilot (the look must be final before the build freeze, I7).

## Scope

In: walls in three tiers, rocks, ore deposits, collectors, the core, the ground and the edge ring.
Out: the enemies (a later round), the interface.

## Constraint that shapes everything

Enemies chew walls and rocks one tile at a time. So every piece is **one tile's model**, and
must look right with any neighbour missing. No piece is sculpted across several tiles.

## Decisions

- **Walls: separate blocks** (the student, 2026-12-10, over joined walls and full auto-tiling).
  Each wall tile is its own block; neighbours do not connect. The tiers differ by shape, not only
  by colour (proposed, accepted by the student):
  - wall (1 ore): a timber palisade block of stakes with an iron band;
  - stone (3 ore): a bevelled masonry block of grey stone courses;
  - fort (5 ore): a heavier masonry block with crenellations and iron corners.
  All keep today's height (`PlayerBuilder.wallHeight` 0.3 of a tile: 0.6 units), so a tower on a
  wall stands where it does now.
- **Rocks:** one rough rock chunk per tile in the rock colours, about three variants; the variant
  and its turn are picked from the tile's position, so the board looks the same every session.
  Height as today (`RockLayout.heightShare` 0.45 of a tile: 0.9 units).
- **Ore deposits:** gold veins and small crystals set in the ground, glowing softly; dimmed when
  dry. The yield label stays.
- **Collectors:** a small timber mine head (frame, winch, gold-filled bucket) on a stone footing.
- **The core:** a small stone keep with a gold-glowing heart on top and a banner; the brightest
  thing on the board.
- **Ground and edge:** dark ground about `#1C2333`; the two-tile ring nothing is built on gets a
  darker, rougher border with a low stone curb on its inner edge, in place of the white line.

**The student approved the sample patch on 2026-12-10** (`Tools/blender/renders/env_patch.png`).

## How

As the towers: scripts in `Tools/blender/env/` using `Tools/blender/common.py`, one FBX per piece
to `Assets/Resources/Environment/`, rendered from the game camera. **A sample patch comes first**
(the three wall tiers, a short rock ridge, a deposit with a collector, the keep) for the student to
approve, as the cannon was. Wiring into Unity (`PlayerBuilder`, `RockLayout`, the core's view) is a
later step, with the primitives kept as the fallback.

## As built (2026-12-10)

- Scripts: `Tools/blender/env/pieces.py` (the pieces), `patch.py` (the sample render),
  `export.py` (the FBX files). Models in `Assets/Resources/Environment/`: `Wall_palisade`,
  `Wall_stone`, `Wall_fort`, `Rock_0` to `Rock_2`, `Deposit`, `Collector`, `Keep`.
- In the game, `BoardArt` loads them. A wall, a collector or a rock goes under a holder with the
  old cube's place and scale, so the pop-in and the shrinking while chewed work unchanged. Rocks
  and deposits are turned by a hash of the tile, never by the simulation's random numbers (I1).
  The keep replaces the core's sphere; the edge ring's ground and curb are plain shapes.
- The game scenes were lit far more dimly than the renders (a sun of 0.35, little ambient light,
  a near-black ground). On the student's word the same day: sun 1.1, ambient (0.16, 0.18, 0.25),
  bloom 0.6 above 0.9, ground `#232B3E` (DEVLOG 2026-12-10).
