❰ [Back to the manual](README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>What the engine has, and what it does not have</h1>

</div>

A game made with SHVLCHCK uses only the systems that the engine has. This page lists them, says what is missing, and has a text for asking for a missing one. It is for AI models that make a game, and for people who plan one.

| CONTENTS |
|---|
| [The rule](#the-rule) |
| [A system or a rule of the game?](#a-system-or-a-rule-of-the-game) |
| [Systems that the engine has](#systems-that-the-engine-has) |
| [Systems that are missing](#systems-that-are-missing) |
| [Ask for a missing system](#ask-for-a-missing-system) |
| [A game that begins as a copy](#a-game-that-begins-as-a-copy) |
| [The engine's own games](#the-engines-own-games) |

***

## The rule

Before writing any code, list every system that the game needs and find each one on this page.

- **The engine has all of them:** show the list, and make the game.
- **One is missing, or is not on this page:** stop and write no code. Tell the user which one it is, suggest a version of the game that works without it, and fill in [the request](#ask-for-a-missing-system). Then wait for the answer.

Never build a missing system in the game, also not a small one, and also not when the description of the game asks for it. Never copy one from a game in `games/`. When the game is done, list every system that is in its own code. There should be none.

## A system or a rule of the game?

Ask this: **could another game use the same thing, with other names, numbers and pictures?** Then it is a system, and belongs in the engine. What makes this one game itself is a rule, and belongs in the game. When you are not sure, it is a system.

| A rule of the game: write it | A system: only from the engine |
|---|---|
| Each star is a point, and three missed stars end the game | Experience points, levels of a character and skills to unlock |
| When and where the next star falls, and how fast | Enemies that notice somebody, follow them and attack |
| A ghost goes back and forth, and touching it costs a life | Fighting, with health, damage, weapons or blocking |
| Touching the golden bell ends the level | An inventory: things that are kept, looked at, used or worn |
| Reaching the flag wins the level | Quests: tasks that are given, followed and finished. Doors, keys and chests |
| A gold coin counts ten points, a silver one five, and the best score is kept | A list of high scores with names or places. Money and a shop to spend it in |
| What one card does, how a piece moves on the board, or a paddle that follows the ball | Computer drivers, or battles between groups on a map in general |
| How fast one kind of enemy is, and what a hit does to it, in `enemies.json` | Enemies in general |

Also part of the game: how it looks, its texts, its levels, and the few lines that connect parts of the engine, as the examples in [the guide](AI-Guide.md) do.

These change nothing: giving a system another name, building only a small part of it, or building it "only for this game". A `Backpack` with three places is an inventory, and "the wolves have three hearts and bite" is fighting.

## Systems that the engine has

| The game needs | Library | Where to read | What it cannot do |
|---|---|---|---|
| A window, steps, the state for tests, runs without a window | `Shvlchck.Engine` | [The main ideas](AI-Guide.md#the-main-ideas) | |
| Data files, random numbers, and files that are kept for the player | `Shvlchck.Core` | [Data files](AI-Guide.md#data-files) · [What is kept for the player](AI-Guide.md#what-is-kept-for-the-player) | It has no [high scores](#music-and-scores-until-then) |
| Keyboard, mouse and gamepad | `Shvlchck.Platform`, used through `InputState` | [Input](AI-Guide.md#input) | A gamepad for each player |
| 2D and 3D pictures, text, cameras, light, shadows, night, sky, clouds, the time of day, fog, wind, grass, swaying trees, flags, rain, snow and wet ground, footprints, tracks and trodden grass, lakes, rivers and the sea, water, rain, snow, fog, slime and jelly in flat games, metal, glass, wood and stone | `Shvlchck.Graphics` | [Draw](AI-Guide.md#draw) | [Limits of drawing](AI-Guide.md#what-the-engine-does-not-have) |
| Particles, also ones that burst, bounce, circle and follow the wind | `Shvlchck.Particles` | [Particles and shaking](AI-Guide.md#particles-and-shaking) | |
| Painted clouds of smoke and fire, glows, rings, stars, and bands behind what moves | `Shvlchck.Graphics` | [Things that burst, painted clouds and bands](AI-Guide.md#things-that-burst-painted-clouds-and-bands) | |
| Finished special effects, such as fire, smoke, explosions, fireworks, hits, moods and water | `Shvlchck.Effects` | [Play an effect](AI-Guide.md#play-an-effect-from-the-library) | |
| Animations from a picture with many frames | `Shvlchck.Animation` | [An animation](AI-Guide.md#an-animation) | |
| Sounds and music from files | `Shvlchck.Audio` | [Sound](AI-Guide.md#sound) | MP3 and OGG files |
| Rain, wind, water, fire, thunder, blasts, steps, hits, magic and rewards that are made while they play and never repeat | `Shvlchck.SoundMaking` | [Sounds that are made while they play](AI-Guide.md#sounds-that-are-made-while-they-play) | Finding out which sounds a game needs |
| Sounds that come from a place, rooms with an echo, doors, and filters such as under water | `SoundMixer.Space` in `Shvlchck.Audio` | [Sounds that come from a place, and rooms](AI-Guide.md#sounds-that-come-from-a-place-and-rooms) | Finding rooms, doors and walls in a level. The game says where they are |
| Songs with states that the game can ask for | `Shvlchck.Music` | [Play a song](AI-Guide.md#play-a-song-of-the-soundtrack-editor) | It does not [choose the song or the state](#music-and-scores-until-then) |
| Voices | `Shvlchck.Voices` | [Speak with a voice](AI-Guide.md#speak-with-a-voice) | Recorded or human voices |
| Menus, lists that scroll | `Shvlchck.Menus` | [Menus](AI-Guide.md#menus) | Columns and pages |
| A page for settings, with lines of the game's own, and a page for keys and buttons | `Shvlchck.Menus` | [A page for settings](AI-Guide.md#a-page-for-settings) · [Let players choose their keys](AI-Guide.md#let-players-choose-their-keys) | Graphics quality, the size of the window, the choice of a screen, and languages |
| Keeping saves and settings beside the game, so that it can be taken along | `Shvlchck.Core` and the page for settings | [Files beside the game](AI-Guide.md#files-beside-the-game) | It works only in exported games |
| The manual inside the game, as a page "How to play" with a list of contents and the player's own keys | `Shvlchck.Manuals`, shown by `Shvlchck.Menus` or `Shvlchck.Panels` | [The manual inside the game](AI-Guide.md#the-manual-inside-the-game) | Animations, searching and several languages |
| The manual as a web page in the download | The [export](Exporting.md#what-is-in-the-zip), from the game's `docs/man/` | [manual](Command-Line.md#manual) | |
| Buttons, sliders and text fields for editors and tools | `Shvlchck.Panels` | [Buttons, sliders and text fields](AI-Guide.md#buttons-sliders-and-text-fields) | [Limits](AI-Guide.md#what-the-controls-cannot-do), such as gamepads |
| Dragging things to places | `Shvlchck.Dragging` | [Drag things to places](AI-Guide.md#drag-things-to-places) | It moves things, but does not keep them. It is no inventory |
| Levels made of tiles, with walls, slopes and ledges | `Shvlchck.TileMaps` | [2D levels](AI-Guide.md#2d-levels) | [Limits](AI-Guide.md#what-the-parts-for-levels-cannot-do) |
| A hero who runs, jumps, falls and drops through ledges, seen from the side | `Shvlchck.Platforming` | [Run and jump](AI-Guide.md#run-and-jump) | Ladders, swimming, jumping off walls |
| Health, swings, rolls, leaps and other moves, hits, touches that hurt, jumping on enemies, warnings, shots, clouds, pushes and a short freeze | `Shvlchck.Fights` | [Fights and crowds](AI-Guide.md#fights-and-crowds) | Fights in which everybody waits for their turn: see `Shvlchck.Battles` |
| Weapons that fire by themselves, beside what the player does | `Shvlchck.Fights` | [Weapons that fire by themselves](AI-Guide.md#weapons-that-fire-by-themselves) | Upgrades that change their numbers while the game runs |
| Enemies seen from above who go around walls and surround the player, up to several hundred at once, or who notice, warn, attack, wait for their turn and give up | `Shvlchck.Enemies` | [Fights and crowds](AI-Guide.md#fights-and-crowds) | Ways around walls for somebody wider than a tile |
| Enemies seen from the side who walk to and fro, hop, fly, or stand and shoot | `Shvlchck.Enemies` | [Fights seen from the side](AI-Guide.md#fights-seen-from-the-side) | Following the hero [through a level](#systems-that-are-missing) |
| Waves of enemies, with easy and hard | `Shvlchck.Enemies` | [Waves and a boss](AI-Guide.md#waves-and-a-boss) | |
| Bosses with stages, whose moves can be learned, and who call others | `Shvlchck.Enemies` | [Waves and a boss](AI-Guide.md#waves-and-a-boss) | Bosses that find a way around walls |
| Things that beaten enemies leave, such as hearts, and enemies that split | `Shvlchck.Enemies` | [Things to pick up](AI-Guide.md#things-to-pick-up-and-enemies-that-split) | They work at once. Keeping them would be an [inventory](#systems-that-are-missing) |
| The boxes of a fight above the picture, and warnings on the ground | `Shvlchck.FightViews` | [See the boxes of a fight](AI-Guide.md#see-the-boxes-of-a-fight) | |
| Walking seen from above, and finding a way around walls | `Shvlchck.TopDown` | [Games seen from above](AI-Guide.md#games-seen-from-above) | [Limits](AI-Guide.md#what-the-parts-for-games-seen-from-above-cannot-do) |
| Going from one area to another | `Shvlchck.Travel` | [Go to another area](AI-Guide.md#go-from-one-area-to-another) | |
| Talking to people, with answers to choose | `Shvlchck.Conversations` | [Talk to people](AI-Guide.md#talk-to-people) | |
| Saved games, and remembering facts and numbers | `Shvlchck.SavedGames` | [Save the game](AI-Guide.md#save-the-game) | It remembers what the game tells it. It is no inventory and no list of quests |
| Stories in scenes, with choices | `Shvlchck.Scenes` | [Stories](AI-Guide.md#stories-with-scenes-and-large-figures) | [Limits](AI-Guide.md#what-the-parts-for-stories-cannot-do) |
| Large people with feelings | `Shvlchck.Figures` | [A person with two feelings](AI-Guide.md#a-person-with-two-feelings) | The same limits |
| Reach, sight and pointing on a grid, and the view over a map | `Shvlchck.Grids` | [Games with turns on a grid](AI-Guide.md#games-with-turns-on-a-grid) | [Limits](AI-Guide.md#what-the-parts-for-games-with-turns-cannot-do), such as hexagons |
| Battles in turns on a map: steps, blows, throws, charges, pushes, conditions, aims, and an opponent that plays by itself | `Shvlchck.Battles` | [Battles in turns](AI-Guide.md#battles-in-turns) | [Limits](AI-Guide.md#what-the-parts-for-games-with-turns-cannot-do), such as chance and cover |
| A computer opponent for games with turns | `Shvlchck.TurnPlanning` | [A computer opponent](AI-Guide.md#a-computer-opponent) | More than two sides, and good chess |
| Balls and turning bodies on 3D ground | `Shvlchck.Physics` | [Physics](AI-Guide.md#physics) | [Limits](AI-Guide.md#what-the-physics-cannot-do), such as 2D physics and surfaces that turn |
| Cars | `Shvlchck.Cars` | [A car](AI-Guide.md#a-car) | [Limits](AI-Guide.md#what-the-parts-for-cars-and-roads-cannot-do) |
| A camera behind a car or something else that turns | `Shvlchck.ChaseCameras` | [A camera behind the car](AI-Guide.md#a-camera-behind-the-car) | |
| Things that float on water: crates, logs, boats and balls | `Shvlchck.Floating` | [Waves, rivers and things that float](AI-Guide.md#waves-rivers-and-things-that-float) | Boats that steer or fill with water, and people that swim |
| Roads, the land beside them, and where on the road something is | `Shvlchck.Roads` | [A road from a few points](AI-Guide.md#a-road-from-a-few-points) | Crossings, bridges and tunnels |

## Systems that are missing

The engine has none of these. A game that needs one stops here. This list has the ones that are asked for most, and **a system that is in neither table is missing too.** Those with "planned" will come to the engine later. Until they are in the table above, they are missing like the others.

| Missing system | Also called | Closest parts of the engine | A game that works without it |
|---|---|---|---|
| An inventory (planned) | Items, equipment, backpack, loot | `Shvlchck.Dragging`, the list in `Shvlchck.Menus`, `Shvlchck.SavedGames` | Things that count or work as soon as they are touched |
| Quests, doors, keys and chests (planned) | Missions, tasks, journal, locks, treasure chests | Facts in `Shvlchck.Conversations` and `Shvlchck.SavedGames` | One goal for each level, or a story in scenes |
| High scores and lists of best times (planned) | Leaderboards, rankings | `PlayerFiles` in `Shvlchck.Core` | One best score or time, [as described below](#music-and-scores-until-then) |
| Music that follows the game by itself (planned) | Adaptive music, music director | `SongPlayer` in `Shvlchck.Music` | One song, or states that the game asks for, [as described below](#music-and-scores-until-then) |
| Shops and money | Trading, currency, upgrades to buy | `Shvlchck.Menus`, `Shvlchck.Conversations` | Points that only count |
| Experience and skills | Leveling up, skill trees, attributes | `Shvlchck.SavedGames` | Levels that get harder |
| Crafting, building and farming | Recipes, base building, growing plants | `Shvlchck.Grids`, `Shvlchck.TileMaps` | Levels that are finished from the start |
| Battles with chance, cover, hidden people, or more than two sides | Hit chances, fog of war, overwatch | `Shvlchck.Battles` | A battle in which everything can be foreseen |
| Battles in turns without a map | A party in a row, as in many role-playing games | `Shvlchck.Battles`, which needs a map | A battle on a small map |
| Races against computer drivers | Opponents, places, overtaking | `Shvlchck.Cars`, `Shvlchck.Roads` | Driving alone against the clock |
| 2D physics | Falling and stacked boxes, ropes, ragdolls | `Shvlchck.TileMaps`, `Shvlchck.Physics` for balls in 3D | Boxes that stop at walls, or balls in 3D |
| Turning things that balls hit | Windmill blades, pinball flippers, rotating paddles | `MovingSurface` in `Shvlchck.Physics`, which only slides | A gate or a platform that slides in time. Blades that are only drawn |
| Finding a way in a level seen from the side | Platformer AI | `Shvlchck.TileMaps` | Things that turn around at an edge |
| Several players | Networks, online play, split screen, two gamepads | `Shvlchck.Platform` | Players who take turns |

Some of our games in `games/prototypes/` have such systems of their own, because [the engine grows through them](#the-engines-own-games). They are not part of the engine, so do not use or copy them.

### Music and scores until then

These two are small, so it is tempting to write them. A game does not have to stop for them if it does only this:

- **Music:** play one song, and call `SetState` or play a stinger directly where something happens in the rules, as [the guide](AI-Guide.md#play-a-song-of-the-soundtrack-editor) shows. Going from one song to another as it shows there is fine too. Do not write a class that watches the game, decides which mood, song or state fits, and waits for the right moment to change.
- **Scores and times:** keep one best number for the game or for each level, as `BestScore` does in [the guide](AI-Guide.md#what-is-kept-for-the-player). Do not write a list with several places, names or dates.

If the user's description asks for more than that, the system is missing: stop and ask.

## Ask for a missing system

Fill in one of these for each missing system and give it to the user. The user decides whether to send it to us, as [an issue on GitHub](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/issues). Do not send it yourself.

```text
MISSING SYSTEM: <its name, such as "inventory">

The game: <one or two sentences about the game>
What the game needs it for: <what the player does with it>
What it must be able to do:
- <one thing on each line, only what this game needs>
What it does not need: <what other games may have, but this one does not>
Closest parts of the engine: <libraries and types that you found, and what they lack>
The game without it: <the version that you suggested to the user>
Engine version: <the version on the badge in the engine's README.md>
```

## A game that begins as a copy

The rule is the same for a game that somebody starts by copying one from `games/`. A prototype that is copied to `games/<Name>` ends up one folder less deep, so every path in it that leads out of the game's folder needs one `../` less. A copy may keep what the copied game has, and you may change its rules, data, levels, texts and pictures. Do not add a system that the engine does not have, do not bring one over from another game, and do not grow one that came with the copy. In the list at the end, name the systems that came with the copy.

## The engine's own games

There is one exception. The games with which we grow the engine build new systems first, and what proves itself moves into the engine later. This is only for a game with steps of its own in [the plan of the engine](../dev/Engine-Design.md#steps), which its owner has agreed to. [How we add a game](../dev/Adding-a-Game.md) describes that.

A game in a folder of its own is never one of them. Neither is a game only because it is in `games/`, or because its description asks for something new.

***

❰ [Back to the manual](README.md)
