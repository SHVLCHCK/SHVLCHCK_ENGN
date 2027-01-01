# Menus

## What it does

**Settings and keys:** a page for settings, and a room where each line of it does something: a sound, the size of a text, a view that shakes or stays calm, and the color of your block. These settings are only for this room, and they are forgotten when you leave. The keys are the real ones and count in the whole game.

![A page for settings with a bar for sounds and a line for the color](../../docs/man/img/settings-and-keys.png)

**Saving and best results:** take five yellow blocks as fast as you can. You can save in the middle and go on from there, also after a restart. The five best times are kept in a list.

![A page with two places for saved games](../../docs/man/img/saving-and-best-results.png)

**Buttons for editors:** a page with every kind of button, slider, field and list, as an editor or a tool needs them. Everything works with the mouse and with the keyboard alone, and every change can be undone.

![Three areas with buttons, text fields, sliders, a color and a list](../../docs/man/img/buttons-for-editors.png)

## Which files to change

| To change | Data | Code | Engine |
|---|---|---|---|
| **Settings and keys:** the lines of the page | [placeholder_page.json](../data/menus/settings-and-keys/placeholder_page.json) | [SettingsSpace.cs](SettingsAndKeys/SettingsSpace.cs) | [Shvlchck.Menus](../../../../src/Shvlchck.Menus) |
| **Settings and keys:** what a new player gets | [placeholder_new-player.json](../data/menus/settings-and-keys/placeholder_new-player.json) | The same | The same |
| **Settings and keys:** the room, the colors and the shaking | [placeholder_room.json](../data/menus/settings-and-keys/placeholder_room.json) | The same | The same |
| **Saving and best results:** the map, the page for saved games and the page with the results | [placeholder_saving.json](../data/menus/saving-and-best-results/placeholder_saving.json) | [SavingSpace.cs](SavingAndBestResults/SavingSpace.cs) | [Shvlchck.SavedGames](../../../../src/Shvlchck.SavedGames) |
| **Saving and best results:** how many results are kept, and whether more or less is better | [placeholder_records.json](../data/menus/saving-and-best-results/placeholder_records.json) | The same | [Shvlchck.Records](../../../../src/Shvlchck.Records) |
| **Buttons for editors:** the words in the lists and tabs | [placeholder_lists.json](../data/menus/buttons-for-editors/placeholder_lists.json) | [ControlsPage.cs](ButtonsForEditors/ControlsPage.cs) for the page, and [ButtonsSpace.cs](ButtonsForEditors/ButtonsSpace.cs) for what puts it into a game | [Shvlchck.Panels](../../../../src/Shvlchck.Panels) |
| **Buttons for editors:** the colors, the sizes and the font | [placeholder_panels.json](../data/menus/buttons-for-editors/placeholder_panels.json) | The same | The same |

**From blocks to pictures:** the pages are already the real ones. Their colors and font are in [menus.json](../data/menus.json) and in `placeholder_panels.json`. The guide has more about [A page for settings](../../../../docs/man/AI-Guide.md#a-page-for-settings), [A list of the best results](../../../../docs/man/AI-Guide.md#a-list-of-the-best-results) and [Buttons, sliders and text fields](../../../../docs/man/AI-Guide.md#buttons-sliders-and-text-fields).

## What usually goes wrong

- **The settings are gone at the next start.** This room forgets them on purpose, with `PlayerFiles.InMemory`. Give the `SettingsKeeper` the player files of the game.
- **A setting changes, but the game does not.** The page only saves it. The game has to look at `Current` in every step.
- **An old saved game puts the player into a wall.** The map has changed since then. Look at `IsFree`, and begin at the start when it is false.
- **The best results of players are gone after an update.** They are kept by the name of their list, so never change that name.
- **Nobody can type into a field.** Give `Typing` of the page to the window in every step, and turn it off when the page closes.
- **Escape closes a question and the whole page with it.** Here, `KeepsAllKeys` is true while a question or a page is open.
