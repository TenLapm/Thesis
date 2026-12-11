---
name: tower-art
description: Art direction and Blender workflow for the thesis game's 3D models (medieval with magic, daytime, stylized low-poly). Use before modelling, editing, exporting, rendering or reviewing any tower, enemy, wall, rock, ore, keep or board art in Blender, and before wiring models into TowerView.
---

# Tower art: rules for every Blender session

The decisions behind these rules, and who made which, are in
`Docs/superpowers/specs/2026-12-10-tower-art-direction-design.md`. Read it once. This file is what
to follow while working.

## Before you start

1. Load the Blender tools in one call: `ToolSearch` with query `Blender`, `max_results` 30. Blender
   must be running with the MCP add-on connected; if the tools fail to reach it, ask the student
   to start Blender and connect the add-on, and do nothing else until they say so.
2. Check what exists: `Tools/blender/common.py`, `Tools/blender/towers/`, `Assets/Resources/Towers/`,
   `Tools/blender/renders/`. Build on what is there; do not start over.
3. **The cannon is the test.** Until the student has seen the cannon's renders and approved the
   style, build no other tower.

## The look

- **World: medieval with magic.** Stone, timber and iron for the mundane towers; rune fire, ice
  and crystal for the magic ones. No guns, gears or modern shapes.
- **Mood: day** (since 2026-12-11; dusk before, see the day design spec). A bright, warm
  daytime board; the magic pieces still carry their own light (emission), and in the game a
  small real light beside it.
- **Style: stylized low-poly**, like a painted tabletop miniature: chunky silhouettes, bevelled
  edges (a small bevel modifier, 1 to 2 segments), flat shading, flat colours with no image
  textures, slightly exaggerated proportions (a fat barrel, a tall thin spire). If a detail would
  be under a few pixels at game size, leave it out.
- **Budget:** about 300 to 1,500 triangles a tower, all level pieces included.

## The palette

Tower colours are fixed. They are `TowerView.ColorOfTower`; the tower's main surfaces, or its
magic glow, wear this colour, so the tower is still named by its colour.

| Tower | Colour | Concept |
|---|---|---|
| archer | `#F5F5F5` white | wooden watchtower on stilts, white canvas roof, a bow at the rail |
| ballista | `#9E6B3D` brown | big wooden crossbow on a turning post; the brown is the timber |
| cannon | `#FF382E` red | fat red-lacquered bombard, iron bands, wheeled timber carriage |
| brazier | `#FF8C0D` orange | volcanic maw: jagged black obsidian bursting from the plinth, lava glowing through cracks, fire boiling up from the middle |
| frost | `#59BFFF` sky blue | ice obelisk, smaller crystals at its foot, frost on the plinth |
| sniper | `#9E4DFF` violet | tall thin marksman's spire, violet roof, heavy crossbow on top |
| shard | `#1AE6CC` teal | a crystal hovering over a stone base, smaller shards circling it |
| flak | `#FF59B3` pink | squat volley tower, a rack of bolts aimed at the sky, magenta fletching |
| pylon | `#8CFF40` lime | standing rune stone, lime runes that glow; no weapon |

Shared materials (daytime world, since 2026-12-11):

| Use | Colours |
|---|---|
| stone (plinth, masonry): top, face, shadow side | `#B9B4AA`, `#9A958C`, `#7D7870` |
| rock (natural) | `#8C8378`, `#736B62`, `#5C554E` |
| timber, light and dark | `#6E4D33`, `#5A3F2A` |
| iron | `#2D3038` |
| obsidian (brazier) | `#1E1A20`, `#141117` |
| gold (level 3 trim, ore) | `#F5C842` |
| lava and fire, outer to core | `#FF6A10`, `#FF8C1A`, `#FFD27A` (emission) |
| level ring: level 1, 2, 3 | `#CCD1DB`, `#66B3FF`, `#D980FF` |

The ground the models are seen on is about `#7FA05A` (meadow). Render checks use it as the background.

## Scale, pivot and parts

- **One tile is 2 Unity units.** Model in metres, 1 Blender unit = 1 Unity unit. The plinth is
  about 1.8 wide (it must not touch the next tile) and about 0.25 high; a tower's total height is
  about 1.6 to 3.0 (the sniper's spire the tallest, the brazier and flak the lowest).
- **The origin is the centre of the plinth's underside.** `TowerView` places a tower at the top of
  the wall or rock tile it stands on.
- **Object names are an interface; `TowerView` will look them up by name.** One FBX per tower,
  with these objects:
  - `Base`: everything that never moves (plinth, legs, carriage, the obsidian, the stone).
  - `Turret`: the part that turns to aim, with **its origin on the vertical axis at the point
    shots leave from**, facing **+Z in Unity** (verify after the first export: see below). The
    pylon has a `Turret` too, an empty at the top of the stone, which never turns. Towers with
    nothing that would turn (frost, brazier, shard) still get a `Turret`: make it the glowing
    tip, the fire, or the hovering crystal, so turning it does not look wrong.
  - `LevelRing`: a thin ring round the plinth's top edge, white in Blender; the game tints it.
  - `L2_*` and `L3_*`: the level pieces, children of `Base` or `Turret`. Level 2 adds a banner and
    metal trim; level 3 adds a gilded crown piece and a brighter glow. The game shows level 2's
    pieces from level 2 and level 3's from level 3.
  - `Glow*`: any mesh whose material is emissive, so the game can find and brighten them.
- Apply all transforms before export (scale 1, rotation 0) except the turret's own origin.

## Code layout

- `Tools/blender/common.py`: the palette (as above, in one dict), material makers (flat, emissive),
  `plinth()`, `level_ring()`, the bevel helper, `export_fbx(tower_id)`, and `render_checks(tower_id)`.
  Write it with the first tower; every later tower imports it.
- `Tools/blender/towers/<id>.py`: builds one tower in an empty scene using `common`, then exports
  and renders. A tower script never defines its own colour or its own plinth.
- Run a script through the Blender MCP's code tool by executing the file, with
  `Tools/blender` on `sys.path`. Scripts must be re-runnable: each starts by clearing the scene.
- Write paths in scripts as `E:/Thesis/...` with forward slashes.

## Export

- FBX to `Assets/Resources/Towers/Tower_<id>.fbx` (a Resources folder: `TowerView` loads them by name) through `common.export_fbx`, which is settled
  (checked in Unity with the cannon, 2026-12-10); do not change its settings per tower:
  - Each tower hangs from an empty `Tower_<id>` (`common.tower_root`) that is **not exported**;
    `Base`, `LevelRing` and `Turret` go into the file as top-level nodes. (Exported, a single
    root is folded into Unity's model root and loses its name.)
  - The tower is modelled facing **-Y**; the export turns it half round, because Unity maps
    Blender's +Y to its +Z whatever forward axis the exporter is given.
  - "Apply transform" (bake space transform) stays **off**: it misplaced every child of `Turret`.
    `Assets/Scripts/Editor/TowerModelImport.cs` folds the exporter's node rotations into the
    meshes on import, so every node ends with rotation 0 and scale 1 at the right place.
- After each new tower's export, run the same check in Unity (Unity MCP): every node rotation
  0, `Turret` on the vertical axis, the weapon's front at +Z.
- Materials go across with the FBX; in Unity they need URP Lit (emission on for `Glow*`). Making
  them is part of wiring the models in, not of modelling.

## Checking a model

Render every tower two ways into `Tools/blender/renders/` and look at both before calling it done:

1. **Game view:** an orthographic camera tilted 52° from horizontal (`TiltCamera`), looking north,
   framing a 5 × 5-tile patch, at about 480 px wide, so one tile is about 96 px, as on a large
   screen. The tower must still say what it is, and its colour must still say which tower.
2. **Close-up:** the same angle, the tower filling the frame, at 1024 px, for the student.

Meadow background `#7FA05A`, one warm key light (`#FFF1D6`) from the upper left, a weak cool fill, and the emission
visible. Show the student both renders before moving on. Put the tower's three levels side by
side in one extra render once level pieces exist.

## Wiring into Unity (a separate step, after the models)

- Only `TowerView` changes: `Body` and `Ghost` load `Tower_<id>` (from `Resources` or a mapping
  asset) in place of the primitives, keep `turret` pointing at the model's `Turret`, tint
  `LevelRing`, and show the `L2_*` and `L3_*` pieces by level. The ghost is the same model with a
  see-through material. Keep the primitives as the fallback when a model is missing.
- The game scene uses the 3D body, not the billboard figure (`PlayerBuilder.billboards` is off in
  `StaticTest`).
- No game rule moves into a MonoBehaviour, and nothing in `Assets/Thesis` changes.
- Run the EditMode tests after the change; they must all still pass.
- Record what was done in `Docs/DEVLOG.md`, in plain English (the student's style).

## The board's pieces

Walls, rocks, ore, collectors and the keep follow the same look; their design is
`Docs/superpowers/specs/2026-12-10-environment-art-design.md`. Scripts in `Tools/blender/env/`
(`pieces.py` builds them, `patch.py` renders a sample patch, `export.py` writes
`Assets/Resources/Environment/<name>.fbx`). Each piece is one tile's model and must look right with
any neighbour missing (enemies chew tiles one by one). A wall is 0.6 high, a rock 0.9, and the
middle of either stays flat up to the plinth's radius so a tower fits on top. `BoardArt` loads them.

## Do not

- Do not change a tower's colour or concept without the student; the table above is theirs.
- Do not use image textures, sculpted detail or AI-generated meshes; they break the set.
- Do not build the other towers before the cannon is approved.
- Do not change the look after the pilot starts (I7: the build freeze).
