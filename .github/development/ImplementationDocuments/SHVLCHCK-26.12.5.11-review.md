# SHVLCHCK 26.12.5.11 code review

Reviewed commit `9130c7dfb8f1114b9f674d5360a3f21b12b2263f` against the release badge in `README.md`. Git showed no changes on top of the commit in scope. I worked in a separate copy. I compared the 2,926 tracked files under `src`, `tools`, `games` and `tests` with the original. Only the copy of the story test class differed, as expected. The other probes were new files in the copy. I made no changes in the repository.

**Five findings reproduced.** The highest priority is #5. A damaged Turned Earth save can load successfully and then crash the game when the player ends the turn. The three engine findings affect callers of AnimationPlayer. I did not establish that the shipped games trigger those three cases during ordinary play.

## 1. Engine

### #1 · Medium · Changing animation speed at a transition puts the next animation on the wrong frame

**Location** — `src/Shvlchck.Animation/AnimationPlayer.cs:187–209`, especially line 206.

`Step` passes the number of surplus frames to `GoOnWith`. When both clips use distance, the second one receives that frame count even if it covers a different number of frames per unit. A sound or hit attached to the intended frame can fire late. The same calculation applies to two time-based clips.

**Reproduce** — Give A two frames at one frame per unit. Set its next animation to B at frame zero, with eight frames at two frames per unit. Call `Step()` to show A's first frame, then `Step(3)`. A consumes two units. The remaining unit should advance B two frames. The player reports B frame 1.

**Suggested fix** — Convert the surplus back to distance or time using A's rate and then forward using B's rate. Preserve the existing rule for switching between time and distance.

**Confirmed by running** `ReviewTests.RateChanges` for distance. The time variant follows from reading the shared calculation. The existing `TheDistanceBeyondTheEndCountsForTheNextAnimation` uses equal rates.

### #2 · Medium · A step crossing two animation boundaries loses events

**Location** — `src/Shvlchck.Animation/AnimationPlayer.cs:200–209`, especially line 208.

When a step exhausts the following nonrepeating clip too, the player clamps to its last frame and discards the rest of the step. It never reaches the third clip in that step. This breaks the promise to report all moments reached during a step in `docs/dev/Engine-Design.md:1142`. It happens even at identical rates.

**Reproduce** — Chain A → B → C, all at one frame per unit, with 2, 2 and 8 frames respectively. Start each at zero. Put a moment named `hit` on C frame 1. Call `Step()`, then `Step(5)`. C frame 1 should be reached. The returned moments list is empty.

**Suggested fix** — Consume the remaining movement across successive clips, collecting moments in order until the movement is spent, a repeating clip absorbs it, or the sequence ends. Handle a terminal clip's ended state in that same step.

**Confirmed by running** `ReviewTests.ChainedMoments`. The existing `MomentsAroundTheEndBelongToTheirOwnAnimation` crosses one boundary.

### #3 · Low · A longer animation can keep reporting that it has ended

**Location** — `src/Shvlchck.Animation/AnimationPlayer.cs:87–113,178–194`.

`ContinueAs` accepts nonrepeating clips with different lengths when their timing matches and the current frame exists in both. It replaces the animation while retaining the old `HasEnded` flag. A game that checks this flag can leave the new action early.

**Reproduce** — Use clips of two and eight frames, both at 60 frames per second with 60 steps per second. Call `Step()` three times on the shorter clip. Verify it ended. Call `ContinueAs` for the longer clip and step once more. The longer clip reports `HasEnded == true` while still partway through.

**Suggested fix** — Recalculate completion against the new clip and rebase playback to the displayed position if the old clip had stopped. Check both immediate continuation and continuation after several steps held on the last frame.

**Confirmed by running** `ReviewTests.LongerAnimationContinues`. Existing continuation tests cover timing and frame compatibility, without switching away from a finished clip to a longer one.

## 2. Tools

### #4 · Low · Creating StarterKit gives it the title “StarterKit Kit”

**Location** — `tools/Shvlchck.Cli/New/StarterCopy.cs:87–92`, called by `NewCommand.cs:64–66` in the same directory.

The template first inserts the human-readable title “Starter Kit”. The final replacement scans that inserted text and changes “Starter” a second time. The manual heading, game title and menu heading all use this sequence.

**Reproduce** — In a disposable copy, run `dotnet run --project tools/Shvlchck.Cli -- new StarterKit`. Inspect the generated title in `games/StarterKit/src/data/game.json` and the heading in `menus.json`. The minimal reproduction passes `# Starter` and the name `StarterKit` to `ReplaceName`. It returns `# StarterKit Kit`.

**Suggested fix** — Replace the distinct template fields in one pass over the original text so generated titles cannot be processed as template tokens.

**Confirmed by running** the minimal `ReviewTests.TitleIsExpandedOnce` case. I traced the JSON and manual call sites by reading. I did not generate a complete game. Existing `NewCommandTests` use “SpaceRocks” for the generated titles.

## 3. Games

### #5 · High · Turned Earth crashes after continuing a save with an out-of-map sighting

**Location** — `games/TurnedEarth/src/Saving/BattleSnapshot.cs:85–104`, `games/TurnedEarth/src/TurnedEarthGame.Story.cs:148–156`, `games/TurnedEarth/src/Opponent/SideNotes.cs:80` and `games/TurnedEarth/src/Rules/SideView.cs:160`.

The save format accepts coordinates beyond the current board. The restore checks validate the board dimensions and occupied tiles but leave the computer's remembered sightings unchecked. Continue succeeds. When the computer updates its notes it reads a tile outside the array and throws `IndexOutOfRangeException`. This can repeatedly block progress from that save. I found no evidence that ordinary play writes this invalid sighting. The manual explicitly promises recovery from damaged saves at `games/TurnedEarth/docs/manual.md:61`.

**Reproduce** — Start the campaign, skip the opening conversation and let the first round save. In a copy of the save, replace the round's sightings with a single sighting for piece 0 at column 0 and row equal to the saved row count. Restart, select Continue and confirm End Turn. The first row beyond the board produces the exception in `SideView.GetTile`.

**Suggested fix** — Check sightings against the actual map before restoring the computer's notes. Discard invalid sightings to preserve the playable round, or use the existing invalid-round fallback. Add a regression test that plays through the computer's turn after recovery.

**Confirmed by running** `StoryGameTests.OutOfMapSighting` headlessly with in-memory player files through the game's save format. The existing `ADamagedSaveNeverStopsTheGame` covers malformed JSON and missing fields. The round-trip test checks valid sightings.

## Coverage and limits

This was a targeted review across the current tree, independent of the last commit's diff. I read the repository instructions, relevant design sections and known issues, and sampled the following paths in order. A listed project received a focused pass, not a line-by-line audit.

| Engine library under src/Shvlchck.* | Path examined |
|---|---|
| Animation | Playback, continuation, transitions and moments |
| Audio | Voice interpolation, loop boundaries and stopping |
| Cars | Gear selection, reverse and braking |
| ChaseCameras | Heading smoothing and obstruction checks |
| Conversations | Choices, facts and progression |
| Core | Player files, unreadable backups and action state |
| Engine | Fixed steps, catch-up, close requests and input |
| Graphics | Text line wrapping and rune indexing |
| Grids | Weighted movement, reachability and path reconstruction |
| Menus | Selection, scrolling, pointer input and settings |
| Music | SongPlayer state access and queued changes |
| Particles | Particle capacity and lifetime handling |
| Physics | World stepping, moving surfaces and area events |
| Platform | Focus, device removal, short presses and file drops |
| Roads | Distance wrapping and nearest-road lookup |
| SavedGames | Slot ordering and failed writes |
| TileMaps | TileBox movement, moving ledges and dropping through |
| TopDown | WayFinder goals and next steps |
| Travel | Exit detection on arrival and re-entry |
| TurnPlanning | Search initialization, move filtering and plan selection |

**Tools** — Cli game creation, naming and run output handling. Measuring share and interval calculations. PixelArt cell deduplication and sheet assembly. SongReferences entry point and output dispatch only.

**Games and samples** — Breakout scoring and match transitions, Deep Sett slot choice and saved position recovery, Jukebox menu and dropped files, ManySprites update and draw, Marble Run results and best times, MixedScene interpolation and drawing, Pong serves, collisions and pause, Roadworks lap gates, results and recovery, Spadework unlocks and progress, Starter movement and bumps, Turned Earth campaign saves and computer turns, and Window color cycling.

**Outside this pass** — I did not inspect every method, art generator, balance simulation, data file, shader or asset. I did not run the full solution, play through the games interactively, assess audio or graphics quality, benchmark performance, test native hardware or macOS, or build exports. I excluded the restricted development directory. A project with no listed finding may still contain defects.

## Tests and results

Windows x64, .NET SDK 11.0.101. I ran one project or class at a time in the separate copy using `dotnet test --project tests/Shvlchck.<Name>.Tests` with `--filter-class` for the two named classes. The first launch hit a registry restriction, then the copy needed the existing SDL3 runtime. I copied that runtime from the supplied artifacts and reran. Neither setup issue is counted as a product failure.

| Project or class | Existing tests passed | New reproduction tests failed as described |
|---|---:|---:|
| Animation, final run | 38 | 3 |
| Cli · Shvlchck.Cli.Tests.ReviewTests | 0 | 1 |
| TurnedEarth · Shvlchck.TurnedEarth.Tests.Saving.StoryGameTests | 10 | 1 |
| SavedGames | 14 | 0 |
| Menus | 40 | 0 |
| Travel | 8 | 0 |
| TurnPlanning | 11 | 0 |
| **Total, excluding repeat runs** | **121** | **5** |

All 121 existing tests selected passed. Only the five new probes failed. They remain in the separate review copy. No fixes were applied.

