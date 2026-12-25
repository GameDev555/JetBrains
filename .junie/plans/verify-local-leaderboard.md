---
sessionId: session-261225-013108-iwkr
---

# Next Steps

### Goal
Verify the implemented local leaderboard in Unity, correct the build-scene setup, and tune the initial scoring references using real runs.

### Immediate Setup
- In `Project Settings > Build Settings > Scenes In Build`, add and enable `Assets/Scenes/Level.unity` after `Menu.unity`. The current `ProjectSettings/EditorBuildSettings.asset` includes `Menu` but not `Level`, while `LeaderboardMenuController` loads `Level` by name.
- Open the project in Unity and wait for script compilation; inspect the Console before playtesting.

### Playtest Checklist
- In the `Menu` scene, confirm all 10 rank numbers appear and the other fields start empty.
- Click `Play`; confirm Enter remains disabled for an empty or whitespace-only name, then enter a name and confirm the level loads.
- Complete a run by defeating the boss; confirm the next menu visit shows the player's name, remaining health, elapsed time, shots fired, and score.
- Repeat with a non-victory run and verify it does not add a record; repeat enough victories to verify only the top 10 remain and that entries persist after restarting Play Mode.

### Scoring Tune-Up
- `LocalLeaderboard` currently uses reference values of 180 seconds and 100 shots with equally weighted health/time/shots subscores. After several representative runs, adjust those references if the score ordering does not match the intended balance.

# Current Implementation

- `LeaderboardMenuController` creates the top-10 and name-entry UI at runtime and requires a Canvas and a GameObject named `PlayButton`; `Menu.unity` has the named button.
- `LevelRunTracker` starts elapsed-time measurement independently of the Level timer text and saves once when `Boss.Die()` completes a run.
- `PlayerHitHandler` in `Level.unity` has three health-bar references, and `Shoot` exposes the shot count.
- The current `ProjectSettings/EditorBuildSettings.asset` has `Menu` enabled but no `Level` entry. `LeaderboardMenuController.SubmitPlayerName()` loads the scene named `Level`.

# Delivery Steps

###   Step 1: Add Level to the build scene list
The build configuration includes both menu and gameplay scenes in the correct order.

- Open `Project Settings > Build Settings > Scenes In Build` in Unity.
- Add `Assets/Scenes/Level.unity` and enable it, keeping `Assets/Scenes/Menu.unity` as the startup scene.
- Save the project settings and confirm the scene name remains `Level` for the runtime name-based load.

###   Step 2: Playtest name entry and victory recording
The menu-to-level flow works, and only boss victories create persistent leaderboard rows.

- Open the project in Unity, wait for scripts to compile, and resolve any Console errors before playtesting.
- Verify the menu initially shows numbered ranks 1–10 with blank unused fields; test empty/whitespace name rejection and successful name submission.
- Complete one boss victory and confirm the next menu visit shows the run's health bars, full-level elapsed time, shots fired, and score.
- Test a death or non-victory exit and confirm it does not create an entry; restart Play Mode and confirm saved records persist.

###   Step 3: Tune and verify leaderboard ranking
The fixed score references produce rankings that match the intended balanced competition.

- Compare representative completed runs with different health, elapsed-time, and shot counts.
- Adjust `TimeReferenceSeconds` and `ShotsReferenceCount` in `LocalLeaderboard` after playtesting if either metric has disproportionate influence.
- Verify ordering, tie-break behavior, and that more than 10 victories leave only the top 10 records.