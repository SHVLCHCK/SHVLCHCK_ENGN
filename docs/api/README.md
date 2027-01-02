❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>API reference</h1>

</div>

Look up the public types and members a SHVLCHCK game can use. The reference covers how to get each type, what its members accept and return, and what can go wrong. For worked examples and game setup, see the [manual](../man/README.md) and the [AI guide](../man/AI-Guide.md). For an overview of what the engine provides, see [Engine systems](../man/Engine-Systems.md).

Composing, Platform and Videos link to their source folders because they have no public types.

A signature shows the parameter types and any default values. A question mark allows null. Set every `required` property when creating the object. For a record with parameters, those parameters are also properties. The member tables cover declarations on each type. For inherited members, see the base type named in its declaration.

Examples use variables supplied by the game. File names stand for matching files in its data folder. Examples marked “Not compiled” depend on a surrounding game or setup that was not built in this review.

These pages were last checked against commit `e9a0f567833e0aab2270313d6dfc9e5d3682d905`.

| Library | What it does |
| --- | --- |
| [Shvlchck.Animation](Shvlchck.Animation.md) | Plays sprite animations and tracks the current frame. |
| [Shvlchck.Audio](Shvlchck.Audio.md) | Plays and mixes sound effects, voices and music. |
| [Shvlchck.Battles](Shvlchck.Battles.md) | Runs battles in turns on a grid. |
| [Shvlchck.BattleViews](Shvlchck.BattleViews.md) | Shows a turn-based battle on a grid. |
| [Shvlchck.Cards](Shvlchck.Cards.md) | Tracks cards in decks, hands and piles. |
| [Shvlchck.CardViews](Shvlchck.CardViews.md) | Places cards on a table and animates moves and turns. |
| [Shvlchck.Cars](Shvlchck.Cars.md) | Simulates how a car drives. |
| [Shvlchck.ChaseCameras](Shvlchck.ChaseCameras.md) | Keeps a camera behind a moving target. |
| [Shvlchck.Composing](../../src/Shvlchck.Composing/) | Provides internal music composition routines. |
| [Shvlchck.Conversations](Shvlchck.Conversations.md) | Runs conversations with choices and conditions. |
| [Shvlchck.Core](Shvlchck.Core.md) | Provides shared types for game data, input and player files. |
| [Shvlchck.Courses](Shvlchck.Courses.md) | Times a run through checkpoints. |
| [Shvlchck.Dragging](Shvlchck.Dragging.md) | Tracks picking up, carrying and dropping things. |
| [Shvlchck.Effects](Shvlchck.Effects.md) | Loads and plays timed special effects. |
| [Shvlchck.Enemies](Shvlchck.Enemies.md) | Controls groups of enemies, waves and bosses. |
| [Shvlchck.Engine](Shvlchck.Engine.md) | Runs a game and gives it access to its devices. |
| [Shvlchck.Fights](Shvlchck.Fights.md) | Runs real-time fights from above or from the side. |
| [Shvlchck.FightViews](Shvlchck.FightViews.md) | Draws fighters, warnings and health bars. |
| [Shvlchck.Figures](Shvlchck.Figures.md) | Draws and animates figures with expressions. |
| [Shvlchck.Finds](Shvlchck.Finds.md) | Tracks carried things, keys, doors and chests. |
| [Shvlchck.Floating](Shvlchck.Floating.md) | Floats physics bodies on water and reports splashes. |
| [Shvlchck.Graphics](Shvlchck.Graphics.md) | Draws sprites, text and 3D objects. |
| [Shvlchck.Grids](Shvlchck.Grids.md) | Finds paths and tracks what each side sees and remembers on a grid. |
| [Shvlchck.Inventory](Shvlchck.Inventory.md) | Stores stacks of things in grids such as bags and chests. |
| [Shvlchck.InventoryViews](Shvlchck.InventoryViews.md) | Draws an inventory and handles the mouse, keyboard and gamepad. |
| [Shvlchck.JointedFigures](Shvlchck.JointedFigures.md) | Animates figures made of parts joined at moving joints. |
| [Shvlchck.LevelPlans](Shvlchck.LevelPlans.md) | Builds repeatable plans of rooms and paths from a number. |
| [Shvlchck.Manuals](Shvlchck.Manuals.md) | Opens manual pages for games and editors. |
| [Shvlchck.MapRooms](Shvlchck.MapRooms.md) | Builds 3D rooms and models from maps and shapes. |
| [Shvlchck.MapViews](Shvlchck.MapViews.md) | Draws maps from above or from the side. |
| [Shvlchck.Menus](Shvlchck.Menus.md) | Builds menus, settings pages, quest lists and result screens. |
| [Shvlchck.Music](Shvlchck.Music.md) | Plays songs and changes the music as the game changes. |
| [Shvlchck.Numbers](Shvlchck.Numbers.md) | Applies changes to game values and explains each result. |
| [Shvlchck.PaintedPlaces](Shvlchck.PaintedPlaces.md) | Shows painted places in a story. |
| [Shvlchck.Panels](Shvlchck.Panels.md) | Provides controls such as buttons, sliders and text fields. |
| [Shvlchck.Particles](Shvlchck.Particles.md) | Creates and updates particles for visual effects. |
| [Shvlchck.Physics](Shvlchck.Physics.md) | Simulates moving bodies and collisions in 3D. |
| [Shvlchck.Placeholders](Shvlchck.Placeholders.md) | Draws stand-ins for unfinished game art. |
| [Shvlchck.Platform](../../src/Shvlchck.Platform/) | Provides windows, device input and sound output. |
| [Shvlchck.Platforming](Shvlchck.Platforming.md) | Moves a character through a side view of a tile map. |
| [Shvlchck.Quests](Shvlchck.Quests.md) | Follows quests and their steps through saved facts. |
| [Shvlchck.Races](Shvlchck.Races.md) | Runs races with computer drivers and tracks laps. |
| [Shvlchck.RaceViews](Shvlchck.RaceViews.md) | Draws a track map, start line, speed dial and race messages. |
| [Shvlchck.Records](Shvlchck.Records.md) | Keeps the best scores and times for a player. |
| [Shvlchck.Roads](Shvlchck.Roads.md) | Builds roads and nearby ground from points. |
| [Shvlchck.Roadsides](Shvlchck.Roadsides.md) | Places signs, rows and groups of things beside roads. |
| [Shvlchck.SavedGames](Shvlchck.SavedGames.md) | Saves and restores game state, including things in inventory squares. |
| [Shvlchck.Scenes](Shvlchck.Scenes.md) | Reads and runs story scenes with choices. |
| [Shvlchck.SoundMaking](Shvlchck.SoundMaking.md) | Makes sounds as they play and reads room and filter recipes. |
| [Shvlchck.StoryMaps](Shvlchck.StoryMaps.md) | Checks whether a player can finish a story on a map. |
| [Shvlchck.TileMaps](Shvlchck.TileMaps.md) | Builds 2D levels from tiles and checks movement against them. |
| [Shvlchck.Tips](Shvlchck.Tips.md) | Shows first-time tips and remembers which ones the player read. |
| [Shvlchck.TopDown](Shvlchck.TopDown.md) | Moves characters and finds paths in games seen from above. |
| [Shvlchck.Traps](Shvlchck.Traps.md) | Runs traps such as holes, closing walls and bells. |
| [Shvlchck.TrapViews](Shvlchck.TrapViews.md) | Draws holes, breakable walls, moving walls and bells. |
| [Shvlchck.Travel](Shvlchck.Travel.md) | Moves the player between areas. |
| [Shvlchck.TurnPlanning](Shvlchck.TurnPlanning.md) | Helps a computer opponent choose moves in a turn-based game. |
| [Shvlchck.Videos](../../src/Shvlchck.Videos/) | Decodes video for the engine. |
| [Shvlchck.Voices](Shvlchck.Voices.md) | Makes speech and provides timing for words and mouths. |

***

❰ [Back to repository main page](../../README.md)
