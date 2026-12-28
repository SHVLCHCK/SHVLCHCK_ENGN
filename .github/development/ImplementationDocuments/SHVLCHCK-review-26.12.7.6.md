# SHVLCHCK code review, 26.12.7.6

**The first fix I’d make is in Call a Spade.** A damaged opponent number can prevent the title screen from opening on every launch. I also reproduced two crashes during data reload, a missed player action after loading a story, and incorrect results in four engine libraries.

## Revision and scope

I compared `9130c7d` (26.12.5.11) with `3236f25f2f90652758be0828895c40331ae115b5` (26.12.7.6) under `src`, `games`, `tools` and `tests`. The supplied workspace under `.trash` ended at `342617c` and lacked the new projects. I used the matching `D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN_review` checkout. Its HEAD matched the main engine checkout and its four scoped directories were clean. I reviewed committed files only, with no changes on top. I ran checks in an isolated export. Neither repository was changed.

- I reviewed the new Voices, Scenes, Figures and Dragging libraries, then WellSpoken, CallASpade, Voices and VoiceReferences. I followed the runtime paths through their callers, data definitions and related tests.
- I reviewed the changes in Audio, Graphics, TurnPlanning, Animation, Conversations, Core, Engine, Menus, Particles, TurnedEarth, Cli and PixelArt. I checked relevant design decisions and known limitations against `docs/dev/Engine-Design.md` and `docs/KNOWN-ISSUES.md`.
- Every named project received review. Coverage was selective for the games’ art generators, drawing routines, individual data entries and test bodies. I did not inspect every generated asset or release archive, regenerate the external editor references, evaluate sound by ear, or exercise real GPU, mouse, gamepad or Mac behavior. The test results below cover only the listed projects and classes.

All line numbers refer to the committed revision. Each reproduction describes a regression test missing from the existing suite.

## 1. A damaged opponent number prevents Call a Spade from starting

**High · Confirmed by running**  
`games/CallASpade/src/GameFlow.cs:493–495` · `games/CallASpade/src/Saving/EveningBook.cs:231–261`

The save reader accepts a negative opponent. The title menu checks only the upper bound before indexing the guest list. The stricter check in `CallASpadeGame.AreGuestsKnown` comes too late. The player cannot reach the menu to start over.

**Reproduce.** Save a running duel, change only `numbers.opponent` to `-1` and restart. I wrote this value through the game's save code. Startup threw `ArgumentOutOfRangeException` in `ListTitleLines`. The existing damaged-save cases use invalid JSON and an empty object.

**Suggested fix.** Validate all saved guest indices before exposing the running duel to the menu. Keep the evening’s other progress when rejecting a duel. Test negative, out-of-range and missing guest references in otherwise readable saves.

## 2. Continuing a story opens a jar the player left sealed

**Medium · Confirmed by running two probes**  
`src/Shvlchck.Scenes/Reading/SceneReader.cs:64–71,275–310` · `games/WellSpoken/src/WellSpokenGame.cs:497–503,526–549`

The reader announces and remembers a line before its directions finish. The game immediately saves the position. Continuing reconstructs the stage after all directions and begins the words, bypassing any unfinished task. The history page also includes those words while the task is pending.

**Reproduce.** Reach the first beekeeper’s jar and leave the wax untouched. Open the history page. It already says “The wax breaks like thin ice.” In a separate run, close the game at that prompt and continue the save. The jar is open without any input. The existing restart checks compare eventual story outcomes, which can stay identical despite the missing interaction.

**Suggested fix.** Distinguish a pending direction from a line whose words have begun. Resume the pending interaction or restore a checkpoint just before it. Keep pending words out of history and the read set. Test quitting before opening, during the task and after completion so completed actions do not repeat.

## 3. Keyboard and gamepad drops can use expired permission

**Medium · Confirmed by running**  
`src/Shvlchck.Dragging/DragAndDrop.cs:294–312`

With a place selected, `CarryWithKeys` trusts the previous `IsAccepted` value until the player moves the selection. A game following the documented instruction to act on `Dropped` can apply a move it currently forbids.

**Reproduce.** In `DragAndDropTests`, select and pick up a thing with keys, set the test table’s `IsEverythingClosed` to true, then confirm without moving. The result was `Dropped`. Existing tests close the places before pickup.

**Suggested fix.** Recheck membership in `Places` and call `CanDrop` each step before accepting a keyboard drop. If the destination disappears or closes, refresh the selection and require confirmation of any replacement. Test both changes.

## 4. Starting facts can select the wrong opening scene part

**Medium · Confirmed by running the reader and inspecting both analysis tools**  
`src/Shvlchck.Scenes/Telling/StoryProgress.cs:34,263` · `src/Shvlchck.Scenes/Checking/StoryExplorer.cs:153` · `src/Shvlchck.Scenes/Checking/StoryWays.cs:95–96`

All three paths copy starting facts directly into a set. Rules run only when `Story.AddFact` adds a new fact. The first branch can therefore miss a fact implied entirely by the initial state. An unrelated fact added later can suddenly activate the rule.

**Reproduce.** Start with `has-gold`, define a rule that sets `rich` when the player has gold, and put a beginning requiring `rich` before the fallback. The reader chose “Hm.” instead of “Gold!” Existing tests cover starting facts and rule evaluation separately.

**Suggested fix.** Share one initialization routine that loads all starting facts and applies rules until no new facts appear, before selecting a beginning. Use it for replay, exploration and measurement too. Test a chain of two rules and compare all paths.

## 5. A repeatable choice defeats the story route limit

**Medium · Confirmed with a bounded run**  
`src/Shvlchck.Scenes/Checking/StoryWays.cs:98–101,137–152,162–166`

`MostWays` counts completed routes. A valid choice can lead back to itself while another answer leads to an ending. The depth-first traversal can keep taking the repeat branch and stacking unfinished exits. The recommended preliminary `StoryExplorer` check accepts this story because an exit exists.

**Reproduce.** Give a question two answers in order. The first goes to a finishing part. The second goes to a part that returns to the question, with no facts changed. Set `MostWays = 2`. A temporary guard stopped the run with **101 pending routes and zero completed**. The existing limit test uses a finite tree.

**Suggested fix.** Detect a repeated scene, part and relevant fact state along the current route and report an unbounded set of routes. Keep a separate work limit for protection. Test both answer orders and a loop that becomes unavailable when a fact changes.

## 6. Rapid reloads in Voices exhaust the mixer’s echo slots

**Medium · Confirmed by running**  
`games/Voices/src/ListeningDesk.cs:122–133,188–196` · `src/Shvlchck.Audio/ActiveEchoes.cs:25`

Reloading recreates every echo and immediately speaks again. Previous instances remain active while their tails fade. Even one named place can consume the eight slots. The next request throws an unhandled `InvalidOperationException`.

**Reproduce.** Select the supplied `den` echo. Repeat the reload action ten times with three simulation steps between presses. The game failed with the eight-echo limit. Existing tests reload once.

**Suggested fix.** Reuse echo instances by name and update their settings in place. Handle removed places while old tails finish. Test rapid reloads with unchanged data and with a changed echo size.

## 7. Well, Spoken accepts an invalid music state during reload and then crashes

**Medium · Confirmed by running**  
`games/WellSpoken/src/Playback/MusicDirector.cs:35–37,52–56,67,96` · `games/WellSpoken/src/WellSpokenGame.cs:295–301`

Startup checks the state names against the song. Reload retains the song but installs the new names without that check. The next update requests the unknown state outside the reload error handler, after replacing the working data.

**Reproduce.** On the title screen, change the value of `states.menus` in `sounds.json` to `missing-state` and reload. The next music update threw `SHV7003`. The existing recovery test uses a malformed field that fails earlier.

**Suggested fix.** Validate the candidate names against the retained song before replacing any resources or stopping the ambient sound. Verify that an error is displayed, the old state keeps playing and a corrected reload succeeds.

## 8. Repeated stops shorten the requested speech fade

**Low · Confirmed by running**  
`src/Shvlchck.Voices/SpeechPlayer.cs:115,129–132` · `games/WellSpoken/src/Playback/LineSpeaker.cs:55–65`

`Stop` promises to do nothing when nobody is speaking. It marks the line stopped but still forwards subsequent calls to the fading sound. `Say` calls `Stop()` internally, so a quick replacement can override the game’s explicit 0.15-second fade.

**Reproduce.** Speak the existing test line for 0.3 seconds, call `Stop(0.15f)`, verify `IsSpeaking` is false and call `Stop()` again. Every sample from 25 to 75 milliseconds after the first stop was zero. Existing tests check a single fade and replacement separately.

**Suggested fix.** Preserve an already requested fade when the line is logically stopped. Compare the output of one stop with two stops and with a silent replacement line.

## 9. An out-of-bounds figure cell passes picture validation

**Low · Confirmed by running the validator**  
`src/Shvlchck.Figures/Files/FigureCheck.cs:61–63` · `src/Shvlchck.Figures/FigurePicture.cs:37–38,97–100`

The row calculation uses 32-bit arithmetic. A malformed cell index can wrap the computed bottom edge into the picture, so loading accepts a part whose source rectangle is invalid.

**Reproduce.** In the existing 50 × 30 test picture with five columns of 10 × 10 cells, replace the first cell index with `2147483647`. Both validation passes returned no mistakes. The computed bottom edge wraps to 4. I did not draw this invalid rectangle.

**Suggested fix.** Check the maximum cell against the available complete rows using 64-bit arithmetic. Test the final valid cell, the first invalid cell and a very large index.

## 10. Changing reading preferences retains obsolete graphics resources

**Low · Confirmed by code inspection only**  
`games/WellSpoken/src/WellSpokenGame.cs:298,443–444` · `games/WellSpoken/src/Drawing/ReadingPainter.cs:32–33` · `src/Shvlchck.Scenes/Reading/SaidPagePainter.cs:41–48`

Each preference change replaces the reading painter. Its conversation and history painters own disposable box and list textures. The game drops the old painter without disposing those children. The graphics device keeps their textures registered until shutdown. Reload disposes the stage painter alone.

**Reproduce.** On a graphics-backed run, alternate normal and large text repeatedly. Count live textures after each switch in `GraphicsDevice`. Each replacement creates new box textures with no corresponding release. Existing drawing tests measure ordinary frames, leaving repeated preference changes uncovered.

**Suggested fix.** Give the reading painter ownership of disposing both children. Release the replaced painter after a successful swap on settings changes and reload. Verify a stable live texture count after repeated switches.

## Verification and test results

I ran `dotnet run --project tools/Shvlchck.Cli -- setup` in the copy before testing. The sandbox blocked .NET startup on registry access. The approved retry succeeded and verified the SDL 3.4.22 checksum. I ran focused `dotnet test --project tests/<project>` commands, adding `--filter-class` for the classes shown below.

All existing tests in these runs passed. Each row’s command returned a failure because the added regression probes exposed the behavior described above. The second Scenes run repeats existing tests from the first run. Counts are per invocation.

| Project or class | Existing tests passed | Added probes that failed | Finding |
|---|---:|---:|---|
| Shvlchck.Dragging.Tests | 27 | 1 | 3 |
| Shvlchck.Scenes.Tests | 62 | 1 | 5 |
| Shvlchck.CallASpade.Tests · EveningTests | 10 | 1 | 1 |
| Shvlchck.WellSpoken.Tests · JarOpeningTests | 12 | 2 | 2 |
| Shvlchck.Samples.Tests · VoicesTests | 7 | 1 | 6 |
| Shvlchck.Voices.Tests | 42 | 1 | 8 |
| Shvlchck.Scenes.Tests · StoryExplorerTests | 15 | 1 | 4 |
| Shvlchck.Figures.Tests | 43 | 1 | 9 |
| Shvlchck.WellSpoken.Tests · PeoplePageTests | 7 | 1 | 7 |

The first Scenes run included a temporary guard in the copy to stop unbounded growth. I restored that source file from the committed export before the subsequent checks. All probes stayed outside the repository. I did not run the full solution.

