# Daylight, tiled ground and the game's interface: implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Turn the game from a dark dusk board with a program-like HUD into a bright daytime board of real tiles with map-driven zones, lights on what matters, and a "war table" interface built from Blender-rendered pieces.

**Architecture:** View only. Blender scripts in `Tools/blender` make every model, tile and interface sprite; Unity loads them from `Resources` with the old primitives and code-drawn shapes as fallbacks. The one piece of real logic (which zone a tile is) lives in a small pure assembly, `Thesis.View`, so it can be unit-tested; everything else is checked by renders from the game camera.

**Tech Stack:** Unity URP (Forward+, `PC_Renderer`), uGUI built in code, Blender 5.3 Python via the Blender MCP, Unity via the Unity MCP, NUnit EditMode tests.

**Spec:** `Docs/superpowers/specs/2026-12-11-daylight-ground-ui-design.md` (approved 2026-12-11). Read it first; this plan does not repeat its tables.

## Global Constraints

- Nothing under `Assets/Thesis` changes. Replays and telemetry stay byte for byte the same.
- The full EditMode suite (909 tests: 907 pass, 2 skipped) still passes after every task.
- No game rule in a MonoBehaviour (CLAUDE.md §1).
- Visual randomness uses its own hash of the map seed and tile (`BoardArt.TileHash`-style), never the simulation's random streams (I1).
- Every model and sprite is made by a re-runnable script in `Tools/blender`; paths written as `E:/Thesis/...`.
- Every new look keeps a fallback: a missing model or sprite shows today's primitive or code-drawn shape.
- Tower colours (`TowerView.ColorOfTower`) and level-ring colours do not change.
- Day palette: stone `#B9B4AA` `#9A958C` `#7D7870`; rock `#8C8378` `#736B62` `#5C554E`.
- Sun `#FFF1D6`, about 1.3, about 50° up from the upper left behind the camera; ambient gradient sky `#A9C8E8`, horizon `#C9C2B0`, ground `#6B6050`; bloom about 0.3, threshold about 1.1.
- Fonts Cinzel and Nunito (SIL OFL) are downloaded only after the student says yes.
- Commits only when the student asks (CLAUDE.md); the "Commit" steps below are where a commit belongs once they have.
- `Docs/DEVLOG.md` gets one plain-English entry per task group (daylight, ground, lights, interface).

## Review Focus

1. **Screen sizes other than 1920 × 1080** (1366 × 768, 2560 × 1440, 21:9): the new layout must not overlap or clip; owned by Task 9, checked at all four sizes.
2. **A rock enemies broke** (`SimConfig.RockHealth`): the tile under it must show ground (scree), not a hole; owned by Task 3 (a rock tile's own zone is Scree) and Task 5.
3. **Retry and Undo** bring rocks back, and a deposit runs dry or fills again with a retry: lights and quarry veins follow the state, not the first frame; owned by Tasks 5 and 6.
4. **Scenes without a generated map** (the Bench scenes, `SessionStart`): `GroundView`, `BoardLights` and the new HUD must do nothing or fall back, never throw; owned by Tasks 5, 6 and 9.
5. **A late-game board** (40+ towers, every deposit lit): frame time at 1920 × 1080 no more than a few milliseconds worse than today's; owned by Task 6.

---

### Task 1: The day palette and re-exported models

**Files:**
- Modify: `Tools/blender/common.py` (the six `stone_*` and `rock_*` entries of `PALETTE`)
- Modify: `Tools/blender/env/pieces.py` (any dusk colour written inline, e.g. deposit earth, curb)
- Modify: `.claude/skills/tower-art/SKILL.md` (Mood: day; the shared-material table; ground reference colour `#7FA05A` for render checks)
- Modify: `Docs/superpowers/specs/2026-12-10-tower-art-direction-design.md`, `Docs/superpowers/specs/2026-12-10-environment-art-design.md` (a dated note: "day since 2026-12-11")
- Regenerate: `Assets/Resources/Towers/*.fbx`, `Assets/Resources/Environment/*.fbx`, `Tools/blender/renders/*`

**Interfaces:**
- Produces: `PALETTE` keys unchanged (`stone_top`, `stone_face`, `stone_shadow`, `rock_top`, `rock_face`, `rock_shadow`), new values; render background changes to the day ground colour.

- [ ] **Step 1:** Set the six palette values to the day palette (Global Constraints). Grep `pieces.py` and `towers/*.py` for literal `#` colours of the dusk set and move them to `PALETTE` keys.
- [ ] **Step 2:** Change the render-check background and light in `common.render_checks` to day: background `#7FA05A`, key light warm `#FFF1D6`.
- [ ] **Step 3:** Run every tower script and `env/export.py` through the Blender MCP. Expected: nine `Tower_*.fbx` and nine environment FBX rewritten, no Blender errors.
- [ ] **Step 4:** In Unity, refresh and check the console. Expected: no import errors; `TowerModelImport` bakes rotations (spot-check `Rock_0` has rotation 0 and correct bounds, as on 2026-12-10).
- [ ] **Step 5:** Render `set_lineup.png` and `env_patch.png`. Expected: stone warm grey, rocks warm grey-brown, every tower still named by its colour.
- [ ] **Step 6:** Update the skill and the two specs as listed. Run the EditMode suite. Expected: 907 pass, 2 skipped.
- [ ] **Step 7: Commit** `Tools/blender Assets/Resources .claude/skills Docs/superpowers` — "Day palette: stone and rock warm for daylight, models re-exported".

### Task 2: Daylight in the game scenes

**Files:**
- Create: `Assets/Scripts/Editor/DaylightSetup.cs` (menu `Thesis/Art/Apply Daylight`)
- Modify (by running it): `Assets/Scenes/StaticTest.unity`, `DirectorTest.unity`, `FullDirectorTest.unity`, `Assets/Settings/SampleSceneProfile.asset`, `Assets/Materials/Neon/NeonGround.mat`

**Interfaces:**
- Produces: `public static class DaylightSetup { [MenuItem("Thesis/Art/Apply Daylight")] public static void ApplyToGameScenes(); public static void ApplyToOpenScene(); }`

- [ ] **Step 1:** Write `ApplyToOpenScene()`: find the scene's directional light and set colour, intensity and rotation (Global Constraints), soft shadows on; set `RenderSettings.ambientMode = Trilight` with the three ambient colours; set the camera background to the haze colour `#C9D6DE`; on `SampleSceneProfile` set Bloom intensity 0.3, threshold 1.1, Tonemapping Neutral, Color Adjustments saturation +10; set `NeonGround` base colour to `#7FA05A` (the fallback ground). `ApplyToGameScenes()` opens the three scenes in turn, applies, saves.
- [ ] **Step 2:** Run the menu item through the Unity MCP. Expected: three scenes saved, console clean.
- [ ] **Step 3:** Enter play mode in `StaticTest`, place a core, build a wall of each tier, a cannon and a collector, render from the game camera at 1920 × 1080 to `Tools/blender/renders/day_step1.png`. Expected: a bright board, blue-grey shadows, no blown-out whites; glows still bloom.
- [ ] **Step 4:** Show the render to the student; tune intensities in `DaylightSetup` and re-run until approved.
- [ ] **Step 5:** EditMode suite passes. DEVLOG entry "Daylight". **Commit** — "Daylight in the game scenes".

### Task 3: Zones (the tested logic)

**Files:**
- Create: `Assets/Scripts/View/Thesis.View.asmdef` (references `Thesis.Core`, `Thesis.Sim`; `autoReferenced: true`)
- Create: `Assets/Scripts/View/GroundZones.cs`
- Create: `Assets/Tests/ViewEditMode/Thesis.Tests.View.asmdef` (Editor only; references `Thesis.View`, `Thesis.Core`, `Thesis.Sim`, the test runner, `nunit.framework.dll`; outside `Assets/Tests/EditMode` so the headless `dotnet` build does not pick it up)
- Create: `Assets/Tests/ViewEditMode/GroundZonesTests.cs`

**Interfaces:**
- Produces:
  - `public enum GroundZone { Field, EdgeRoad, EntryScorch, Quarry, Scree, CoreYard }`
  - `public enum FieldKind { Meadow, DryGrass, Dirt }`
  - `public static class GroundZones`
    - `public static GroundZone ZoneOf(MapData map, TileCoord tile, TileCoord core, IReadOnlyList<int> scorchedSpawns)` — first match wins, in this order: EntryScorch (tile is one of `map.Spawns[i]` for `i` in `scorchedSpawns`, or its neighbour along the edge), EdgeRoad (`map.InBuildMargin(tile)`), Quarry (Chebyshev distance ≤ 1 from a deposit), Scree (the tile is a rock, or next to one: `!map.IsWalkable`), CoreYard (Chebyshev distance ≤ 2 from `core`), else Field.
    - `public static int QuarryYield(MapData map, TileCoord tile)` — the highest yield of a deposit within distance 1, 0 if none.
    - `public static FieldKind FieldOf(ulong mapSeed, TileCoord tile)` — value noise on a 6-tile lattice from a Fnv1a64 hash of `(mapSeed, lattice x, lattice y)`, smoothed, cut at thirds into Meadow, DryGrass, Dirt.
    - `public static int Variant(ulong mapSeed, TileCoord tile, int count)` — `0 .. count-1` from the same hash.

- [ ] **Step 1: Write the failing tests** in `GroundZonesTests.cs`, on a 16 × 16 `MapData` built in the test (margin 2, one rock at (8,8), one deposit yield 3 at (5,5), spawns at (0,6) and (15,6)):
  - `EdgeTileIsRoad`: `ZoneOf(map, (1,7), core (10,10), none) == EdgeRoad`.
  - `ScorchBeatsRoad`: with `scorchedSpawns = [0]`, `ZoneOf(map, (0,6), …) == EntryScorch` and `(0,7)` too; `(0,9)` is `EdgeRoad`.
  - `QuarryAroundDeposit`: `(4,4)`, `(5,5)`, `(6,6)` are `Quarry`; `(7,7)` is not; `QuarryYield(map,(4,5)) == 3`.
  - `RockTileAndNeighboursAreScree`: `(8,8)` and `(9,8)` are `Scree`.
  - `QuarryBeatsScree`: put a deposit at (7,8) beside the rock; `(7,8)` is `Quarry`.
  - `YardFollowsCore`: with core (10,10), `(12,12)` is `CoreYard`, `(13,10)` is `Field`; with core (4,10), `(12,12)` is `Field`.
  - `FieldIsStableAndVaried`: `FieldOf(seed, t)` is the same on two calls; over all 16 × 16 tiles of seed 109 all three kinds occur; seed 109 and seed 116 differ on at least a quarter of tiles.
  - `VariantInRange`: `Variant(seed, t, 4)` in `[0,3]` for every tile.
- [ ] **Step 2:** Run the `Thesis.Tests.View` tests through the Unity MCP. Expected: compile failure (types missing).
- [ ] **Step 3:** Implement `GroundZones` as specified. No `UnityEngine`, no `Math.Log/Exp/Pow`/trig (use plain arithmetic for the smoothing).
- [ ] **Step 4:** Run `Thesis.Tests.View`. Expected: all pass. Run the full EditMode suite and `dotnet test` under `Tools/dotnet`. Expected: unchanged counts, all pass.
- [ ] **Step 5: Commit** — "Ground zones from the map, tested".

### Task 4: Ground tiles and the world beyond the board, in Blender

**Files:**
- Create: `Tools/blender/env/ground.py`
- Modify: `Tools/blender/env/export.py` (export the ground set)
- Modify: `Tools/blender/common.py` (palette keys for the ground below)
- Create: `Assets/Resources/Environment/Ground_<zone>_<n>.fbx`, `Ground_Detail_<name>.fbx`, `Beyond_<name>.fbx`

**Interfaces:**
- Produces, one FBX each, origin at the slab's top centre, 1 unit = 1 Unity unit:
  - `Ground_Meadow_0..3`, `Ground_DryGrass_0..3`, `Ground_Dirt_0..3`, `Ground_Road_0..2`, `Ground_Quarry2_0..2`, `Ground_Quarry3_0..2`, `Ground_Quarry4_0..2` (veins more gold with the yield), `Ground_Scree_0..2`, `Ground_Yard_0..2`, `Ground_Scorch_0..2` (its cracks a `Glow*` mesh)
  - slab: 1.94 × 1.94, 0.15 thick, bevel 0.03, top at local y 0; a variant differs by a small tilt (≤ 2°), a step (≤ 0.03) or a chipped corner
  - details: `Ground_Detail_Tuft`, `_Pebbles`, `_Flowers`, each ≤ 60 triangles
  - beyond the board: `Beyond_Grass` (a 2 × 2 slab, darker), `Beyond_Tree_0..2`, `Beyond_Rock_0..1`
- Palette keys (added to `PALETTE`): `meadow #7FA05A`, `dry_grass #A8A25E`, `dirt #8A6A48`, `road #B59E7A`, `quarry #7A6656`, `scree #8E8A84`, `yard #9C8A6C`, `scorch #4A3A32`, `ember #FF6A10` (glow), `beyond_grass #5F7F45`, `leaf #4F7A3A`.

- [ ] **Step 1:** Write `ground.py` with one function per zone returning the variants, using `common` helpers (`box`, `bevel`, `join`, materials).
- [ ] **Step 2:** Add the ground set to `export.py`; run it. Expected: the FBX files above, each slab ≤ 60 triangles.
- [ ] **Step 3:** Render a 6 × 6 patch with every zone side by side and a route-line-coloured strip across it (`renders/ground_patch.png`) from the game angle. Expected: six zones told apart; the seams read as a grid; the magenta, brown, blue and green route colours all visible on every zone. Show it to the student before Task 5.
- [ ] **Step 4: Commit** — "Ground tiles and the world beyond the board".

### Task 5: GroundView in the game

**Files:**
- Create: `Assets/Scripts/GroundView.cs`
- Modify: `Assets/Scripts/RockLayout.cs` (`Start`: when `GroundView` has models, skip `DrawEdge` and keep the build-border line disabled)
- Modify: `Assets/Scripts/BoardArt.cs` (`public static Mesh[] MeshesOf(GameObject model)` helper if needed for combining)
- Modify: the three game scenes (add `GroundView` beside `RockLayout`)

**Interfaces:**
- Consumes: `GroundZones.ZoneOf/QuarryYield/FieldOf/Variant` (Task 3); `Ground_*`, `Beyond_*` models (Task 4); `SimHost.Find()`, `host.Map`, `host.Seed`, `host.State.Core`, `host.State.Phase`, `host.State.NextPlan` / `CurrentPlan` (`AgentGroup.SpawnIndex`), as `PathPreviewer.CollectLanes` reads them.
- Produces: `public class GroundView : MonoBehaviour { public bool HasModels { get; } public IReadOnlyList<int> ScorchedSpawns { get; } }` — `ScorchedSpawns` is read by `BoardLights` (Task 6).

- [ ] **Step 1:** In `Start`, if `SimHost.Find()` has no generated map or `BoardArt.Load("Ground_Meadow_0")` is null, do nothing (`HasModels` false). Otherwise for every tile pick zone and variant and add the slab's mesh, placed at the tile's world centre at ground height, into one combined mesh per zone (`Mesh.indexFormat = UInt32`), plus details on Field tiles where `Variant(seed, tile, 5) == 0`. No colliders: the existing ground plane stays the mouse's target, its renderer turned off.
- [ ] **Step 2:** Lay the world beyond the board: `Beyond_Grass` six tiles out on every side, trees and rocks on about one tile in six by the hash.
- [ ] **Step 3:** In `Update`, fingerprint (Fnv1a64) the core tile and the scorched spawns (the `SpawnIndex` set of the plan shown, `CurrentPlan` during a wave, `NextPlan` otherwise); when it changes, rebuild only the zone meshes affected (CoreYard, EntryScorch, and the zones they displaced).
- [ ] **Step 4:** Play `StaticTest`: place a core, start two waves, use Retry once. Render at 1920 × 1080 to `renders/day_ground.png`. Expected: tiles and seams visible everywhere; quarry around every deposit with richer veins toward the edge; scree at every ridge's foot; a yard round the keep that moves when the core is placed; scorch at this wave's entries only; no white border line; clicks still place on the right tile.
- [ ] **Step 5 (Review Focus 2):** In the same session let an enemy break a rock (or remove a rock view via the existing `RockLayout` sync path). Expected: scree shows underneath, no hole.
- [ ] **Step 6 (Review Focus 4):** Open `Bench_Open` and `SessionStart` in play mode. Expected: no exceptions; the old ground shows.
- [ ] **Step 7:** EditMode suite passes. DEVLOG entry "The tiled ground". **Commit** — "The ground is tiles, with zones from the map".

### Task 6: Lights and markers

**Files:**
- Create: `Assets/Scripts/BoardLights.cs`
- Modify: `Assets/Scripts/TowerView.cs` (`SetGlow` also dims the tower's light; a `public Light Light` made in `Body` for brazier, frost, shard, pylon)
- Modify: `Assets/Scripts/PathPreviewer.cs` (ribbon look: width 0.5, a shared unlit additive material with a scrolling dash texture made in code, flowing toward the core; colours unchanged)
- Modify: `Assets/Scripts/PlayerBuilder.cs` (the `PowerTile` pool: a lime rune ring on each powered tower's tile, none on unpowered; `PowerLink` lines thin glowing threads)
- Modify: `Assets/Scripts/RockLayout.cs` (`SyncDeposits`: each deposit's light off when spent)

**Interfaces:**
- Consumes: `GroundView.ScorchedSpawns` (Task 5); `RockLayout.depositSpent`; `TowerView.SetGlow(bool)`.
- Produces: `public static class BoardLights { public static Light Point(Transform parent, Color color, float rangeTiles, float intensity); }` — the one place point lights are made (no shadows, `LightRenderMode.ForcePixel`).

| Light | Colour | Range (tiles) |
|---|---|---|
| brazier | `#FF8C1A` | 1.5 |
| frost | `#59BFFF` | 1.5 |
| shard | `#1AE6CC` | 1.5 |
| pylon | `#8CFF40` | 1.0 |
| keep | `#FFD27A` | 2.0 |
| deposit | `#F5C842` | 1.0 |
| entry scorch | `#FF6A10` | 1.5 |

- [ ] **Step 1:** Write `BoardLights.Point` and add the lights above where each piece is made. Intensities start at 2 and are tuned by render.
- [ ] **Step 2:** Restyle route lines, power rings and links, and add a gate mark (a small glowing arch model or two posts, from `pieces.py`) at each scorched entry.
- [ ] **Step 3:** Play `StaticTest`, build a brazier, a frost tower, a shard and a pylon, one unpowered on purpose. Render `renders/day_lights.png`. Expected: each glowing piece lights its neighbours visibly in daylight; the unpowered tower has no ring and a dim glow; routes flow toward the core; entries marked.
- [ ] **Step 4 (Review Focus 3):** Run a deposit dry, then Retry. Expected: its light goes off when dry and comes back with the retry.
- [ ] **Step 5 (Review Focus 5):** Build a late-game board through the Unity MCP (40 towers, all deposits collected) and read frame time from the profiler at 1920 × 1080 before (git stash of Task 6) and after. Expected: no more than about 3 ms worse. If worse, drop deposit lights first.
- [ ] **Step 6:** EditMode suite passes. DEVLOG entry "Lights". **Commit** — "Lights on the glowing pieces; routes, power and entries marked".

### Task 7: The interface kit in Blender

**Files:**
- Create: `Tools/blender/ui/kit.py` (frames, buttons, bars, badges), `Tools/blender/ui/icons.py`, `Tools/blender/ui/portraits.py`, `Tools/blender/ui/render_ui.py` (renders to PNG)
- Create: `Assets/Resources/UI/*.png`, `Assets/Resources/UI/slices.json`
- Create: `Assets/Scripts/Editor/UiSpriteImport.cs` (an `AssetPostprocessor` for `Assets/Resources/UI/`: Sprite, no mipmaps, bilinear, borders from `slices.json`)
- Create (after the student's OK): `Assets/Resources/UI/Fonts/Cinzel-Bold.ttf`, `Nunito-Regular.ttf`, `Nunito-Bold.ttf`, with their `OFL.txt`

**Interfaces:**
- Produces sprite names (file stem = name): `Panel`, `Plaque`, `Tab`, `TabActive`, `Card`, `CardActive`, `Slot`, `Badge`, `Button_{Stone,Gold}_{Normal,Hover,Pressed,Disabled}`, `BarFrame`, `BarFill_Core`, `BarFill_Wave`, `Tooltip`, icons `Icon_{Ore,Power,Research1,Research2,Research3,Heart,Pause,Speed1,Speed3,Speed6,Sell,Move,Upgrade,Target,Repair,Legend}`, portraits `Portrait_{archer,ballista,cannon,brazier,frost,sniper,shard,flak,pylon,wall,stone,fort,collector}`.
- `slices.json`: `{ "Panel": [l,b,r,t], ... }` in pixels, for every sliced sprite.

- [ ] **Step 1:** Model the frame pieces low-poly (wood frame `#6E4D33`/`#5A3F2A`, parchment `#E9DCC0`, stone the day palette, gold `#F5C842`), each rendered straight on, orthographic, soft key light, transparent, at 2× the size the layout uses. Icons as small models in the same light at 128 px. Portraits: each model at the game angle, 256 px, transparent.
- [ ] **Step 2:** Run `render_ui.py`. Expected: every name above as a PNG and `slices.json` written.
- [ ] **Step 3:** Ask the student to OK downloading Cinzel and Nunito from Google Fonts; on yes, add them with `OFL.txt`.
- [ ] **Step 4:** Refresh Unity. Expected: every PNG imports as a Sprite with its borders; console clean. Make a contact sheet of all sprites (`renders/ui_kit.png`) and show the student.
- [ ] **Step 5: Commit** — "The interface kit, rendered in Blender".

### Task 8: UiKit, the runtime side

**Files:**
- Create: `Assets/Scripts/UiKit.cs`
- Modify: `Assets/Scripts/HudArt.cs` (`Skin` uses `UiKit.Sprite("Panel")` when present)

**Interfaces:**
- Consumes: the sprite names of Task 7.
- Produces:
  - `public static class UiKit`
    - `public static Sprite Sprite(string name)` — from `Resources/UI`, cached; null if missing
    - `public static Image Frame(Transform parent, string name, Color fallback)` — a sliced Image of the sprite, or `HudArt.Rounded()` tinted `fallback`
    - `public static Button Button(Transform parent, string kind /*"Stone"|"Gold"*/, string label, System.Action onClick)` — a `SpriteState` from the four states; hover lift 2 px, press sink 1 px, ≤ 0.2 s
    - `public static Text Label(Transform parent, string text, int size, bool title)` — Cinzel for `title`, Nunito otherwise, the legacy font when missing
    - `public static Image Icon(Transform parent, string name, float size)` — `Icon_<name>`, else `HudArt.Icon` of the nearest old icon
    - `public static Sprite Portrait(string id)`

- [ ] **Step 1:** Implement `UiKit` with the fallbacks above.
- [ ] **Step 2:** Check the fallback through the Unity MCP: `UiKit.Sprite("NoSuch")` returns null without an exception, and `UiKit.Frame(parent, "NoSuch", Color.gray)` returns a rounded Image.
- [ ] **Step 3:** EditMode suite passes. **Commit** — "UiKit: the kit's sprites and fonts, with fallbacks".

### Task 9: The new layout

**Files:**
- Modify: `Assets/Scripts/HudOverlay.cs` (keep plaque top left; resource plank top right; the next-wave scroll under it; the legend button; Start wave gold button and stone speed/pause bottom right)
- Modify: `Assets/Scripts/DeckBar.cs` (the build bar: category tabs Walls, Economy, Towers, Upgrades from `SimConfig.BuildMenu`; cards with `UiKit.Portrait` and the ore price; dimmed when unaffordable; hover card as a parchment `Tooltip`; the inspect pane bottom left, shown only with a selection; wall and sell tools moved in)
- Modify: `Assets/Scripts/TowerShopPanel.cs` (the right panel is no longer built; its board tooltip becomes the parchment tag; its route key moves behind the legend button)
- Modify: `Assets/Scripts/DamagePanel.cs` (parchment, folded under the resource plank, Tab unchanged)
- Modify: `Assets/Scripts/Study/SessionStartScreen.cs`, `Study/StudySessionView.cs`, `Study/StudyUi.cs` (the same kit; `DirectorOverlay` unchanged)

**Interfaces:**
- Consumes: `UiKit` (Task 8). Every command still goes through the methods it calls today (`PlayerBuilder.*`, `SimHost.*`); no new path into the simulation.

- [ ] **Step 1:** List every action today's HUD offers (build each item, sell, move, upgrade each path, target order, gear, repair, research, start, retry, speeds, pause, Tab, route key, F9) in the DEVLOG draft as a checklist.
- [ ] **Step 2:** Rebuild the top of the screen (HudOverlay) per the spec's sketch; hide, not grey, what the phase cannot use.
- [ ] **Step 3:** Rebuild the bottom (DeckBar) and remove the right panel (TowerShopPanel), moving its tools and key.
- [ ] **Step 4:** Restyle DamagePanel and the study screens.
- [ ] **Step 5:** Play a full game in `StaticTest` and tick every action of the Step 1 checklist from the new HUD. Expected: all reachable; no console errors.
- [ ] **Step 6 (Review Focus 1):** Render the build phase and a running wave at 1920 × 1080, 1366 × 768, 2560 × 1440 and 2560 × 1080 (`renders/ui_<w>x<h>_{build,wave}.png`). Expected: nothing overlaps or clips; text readable at 1366 × 768.
- [ ] **Step 7 (Review Focus 4):** Open `SessionStart` and run through to a practice session. Expected: the kit's look, no errors.
- [ ] **Step 8:** Show the renders to the student; adjust.
- [ ] **Step 9:** EditMode suite passes. DEVLOG entry "The interface". **Commit** — "The war-table interface: new layout from the kit".

### Task 10: Final check

- [ ] **Step 1:** `git diff --stat main...HEAD -- Assets/Thesis` is empty.
- [ ] **Step 2:** Full EditMode suite (Unity) and `dotnet test` (Tools/dotnet) pass; `thesis replay` on one pinned replay reports the same hashes.
- [ ] **Step 3:** One last set of renders (build phase, wave, late game) for the student, and the spec's legibility list ticked: zones apart, deposits found at a glance, routes on every zone, unpowered towers obvious, three wall tiers apart.
- [ ] **Step 4:** Update CLAUDE.md §1's "The interface is drawn in code … there are no art files" line and the file map (GroundView, BoardLights, UiKit, `Assets/Scripts/View`, `Assets/Tests/ViewEditMode`, `Tools/blender/ui`). **Commit** — "Daylight, ground and interface: docs".
