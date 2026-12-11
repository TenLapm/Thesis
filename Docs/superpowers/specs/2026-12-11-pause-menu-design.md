# Pause menu (approved 2026-12-11)

**Why.** The student wants to stop the game, adjust settings and go back to the start screen from
inside the game scene. Settings have no content yet ("it can be blank for now"); the page exists so
options can be added later.

**What the player gets.**
- Esc opens the menu when it has nothing else to cancel (no tool in the hand, nothing selected); a
  menu button (three bars) left of the route-key button opens it too. Esc or Resume closes it; Esc
  on a sub-page goes back to the menu.
- While it is open the game is frozen (`Time.timeScale` 0, the earlier value restored on close),
  in a build phase too. A dimmer covers the screen and takes every click; the speed keys and the
  builder's shortcuts are ignored.
- Menu: PAUSED, Resume, Settings, Main menu, in the kit (Panel frame, stone buttons, Cinzel title).
- Settings: an empty page, "No settings yet.", and Back.
- Main menu asks first: "End this session and go to the start screen?" with Stay and End session.
  End session sets `Time.timeScale` 1 and calls `SessionSetup.ReturnToStart()` (the replay and the
  telemetry are saved as the scene closes).
- In a study session that is not practice, Main menu is hidden (my call: a participant must not end
  a session by accident; the experimenter has Ctrl+Shift+Q).

**Approaches.** (1) A view script built in code with `UiKit`, added by `DeckBar` like the other HUD
pieces — chosen, it matches how the whole HUD is made and needs no scene edits. (2) A prefab or a
scene object: rejected, the HUD has no prefabs and three scenes would each need it. (3) Using the
wave's pause (`GameSpeedController.TogglePause`): rejected, it refuses to pause in a build phase and
its state is shown on the pause button.

**Constraints.** View only: no game rule, nothing in `Assets/Thesis` changes. A real frozen
timeScale must not be recorded as anything: the simulation is fed scaled time, so nothing ticks.

**Plan (one task).** `Assets/Scripts/PauseMenu.cs` (new, `[DefaultExecutionOrder(-50)]` so it reads
Esc before `PlayerBuilder` cancels a tool; static `IsOpen`); `PlayerBuilder.HasSomethingToCancel`
and an early return in its `Update` while the menu is open; `GameSpeedController` ignores keys and
does not set the time scale while it is open; `DeckBar` adds the component; `HudOverlay` places the
menu button. Check: in play, script Esc with and without a selection, the button, Settings and Back,
the confirm, End session reaching `SessionStart`, the time scale before and after; the EditMode
suite; a DEVLOG line.
