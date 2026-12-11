# CLAUDE.md — Thesis project (`E:\Thesis`)

Unity / C# / URP. Maze tower-defense with a flow-field pathfinder. The thesis
work is an adaptive wave director driven by a contextual bandit.

**Status (2026-10-28).** The game runs on a deterministic, headless simulation core
(`Assets/Thesis`), with Unity as a thin host around it (`Docs/WORKPLAN.md`: WP0–WP5, the
hardening pass WP-H, and the combat, movement, shop/telemetry, UI and roster packages WP-C1 to
WP-C5 are done). Since the student's first play (2026-10-12) the gameplay has been reworked in
rounds driven by testers, one `Docs/DEVLOG.md` entry per round. §1 describes the game as it plays
**today**, in `StaticTest` (called `ArknightsTest` until 2026-11-18), the game scene (SampleScene was removed on 2026-10-24; its map
file stays as a test fixture). Every round's rules are switched by `SimConfig` and off in the C#
defaults, so the tests and the pinned replays still exercise the older rules as well.
StaticTest runs the development planner `RoughDirector`
(`DirectorHost.Condition.DevRoughDirector`), which is not a study condition. The learner (WP7) is built
(2026-11-10; G1-synthetic passes narrowly, `Results/2026-11-10_g1-synth/`), and so is the build
profile (WP8, 2026-11-16: the proposal's five features, with the formulas the student decided in
`Docs/ARCHITECTURE.md` §5.3), and so are the study's four strategies and the threat cost table
(WP9, 2026-11-16; its flyer and sapper factors, 2.48 and 1.10 since the balance pass, were measured with the new scripted
player `BuilderPolicy`, `Results/2026-11-16_threat-factors/`). **Not built yet:** the director itself
(WP10 and WP11 are built, 2026-11-18: the heuristic director with its constraints, the full director
with its reward, credit and thin-cell prior, selectable as `DirectorHost.Condition.HeuristicDirector`
and `FullDirector`, and replays that store every plan and the director's starting setup). Its numbers are the student's provisional choices (`DirectorConfig.Provisional()`,
S1 to S5 in `Docs/ARCHITECTURE.md` §10), to be revisited at the threshold freeze. **WP12 to WP14 are built
(2026-11-24):** the reacting scripted player `reactive` and the offline ladder (`thesis ladder`; it does **not**
hold at the top, full director = heuristic, and both directors end games in about half the waves of the static
version, `Results/2026-11-24_ladder`), the gates (`thesis gate`; G1 and G2 pass, **G3 fails**: the binary reward
learns faster, so by its rule the director ships binary; **switched on 2026-12-10**, `DirectorConfig.Reward`), and the study's
session setup (the `SessionStart` scene, `StudySessions`: seeds X 109, Y 116, practice 103). What remains is
tuning and design: the balance pass, the threshold freeze, the pre-pilot checklist (`Docs/WORKPLAN.md`). The older scripted players were written for the random shop and lose wave 1 under
today's rules; `builder` is the one that plays the game (7 to 16 waves against the old baseline; about 6 since the balance pass of 2026-11-24, which tuned the waves to a tester's boards, so the ladder needs a stronger scripted player). The student finishes the gameplay before WP7 starts.
A course proposal describing the whole project is in `Docs/proposal/` (submitted 2026-10-28;
brought up to the December state and rewritten in plain English on 2026-12-09 as
`Proposal-2026-12.docx` and `.pdf`; how to build it, and the appendix that must stay word for word,
are in `Docs/proposal/README.md`). A 10-slide progress update for the supervisor (2026-12-10) is a
private claude.ai deck: https://claude.ai/artifact/3XCxEamrZDscPCnHtA3tB3.

Read §1 and §2 before writing any code.

- What the player sees and does, the screens, and every design question still open:
  `Docs/GDD.md` (rewritten 2026-10-28 for the game of §1; the first version, 24 × 24 with a
  random shop, is in git at `132d8ca`).
- Code structure: `Docs/ARCHITECTURE.md` (decisions D1–D9 are in its §0).
- Work packages and their order: `Docs/WORKPLAN.md` (re-planned 2026-10-02).
- What was done and found, package by package and round by round: `Docs/DEVLOG.md`.
- The review after WP5 and what became of each finding: `Docs/REVIEW-2026-10-02.md`.

---

## 1. What the game actually is today

A maze tower defense with one unusual rule: **nothing the player builds blocks the path.**
This section is the game in `StaticTest` with the numbers of `SimConfig.asset`, as of
2026-10-28. Every number below is a first guess checked by the next tester session, not a
balanced value.

**The board and the session**
- **The map is generated from the session's seed** (`MapGenerator`): 48 × 48 tiles, 22 ridges of
  rock, 28 ore deposits in clusters of four (at least one cluster near the middle), and a two-tile
  ring at the edge on which nothing is built. `SimHost.randomSeed` is on, so every session gets a
  new seed; the study must use fixed seed sets instead (D9).
- The camera is orthographic and tilted 52° (`TiltCamera`); towers are figures standing on the board.
- **The player places the core** before wave 1 (`PlaceCore`, at least 6 tiles from the edge). It
  has 10 HP; a repair gives 3 back for 10 ore.
- **Waves wait for Start** (`WaitForStart`). The next wave is planned as the build phase begins and
  shown to the player (`PlanAhead`): enemy chips, one route line per kind of enemy, and the
  director's line in the top banner. Enemies enter at one to three edge points chosen wave by wave
  (`RaidPlanner`). A wave, running or lost, can be restarted from its start with the build kept
  (`RetryKeepsBuild`). Speed buttons are x1, x3 and x6; pause works only during a wave.

**The economy: one resource, ore**
- 80 ore at the start. After each wave the core pays 4 and every standing collector pays its
  deposit's yield (2 near the middle, up to 4 near the edge). Kills, breaches and destroyed towers
  pay nothing (`KillReward`, `WallBreakReward`, `TowerBreachReward` are 0).
- A **collector** (6 ore) stands on a deposit. A deposit holds 30 ore and then runs dry; a
  collector on an empty deposit earns nothing. A destroyed collector pays half its price back.
- **Building is from a menu** in the bottom bar (`BuildMenu`): walls in three tiers (wall 1 ore,
  stone 3, fort 5), collectors, eight towers and a pylon, gear, research and repair. **There is no
  random shop any more** (since 2026-10-20); see §2.
- Every tower can be built from the start. Research tier 2 (15 ore) allows a tower's first upgrade,
  tier 3 (30 ore) its second (`ResearchUnlocksUpgrades`). Each tower has three upgrade paths of two
  steps (`TowerLevelMod.Path`). Gear is flat: range, damage a second, and the extractor (`FlatGear`).
- Anything sold in the build phase it was bought in gives all its ore back; older things give half
  (`FreshSellFullRefund`).

**Towers, walls and power**
- **Towers stand only on a wall or a rock** (`TowersOnWalls`) and can be moved freely in a build
  phase. Each has one of five target orders. **A tower reaches an enemy standing on any tile it
  lights up** (`TileRange`, 2026-11-24: the tile's centre within range), not a circle to the
  enemy's exact position. A pylon takes no gear. **A tower on a wall or rock adds its digging
  cost and health to the tile's** (`TowerAddsToFoundation`, 2026-11-24): it no longer softens a
  fort or opens a tunnel through a mountain.
- **A collector may go back on a dry deposit** (`CollectorOnDryDeposit`, 2026-11-24): it earns
  nothing there but still powers towers. **Damage gear is a percentage** (`PercentDamageGear`:
  "+10% damage" for 8 ore, "+30%" for 20) in place of the flat damage a second.
- **Towers fire only while powered** (`PowerRule`): the core powers up to 4 towers within 4 tiles,
  each collector 2 within 3, a pylon 2 within 3 (a pylon may not stand within 5 tiles of the core).
  Which source powers which tower can be swapped by the player.
- Walls, towers, collectors and rocks are **destructible terrain, not obstacles**: each has a
  `SimNode.TerrainCost` (wall 15, stone 30, fort 45, collector 20, rock 60) and a `SimNode.WallHealth`
  (seconds of chewing: 6, 18, 36, 8 and 60). Rocks are breakable mountains (`RockHealth`) that cannot
  be sold and pay nothing when broken. A path to the core therefore **always exists**.
- Enemies follow the flow field. When standing on a built tile they **chew through it** instead of
  walking. The field's cost model means enemies trade "walk round" against "dig through" by
  themselves; nobody scripts that choice. Chewing through a tower's tile destroys the tower (a rock
  under it stays).
- An enemy at 0 HP dies. An enemy that reaches the core costs it 1 HP.

**Enemies**
- The static baseline (`EscalationPlanner`, composed by `RaidPlanner`) escalates every wave: 12
  enemies in wave 1 and one more every two waves; hit points 30 + 14 a wave, then +1 % compounded (balance pass 2026-11-24, `Results/2026-11-24_balance`; was 4.5 and 4 %);
  speed up 0.0375 a wave to 2.25. Waves are squads of a few types.
- Twelve enemy types (`EnemyArchetypes`): basic, swarm, runner, brute, armored (resists physical),
  ember (resists fire), flyer, bats, sapper, raider, siege, and frostborn (kept for the tests, no
  longer sent).
- **Movement classes** (`MovementClass`), which is what the director's strategies vary:
  - **Ground**: the above.
  - **Sapper**: follows its own flow field in which player-built tiles are cheap
    (`SapperDigCostFactor`, 0.2) and rocks keep full price, so it digs through walls but does not
    tunnel the same mountain every time.
  - **Flying**: no field; a straight line to the core over everything; never digs; only a tower
    with `CanHitFlying` can shoot it.
- Two behaviours are set per group rather than per class:
  - **Raiders** (`TargetsCollectors`) follow the raid field to the nearest collector, then the next,
    then the core.
  - **Siege enemies** (`Siege`) stop when a tower is within 4.5 tiles, set up, then shell the tower
    with the most towers round it. A tower that has taken 10 is knocked out until the next build
    phase, never destroyed.
- A tower with the lure ability pulls enemies on foot within 4 tiles to it (the lure field).

**The development director.** `RoughDirector` (DEVLOG 2026-10-26 and 2026-10-28) reads the board
as the build phase begins and picks one strategy by authored scores with a repeat penalty:
`baseline`, `outpost_raid` (bare collectors, from wave 4), `siege_stack` (one dense tower cluster,
from wave 8, one engine alone for the first three siege waves), `resist_mix` (one damage type over
60 %), `air_raid` (little anti-air; vetoed when nothing can hit flyers) or `maze_breach` (a long
wall maze; the only time sappers come). At least half of every wave goes for the core. It is a
rough cut of layer 2 (§5) for play-testing: no learning, no build profile and no threat cost table,
so it breaks I2, and its raids touch the player's income (I11). It is **not** a study condition.

**Where the numbers live.** The roster is eight towers (archer, ballista, cannon, brazier, frost,
sniper, shard, flak) and the pylon, as `TowerDefAsset`s listed in `SimHost.towerRoster` and exported
to `Maps/Towers.json`. **The game's numbers are `SimConfig.asset`, exported to
`Maps/SimConfig.json`; `SimConfig`'s C# defaults are the older numbers the tests are written
against.** `thesis run` and `thesis balance` read the file. **The art (2026-12-10 and 12-11):** the towers,
walls, rocks, deposits, collectors, the keep, the tiled ground and the interface kit are low-poly
models made by the Blender scripts in `Tools/blender` (rules: `.claude/skills/tower-art`), exported
to `Assets/Resources` (FBX models; the interface kit as PNG sprites in `Resources/UI`). It is day
light (`Thesis/Art/Apply Daylight`). The ground is laid by `GroundView` in zones that follow the
map (road at the edge, scree by rocks, quarry by ore, the core's yard, the wave's entries scorched,
fields from the seed; `Thesis.View.GroundZones`, its own hash, never the simulation's random
numbers). Glowing pieces carry point lights (`BoardLights`). The HUD is built in code
(`HudOverlay`, `DeckBar`, `DamagePanel`) from the kit (`UiKit`): keep plaque top left, resource
plank and next-wave scroll top right, the build bar with model portraits at the bottom, Start
wave in gold bottom right. Every piece falls back to the older shapes drawn in code (`HudArt`,
primitives) when its file is missing.

### Where the rules live

All of the above is `Thesis.Sim`: plain C# with no `UnityEngine`, advancing in fixed ticks of
0.02 s. The MonoBehaviours in `Assets/Scripts` are a **host and views**: `SimHost` runs the
simulation, passes player input in as commands and hands events out; `FlowAgent`, `PlayerBuilder`,
`HudOverlay`, `DeckBar` and the rest only draw state and forward clicks. **A game rule never goes
into a MonoBehaviour.** The same simulation runs headless under `dotnet` (`Tools/dotnet`), which is
how tests, replays and the offline harness work.

**What a session leaves behind (WP5, WP-C3):** `replay.json` (the seed, every command with its
tick, state hashes, and since WP10 every plan the planner made, which a replay plays back so it needs
no planner code; `thesis replay --rerun-director` checks the rebuilt planner still makes them) and `telemetry.jsonl` (one row per wave: what was sent, how it went, and
what the player built, bought and sold around it). Unity writes both under
`Runs/Sessions/<session>/`; a headless run under `--out`. The replay is the exact record.
Telemetry is made from the simulation alone, so `thesis telemetry <replay>` gives back the same
file, byte for byte, on either runtime. The primary metric (§3) is computed from telemetry rows,
after the fact (`thesis entropy`).

### Flow field — read this before touching pathfinding

`Thesis.Sim.FlowField` is a **synchronous, whole-map, weighted flood fill (SPFA).**
The previous chunked/background-threaded version, along with
`isCalculating`, `ValidatePath`, sinkhole detection and the global fallback, was
**deliberately deleted**. On this grid a full rebuild costs about a millisecond
(measured 2026-10-02 on 38×38 with up to a quarter of the tiles built, both fields
together: 0.3 to 0.6 ms under .NET, 0.8 to 1.1 ms in the Unity editor). Do not
reintroduce chunking, threading or incremental invalidation without a measured reason.

There are **four fields**, built by the same flood code: the ground field
(`SimNode.BestCost` / `NextIndex`, exactly the field described below); the sapper
field (`SapperCost` / `SapperNextIndex`, WP-C2), which differs only in what a built tile
costs (rocks keep full price); the raid field (`RaidCost`, 2026-10-20), flooded out from
every standing collector; and the lure field (`LureCost`), flooded out from every tower
with the lure ability. The simulation rebuilds all four together through `FlowFieldSet`
and never one without the others. `SimGrid.NextStep` is the one step rule (raid field,
own field, or a lure within reach) that the agent pass and the route lines both use.
`FlowField.Generate()` on its own builds the ground field only; that is for a caller
with a grid of its own (a policy's scratch copy). The timing above was measured with two
fields on 38 × 38; four fields on the 48 × 48 board have not been measured again.

- Costs are **integers ×10**: `CardinalCost = 10`, `DiagonalCost = 14`, multiplied
  by the `TerrainCost` of the tile being **left** (the flood runs outward from the
  core and prices "neighbour → current" by the neighbour's terrain). So
  `BestCost / 10f` is in tile units. Any feature derived from `BestCost` must divide by 10.
- A rebuild resets cost and next pointer for every node up front. The simulation
  rebuilds after every placement, and once at the end of a tick in which a wall or a
  tower was breached.
- `SimGrid.GetNeighbors` enforces a corner-cut rule via `SimNode.BlocksCorner`:
  an agent may enter a wall tile head-on (that is how digging starts) but may not
  slip diagonally between two solid tiles. Its iteration order decides ties, so it
  is part of the rules.
- `SimNode.IsWalkable` is **static geometry only**: the map's `X` tiles, scanned
  once from `unwalkableMask` by `SceneMapBuilder` or placed by `MapGenerator`. Player
  walls never touch it. With `SimConfig.RockHealth` above 0 (the game) every rock is
  instead a wall tile of piece `SimNode.RockPiece`, so it is diggable terrain like any
  wall; with it at 0, rocks are impassable as before.

### File map

```
Assets/Thesis/                pure C#, no UnityEngine; each folder is one assembly
  Core/       Pcg32, RngStreams, Fnv1a64, Vec2f, TileCoord, Json (also the number text of
              telemetry lines), NamedValues, DetMath
  Sim/        the game rules
    Simulation.cs SimState.cs SimConfig.cs   tick loop, all mutable state, all tunables
    Map/      MapData, MapGenerator (the seeded map: rocks, deposits, entries), WorldPoint
    Grid/     SimGrid (GetNeighbors, corner-cut rule, NextStep), SimNode, FlowField (ground,
              sapper, raid and lure floods), Route (the route lines' walk), Occupant
    Agents/   AgentState, AgentSystem          hit points, movement by class, digging, slow,
                                               raiders, siege (Besiege)
    Movement/ MovementClass (Ground, Sapper, Flying), FlowFieldSet (all four fields,
              rebuilt together), FlyingMovement, RouteCost (way left, per class)
    Combat/   TowerDef, TowerState (power, gear, upgrades), TowerSystem (the tower pass),
              Targeting, TargetingMode, TowerUpgradeChoices (paths), GearDef, DamageMap,
              DamageType, TowerLibraryFile (the roster file, Maps/Towers.json)
    Build/    Placement (CanPlace = I9; building, moving and selling), PlacementRecord (a row of
              the build log), ShapeDef, ShapeBag (7-bag, hold, rotate: the tests' tetrominoes),
              TowerUpgrades; TowerBench, TowerCombine, TowerMerge (earlier rounds, off in the game)
    Shop/     ShopState, TowerOffer, ShopRoller (offers from seed, wave, reroll count = I10;
              the game has no random shop since 2026-10-20)
    Waves/    IWavePlanner, EscalationPlanner (static baseline), RaidPlanner (composes the
              baseline's squads and picks the entries), SafePlanner, PlanValidator, WavePlan,
              WaveOutcome, EnemyArchetype, RoughDirector (development director, StaticTest),
              ClassCyclePlanner (development only)
    Replay/   ReplayFile (schema 16: recorded plans), ReplayRecorder, ReplaySetup, RecordedPlanner,
              StudyInfo (the participant and session, WP14)
    Debug/    StateHasher, StateDump, AsciiMap, AsciiState, BenchScenarios
    Commands/ Events/ Stats/
  Learning/   BetaSampler, BinnedPosterior, KernelEstimator, CalibrationReport, IStrategyEstimator
              (WP7), KernelPriorEstimator (the director's: cells + kernel prior, WP11); Synthetic/ ThresholdBanditEnv, SyntheticRun (G1-synthetic, `thesis synth`)
  Director/   Telemetry/: WaveRecord (the row), TelemetryRecorder, TelemetryWriter,
              PlacementEntropy (the primary metric); Profile/ (WP8a): BuildProfiler, BuildProfile,
              ProfileInput, EmptyBoard, IBuildFeature, FeatureValue; Features/ MazeLength,
              BreachVulnerability, ChokepointReliance, TowerConcentration, DamageTypeMix (WP8b);
              Strategies/ (WP9): ThreatCostTable (I2), IWaveStrategy, StrategyKit, StrategyPool,
              BreachThinWall, SwarmChokepoint, SplitGroups, FlyingBypass, FixedStrategyPlanner;
              (WP10) Layers/ Constraints, AuthoredHeuristic; Context/ ContextBucketizer;
              Decision/ WaveDirector, DirectorTrace, DirectorConfig; Baselines/ RandomPlanner,
              RoundRobinPlanner; Announce/ AnnouncementTable; PlannerFactory (every planner by name);
              (WP11) Reward/ RewardEvaluator; Decision/ DirectorSetup (in WaveDirector.cs);
              (WP14) Session/ StudySessions (participant code -> condition and seed)
  Harness/    editor and headless only: EpisodeRunner, scripted policies (Idle,
              GreedyDetour, Sentry, Seller, Sequence, Raid; Builder and Reactive, the two for today's
              rules), GameMaps (the game's 48 x 48 map), ReplayRunner, PinnedEpisodes,
              PathfindingBench, ThreatCalibration (`thesis threat`); Ladder/ Ladder, Counterfactual,
              ResultWriter (`thesis ladder`, WP12); Gates/ Gates (`thesis gate`, WP13)
Assets/Scripts/               Unity host and views
  SimHost.cs               runs the Simulation: fixed ticks, input in, events out, records the
                           replay and the telemetry; generates the map from the seed
  DirectorHost.cs          picks the planner (the study condition), wraps it in SafePlanner;
                           an estimator snapshot to start the full director from (transfer)
  Study/                   WP14: SessionStartScreen, SessionSetup (the start screen's choice),
                           StudySessionView (practice end, Ctrl+Shift+Q), DirectorOverlay (F9,
                           development only), StudyUi
  SceneMapBuilder.cs RockLayout.cs   scene or generated map → MapData; the rocks on the board
  WaveSpawner.cs BlockManager.cs PlayerCore.cs
                           thin adapters that keep the member names the HUD reads
  PlayerBuilder.cs         the hand (walls, towers, collectors, sell, move, upgrade): clicks and
                           drags to commands; selection; power links
  HudOverlay.cs HudArt.cs  the HUD: core and wave bars, the director's banner, ore, power and
                           research badges, enemy chips, speed and wave buttons; art drawn in code
  DeckBar.cs DamagePanel.cs  the bottom bar (build menu by category, cards, inspect pane, gear);
                           the damage panel
  TowerShopPanel.cs        the right panel and the hover tip (once the shop's cards)
  FlowAgent.cs             view only: interpolates one AgentState, shows its HP bar and its class
  TowerView.cs             one tower or pylon: its figure, colour, range and shots
  GridManager.cs Node.cs FlowFieldManager.cs   view data and bindings, no rules
  FlowFieldVisualizer.cs PathPreviewer.cs GhostPreviewer.cs CanvasDashboard.cs
  GameSpeedController.cs   pause / speed (x1, x3, x6); pause only during a wave
  TiltCamera.cs            the game's camera (orthographic, tilted 52°); TopDownCamera.cs and
                           CameraMovement.cs serve the benchmark scenes
  BenchPanel.cs DragCard.cs Billboard.cs WallSpawnAnimator.cs BlockShape.cs
  Config/SimConfigAsset.cs inspector home of SimConfig; Config/TowerDefAsset.cs of one tower
  Towers/                  the nine tower assets (eight towers and the pylon)
  Benchmark/ScenarioBenchmark.cs   the Unity-only frame-time scenarios
  GroundView.cs            the tiled ground in zones, the grass and trees beyond the board (2026-12-11)
  BoardLights.cs           the point lights of glowing pieces (towers, keep, ore, entries)
  UiKit.cs                 the interface kit: sprites from Resources/UI, frames, buttons, icons
  View/                    Thesis.View (no UnityEngine): GroundZones, which zone a tile is in
  Editor/                  MapExporter, ShapeExporter, TowerExporter, ConfigExporter, ReplayMenu, BuildGuard,
                           TowerModelImport, UiSpriteImport, DaylightSetup, UiShot (HUD check pictures)
Assets/Resources/             the models (Towers/, Environment/) and the interface kit (UI/)
Assets/Tests/EditMode/        one set of tests, run by Unity and by `dotnet test`
Assets/Tests/ViewEditMode/    Unity-only tests of Thesis.View (the ground zones)
Tools/dotnet/                 headless build of Assets/Thesis, and Thesis.Cli
                              (run, replay, ascii, pin, bench, telemetry, trace, entropy, balance, towers,
                              synth, threat, profile, ladder, gate)
Tools/blender/                the Blender scripts of all the art: common.py (palette, export),
                              towers/, env/ (pieces, ground), ui/ (kit, icons, render_ui); renders/
Tools/gdd/                    makes Docs/GDD.pdf and the pictures in Docs/gdd from Docs/GDD.md
Docs/proposal/                the course proposal (submitted: Proposal.docx and .pdf; current:
                              Proposal-2026-12.docx and .pdf), its figures, the Graphviz sources,
                              the script that builds it (build-proposal.js), tools/ (docx-js and
                              the Google Docs paste helpers) and README.md (how to build it)
Maps/                         exported maps, Shapes.json, Towers.json and SimConfig.json (the game's
                              numbers); Fixture_Open38 and SampleScene are test fixtures
Results/                      committed results; Results/pinned-replays (recordings and their
                              telemetry) is re-run by tests
Runs/                         (gitignored) raw output and Unity sessions (replay and telemetry)
Assets/Scenes/                SessionStart (the study build's first screen, WP14) + StaticTest (the game; ArknightsTest until 2026-11-18) + DirectorTest (the same game with the heuristic director,
                              for play-testing WP10; not in the build list) + FullDirectorTest (the same with the full director, learning on; 2026-11-24) + Bench_Open / Bench_Maze / Bench_Choke / Bench_Stress
                              (SampleScene, the old top-down scene, was removed 2026-10-24)
Assets/Scripts/BlockS/        the wall shape assets: Wall (one tile, the game's) and the tetrominoes
```

The offline harness is `Thesis.Harness` plus `Thesis.Cli`. `ScenarioBenchmark`
keeps only the scenarios that need Unity's frame loop.

---

## 2. RESOLVED — Option B: towers with a random shop (decided 2026-09-15)

The proposal's player model assumed towers, and the base game had none. The
student chose to **add towers** instead of re-deriving the features, because the
game should be fun to play, not only a testbed. The rejected Option A is recorded
in §8, and its feature and strategy tables are in git history.

### Tower design (student's decisions)

| Question | Decision |
|---|---|
| Randomness | **Random shop.** Each intermission rolls a few random tower offers. The player chooses which to buy with build budget and where to place them. |
| How enemies lose | **Damage replaces the lifetime clock.** Enemies have HP and the clock is removed. Walls shape and lengthen the path, which means more time under fire. |
| Placement | **Open tiles, acts like a wall.** A tower occupies one tile as expensive diggable terrain. Enemies route around it or chew through it, which destroys the tower. |
| Persistence | **Towers persist and can be sold** for a partial refund. |
| Walls | **Walls can be sold too** *(student, 2026-10-02)*. A whole placed piece is sold at once for a partial refund, in build phases. Before this a wall could only leave the board by being breached. |

**Since 2026-10-20 the shop is gone** (the student, with the ore economy, DEVLOG
2026-10-20): towers and gear are built from a menu at fixed prices, and research tiers
unlock upgrades. The decisions above still hold for damage, placement (now on a wall or a
rock), persistence and selling. What changes for the study: the shop confound below no
longer exists, so I10 is dormant; the remaining luck is the map, its deposits and the
entries, all from the seed, which D9's shared seed sets control. The consequences below
are kept as they were written, because the shop's code, tests and pinned replays remain.

Consequences to keep in mind:

- Walls stay as they are: diggable terrain, and a path always exists (one tile in
  three tiers in the game; the tetromino bag remains for the tests). Everything in §8 about the flow field still applies. The one addition is
  that the player can sell them (`Docs/ARCHITECTURE.md` §4.6).
- The proposal's five features now describe the game: `maze_length`,
  `breach_vulnerability`, `chokepoint_reliance` (how much of last wave's damage a few
  towers dealt), `tower_concentration` and `damage_type_mix`. Their formulas were decided
  by the student on 2026-11-10 (`Docs/ARCHITECTURE.md` §5.3, S9) and built in WP8.
- **Shop randomness is a confound for the primary metric.** Random offers push
  players to rebuild in *both* conditions. Therefore offers are a pure function of
  `(rngSeed, waveIndex, rerollCount)` (I10), telemetry records what was offered,
  bought and sold (built in WP-C3: each row's `shop` block), and features must
  describe what the player *chose*, not what the roll happened to offer.
- The proposal's strategy pool applies: `breach_thin_wall`, `swarm_chokepoint`,
  `split_groups` and `flying_bypass`, and since 2026-11-24 a fifth, `raid_outposts` (the
  student: "there must be something that is aiming for the player's collectors"; it reads the
  sixth feature `collector_exposure`, comes from wave 4 while a collector stands, and breaks I11).
  **Since 2026-11-24 a wave mixes them** (the student): the chosen strategy leads with half the
  budget, the others that scored share the rest by score (`WaveDirector.Compose`); each sends
  pairs of enemy types (sappers + brutes, swarm + runners, walkers + runners, flyers + bats,
  raiders + walkers); a wave comes from `StrategyKit.EntriesFor(wave)` entries (2, one more every
  4 waves, at most 5). The study's static version (`SpreadStaticPlanner`, `static`) spreads the
  escalation's walkers over the same number of entries. The learner still learns the lead only. The movement classes they need exist since
  WP-C2 (sappers for the first, flyers for the last). `flying_bypass` is vetoed
  in layer 1 while the player has no way to hit flyers, **up to wave 5 only**: from wave 6
  every strategy may come (the student relaxed this on 2026-11-24;
  `DirectorConfig.FlyersNeedAntiAirUntilWave`). `split_groups` has the
  multi-spawn support it needs since 2026-10-13 (`RaidPlanner`: one to three entries
  a wave). The development director's strategies (raid, siege, resist, air, breach,
  §1) are further candidates; the final pool is spec gap S10 (WP9).
- **Income must not depend on the strategy** (I11). The kill reward is 0 since the
  ore economy (2026-10-20), so the number of enemies no longer changes income; but
  raiders destroy collectors, so a raid does. Spec gap S14 in
  `Docs/ARCHITECTURE.md` §10; to be closed with the threat cost table (WP9).
- A wall breach pays nothing in the game (`WallBreakReward` 0 since 2026-10-20).

The combat core exists since WP-C1 and the shop log since WP-C3 (the build log, and each
telemetry row's `shop` block). `BuildProfiler` and the five features are built (WP8,
2026-11-16); the profile goes into telemetry with the director (WP10).

---

## 3. What the thesis claims

**Not that the AI wins more. That players rebuild more.**

A competent player finds one strong maze within a few waves and then repeats it.
The hypothesis is that a wave director responding to the specific weakness of the
current maze keeps the player making structural decisions — measured as the
Shannon entropy of their wall-placement distribution across waves. The exact
definition is in `Docs/ARCHITECTURE.md` §5.9; it is provisional until it is frozen
before the pilot.

Therefore:

- Do not optimise the director for core damage, leak rate or stall rate.
- Do not add difficulty scaling. Difficulty is held **constant** on purpose.
- A change that makes the game harder but does not change how the player builds
  is a regression.

Note that the game **already escalates difficulty** every wave (`EscalationPlanner`:
agent count, speed, hit points, spawn delay). That escalation is the *static baseline
condition* for the study. The director varies attack **shape** on top of it; the
shared threat budget must hold total strength constant across strategies at a given
wave number.

---

## 4. Hard invariants

| # | Invariant | Why |
|---|---|---|
| I1 | Deterministic runs: same `{mapSeed, rngSeed, inputLog}` → identical outcome. Replace `UnityEngine.Random` (used in `BlockManager.RefillBag`) and any `System.Random` with a seeded PCG/xorshift. Fixed timestep. | Replay, regression benchmarks, and the answer to "did both study conditions see comparable waves". **Satisfied since WP5 (2026-10-02)** in the Unity editor (Mono) and headless (.NET): every session is recorded and replays to the same state hash on every tick (`Results/2026-10-02_determinism/`). The study build is Windows, Mono (D5), the runtime this was verified on; `BuildGuard` refuses any other. A session recorded by a built player must still be replayed headless before the pilot. |
| I2 | All strategies spend an identical threat budget at a given wave number. Only the shared cost table is tuned. | Otherwise "the adaptive condition was harder" explains the entire result. |
| I3 | The estimator classes have **zero** Unity dependencies. No `MonoBehaviour`, no `UnityEngine` imports. | They must run headless at ~10⁶ episodes and be unit-testable. |
| I4 | The learned term is an **additive correction bounded to ±1** on an authored heuristic score. It never selects directly. | Cold-start safety, debuggability, and it gives the ablation for free. |
| I5 | Hard constraints veto with `float.NegativeInfinity` **before** the learner is consulted. | Legality and fairness sit above learning, not beside it. |
| I6 | After the threshold freeze, bin boundaries and normalisation centres are immutable. | A threshold tuned against outcome data invalidates the comparison. |
| I7 | After the build freeze, no code changes except crash fixes. | Otherwise the participants did not play the same game. |
| I8 | No director logic on the per-frame path. | The simulation ticks 50 to 150 times a second. The director runs once per wave boundary and has 16 ms there (G2). |
| I9 | `Thesis.Sim.Placement.CanPlace` is the single source of truth for placement legality, for walls and towers. `PlayerBuilder.AreTilesPlaceable` only wraps it, and `GhostPreviewer` keeps calling that wrapper. *(Reworded 2026-09-15, D3.)* | The preview can never disagree with a real click, and the harness uses the same rule. |
| I10 | Shop offers are a pure function of `(rngSeed, waveIndex, rerollCount)`. They never depend on the study condition, the director, or the player's board. *(Added 2026-09-15.)* | Both conditions must see the same tower offers, or shop luck could explain the result. **Satisfied since WP-C3:** `ShopRoller.Roll` is given those three numbers, the roster and a count, and nothing else; a test plays five scripted players against both planners for 30 waves and reads the same offers from every session's telemetry. **Dormant since 2026-10-20:** the game has no random offers (build menu, §2); the rule stands for any random offer that comes back. |
| I11 | The director shapes enemy waves only. It never touches the shop, tower stats, prices, or the player's budget. *(Added 2026-09-15.)* | Otherwise the director changes the player's power, and difficulty is no longer held constant (§3). **Knowingly broken since 2026-11-24 (the student):** the study pool has a fifth strategy, `raid_outposts`, whose raiders destroy collectors when the player leaves them unguarded; only the adaptive version sends it. **Decided 2026-12-10 (the student): the director may attack the player's income**, so `raid_outposts` stays in the adaptive version only and I11 stays broken on purpose; the thesis reports it as a limitation. **Earlier note (spec gap S14):** raiders destroy collectors and siege enemies knock towers out, so a strategy that sends them changes the player's income and firepower, which the static baseline does not. Before the pilot this needs a rule (counted in the threat budget, or sent the same way in both conditions) and the supervisor's agreement. |
| I12 | Tower attacks resolve inside the simulation in whole ticks (an instant hit, or a delay fixed at the moment of firing). Projectile motion exists only in the Unity view. *(Added 2026-09-15.)* | Projectile physics would put frame-rate-dependent flight time back into the rules (I1). |

If a task seems to require breaking one of these, stop and say so.

---

## 5. Director design (to build, not yet built)

### Layers — strict precedence

```
1. CONSTRAINT  veto: over budget, repeat streak, unit the player cannot counter.
               Absolute, returns NegativeInfinity.
2. HEURISTIC   authored score per strategy given the build profile.
               A complete, shippable director on its own — this is the
               ablation condition and a baseline rung. Build it properly.
3. LEARNED     bounded correction added to (2). Re-ranks close calls only.
```

### Estimator

Binning, not a linear model. An inspected open-source implementation of a linear
per-arm contextual bandit failed because the optimal action depended on a
**threshold** in one context feature, which a linear model cannot represent. This
domain has the same kind of threshold. Do not "simplify" it back.

- **`BinnedPosterior`** — one context feature discretised into 5 bins; each
  `(bin, strategy)` cell holds a Beta posterior. 5 × 4 = 20 total.
- **`KernelEstimator`** — Nadaraya-Watson weighted average over a 128-entry ring
  buffer of `(profile, strategy, reward)`, Gaussian-weighted by distance in a
  2-D subspace, σ = 0.15. Supplies an **empirical prior for thin cells**:
  `α₀ = 1 + k·Q̂ₖ`, `β₀ = 1 + k·(1 − Q̂ₖ)`.

### Selection — Thompson sampling as a correction

```csharp
foreach (var a in survivingStrategies) {
    float theta = SampleBeta(alpha[bin, a], beta[bin, a]);
    float corr  = IsCold(a) ? 0f : 2f * (theta - 0.5f);   // bounded [-1, +1]
    score[a] = Heuristic(a, profile) + corr;
}
Play(ArgMax(score));
```

Beta from two Gammas via **Marsaglia–Tsang**. Because the shape parameters never
drop below 1 (see the update), the shape-boost branch is unnecessary — the whole
sampler is ~40 lines.

### Reward — behaviour change, not victory

```
r = 0.45 * restructure   // |Δ profile| in normalised L1, capped at tau
  + 0.25 * survived      // core still alive after this wave
  + 0.20 * pressure      // share of the wave that got close to the core
  + 0.10 * novelty       // distance from the previous wave's realised composition
```

`survived` is what stops a strategy profiting by ending the run — a dead player
builds nothing more. A binary control reward `(restructure >= tau) && survived`
is **also implemented**; it was the control condition for gate G3. **G3 failed, and since 2026-12-10
the director learns from the binary reward** (`DirectorConfig.Reward`); the graduated parts above are
still computed and written to telemetry.

### Update

```csharp
int rTilde = Bernoulli(r);                 // keeps Beta conjugacy exact for r in [0,1]
alpha[bin,a] = 1f + G * (alpha[bin,a] - 1f) + rTilde;
beta [bin,a] = 1f + G * (beta [bin,a] - 1f) + (1 - rTilde);   // G = 0.95
```

Decaying toward `Beta(1,1)` rather than toward zero is what guarantees `α, β ≥ 1`.
The discount exists because the environment is non-stationary in *both*
directions — the player learns while the director does.

Credit for an observed restructure is spread backwards with weight `0.5^lag`,
because a player may be reacting to the last two or three waves.

### Anti-collapse and announcement

- Suppress a strategy whose realised composition lies within a threshold L2
  distance of the previous wave's. This replaces any hardcoded "no repeat" rule.
  **Switched off on 2026-11-24 by the student** (`SimilarityThreshold` 0: it made the
  director alternate two strategies); the limit of two in a row (`MaxStreak`) stays.
- Announce every selected strategy before the wave, one authored line keyed by
  `(bin, strategy)`. Templated, never generated. It is both game feel and the
  manipulation check for gate G7. **Not shown since 2026-11-24 (the student: "we don't need to
  tell the player anything")**: the line is still chosen and written to telemetry, but the HUD
  shows no banner (`HudOverlay.showWaveLine`). G7 then rests on players noticing unprompted.

### Classes to add

```
BuildProfiler        gated     grid + tower + damage logs → feature vector   [after WP-C1]
ContextBucketizer    gated     feature → bin 0-4; thresholds in a ScriptableObject
BinnedPosterior      gated     20 Beta posteriors, sampler, discounted update, JSON
KernelEstimator      gated     ring buffer, NW query, ExportState/ImportState
IWaveStrategy x4     gated     threat budget + seed → wave parameters
WaveDirector         gated     profile → veto → heuristic → correction → play
AdaptationAnnouncer  gated     (bin, strategy) → authored line
RewardEvaluator      offline   four components, recency-weighted credit
TelemetryLogger      offline   one JSONL row per wave    [built in WP-C3 as TelemetryRecorder + TelemetryWriter]
SelfPlayHarness      editor    headless loop over scripted player policies
```

`ExportState` / `ImportState` exist for two reasons: seeding a participant from
an offline snapshot, and the **transfer condition** in the study — does a
director trained against player A make player B rebuild more than a cold one?

---

## 6. Gates

Pass number and fail number, both fixed before implementation. The fail branch
names the action, so a failure produces a decision rather than a moved goalpost.

| Gate | Pass | Fail → |
|---|---|---|
| **G1** learner works | ≥ 85% best-strategy selection within 300 episodes, **and** beats uniform-random and round-robin | < 70% or no separation → implementation defect, or the context carries no information. Revisit the features. |
| **G2** costs nothing visible | Director work ≤ 16 ms per wave boundary | Frame spike > 33 ms → make it incremental |
| **G3** graduated beats binary | Reaches G1 accuracy in fewer episodes than the binary control, 20 seeded runs | No difference → ship binary, report it |
| **G4** enough data per bin | Pilot n=5: median observations per visited bin ≥ 8 per session | Median < 4 → drop to 3 bins, document |
| **G5** players rebuild more *(primary)* | n≈24 within-subject, Wilcoxon p < .05, dz ≥ 0.5 | p > .05 or dz < 0.2 → report the negative result |
| **G6** does not feel unfair | Non-inferiority: fairness no worse by > 0.5 on a 7-point scale | Worse → reward or announcement wording at fault |
| **G7** players notice | ≥ 70% identify unprompted that enemies adapted | < 50% → G5 uninterpretable until fixed |

**G1 passing does not license claiming G5.** A learner can converge cleanly
offline and change nothing about how a human plays. That outcome is the finding.

**Offline ladder** — before any participant: `random < static escalation <
authored heuristic < full director`, run against scripted player policies. If the
full director does not beat the authored heuristic, that must surface offline in
semester 1.

---

## 7. Conventions

- **Telemetry**: one JSONL row per wave — seeds, profile vector, bin, strategy,
  reward components, wave outcome, timings. Append-only; schema changes bump a
  version field. *(Built in WP-C3: `WaveRecord`, schema 1, `Docs/ARCHITECTURE.md` §5.8.
  A row holds no wall-clock time and its numbers are written the same way on every
  runtime, so the file can be made again from the replay, byte for byte. Never put
  anything into a row that the simulation does not determine.)*
- **Benchmarks**: reuse the existing `Benchmark/` JSON writers. Every result gets
  its own file with date, the exact command that reproduces it, the hypothesis
  stated *before* the table, then the table — including results that failed.
  This file set becomes the methodology chapter.
- **Deviations**: record them as they happen, in the same file. They become the
  limitations chapter.
- **Persistence**: JSON. Not raw byte reinterpretation.
- **Maths**: nothing in `Thesis.*` calls `Math.Log`, `Math.Exp`, `Math.Pow` or the
  trig functions (they differ in the last bit between runtimes). Use
  `Thesis.Core.DetMath`. Chained float arithmetic is cast step by step. Both rules
  are in `Docs/ARCHITECTURE.md` §9 rule 3, and tests enforce the first.
- **Estimator selection**: one interface behind a config asset. Not compile-time
  flags with exclusivity enforced by comments.
- Keep the existing code's habit of explaining *why* in comments, especially
  where a simpler-looking approach was tried and removed.

---

## 8. Explicitly rejected — do not reintroduce

| Thing | Why |
|---|---|
| Chunked / background-threaded flow field | Deliberately deleted. The synchronous rebuild is about a millisecond here (both fields) and removed an entire bug class. |
| Walls as `isWalkable = false` | Deliberately changed. Diggable terrain is what guarantees a path always exists and killed the sinkhole/validate/revert machinery. |
| Linear contextual bandit (LinUCB-style) | Cannot represent the thresholds this domain is built around. Documented failure in an inspected implementation. |
| Deep RL / policy network | ~25 episodes per session cannot train one. Out of scope, on record, with the reason. |
| ε-greedy exploration | Thompson sampling is better motivated and has no ε to tune. |
| LLM-generated behaviour | Breaks I1 and adds an unbounded failure surface for no measurable gain over a bounded space. |
| Difficulty scaling as the objective | Wrong target. See §3. |
| Hardcoding the layout→counter mapping | It is a *result* to be reported, not a rule. |
| Option A: time-stall features without towers (`dig_share`, `funnel_reliance`, …) | The student chose towers on 2026-09-15 so the game is fun to play, not only a testbed. The tables are in git history. |
| Jev (TypeSafe AI, 2026-09-15) or any hosted/pretrained "System One" decision model inside the director | Reviewed 2026-09-29. Cloud-only, sampled with no seed control, and versioned remotely → breaks I1. At 70–500 ms per call and a 1,200 req/min limit it cannot serve the ~10⁶ headless episodes I3 needs. It is a fixed prior that does not learn from the player, which is the whole thesis claim, and swapping it in for layer 2 would make the ablation test "Jev" instead of "authored rules" (I4). Open replications (CUA-S1, laya) remove the cloud dependency but not the other objections. What *was* borrowed: calibration as a checked property of the learner (WORKPLAN WP7). |

---

## 9. Schedule

Semester 1 has 12 weeks (W5–W16), no presentation. Then a 3–4 week break, then
semester 2 (15 weeks). Weekly capacity is uneven.

```
S1 W5      wave loop restructure + JSONL telemetry
S1 W6      determinism (seeded RNG, fixed timestep, replay test)   <- critical path
S1 W7      build profile: the cheap features                       <- BLOCKED on §2
S1 W8-W9   build profile: the expensive features (2 weeks)         <- critical path
S1 W10     strategy pool + shared threat-budget cost table
S1 W11     constraint + heuristic layers
S1 W12     learned layer
S1 W13     self-play harness (extend Benchmark/)
S1 W14     gates G1, G2, G3
S1 W15     remediation                                             <- reserve
S1 W16     semester report + session prep
Break B1   pilot n=5, gate G4
Break B2   threshold freeze                                        <- irreversible
Break B3-4 buffer                                                  <- do not schedule
S2 W1-W3   UX pass (route-delta preview, arrow overlay, seeded maze)
S2 W4      balance pass                                            <- guards the study
S2 W5      second pilot + questionnaire reliability
S2 W6      build freeze                                            <- irreversible
S2 W7-W11  main study, n≈24
S2 W12-W13 analysis
S2 W14-W15 writing + artifact release
```

**Superseded for semester 1 (approved 2026-09-15):** the schedule that includes the
tower work is in `Docs/WORKPLAN.md`. It shortens the old W8–W9 because the damage
logging moved into the combat package. The student accepted this explicitly. The
semester-2 rows above still apply.

**Re-planned 2026-10-02 (D8):** WP6 is folded into WP-C3, WP7 runs in parallel, and
Flying is cut if WP-C3 is not finished by the end of W9. The order and the reason
are in `Docs/WORKPLAN.md`. If W5 began on 14 September the plan is one week behind,
which is the W15 reserve. **WP-C3 was finished on 2026-10-11, the last day of W8, so
Flying is not cut.** WP7, which was to run beside it, was done on 2026-11-10 (S1 W13).

Cut order: (1) generated-strategies stretch goal, (2) the transfer condition,
(3) the second pilot, (4) n from 24 to 18. **Never cut** determinism, the balance
pass, or the build freeze. Do not recover time by compressing W8–W9.

Recruiting participants and departmental paperwork are handled by the student and
are not tasks here.

---

## 10. Related work

- **Spronck et al., Dynamic Scripting (2006)** — nearest neighbour; will be
  raised. Cite it first and unprompted. Differences: Bayesian posterior vs
  heuristic weights; explicit per-player context vs a global weight vector;
  build diversity vs difficulty balance.
- Al Enezi & Verbrugge (AIIDE 2023) — closest methodological model for the study.
- Sutoyo et al. (Procedia CS 59, 2015) — the one published DDA treatment in TD.
- Thompson (1933); Chapelle & Li (2011); Agrawal & Goyal (2013); Li et al.
  (2010); Marsaglia & Tsang (2000); Nadaraya (1964); Watson (1964).
- `github.com/katopz/katgpt-rs` — inspected engineering practice only; its arena
  figures are **not** citable evidence. Taken from it: the documented
  linear-bandit failure, the tier/layer architecture, per-decision reward
  shaping, recency credit, the novelty filter, and gates-with-fail-numbers.
  This includes its Jev scoreboard (Research 562: "10⁵–10⁷× faster per
  decision"), which compares a local dot product against a networked
  transformer call and is self-run. Do not cite any "N× faster than Jev" figure.
- TypeSafe AI, "Introducing System One Models & Jev" (blog, 2026-09-15) — a
  contrast case for related work: a pretrained, stateless decision model that
  reacts to the current state, versus this director, which learns online from
  one player. No paper or weights exist; cite the blog, and treat its speed and
  quality numbers as vendor claims.
- Guo et al. (2017, temperature scaling / ECE) and Brier (1950) — the
  calibration check on the learner's posteriors (WORKPLAN WP7).
