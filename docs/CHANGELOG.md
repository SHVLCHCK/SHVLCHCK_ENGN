❰ [Back to repository main page](../README.md)

<div align="center">

  <img src="../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Changelog</h1>

</div>

A version such as 26.12.7.9 is the year, the month, a number for each game or editor and a number for each step, not [Semantic Versioning](https://semver.org). Each section below is one release on `main`, and the [release notes](rn/README.md) say more.

## [Unreleased]

Versions after 27.1.1.0 to 27.1.1.13.

### Added

- [A match with rules](man/AI-Guide.md#a-match-with-rules) for card games with two sides: turns, costs, attacks with blocks and reactions, 13 keywords, and tokens. The numbers, the kinds of cards and the cards are data files. `Shvlchck.CardMatches` says what each side can do, what happened, and only what that side may know.
- [Cards with abilities](man/AI-Guide.md#a-match-with-rules), put together in the card file from building blocks: 13 moments, abilities that a player uses or that always hold, 25 effects, 18 kinds of targets, and conditions. A mistake is reported with its line and column. An ability that no player controls chooses its own target, by numbers in the rules.
- [The text of each card](man/AI-Guide.md#a-match-with-rules), written by the engine from its abilities with the words of the game, so a card always says what it does. `CardWords` reads the words from a data file, and a missing one is a mistake with its place.
- [Ready-made decks from a data file](man/AI-Guide.md#a-match-with-rules), with `CardDecksFile`. A deck with which nobody could play is a mistake.
- A kind of card that no ability can copy, with `cannotBeCopied` in the rules, such as a champion of which there is only one.
- [A computer opponent for matches with cards](man/AI-Guide.md#an-opponent-for-a-match), `Shvlchck.CardOpponents`. It plays any cards made of the building blocks, sees only what its side may see, and has what it likes in a data file with usual values.
- `MatchView.Judge` says what cards and targets are worth in a match, for games that write an opponent of their own.
- `check` reads the rules, cards, words, decks and opponents of a card game together, and finds what a schema cannot, such as a token that is not there.
- `CardTable.Exchange` lets two cards change places.
- [JPG pictures](man/AI-Guide.md#draw) everywhere where a game names a picture, also in `check`, in manuals and in files that players change. A painted picture is about a tenth as large as its PNG.
- [Painted pictures that live](man/AI-Guide.md#a-picture-that-lives), for cards, title screens and portraits: a slow view, ripples, a breathing light, drifting sparks or bubbles, glowing eyes and a sweeping shine, all from a data file. `LivingPictures` draws them.
- [`TextureCache`](man/AI-Guide.md#many-large-pictures) loads large pictures when a game draws them first, without stopping it, and frees those that nobody needs.
- [The faces of cards](man/AI-Guide.md#draw-the-face-of-a-card), `Shvlchck.CardFaces`: frames of metal, stone and gems that catch the light, a picture, texts that fit by themselves, signs, changed numbers and marks. The whole design is a data file, and groups and grades, such as factions and rarities, change its colors and frames.
- [`Relief`](man/AI-Guide.md#metal-stone-gems-and-signs) draws raised things without a picture, such as a metal frame or a cut gem, sharp at every size and with a light that can move.
- [Signs of your own](man/AI-Guide.md#metal-stone-gems-and-signs) from outlines in a data file, with `SignSheet`.
- `Font.LoadSharp` for letters that stay sharp at every size. A `Text` can have an `Outline`, and with `Turn` it lies on something that is turned in the world.
- `Frame.BeginTogether` and `EndTogether` keep the parts of a flat thing in the order in which they are drawn, also when it is tilted.
- `LivingPicture.FindShine` tells a frame where the shine of its picture is, so that it can go on over the frame.
- [A card match with effects](man/AI-Guide.md#show-a-match-with-effects), `Shvlchck.CardMatchViews`: everything that happens is shown one after the other, with cards that rush, land, burn, break and appear, numbers that pop up, and a calm setting. A data file says which effect belongs to what, each group of cards can have its own look of it, and `check` reads that file.
- [A whole table for a card match](man/AI-Guide.md#a-whole-table-for-a-match), `Shvlchck.CardTables`, for the mouse, keys and a gamepad. It shows targets, blocks and reactions, says why something is not possible, and has graveyards, a log and a large card to read. Its places, looks and texts are in a data file that `check` reads. The new place `cards/cards-with-powers` in Common Ground is a small game with it.
- [Sounds for a card match](man/AI-Guide.md#show-a-match-with-effects), in the same file as its effects. `MatchSounds` plays each one when its event is seen, with other files for each group of cards, a limit of how many are heard at once, and an importance for each. A game without them stays silent, and `check` finds sounds that are not there.
- `ShownMatch` is a match as it was a moment ago, and goes on event by event. New events say when a keyword did something and when shards are locked, and `IsFromFight` tells the damage of a fight from that of an ability.
- `CardActs` lets cards rush, land, be pushed, appear and step aside, on top of the movement to their places. `CardMovement.StartFrom` says where the way of a card begins.
- `EffectVariant` changes some values of an effect while it is loaded, without a copy of its file.
- `DrawnPicture` can be see-through, so that one card or figure can be a picture that fades or burns.
- `Pose.StandUp` and `CardPainter.IsTableUpright` turn a table that is seen from above into an upright one, so that effects fall down in the picture.
- [Looking for cards and building decks](man/AI-Guide.md#look-for-cards-and-build-a-deck), `Shvlchck.CardCollections`: filters that a game can add to, a search for words, a deck with undo, filling the rest of a deck with good cards, and the saved decks of a player beside the ready-made ones. What a good deck is comes from a data file, and `check` reads it.
- `CardGrid` in `Shvlchck.CardViews`: a grid or a list of any number of cards that fills its area and scrolls softly, for the mouse, keys and a gamepad.
- `TextEditor` in `Shvlchck.Core` does the typing for a game that draws its own text field. It was hidden in `Shvlchck.Panels` before.
- `DragAndDrop.PointAt` takes the keys to a place, such as after something appeared or went away. `SafePlayerFiles.Delete` deletes a file of the player.
- [A title with a painting that lives](man/AI-Guide.md#a-title-with-a-painting-that-lives): `PaintedView` in `Shvlchck.PaintedPlaces` fills a window of any shape with one painting that has depth, drifting clouds, falling water, fog, lights, things that break and come together, and sparks. All of it is a data file, and there is a calm version.
- [Menus with a look of their own](man/AI-Guide.md#a-title-with-a-painting-that-lives): raised headings, frames, plates and a mark for every page of `Shvlchck.Menus`, with `look` in the style. A screen can stand at the side with `left` and `rowWidth`, and have its own `shade` and `panel`. Without a look, menus are as before.
- `RaisedLetters` writes large words, such as the name of a game, in metal, stone or gems. `Frame.DrawOnScreen` draws a `Relief` on the screen, and `RaisedPart` is one for a data file.
- `DeepPicture` draws one painting with depth, for games that want it without `PaintedView`.

### Changed

- A picture with smaller copies goes to the graphics card in about half the time.
- A card of a match never copies itself. Before, one that was played alone did. A saved match in which that happened plays differently now.

### Fixed

- The page with settings was silent. `MenuSounds` of a `MenuFlow` now says what was moved and chosen there too, so games with sounds for their menus are heard on it.
- A game in a folder of its own no longer ends with "Could not load file" when it was built before the engine got a new library.
- [`add`](man/Command-Line.md#add) no longer copies pictures of rooms that a place does not use. This happened when Git had given the engine's files Windows line endings.

## [27.1.1.0] - 2027-01-01

Versions 27.1.0.1 to 27.1.1.0.

### Added

- [An archive of our prototypes](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES), with the source, manual, cartridge and songs of every finished game, test program and the first Common Ground, and a copy of the engine that builds them.
- One short page for each system of the engine in [`docs/dev/systems/`](dev/Engine-Design.md#the-systems), with its libraries, public names, decisions and weak spots.
- [The new Common Ground](../games/Spaces/docs/man/README.md), a map of everything that the engine can do, made of plain blocks and lines. 39 of its 44 places are built, from moving and fights to cards, sound, effects, menus and a crowd of 1,000 blocks. The README files, the guide and the shelf lead to it now. A place turns red when one of its tests fails.
- [Races against computer drivers](man/AI-Guide.md#a-race-against-computer-drivers) for any game: a countdown, laps, places, overtaking, a finish, and levels in a data file. Common Ground has a race of block cars.
- A map of the track, a speed dial, and the place, lap, time and warnings of a race, sharp in every window.
- Trees, signs and other things beside a road from a few lines of data, never on the road or in the way of the view.
- [Decks, hands and piles of cards](man/AI-Guide.md#card-games) for any game: shuffling, drawing and dealing, and what each side may see, so that a hidden card has no name anywhere.
- Cards that are dealt, move softly and turn over, as flat pictures or on a table in 3D. Common Ground has a deck with a hand to drag cards from, and a tiny game of 21.
- [Painted places](man/AI-Guide.md#painted-places) for any game: a light, lamps, things to click on, rain or fireflies, and a soft way from one place to the next. Common Ground has a hill by day and by night, and a room.
- [What each side has seen](man/AI-Guide.md#remember-what-each-side-has-seen) on a grid, for games in which nobody sees the whole map. Common Ground has a small board game with it, and a key shows what the computer knows.
- [Tips that show once](man/AI-Guide.md#tips-for-the-first-time), when the player needs them, also after the game was started again.
- [A library of 187 pictures](man/Pictures.md), in pixel art and as cartoons: people, animals, houses, plants, fences and walls, things and ground. Most are from our games. The new command [`pictures`](man/Command-Line.md#pictures) lists them, and our main characters only when asked.
- [`pictures <picture> <program>`](man/Command-Line.md#pictures) copies a picture of the library into a game, and says how the game shows it. It replaces nothing without `--replace`.
- [Maps show pictures of the library](man/AI-Guide.md#pictures-from-the-library) by the name of their file, seen from above and from the side: grounds, houses, plants, and a fence that joins by itself. `PicturePieces` gives the pieces to any other game.
- [Cartoons for maps seen from above](man/AI-Guide.md#cartoons-on-a-map), drawn smooth with `isSmooth` in `ground.json`. The library has a whole village of them: houses, a fence with gates, a hedge, walls, trees, things and ground.
- [`compose`](man/Command-Line.md#compose), a command that composes a song from a seed and saves it as a project of the Soundtrack Editor.
- [`add`](man/Command-Line.md#add) copies a place of Common Ground into a game, such as a fight, a quest or a race, with its data, sounds, keys and tests. It works right away. Without a name, it lists all 39.
- [`placeholders`](man/Command-Line.md#placeholders) lists the blocks and plain sounds that still stand in for real ones, and [`swap`](man/Command-Line.md#swap) puts a picture or a sound in the place of one and changes its name everywhere. `export` warns when some are left.
- `new --with music,best-times,pictures` gives a new game a song of its own, a list of best times, and a small village to walk in.
- `Shvlchck.Placeholders`, which draws blocks, plain cards, plain rooms and plain worlds until a game has pictures, and [`WalkingPicture`](man/AI-Guide.md#a-picture-instead-of-a-block), which shows a person of the library who stands and walks.
- A clock with laps and checkpoints for any game, also for a ball on a course or somebody who runs.
- [`MenuFlow` and `PlayerPages`](man/AI-Guide.md#from-one-menu-to-the-next) lead from one menu to the next and make the pages for settings, keys and the manual, so that a game no longer needs its own code for it.
- [IMGEDTR](../editors/IMGEDTR/docs/man/README.md), the Image Editor, shows every picture of the library on cards, with kinds, filters and a search. Figures move, a person shows how large things are, and a button copies a picture into a game, or puts it in the place of a stand-in. It can also copy the command that does the same. **Change colors** gives a house a blue roof, with its shading, and saves it as a new picture of the library. It has a cartridge on the shelf and [a manual with pictures](../editors/IMGEDTR/docs/man/README.md), and [a download](../editors/IMGEDTR/docs/man/README.md#start-it) for Windows. The download cannot change the library, and says so where that matters.
- **Try it on a map** in IMGEDTR: draw with a fence, a hedge or a wall on a small map, with a gate and other grounds. The right piece for each side and corner appears by itself, as in a game.
- **Pictures of your own** in IMGEDTR: drag a PNG onto its window, check what is filled in, and add it to the library. The **New** tab has what you added or saved in other colors, with **Keep**, **Redo** and **Remove**. A removed picture can be taken back until the editor closes.
- `MapGround.SetMark` changes what is on a tile while a game runs, such as for a fence that somebody builds. The pieces beside it change too.
- The cartoon bee of the library beats its wings and hovers.
- `ProgramBar` and `Card` in `Shvlchck.Panels`, the bar at the top and the cards that our editors share.
- `AnimationSheet` says where a single frame is, with `GetFrame`, `Origin` and `PixelsPerUnit`.
- [A walk that plays like a person](dev/DEVELOPMENT.md#walk-through-the-games-like-a-person), for work on the engine: it opens Common Ground and Starter in a real window, presses the buttons of every space, and makes a page with a picture of each.
- `DataMistake` creates the error for a mistake in a data file that only a game can find.
- `GraphicsDevice.White`, one white pixel for plain squares, boxes and lines in any color, so that no game has to make its own.
- `MovesFile.GetSeconds` says how long a move of a fight takes.
- [The plan](dev/Plan.md) of what comes next, and [the plan of IMGEDTR](dev/IMGEDTR-Plan.md), the Image Editor.
- The [manual](man/README.md#find-an-example) now gives the names of places to try in Common Ground and shows how to bring them into a new game.

### Changed

- **The same names everywhere.** Many public names changed, and [the list of old and new names](#old-and-new-names) below says which. Two kinds of data files have a new `formatVersion`: in a file for running and jumping, `size` is now `box`, and in a file with the things of an inventory, `sentence` is now `about`. An older file gives an error that says so. Saved games, settings and best results open as before.
- `DugHoles`, `PushingWalls` and `StruckBell` take the steps per second, like everything else, and no longer the seconds per step.
- An error about a data file of an older version can say what to change, with `AdviceForOlder` of `DataFormat`. `check` says it too.
- In `MapGroundFile` and `SideGroundFile`, the values that a picture of the library can bring may now be missing. Files of games stay as they are, but code that reads these two records itself has to expect `null`.
- The ten finished games and five test programs are only in [the archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) now, with their source, manuals and downloads. ActionRoguelite stays here.
- [`new`](man/Command-Line.md#new) makes a nearly empty game, with a title screen, settings, a manual, a pause menu and one empty screen. Before, it was a copy of Starter with its round of a ball, which had to be taken out first. Starter stays as an example.
- Starter moved to `games/Starter`.
- The Common Ground before the map is gone, and with it the option `--like` of `new`, which started games from its corners. [`add`](man/Command-Line.md#add) copies places of the new one instead, and `new --with music,best-times,pictures` gives a game more to begin with. The old one is in [the archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES).
- The examples of [the AI guide](man/AI-Guide.md) that were parts of the old Common Ground are small programs of their own now, or parts of the new one. New are a fight with pictures seen from above, one seen from the side, a battle that plays by itself, and a small story with a quest and a chest.
- The instructions in a new game name the libraries of pictures and of effects.
- The program that draws cartoons, `tools/Shvlchck.CartoonArt`, and the one for pixel art from the side, in `tools/Shvlchck.PixelArt`, no longer belong to a single game. The pictures of the games are the same. The error `SPADEWORK2` of the second one is now `PIXELART2`.
- The page **Try the controls** moved from SFXEDTR to the space with buttons for editors in Common Ground.
- A new release has its downloads on the Releases page of GitHub, and no zip is added to the repository.
- The downloads of SFXEDTR and Starter moved from the repository to the Releases page.
- [The engine design](dev/Engine-Design.md) is a short page that leads to the others. Its plans of finished steps moved to the archive.

#### Old and new names

For a game of your own, replace each name on the left with the one on the right. The compiler finds all of them. [The making-of](dev/makingof/R27.01.00.14.md) says why each one changed.

| Old | New |
|---|---|
| `PlatformerFeel`, `RunFeel`, `JumpFeel`, `PlatformerFeel.Size` | `PlatformerSettings`, `RunSettings`, `JumpSettings`, `PlatformerSettings.Box` |
| `FindsRules`, `QuestRules` | `FindsFile`, `QuestsFile` |
| `QuestNews`, `QuestNewsKind` | `QuestEvent`, `QuestEventKind` |
| `CardMotion`, `CardMoment`, `CardMomentKind` | `CardMovementSettings`, `CardEvent`, `CardEventKind` |
| `CardMovement.Moments`, `ClearMoments` | `Events`, `ClearEvents` |
| `RoomSettings` in `Shvlchck.Audio` | `SoundRoomSettings` |
| `RoomReader.Read`, `FilterReader.Read` | `SoundRooms.Load`, `SoundFilters.Load` |
| `ThingSettings` in `Shvlchck.Enemies` | `DroppedThingSettings` |
| `GridRule`, `ThingGrids.Load`, `InventoryThing.Sentence` | `ThingGridRule`, `ThingGrids.Restore`, `InventoryThing.About` |
| `FightSoundsLook`, `BattleSoundsLook` | `FightSoundSettings`, `BattleSoundSettings` |
| `SelfReadingStyle` | `SelfReadingSettings` |
| `SideFigurePictures`, `SideFigure`, `SidePiece` | `SideFigurePicture`, `SideFigureMotion`, `SidePart` |
| `Read` of `Effect`, of `EffectBlur` to `EffectWind`, and of `SoundRecipe` | `Load` |
| `ModelBuilder.Create`, `RoomSurfaceBuilder.Create` | `Build` |
| `StartAgain` of `CourseClock`, `TrackRun` and `SingleSave`, `GameMusic.BeginAgain` | `Restart` |
| `PlatformerCharacter.Speed`, `SmoothedPose.Speed` | `Velocity` |
| `Middle` of `Fighter`, `FlatCard`, `GroundMemory`, `RoadPlace` and `TileMark` | `Center` |
| `GetMiddle` of `InventoryPage`, `ShownThing` and `IDragMap`, `LevelPlanMap.FindMiddle` | `GetCenter`, `FindCenter` |
| `Chance` of `Painting`, `PatternPainting`, `Guise`, `FogBank`, `ChangeLook`, `PictureLooks`, `SilhouettePattern`, `GrassPlan`, `SkyShootingStars` and `Weather` | `Seed` |
| `Image.MaximumSize` | `Image.LargestSize` |
| `CharacterSize` in `Shvlchck.Platforming`, `BoxSize` in `Shvlchck.TopDown` | `BoxSize` in `Shvlchck.TileMaps` |
| `VoicesSetting` in `Shvlchck.Menus`, `VoiceMode` in `Shvlchck.Voices` | `VoiceMode` in `Shvlchck.Core` |
| `DataMistake` and the code `COMMONGROUND1` in Common Ground | `DataMistake` in `Shvlchck.Core`, with the code `SHV3008` |
| `new` with the name of a file, for `BossBar`, `HeartsPicture`, `PicturePieces`, `MapGround`, `SideGround`, `ScreenText` and `MapFigureAnimations` | `Load`, with the same values, such as `MapGround.Load` |
| `Layer` and `ToWorld` between `{ }` after `new` of `BossBar` and `HeartsPicture` | The same names, set on the next line |
| `Dispose` of `MenuPainter`, `ScrollingListPainter`, `ConversationPainter`, `SaidPagePainter`, `InventoryPainter`, `TileSigns` and `BossBar` | Nothing. They have nothing to free any more |
| `size` in a file for running and jumping | `box`, with `"formatVersion": 2` |
| `sentence` in a file with the things of an inventory | `about`, with `"formatVersion": 2` |

Parameters matter only to code that names them: `chance` is now `seed` where it chooses a look, `middle` is `center`, `speed` is `velocity` where it has a direction, `name` is `fileName` where it is the path of a file, and the `seconds` of a step are `stepSeconds`.

### Fixed

- [`swap`](man/Command-Line.md#swap) refuses a stand-in as the new file for itself. Before, it deleted it and put nothing in its place.
- When `add`, `pictures`, `swap` or an editor cannot finish, every old file comes back. If one cannot, the message says where its old contents are.
- A race ends at the line when the number of laps was lowered below the one that was running.
- A view of a card table takes only a table with the same places and owners, so that no side can see hidden cards.
- Saving a file no longer overwrites another one that happens to have the name of the temporary file beside it, which ends in `~unfinished`.

## [27.1.0.0] - 2026-12-31

Versions 26.12.9.1 to 27.1.0.0.

### Added

- Fights for any game, with health, swings, rolls, pushes and a short freeze, all described in data files.
- Crowds of several hundred enemies that go around walls, make room for each other and surround the player.
- Enemies that notice somebody, warn, attack, wait for their turn and give up, with shots and clouds.
- Running and jumping for any game seen from the side, with a file that says how it feels.
- Fights seen from the side, with throwing in the air, touches that hurt, jumping on enemies, and enemies that walk to and fro, hop, fly or stand and shoot.
- Waves of enemies, bosses with several stages, and enemies that split or leave hearts to pick up.
- Weapons that fire by themselves, beside what the player does.
- Battles in turns on a map, for any game: steps, blows, throws, charges, pushes and conditions from data files, a preview of what each action will do, and a computer opponent on easy, normal and hard.
- Quests, chests, doors and keys for any game, in data files, with a page of what is open and done, and a check that walks through the game and finds a key behind its own door or a step that can never be done.
- Music that follows the game, for any game: moods and short tunes in a file, a song for each place, and quieter music in menus and pauses.
- Lists of the best scores and times, for any game, with a page that shows them and the place of a new result.
- `--show-boxes`, which draws the boxes, warnings and hits of a fight above the picture of a game.
- Common Ground, an example game to try and to copy from. On the green, a round of six waves ends with a giant badger. On the hillside, a heroine runs, jumps and throws clods of earth, and a boar guards the flag. In the yard, three villagers keep the baker safe in a battle in turns. In the lane, a quest leads through all three to a chest, a gate and a feast. Its music follows the fights, and it keeps the best times of the green and the hillside.
- [The shelf](../editors/Shelf/docs/man/README.md) is a wooden case now, whose cartridges rise when you point at them, and Starter has a new cartridge.
- New games that start from a corner of Common Ground, with `new` and `--like green`, `hillside`, `yard`, `lane` or `cellar`.
- Parts that draw a map, a fight and a battle in turns for any game: ground, things, people, heroes, enemies, attacks, hearts, the bar of a boss, and sentences and sounds. Until now they were in Common Ground.
- Fences on a map that join by themselves at corners, ends and gates.
- Sounds that effects ask for are played by the engine.
- [The engine's intro video](man/Exporting.md#show-the-engines-intro) for games that want it, with 15 or 4 seconds. The shelf has checkboxes for it, any key skips it, and `--intro` shows it while a game is made.
- The `decoders` command, which downloads or builds what plays the intro.
- A table in the guide that says which parts a kind of game needs.
- A cartridge for Common Ground on the shelf.
- Upright pictures in a 3D world that keep their right shape when the camera looks down.
- People made of several sprites, such as a body with arms that turn, count as one thing in a 3D world. Their parts never mix with those of somebody beside them, and they have one shadow and one outline.
- Keys and gamepads that go up, down, left and right through squares when things are moved, and from one field of squares into the next.
- Saved games that keep what lies in each square of a bag or a chest. Older saved games still load.
- Somebody in a fight who gets other moves and another number of hearts in the middle of it, such as by putting on a hat.
- [ActionRoguelite](../games/prototypes/ActionRoguelite/README.md), a dungeon game: a heroine fights clods, rats, boars, toads and lantern moles with a shovel, a pickaxe, two trowels, a roll, jars and holes that she digs. After each fight she chooses one of three upgrades, out of 20. A bag, a storage chest and 20 things hold what she finds, and what she wears changes how she fights. In her village, the bricks and the lost things that she brings home become a bakery, a smithy, a garden with beehives, grandmother's corner and a bell tower, and each gives her something for the next night. Below everything waits the Landlord, who throws chairs, digs himself in and pushes the walls of his hall, and only the bell in the middle dazes him. Hats and boots show on her, and the villagers breathe, look at her and talk. The three levels look different: badger tunnels, a cellar with sunken village things, and the Landlord's corridors with door plates, each in a light of its own. In the evening village, every building has two sizes, windows glow and grass moves in the wind. The tunnels are different every night. Each night has a number, and you can stop and go on later. It has a story with a beginning and an end, letters from the Landlord, villagers with something new to say, music, and sounds with the echo of each place.
- An inventory for any game: bags, chests, shelves and things to wear in squares, things that lie on the ground, and a page for the mouse, the keyboard and a gamepad.
- Numbers that things and upgrades change, always in the same order and with their reasons, and upgrades to choose from.
- Rooms in 3D from a flat map, with pillars, pits, models from simple shapes, and things along the walls.
- People and animals that move at their joints in a 3D world, and the command `figures`, which makes plain ones from blocks.
- Plans of rooms that are different each time and can always be finished, with ways to choose.
- Holes that hold enemies, walls that break, a bell that dazes, and walls that close in, with their pictures.
- Warnings of attacks on the ground of a 3D world, with one part that draws them.
- A lit cellar in Common Ground, and new games that start from it with `--like cellar`.
- `export` with `--to`, which puts the zip into a folder of your choice.
- Names of data files that begin with `placeholder_`, for pictures and sounds that wait for better ones.
- A fighter can come into a fight with fewer hearts than usual, such as from the room before.
- A game can send a single shot or leave a cloud anywhere in a fight, without a move.
- Signs on the ground of a 3D world that everybody stands on, wherever the camera is.
- An effect for SFXEDTR, a clod that bursts.
- A page [Sounds](../editors/SFXEDTR/docs/man/Sounds.md#find-a-sound) in SFXEDTR for the effects that are only heard. A card there is heard while the mouse rests on it.

## [26.12.9.0] - 2026-12-30

Versions 26.12.8.0 to 26.12.9.0.

### Added

- A start page, `docs/index.html`, that links to the manuals of the engine, the editors and the games.
- SFXEDTR, an editor for special effects, with 321 effects, new ones built from parts and a download for Windows.
- A timeline for the parts of an effect in SFXEDTR, and curves drawn by hand.
- Scenes in SFXEDTR in which several effects play together, and a tour that shows them by itself.
- A manual of SFXEDTR with pictures, animations and four walkthroughs, for somebody who has never seen an editor.
- A table of all effects in the guide for AI models, and the effects in the prompt for a new game.
- The steps for the first start on a Mac, wherever something is started there.
- A library that plays an effect from one file, in 2D and 3D and in three art styles.
- The `effects` command, which lists effects and copies one into a game.
- A shelf that starts SFXEDTR or makes a new game with a double-click.
- A library for buttons, sliders, text fields, lists and undo in editors and tools.
- Typed text, the mouse wheel, copy and paste, file windows and `.ttf` fonts.
- Light that is brighter than white, with glare, a blurred background and shock waves that bend the picture.
- Lamps in 3D games.
- Fire, smoke, explosions and fireworks.
- Hits, swings and shots, with a short standstill, a zoom and black and white.
- Magic, such as beams, lightning, shields and portals.
- Things that shatter, burn away or dissolve.
- Changes of the whole picture, such as an old TV or night vision, and from one scene to the next.
- Rewards and signs, such as coins that fly to where the game counts them.
- Lakes, pools and puddles that mirror, with rings.
- The sea, rivers and waterfalls, and a library for things that float.
- Materials such as metal, glass, wood, stone and lava.
- A sky with sun, moon, stars, clouds and a time of day, with fog and beams of light.
- Wind, with grass, trees and flags that move in it.
- Rain, snow and thunderstorms in 3D, and a world that gets wet or white.
- Footprints, wheel tracks and fog that parts.
- Water, weather, slime and jelly for flat games.
- Sounds that are made while a game runs and never repeat: rain, wind, water, waves, fire, thunder, blasts, steps, hits, magic and rewards.
- Sounds that come from a place in 2D and 3D, rooms that echo, doors, and filters such as behind a wall, under water, an old radio and a telephone.
- Gamepad vibration, and the test program Controls.
- A page on which players choose their own keys and buttons, which new games have.
- A page for settings with sound, picture, controls and lines of the game's own, which new games have. Texts can be larger, and a game can be silent in the background.
- Portable games, which keep saves and settings beside themselves. New games become portable with one line of their settings.
- The `manual` command, which makes web pages from a manual, and the manuals of the engine and the editors as web pages.
- The manual and a short text for players in the download of every game that is exported from now on.
- The manual inside the game, on a page "How to play" that new games have, and inside SFXEDTR and the shelf with F1.
- The engine's version in exported games, also as `EngineInfo.Version`.
- The manuals of the engine, the editors and the shelf as a website.
- Reference pages for the new libraries and for materials, water, weather and whole-picture looks.

### Changed

- Every manual now starts at `docs/man/README.md`, also those of the games and editors, which were in `docs/manual.md`. New games are made the same way.
- A game exported for Windows is about 18 MB smaller, because it has only the shaders of its own system.
- `new` accepts a name that ends in "Game" and a version with four numbers.

### Fixed

- Falling planks in a flat cartoon game are no longer all black.
- A figure file with a mistake is reported instead of stopping the check.
- Small bugs in menus, animations, way finding and particles.

## [26.12.7.9] - 2026-12-28

Versions 26.12.6.0 to 26.12.7.9.

### Added

- Call a Spade, a card game on a 3D table against five opponents, with a story and a download.
- Well, Spoken, a visual novel with voices and three endings, with a download.
- Voices that are made while a game runs, with word times, feelings and mouths that move.
- The test program Voices.
- Echo, stopping a sound early, sounds from samples, a volume for voices and quieter music while somebody speaks.
- A library for dragging things to places with the mouse, keys or a gamepad.
- Values, turns and things that follow a goal softly.
- A library for stories in scenes, and one for large people made of parts.
- Conversations whose words follow a voice, that continue in the middle and that facts can steer.
- A computer opponent that guesses what is hidden from it.
- Knowing when a button was let go, and finding the point below the mouse on level ground.
- Smaller copies of textures for things that are far away.
- Pages on voices, stories, large figures and moving things.

## [26.12.5.14] - 2026-12-27

Versions 26.12.3.1 to 26.12.5.14.

### Added

- Deep Sett is finished: a role-playing game seen from above, with a story, music and a download.
- Roadworks, a 3D racing game against three computer drivers, with a download.
- Turned Earth, a turn-based strategy game, with a download.
- Libraries for walking and finding a way, going between areas, saved games, conversations and scrolling lists.
- Libraries for cars, a camera that follows a car, and roads and land built from points.
- Physics bodies that turn, push each other and can look along a line.
- A library for games on a grid, and one for a computer opponent in games with turns.
- A tool that plays a game many times to measure how fair it is.
- Particles, a view that shakes, lamps, glow, color moods, flashes, a sky and haze.
- Music that fades into another piece.
- The exact direction of a gamepad's stick, for games that choose it.

### Changed

- Breakout is now called Fixin'.
- The engine has a new address on GitHub.
- Marble Run follows the exact direction of the stick.
- Games load their pictures in a little more than half the time.
- Effects with smooth edges need less time and memory.
- The documentation has contents tables and more links to examples.

### Fixed

- Recordings no longer erase an older one when a game cannot start.
- Animations keep the right frame and all their moments when one step runs into the next ones.
- `new` gives a name such as StarterKit the right title.

## [26.12.3.0] - 2026-12-26

Versions 26.12.0.6 to 26.12.3.0.

### Added

- Spadework, a platformer in pixel art with three levels and a download.
- The Jukebox, which plays songs of the Soundtrack Editor, also your own, with a download.
- Songs that sound as in the editor, change with the game and can have an intro.
- Files can be dragged onto a game's window.
- Libraries for tile maps, animations and a camera for 2D levels.
- A smaller game to start new ones from.
- Games in a folder of their own, with a prompt for AI models.
- The start of Deep Sett, a role-playing game seen from above.
- Release notes and a page about the command line tool.

### Changed

- Games pause when you switch windows.

### Fixed

- Games no longer go on after they are closed.

## [26.12.0.5] - 2026-12-24

Versions 26.12.0.1 to 26.12.0.5.

### Added

- The ground rules of the project and the design of the engine.
- The first engine code, with light and shadows, smooth edges, menus and physics.
- Export of a game as one program.
- Testing games without a window, with sound checks.
- A guide for AI models.
- The games Breakout, Paddle Duel and Marble Run.

[Unreleased]: https://github.com/SHVLCHCK/SHVLCHCK_ENGN/compare/main...development
[26.12.7.9]: https://github.com/SHVLCHCK/SHVLCHCK_ENGN/compare/94cc7a6...d956a0d
[26.12.5.14]: https://github.com/SHVLCHCK/SHVLCHCK_ENGN/compare/16ad930...94cc7a6
[26.12.3.0]: https://github.com/SHVLCHCK/SHVLCHCK_ENGN/compare/c3acb92...16ad930
[26.12.0.5]: https://github.com/SHVLCHCK/SHVLCHCK_ENGN/compare/8122d70...c3acb92

***

❰ [Back to repository main page](../README.md)
