# Tower art direction: design

> **2026-12-11: day, not dusk** (the student: the board was too dark, and too little glows for
> dusk to work). The shared stone and rock colours are now warm daytime ones, the tower colours
> are unchanged. See `2026-12-11-daylight-ground-ui-design.md`.

Decided with the student on 2026-12-10, in a brainstorm with mockups. The rules a modelling
session follows are in the project skill `.claude/skills/tower-art/SKILL.md`; this file records
what was decided and why.

## Intent

The game should look good for a **showcase**: in a screenshot or a 20-second clip. Today every
tower is a pair of coloured quads or primitives drawn in code (`TowerView`), and the GDD calls the
look a placeholder (GDD §11, open question 13). The towers come first; the same art direction is
meant to carry over to the board, rocks, walls, ore, the keep and the enemies later, so that a
handsome tower does not stand on a placeholder board.

## Goals, non-goals, anti-goals

- **Goals.** Nine tower models (eight towers and the pylon) that read as one set, look good in a
  dusk scene, and are still told apart at a glance at the game's camera distance.
- **Non-goals.** Enemies, walls, rocks, ore, the keep and the board's ground are not in this
  round. Animation beyond a turret turning and glows is not in this round. No sound.
- **Anti-goals.** A model that looks fine in a close-up render but becomes mush at one tile on a
  48 × 48 board. A tower whose colour no longer says which tower it is. Any change to the game's
  rules: this is view work only.

## Constraints

- **Each tower keeps its colour**: players already know "red is the cannon". The colours are the
  ones in `TowerView.ColorOfTower` (listed in the skill).
- **The level still reads at a glance** (grey, blue, purple today).
- **Scale and camera.** One tile is 2 Unity units (48 tiles over `gridWorldSize` 96). The camera
  is orthographic and tilted 52° (`TiltCamera`). A tower stands on a wall or a rock tile.
- **The turret turns.** `TowerView` rotates a child called the turret about the vertical axis to
  face the target, and shots start from the turret's position. A pylon's turret never turns.
- **The look must be final before the pilot.** After the build freeze nothing changes (I7), and
  participants in the pilot and the study should see the same game. Art is not a rule, but a late
  change of look is still a change of the game participants play.
- **No rule in a MonoBehaviour.** Loading the models is a `TowerView` change and nothing else.

## Decisions (the student's)

1. **World: medieval with magic.** Stone, timber and iron for the mundane towers; rune fire,
   ice and crystal for the magic ones. The code's ids stay (`sniper`, `flak`, `pylon`); only the
   look changes.
2. **Mood: dusk.** Blue-grey stone and dark ground at nightfall. The magic towers, the ore and
   the keep's banner carry light of their own. It grows out of today's dark board with its
   glowing edge. Daylight (lost glows, bright ground fighting white and yellow pieces) and grim
   overcast (dulled tower colours) were shown and rejected.
3. **The towers:**

   | Tower | Concept |
   |---|---|
   | archer | a wooden watchtower on stilts with a white canvas roof, a bow at the rail |
   | ballista | a big wooden crossbow on a turning post |
   | cannon | a fat red-lacquered bombard with iron bands on a wheeled carriage |
   | brazier | **a volcanic maw**: jagged black obsidian bursting out of the plinth, lava glowing through cracks, fire boiling up from the middle (chosen over a spiked fire cage and a horned fire idol, to look more intimidating) |
   | frost | an ice obelisk with smaller crystals at its foot and frost on the plinth |
   | sniper | a tall, thin marksman's spire with a violet roof and a heavy crossbow on top |
   | shard | a teal crystal hovering over a stone base, smaller shards circling it |
   | flak | a squat volley tower with a rack of bolts aimed at the sky, magenta fletching |
   | pylon | a standing rune stone with lime runes that glow while it carries power |

4. **Levels.** Each upgrade adds to the model: level 2 a banner and metal trim, level 3 a gilded
   crown piece and a brighter glow. The level colour moves to a thin ring on the plinth.

The mockups the student reacted to are on disk (not committed) under
`.superpowers/brainstorm/499-1796862231/content/`: `mood.html`, `towers.html`, `brazier-v2.html`.

## Decisions (mine, open to correction)

- **Style: stylized low-poly**, like a painted tabletop miniature: chunky shapes, bevelled edges,
  flat colours, soft light, slightly exaggerated proportions. It holds up at one tile under an
  orthographic camera, and it can be built from shaped primitives in code. Realistic detail would
  turn to mush at that size and needs an artist.
- **Every tower stands on the same stone plinth**, the brazier included, so the set stays one set
  even where a tower looks grown rather than built.

## Approaches considered

1. **A Python script per tower, kept in the repo** *(chosen)*. Shared helpers for the plinth,
   palette, materials, level pieces and export; one script per tower; run in Blender through the
   Blender MCP. Consistent by construction, a style change is one edit and a re-run, and the
   models can be rebuilt at any time. Slower to the first tower.
2. **Model live in Blender and keep only the `.blend` files.** Faster to the first result, but
   nothing records how a model was made, towers drift apart, and a style change is redone by hand.
3. **Generate with AI** (Houdini `opus_create_model`, Unity `generate_model`) and clean up.
   Most detail quickly, but colour, proportion and polygon count are hard to control, and nine
   separate generations do not look like one set.

## The build

- Scripts in `Tools/blender/`: `common.py` (palette, materials, plinth, level pieces, bevel,
  export, the camera-view render) and `towers/<id>.py`, one per tower.
- Output: `Assets/Resources/Towers/Tower_<id>.fbx` (moved there from `Assets/Art/Towers` so `TowerView` can load them by name), one per tower, with the object names the skill
  gives (`Base`, `Turret`, `LevelRing`, `L2_*`, `L3_*`, `Glow*`).
- Check renders from the game's camera, at game size and close up, in `Tools/blender/renders/`.
- **The cannon first.** Model it, show the student the renders, and build the other eight only
  once the student likes the style.
- **The student approved the cannon's style on 2026-12-10** (renders in `Tools/blender/renders/`),
  which released the other eight towers.
- Then, in its own step, `TowerView` loads the models in place of the primitives (view code only;
  the ghost for placing, the turret, the level ring and the level pieces).

## Left to the builder

The exact shapes and proportions of each tower within its concept; triangle counts within the
skill's budget; how glows are made (emission materials, and whether URP bloom is turned on in the
game scene, which is a scene setting to raise with the student); whether materials are one per
palette colour or vertex colours.
