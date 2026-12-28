<div align="center">

  <img src="../img/SFXEDTR-Cartridge.png" alt="SFXEDTR" width="346">

</div>

SFXEDTR is an editor for special effects. You open the library, find an effect, change it while it plays, and save it or copy it into a game.

The library has 49 effects so far: fire, smoke, explosions and fireworks, hits that shake the view, lamps, street lamps and torches, dust and sparks, moods for a whole picture, skies, light that dazzles, soft backgrounds, hot air and shock waves. Hits with weapons, magic, water, weather and more come with the next steps.

## Start the editor

1. Download [SFXEDTR.zip](../release/SFXEDTR.zip) and unpack it.
2. Start `SFXEDTR.exe`. Nothing has to be installed.

It needs 64-bit Windows 10 or newer and a graphics card with Direct3D 12. The program is not signed, so Windows can [warn you or block it](../../../docs/man/Exporting.md#what-players-see-on-windows). There is no version for Macs yet.

**To change the library of the engine itself,** start the editor from the folder of the repository. It then saves into the library:

```powershell
dotnet run --project editors/SFXEDTR/src
```

## Find an effect

The page **Library** shows a card for each group of effects. Rest the mouse on a card to see it play.

<img src="../img/Library.png" alt="The library, with a card for each group of effects" width="720">

- **Search** knows everyday words, such as `boom` or `rocket`.
- **Themes** on the left show one kind, such as hits.
- **Show only** leaves out what you do not need: flat games or games with depth, an art style, or the effects that one of your games has a copy of.
- **Favorites** has the effects that you marked, and **My own** those that you saved as new ones.

Click a card to open it. A group has several versions, such as an earthquake, a heavy hit and a small hit. They are in a list on the left of the next page.

## Change an effect

The page **Effect** shows it large in the middle, with its controls on the right.

<img src="../img/Effect.png" alt="A big blast at night, with its sliders on the right" width="720">

| Control | What it does |
|---|---|
| Size, Speed, Strength | Change the whole effect. 1 is as it was made |
| Colors | Each color has a name. A change is seen everywhere that color is used |
| This effect | Up to four controls that fit this effect, such as Dust or Flicker |
| Every number | A second page beside **Simple**, with all values of each part. Rest on one to read what it does |

Below the effect you can play it again, pause it, let it repeat and see it in slow motion. A number for chance decides how the pieces fly, and the same number always looks the same. **New chance** takes another one, as a game does each time.

There you also choose how you see it. This changes nothing in the file:

- **Style** shows the effect as a realistic, a cartoon or a pixel art game draws it. When you see another style than the one it was made for, what you change under **Every number** counts only in that style.
- **Redraw** shows it with more or fewer pictures in one second. Pixel art has 12 and cartoons 15, as if somebody had drawn each one. **Smooth** moves in every picture. A game can choose its own number, as [the guide](../../../docs/man/AI-Guide.md#how-often-an-effect-moves) shows.
- **Backdrop** puts it in front of something dark or bright, a garden in pixel art, or things with depth: a floor, a dark workshop, a meadow with a low sun, a toy world, a figure seen from near by, a street at night, a small stage with three colored lights, and a clearing in the woods at night. A chimney has its house below it, and a torch its post. Each effect offers only those on which one can see it, so hot air has no plain wall. In the street and on the stage, the lamps of an effect light everything around them.
- **Calm** shows what players see who turned on calm effects: less shaking and flashing, and no flicker.
- **Sound** turns the sounds of the effects on or off.

The line at the bottom of the picture says how many particles there are at most, and how much of the view they paint. An effect that paints the view many times over can make a game slow.

**See saved** jumps between the saved version and yours. **Undo** takes back every change, one after the other, also after saving.

## Fire, smoke and blasts

| Group | Effects | What changes them the most |
|---|---|---|
| Fire | Candle, campfire, torch, burning house | **Flames** or **Fire**, **Smoke**, and **Light** or **Sparks** |
| Smoke | Chimney smoke, steam, dust cloud | **Amount** or **Thickness**, **Height** or **Pressure**, and **Wind** or **Spread** |
| Embers and ash | Rising embers, falling ash | **Amount**, **Speed** and **Glow** |
| Explosions | Small pop, big blast, magic burst, plasma blast, poison cloud | **Size** at the top, **Fireball** or **Force**, and **Smoke** or **Light** |
| Fireworks | Golden willow, colored ball, crackling stars, finale | **Width** or **Size**, **Stars** or **Rockets**, and **Length** or **Time** |

- **Look at them in all three styles.** The realistic ones are soft. A cartoon has hard edges and few colors, and pixel art has whole pixels.
- **Slow motion** shows how a blast is made: first the flash, then the fireball, the ring and the stones, then embers, and smoke at last.
- **Nothing flashes more than three times in one second,** also in the finale. **Calm** makes the flashes softer.
- **When too much happens at once,** a game leaves out smoke and lamps first, so that every hit is still seen.

## Move a lamp

The effects of **Lamps in 3D** shine on what is around them. Rest the mouse on the view, and two handles appear:

- **Drag the lamp** to move it over the ground.
- **Drag the small handle above it** to raise or lower it.
- **A double click** on the lamp puts it back.

Without a mouse, go to the lamp with the Tab key. The arrow keys move it, Page Up and Page Down raise and lower it, and Home puts it back. The place is only for trying and is not saved: in a game, the code decides where an effect starts.

| Effect | What to try |
|---|---|
| Street lamp | **Brightness** changes it the most. **Broken lamp** makes it flicker |
| Flickering torch | **Reach** decides whether it lights one person or the whole street |
| Stage lights | **Width** goes from three narrow spots to a stage that is lit everywhere. Where the three lights meet, their colors add up |

A lamp throws no shadows, so its light goes through houses and people.

## Light, blur and bending

These effects change how the whole picture looks, so what is behind them matters:

| Effect | What to try |
|---|---|
| Sun glare | **Glare** and **Sun**, in front of the low sun. The sun dazzles less when a tree covers it |
| Glowing metal | **White from** decides how hot metal must be to look white. More of it leaves the metal orange |
| Eyes in the dark | Wait until the light goes out. After a few seconds, one sees the room again |
| Close-up, Toy world | **Blur**, and the distance at which it begins |
| Focus that moves | Play it again to see the focus go from the near figure to what is behind it |
| Heat haze | It needs lines behind it, such as pillars or walls. Above calm ground, it can hardly be seen |
| Shock wave | **Force** and **Reach**. Slow motion shows how the ring bends the world |

The first six need a game with depth. Hot air and shock waves work in flat games too, and move by whole pixels in pixel art.

## Save it

- **Save** keeps your changes. The downloaded program writes them into `%APPDATA%\Shovelchick\sfxedtr\effects`, and you see your version from then on. To get the first one back, delete your file there. Started from the repository, it writes into the library itself, in `editors/SFXEDTR/src/data/effects`, and Git keeps the older versions.
- **Save as a new one** asks for a name and leaves the first one as it was.
- Nothing is saved by itself. When you close the window with changes, the editor asks first.

## Copy it into a game

Under **Copy into a game**, choose a game and press **Copy**. The game gets a copy of the saved effect and its sounds, in `data/effects` and `data/sounds`. Started from the repository, the editor knows the games in it. For every other game, press **Another folder** once. The editor remembers it.

- **The copy belongs to the game.** When you change the effect in the library later, the game does not change.
- When the game already has the effect in another version, the editor asks before it replaces it.
- A copy does nothing by itself. The game's code has to start it, for example when something explodes. [Play an effect from the library](../../../docs/man/AI-Guide.md#play-an-effect-from-the-library) shows how.

## Keys

| Key | What it does |
|---|---|
| F2 | Jumps between the saved version and yours |
| F3 | Plays the effect again |
| F5 | Reads the files again, for example after somebody changed them in a text editor. Your unsaved changes stay |
| Ctrl and S | Saves |
| Ctrl and Z | Takes the last change back |
| Ctrl and Y, or Ctrl, Shift and Z | Does it again |
| Tab, Shift and Tab | Go to the next or the previous control. A blue frame shows where you are |
| Arrow keys | Move a slider, a line between two areas or the choice in a list, or go to the control beside this one. With Shift, a slider moves ten times as far |
| Enter, space bar | Press a button, or open a choice |
| Escape | Closes what is open. In a field, it brings back the text from before |

On a Mac, use the Command key instead of Ctrl.

With the mouse, you can also drag the lines between the areas. A double click on a line brings back the first size. The number beside each slider can be typed.

## The page for trying the controls

**Try the controls** has every kind of button, slider and field that the editor uses. Nothing on it is kept, and nothing can break.

## The size of everything

Texts and controls follow the size that is set in Windows. **Size** at the top right makes them larger or smaller on top of that.

***

❰ [Back to the editors](../../README.md)
