---
description: Guides changes to special effects: the file of an effect, the library that plays it, its checks, the recipes and the pages of SFXEDTR.
---

<!--
  SHVLCHCK Effects Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261230
-->

# SHVLCHCK Effects Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Effects`, `src/Shvlchck.Floating` and `src/Shvlchck.SoundMaking` with their test projects, `LiveEffect` and the folder `Rooms` in `src/Shvlchck.Audio`, `editors/SFXEDTR` with its tests and the effects in its data folder, `Amount` and `JsonTextPatch` in `src/Shvlchck.Core`, `DrawnPicture`, `Bend`, `BrightLight`, `BackgroundBlur`, `Lamp`, `Painting`, `PatternPainting` with its patterns, `Ribbon`, `Silhouette`, `Guise`, `BreakPattern`, `BrokenMesh`, `PictureLooks`, `PictureChanger`, `Water`, `WaterLook`, `WaterRings`, `Sea`, `SeaWaves`, `River`, `Material`, `MaterialPattern`, `Surroundings`, `Sky` with its parts, `TimeOfDay`, `GroundFog` and `Sunbeams` in `src/Shvlchck.Graphics`, and the `effects` command. Use this file with the [Development agent](SHVLCHCK-Development.agent.md) and the [Game data agent](SHVLCHCK-GameData.agent.md). The controls of the editor belong to the [Panels agent](SHVLCHCK-Panels.agent.md). A game that only plays effects needs the guide and not this file: [Play an effect from the library](../../docs/man/AI-Guide.md#play-an-effect-from-the-library).

The parts of the plan about what [step 79](../../docs/dev/Engine-Design.md#what-step-79-settled), [step 80](../../docs/dev/Engine-Design.md#what-step-80-settled), [step 81](../../docs/dev/Engine-Design.md#what-step-81-settled), [step 82](../../docs/dev/Engine-Design.md#what-step-82-settled), [step 83](../../docs/dev/Engine-Design.md#what-step-83-settled), [step 84](../../docs/dev/Engine-Design.md#what-step-84-settled), [step 85](../../docs/dev/Engine-Design.md#what-step-85-settled), [step 86](../../docs/dev/Engine-Design.md#what-step-86-settled), [step 88](../../docs/dev/Engine-Design.md#what-step-88-settled), [step 89](../../docs/dev/Engine-Design.md#what-step-89-settled) and [step 90](../../docs/dev/Engine-Design.md#what-step-90-settled), [step 91](../../docs/dev/Engine-Design.md#what-step-91-settled) and [step 96](../../docs/dev/Engine-Design.md#what-step-96-settled) settled have the reasons, and ["SFXEDTR"](../../docs/dev/Engine-Design.md#sfxedtr) the plan. The four rules for effects and recipes are in [the rules for a new game](SHVLCHCK-NewGame.agent.md#special-effects).

## Rules to keep

Each of these has tests.

- **Old files stay good.** Games have copies that nobody updates. A new kind of part, a new family and new values are optional additions. Never change what an existing value means.
- **An effect never changes the game.** It wishes for a shake, a flash, a freeze or a sound, and the game does it. `EffectFeel` does it for a game that wants that, and `EffectSounds` in `Shvlchck.SoundMaking` plays the sounds. `Shvlchck.Effects` does not need the sound library, which `PublicApiTests` checks.
- **The same number for chance gives the same effect,** and each part has random numbers of its own.
- **There is a fixed number of particles and effects at once, and playing makes no garbage.** When there is no room, the least important goes first. Something important never waits for smoke.
- **Nothing flashes more than three times in one second,** also when several effects play. `FlashGuard` counts a second as a little longer, because flashes 0.05 seconds apart look like one. A picture in black and white counts as a flash. Calm effects shake and flash less, do not flicker or zoom, and are never black and white. They do not change a freeze, because a recording would then play differently.
- **What is wrong is found before it plays.** What a schema cannot say is in `EffectChecker`. The game, the `check` command and the editor use the same code.
- **`Files` needs nothing but `Core`.** The command line tool compiles this folder, because it must build before SDL3 is installed.
- **The editor changes the text of a file,** one value at a time. Everything else stays, byte for byte. It never writes a file that `check` would refuse, and never replaces a file of a game without asking.
- **Every change in the editor can be undone and done again,** also on the page for parts and in variations. It goes through `EffectDocument.History`, and the change of the text is in `PartEdits` or `EffectEdits`. Looking at an effect never changes it.
- **The timeline shows what the player does.** `PartTimes` takes its beginnings and ends from `EffectTimes`. When the player begins or ends a part in another way, change both, and `TimelineTests` compares them for every effect.
- **A usual curve never changes in a file.** Drawing goes through `CurveEdits`, which gives a number its own curve when another number uses the same one.
- **What refers to a part, a number or a color goes along** when it gets another name or is removed: controls, styles, and parts that wait.
- **A game pays only for what it asks for.** Bright light, distances and the copy of the picture exist only from the first frame that needs them. A game without them is drawn by the same shaders as before, and its pictures stay the same byte for byte. Compare all games before and after a change.
- **In pixel art, everything keeps to whole pixels.** Something that turns turns its pattern and not its pixels, and a band is a row of squares.
- **A pattern is a formula for the graphics card and not a picture.** [How to add one](../../docs/dev/DEVELOPMENT.md#add-a-painted-pattern) is written down. It gives only a height from 0 to 1, and has no seam on a ball.
- **Lightning is the same again for the same number,** and never depends on the time. It counts as a flash, and one too many is weaker and not gone.
- **A figure without a look is drawn as if there were no effects,** byte for byte.
- **At the first moment, all pieces together are exactly the whole thing.** This is true for a sprite and for a mesh, in every material.
- **The looks of the whole picture have one fixed order,** and all of them together are one pass. A new one gets its place in that order, in `PictureLooks`, its shader and [the guide](../../docs/man/AI-Guide.md#break-dissolve-and-change-the-picture).
- **Texts stay easy to read.** A look covers what `DrawOnScreen` draws only when its file says so.
- **A change ends exactly on the new picture,** and can start from anything, stop, or be replaced halfway.
- **There is a fixed number of marks and words.** The oldest marks fade first. Words move aside for each other and stay inside the picture.
- **A bend never shows anything from beyond the edge of the picture,** and moves by whole pixels in pixel art.
- **A lamp only adds light, and none appears or goes out from one picture to the next.** It works with a flat camera and in a world with depth. The camera decides which, and the file is the same.
- **Nothing in front of water gets into the picture that one sees through it,** and nothing below its surface into its mirror. What is smaller than a pixel makes the mirror softer and the glitter wider, and never just vanishes, because it would flicker.
- **The water in C# is the water in the picture.** `SeaWaves` and `SeaShape.hlsli` change together. Waves never cut through themselves, and calm effects never change how high they are.
- **What floats knows the water only by a function,** and `Shvlchck.Physics` and the water never need each other.
- **A thing without a material keeps its old shader,** and a material gives back no more light than it gets.
- **A pattern is a formula with an average.** What is smaller than a pixel becomes its average color and a rougher surface. A new pattern needs both, and its name in `MaterialPattern` and `SurfacePattern`.
- **A sky without a sun, stars or clouds keeps its old shader,** and a picture without fog and beams has no pass for them.
- **The time of day has no jumps.** Every number follows from the height of the sun, and midnight is like any other moment. The light changes from the sun to the moon only while it is at 0. What the rules of a game may ask, such as `SunHeightDegrees`, never waits for a picture.
- **There is one wind.** `Wind` in C# and `Wind.hlsli` change together and give the same answer. A new speed or direction moves no gust. What was made before keeps its own numbers until a game gives it the wind.
- **A blade of grass keeps its length,** however it bends, and grass thins out in the distance without a jump. The ground below has `GrassLook.GroundColor`.
- **Only "wind" and "weather" can be in a file together, and with "parts".** In a weather, the parts are one strike of lightning. Every other family stands alone. A wind without a weather is only for a world with depth.
- **How wet and how white the world is are two numbers,** and a game saves no more. The same steps give the same drops, and nothing falls or lies under a roof.
- **A picture without a weather keeps its old shaders.** What gets wet or white is in the `Weathered` ones, for bright light and without it.
- **Marks never move and never get softer.** `GroundMemory` has cells that are fixed to the world, counts in the steps of the game, and gives the same marks in each run. It changes only what is seen, never the ground of the physics.
- **A picture without a memory of the ground keeps its old shaders.** What shows marks is in the `Marked`, `Stirred` and `Trodden` ones.
- **Marks of an effect and marks in the ground are two things.** Burned spots, cracks and bullet holes are parts of an effect. What walks or rolls uses the memory.
- **Flat water, weather, slime and jelly are drawn by `FlatRenderer`** and its own shaders. In pixel art they find the pixel of the art first and the color after it, so that nothing lies between two pixels. A test looks at every block of the picture.
- **The surface of flat water is a row of springs that can never fly apart.** The time step is cut into as many parts as the speed of the waves needs, and a splash is as high as the fall was.
- **Jelly changes only what is seen.** A wobble never changes the size that a game uses for hits.
- **A value that only a flat view uses, or only one with depth, says so.** The lists `OnlyFlat` and `OnlyWithDepth` are in `WaterValues` and `WeatherValues`, and the checker names what does nothing.
- **Lightning never strikes more than three times in a second,** and gets weak with calm effects. Thunder follows it as a wish.
- **Sounds that are made while they play never repeat and never click.** `Shvlchck.SoundMaking` reads the section "sound". A value means the same in every kind, and `SoundRules` says which kind uses it. A strength glides, a sound that plays once is different each time, and the same number for chance gives the same samples. Nothing makes garbage on the sound thread.
- **The folder `Making` needs nothing but the files of effects and `LiveEffect`.** The command line tool compiles it.
- **A sound with a place goes through `SoundMixer.Space`, and one without a place never does.** A test compares it sample for sample with a mixer without rooms. `SoundEcho` and the echo of songs are something else and stay as they are.
- **The game says where rooms, doors and walls are.** Nothing is searched for. Only the room of the listener echoes, and an echo can only die away.
- **Every change on the way of a sound glides:** loudness, side, tones and pitch. A jump of more than 4 meters changes no pitch.
- **A file with a room is only a room.** A filter can stand beside a sound, and a movement needs one.
- **A file that names a sound can name a WAV file or a file that is only heard and plays once.**
- **The sun is seen where its light comes from,** in the sky, in water and in the beams.
- **Fog and beams have no grain that moves** and no edge around things. They are taken at half size and read the distances when they are made large.
- **Rings are the same in each run,** stop by themselves, and cost nothing on calm water.
- **Tests, scripts and recordings change nothing outside.** The tests of the editor work on a copy of the library.

## A new kind of part

- Add it to `PartKind` in the editor, with the few numbers that matter most, and give it at least one file in `editors/SFXEDTR/src/data/parts` that looks good at once. Such a file is a whole small effect.
- Give each value a sentence in its XML comment, because the editor shows it.
- The tests change every value, make variations, and undo and redo.

## A new recipe

- It can be built in SFXEDTR, on the page **Parts**, or written by hand. It is a complete file in `editors/SFXEDTR/src/data/effects/<theme>`. Its name is free in the whole library, because a game keeps all of its effects in one folder.
- `name`, `about` and `tags` are for people: a short name, one sentence that says what one sees, and everyday words.
- `spot` says what it stands on, such as a post, a chimney or a meadow, or `viewer` for what flies around the camera, and `height` how high all of it is, so that the editor shows it whole.
- A blast is not one thing: the flash comes first, then the fireball, the ring and the pieces, then embers, and smoke last.
- A hit is a small sequence: contact, a freeze of a few hundredths of a second in which only the effects move, then the shake. Sparks, the freeze and the shake are in one file, and the swing in another.
- A warning can be read without colors: by its edge, and by the front that moves. A condition has a sign as well as a color, and can be told apart when a figure has two.
- What burns goes on until the game ends it, and what explodes ends by itself, its sounds too.
- A curve with the factor 1 is written short, as `"fade"` and not as `["fade", 1]`.
- It has up to four controls that a person understands. Each one still looks sensible at both ends.
- Look at it in all three art styles, and on a dark and a bright backdrop. An effect that bends needs a backdrop with details, and bright light and blur need one with depth. Look at an effect with a lamp in the street at night and on the stage, at a hit in the training yard, with and without freeze and shake, at magic with two figures in the ring of stones, at what breaks with the row of bricks in 2D and 3D, at a change of scenes halfway, with the slider, and at water close to the shore, from above and toward the sun, with rings, at the sea and the river with balls that float, at wind and grass on the meadow with the ball rolled through it, at rain and snow dry, wet and white and below the shelter, at marks with the figure or the car and with a trail drawn with the mouse, at water, weather, slime and jelly in 2D at the pond in pixel art, in all three styles, while the figure jumps in, and at a material on the workbench in the sun, under the lamp and at night, and on the ground from close by to the horizon. Look at a sky at sunrise, noon, sunset and midnight, above the lake and at sea, and at fog and beams in the wood and in the room.
- Sounds are made by us. No recording is used without asking the user. A new sound is a file in the theme "Sounds", or a section "sound" beside what one sees. Nobody here can listen: measure how loud it is, which tones it has, clicks and repeats, and tell the user which ones to listen to first.
- The name of a control has at most about 14 letters, or it is cut off beside its slider.
- Ideas from other projects go into `docs/dev/Inspiration.md`. Never copy their code or their numbers.

## Scenes, the tour and the table of effects

- A scene in `editors/SFXEDTR/src/data/scenes` uses recipes of the library only. An effect that sets up the whole place, such as weather or water, is its first one.
- The table of all effects in docs/man/AI-Guide.md is made from the files by `EffectTableTests`. After a recipe is added, renamed or moved, run that test and copy the file that it names. A new group gets its purpose, cost and limit in `tests/Shvlchck.SFXEDTR.Tests/EffectTable.cs`.
- No two effects have the same name.

## The library and the page Sounds

- What is only heard is on the page **Sounds**, and everything else in the library. `EffectFile.IsOnlyHeard` decides, never the theme or the name of a card. Both pages are the same `LibraryPage`.

## The manual of SFXEDTR

- It is in `editors/SFXEDTR/docs/man`, one short page for each subject, for somebody who does not program. A change to the editor changes its page in the same change.
- `dotnet run --project editors/SFXEDTR/manual` makes all pictures and animations, `Every-Value.md` and `Every-Mistake.md`, and the effects of the walkthroughs. Never change these by hand. A word after `--` makes only the files with that word in their name. Look at every picture that changed.
- **Bold is only for names on the screen,** exactly as they are written there. `ManualTests` compares each one with the editor.
- A new message of the editor gets its line in `Problems.md`, and a new picture a function in `editors/SFXEDTR/manual/Pictures`. The tests say when one is missing.
- A step of a walkthrough is done by `Walkthrough.cs` and told by its page. Change both together.
- No picture shows a path with the name of a user. Take the picture of saving before the button is pressed.

## Verification

Run the tests of `Effects`, `SoundMaking`, `Audio`, `SFXEDTR`, `Cli`, `Core`, `Graphics` and `Samples`, and `check editors/SFXEDTR`. The tests play every file of the library in all styles, and move every control to both ends. Then open SFXEDTR in a real window and look, because no test can say whether an effect is beautiful.
