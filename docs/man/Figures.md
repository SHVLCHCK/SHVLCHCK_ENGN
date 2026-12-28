❰ [Back to the manual](README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Draw a large figure</h1>

</div>

Start with [the girl and the smith](AI-Guide.md#a-person-with-two-feelings). They use the same parts with different colors. Add the [Shvlchck.Figures project reference](AI-Guide.md#stories-with-scenes-and-large-figures). The group can follow a [scene](Scenes.md) or take its cues straight from your game.

## Prepare the parts

Look at [MarketPerson.cs](../../tests/Shvlchck.Samples.Tests/Guide/MarketPerson.cs) for a picture made in code. For a picture on disk, use `FigureFile.Load` for the description and `FigurePicture.Load` with the game data, the same file name and the graphics device during loading. Keep the picture and dispose of it when you replace it.

- In [the figure file](../../src/Shvlchck.Figures/Files/FigureFile.cs), name the PNG and give the heights of the hips, shoulders, neck and eyes. The body bends above the hips. The head tilts around the neck.
- List the parts from back to front. For each, `follows` says what it moves with. The ranges in `values` say how many pictures to choose from as a number changes.
- For a mouth with two curves and three degrees of opening, list curve first and opening last to put the three openings of one curve together in `cells`. The last value changes fastest. If you generate the sheet, check `FindMistakes` with its width and height before trying it in the game.

## Give them room

Read [faces.json](../../tests/Shvlchck.Samples.Tests/Guide/market-game/faces.json) with `FacesFile.Format` and [movement.json](../../tests/Shvlchck.Samples.Tests/Guide/market-game/movement.json) with `FigureMovementFile.Format`. The first says what changes with a feeling. The second sets how people move.

Build a `FigureGroup` from the named members, those two files, a `FigureStage` and the game's steps per second. Use the same units for stage width, each member's `Room` and each place measured from the left. `UnitsPerPixel` converts one pixel of the artwork to those units. For a talking object, leave `Figure` empty, set `EyesY` for where people should look and draw the object yourself.

## Move and draw

Each step, give `Step` a `FigurePlace` for each person still on stage and one `FigureSpeech` with the speaker, feeling and [mouth opening](Voices.md). Leave out a person to let them walk away. Use `Jump` when loading a saved position or going back to a choice. Use `RemoveAbsent` to clear people who should disappear at a change of place.

Follow `DrawPeople` in [MarketGame.cs](../../tests/Shvlchck.Samples.Tests/Guide/MarketGame.cs). Draw the group's `Figures`, including those still walking out. Pass the screen width divided by the drawing scale to `FindPixel`. Its result is a distance from the **middle** in artwork pixels. Multiply by the scale and add half the screen width to get the horizontal position for `DrawOnScreen`. The foot is the middle of the lower edge. Use `frame.Blend` for both calls.

Try a wider window. People should still walk in from outside the picture. If they jump sideways when the window changes size, check which widths you measured in screen pixels.

***

❰ [Back to the manual](README.md)
