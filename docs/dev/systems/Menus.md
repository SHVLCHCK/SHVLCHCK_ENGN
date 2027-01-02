❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Menus</h1>

</div>

This system has the pages around a game: the title, the pause, settings, choosing keys, the manual, quests and best results. It also keeps saved games. Editors have a library of their own for buttons, sliders and text fields.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Menus` | Menus, lists that scroll, settings, keys, the manual, quests and results, for the keyboard, the mouse and a gamepad | `Core`, `Graphics`, `Manuals` |
| `Shvlchck.SavedGames` | Saved games in slots | `Core` |
| `Shvlchck.Records` | Best results | `Core` |
| `Shvlchck.Panels` | Buttons, sliders, text fields and undo, only for editors and tools | `Core`, `Graphics`, `Manuals` |

## Public names

| Group | Names |
|---|---|
| From one menu to the next | `MenuFlow`, `PlayerPages`, `GameMenus` |
| A menu | `Menu`, `MenuInput`, `MenuResponse`, `MenuItem`, `MenuScreen`, `MenuStyle`, `MenuPainter`, `DesignFit` |
| The look of menus | `MenuLook`, `MenuOutline`, `MenuHeading`, `MenuMark` |
| Settings | `PlayerSettings`, `SettingsKeeper`, `SettingsMenu`, `SettingsScreen`, `ReadingSize`, `ReadingSpeed` |
| Keys | `ControlsMenu`, `ControlsScreen`, `ControlsKeeper`, and in Core `ChosenControls` and `InputControl` |
| Pages | `ManualMenu`, `ManualScreen`, `QuestsMenu`, `QuestsScreen`, `ResultsMenu`, `ResultsScreen`, `ScrollingList`, `ScrollingListPainter` |
| Words over a game | `ScreenText`, `ScreenTextFile`, `Notice` |
| SavedGames | `GameMemory`, `SaveSlots`, `SlotState`, `SavedGame`, `SavedPlace`, `SavedThing`, `SavedTile`, `SingleSave` |
| Records | `GameRecords`, `GameResult` |
| Panels | `ToolScreen`, `AreaOptions`, `AreaSide`, `PanelStyle`, `PanelColors`, `PanelSizes`, `PanelFontNames`, `OwnControl`, `ChangeHistory`, `ManualPanel`, `ProgramBar`, `ShownCard`, `CardSizes` |

Each page of `Shvlchck.Menus` also has types that end in `Response`, `Texts` or `Style`.

## Decisions that hold

**Menus**

- **They are a library of their own,** because a small game can do without. It knows neither the window nor the sound, so the game applies settings to them itself.
- **`Menu` draws nothing.** It says which line is chosen, so tests need no graphics card.
- **A line has an action or a setting.** Actions are an enum of the game, so `check` finds a misspelled one.
- **Which page comes next stays in the game.** `MenuFlow` makes the menu of each screen, remembers the line that opened a page, and checks all menus at the start. A game inherits from it, and its own code says what a line does and which screen follows.
- **`PlayerPages` has what every game did alike:** the settings, the keys, the manual and the safe files of the player. What they change in the window and the mixer stays in the game, because this library knows neither.
- **A look is an optional part of `MenuStyle`,** so every page has it and no page needs a file of its own. Without it, a menu is drawn with exactly the same pixels as before. It is made of raised parts, as cards are, and not of pictures, so it stays sharp at every size and needs nobody who draws.
- **A style with a look needs `MenuPainter.Load`,** because its letters and its mark are files. The constructor refuses it and says so.
- **What moves behind a menu is not in this library.** `PaintedView` is in `Shvlchck.PaintedPlaces`, and a game draws one after the other.
- **The settings page is made from `settings-page.json`.** New values in `PlayerSettings` are always optional, so old files still load.
- **Own keys are saved as differences only.** A new key takes the place of all keys of that device for the action. The menu's keys are fixed, Escape cannot be chosen, and the page stops waiting after 8 seconds.
- **The manual in a game** is read by the same reader as the web pages, as [Exporting](Exporting.md) says.

**Saved games**

- **The format knows no game.** It has a place, facts, whole numbers, things, and lists of tiles for each area.
- **Names of facts and areas are in players' files.** Renaming one makes people forget.
- **A running number says which slot is newest,** and not a clock.
- **A damaged file closes only its own slot** and is kept beside the new one.
- **A test reads a file of the first version.** Never change that file.
- **A new kind of content gets a new format version only when a game uses it.**

**Best results** keep the first of two equal ones ahead. A damaged file never stops a game.

**Buttons and text fields for editors** (`Shvlchck.Panels`)

- **`Update` describes all controls in every step, and `Draw` shows what was described.** There are no objects to keep in step.
- **It has a painter of its own and does not need `Menus`.** Menus are for a gamepad, panels for a mouse and a keyboard.
- **`ChangeHistory` keeps 200 changes.** Changes with the same name become one until `Settle`, so dragging a slider is one step to undo.
- **While somebody types, keys do no actions,** apart from F1 to F12.

## What is still weak

- A saved slot cannot be emptied. Results have no typed names and are not online.
- Nothing in the look of a menu moves. It has been used by one game and one small example.
- A menu has no columns. Pages cannot be searched. Everything is in one language.
- Choosing keys was never tried with a real gamepad. A second key cannot be added.
- Every game still has the same few lines that give the settings to the window and the mixer, and that open the licenses and the folder of the player. No library knows the menus and the window.
- **Panels:** no gamepad, no menu on a right click, the mouse pointer stays an arrow, and no Chinese, Japanese or Korean letters.
- **Panels, for the Soundtrack Editor:** tables, a progress bar, radio buttons, lines and circles for its notes, windows of its own, and colors for a single control.

## Read next

- [The space Menus](../../../games/Spaces/src/Menus/README.md) in Common Ground, to see a page for settings, saved games with best results, and every control of `Shvlchck.Panels`
- [Menus](../../man/AI-Guide.md#menus), [A title with a painting that lives](../../man/AI-Guide.md#a-title-with-a-painting-that-lives), [Save the game](../../man/AI-Guide.md#save-the-game) and [Buttons, sliders and text fields](../../man/AI-Guide.md#buttons-sliders-and-text-fields) in the guide
- [The rules for panels](../../../.github/agents/SHVLCHCK-Panels.agent.md), [for saved games](../../../.github/agents/SHVLCHCK-SeenFromAbove.agent.md) and [for settings and data](../../../.github/agents/SHVLCHCK-GameData.agent.md)

**History:** steps 17, 39, 46, 78, 87b, 101, 102, 108, 125 (K), in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
