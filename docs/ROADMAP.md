❰ [Back to repository main page](../README.md)

<div align="center">

  <img src="../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Roadmap</h1>

</div>

SHVLCHCK is built in steps, and each one ends with something to see. There are no dates. [The plan](dev/Plan.md) has the steps that come next, [the engine design](dev/Engine-Design.md) says what the engine has today, and [known issues](KNOWN-ISSUES.md) lists what is missing or untested today.

## Done

| Step | What it gave |
|---|---|
| 1 | A window and the game loop |
| 2 | A program exported as a single file |
| 3 | Sprites and a 3D shape in one scene |
| 4 | Game data outside the code, with clear errors |
| 5 | Fixin', then called Breakout, playable with keyboard, mouse and gamepad |
| 6 | Sound, text and menus |
| 7 | Running and testing a game without a window, and a guide for AI models |
| 8 | Fixin' exported as a game that players can start |
| 9 | A second game, Paddle Duel, built from the guide alone |
| 10 | This front page, manual, roadmap and list of known issues |
| 11 | What the first two games taught us, and a corrected plan |
| 12 | A camera that keeps a whole field visible, tests that can check sounds, and less code in each game |
| 13 | [A marble](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/MarbleRun) that rolls over a plain test course, the first part of the marble game below |
| 14 | A moving platform, a bumper and loose marbles on the same course |
| 15 | Light, shadows and standing sprites on the course |
| 16 | Three courses with a clock, checkpoints and a finish: the first [marble game](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/MarbleRun) that can be won and lost |
| 17 | Menus, settings and best times in the [marble game](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/MarbleRun), with menus that any game can use |
| 18 | Sounds, a tune, scenery and small effects in the [marble game](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/MarbleRun), and a command that makes simple sounds from descriptions |
| 18b | Smooth edges on the walls of the [marble game](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/MarbleRun), which any game can turn on |
| 19 | [Physics](man/README.md#physics) and a following camera that any game can use, and the [marble game](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/MarbleRun) as a download |
| 20 | [Music](man/README.md#sound) whose intro plays only once |
| 21 | A new library that makes a song of the Soundtrack Editor sound exactly as in the editor, and a command that saves it as a WAV file |
| 22 | Songs of the Soundtrack Editor [play in a game](man/README.md#sound), which can follow their beat and layers. A [jukebox](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/Jukebox) shows it |
| 23 | Songs that change with the game: states that bring layers in and out, short tunes for events, a break and an end. The [jukebox](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/Jukebox) has a button for each |
| 24 | The [jukebox](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/Jukebox) as a download, which plays any project of the Soundtrack Editor that is dragged onto its window. Any game can take files that way |
| 25 | A plain box that [runs and jumps](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/Spadework) through a test room with slopes and ledges, the first part of the platformer below |
| 26 | The hero of the platformer, whom a program draws as pixel art from text files, with 22 animations that follow the controls |
| 27 | [Pixel art](man/AI-Guide.md#pixel-art) that stays crisp in a window of any size, for any game, and a long level for the platformer with a camera that follows the hero |
| 28 | The world of the platformer: ground, slopes, ledges, loose earth, plants and two backgrounds, drawn by a program from text files |
| 29 | [Things to do](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/Spadework/manual/README.md#what-there-is) in the platformer: digging, moving platforms, spikes, three kinds of creatures, seeds, a golden egg, checkpoints and an exit |
| 30 | Three [levels](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/Spadework/manual/README.md#the-levels) for the platformer, with a golden egg hidden in each |
| 31 | [Menus, sounds](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/Spadework/manual/README.md#the-menus), small effects and kept progress for the platformer |
| 32 | [Music](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/Spadework/manual/README.md#change-the-music) for the platformer that reacts to danger |
| 33 | The [platformer](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/Spadework) as a download, and [parts for 2D levels](man/README.md#2d-levels) that any game can use: tile maps, animations, a camera and scrolling backgrounds |
| 34 | A smaller game that new games start from, with a title, a pause and a result screen |
| 35 | A woman made of plain shapes who [walks around a test area](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/DeepSett) seen from above, the first part of the game below |
| 36 | The same woman in finished pixel art. She runs, walks and turns smoothly, seen from [16 sides](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/DeepSett/manual/README.md#how-she-is-drawn) |
| 37 | [Fighting](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/DeepSett/manual/README.md#fighting): she swings the shovel and rolls away from rats, boars and toads, each with a warning before it attacks |
| 38 | [A village, a forest and a burrow](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/DeepSett/manual/README.md#the-areas) in pixel art, with animated enemies, five villagers and a small bird that will show the way |
| 38b | Games that are made in [a folder of their own](man/README.md#where-a-game-can-be), without changing the engine, and [a prompt](man/New-Game-Prompt.md) for AI models that make them |
| 39 | [Ways between the areas](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/DeepSett/manual/README.md#the-areas), campfires to rest at, and [three saved games](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/DeepSett/manual/README.md#saved-games) that can be continued |
| 40 | [Conversations](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/DeepSett/manual/README.md#talking) with choices, and five villagers who remember what was said |
| 41 | [Items and quests](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/DeepSett/manual/README.md#items-and-quests): digging, chests, a gate that needs a key, an inventory, and a quest page with two small test quests |
| 42 | [The fight against the giant honey badger](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/DeepSett/manual/README.md#the-giant-honey-badger) in three stages, which digging wins and not hitting |
| 43 | [The whole adventure](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/DeepSett) of Deep Sett from start to end, with its story, two quests and a honeyguide that gives hints |
| 44 | [Sounds](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/DeepSett/manual/README.md#sounds-and-effects), dust and sparks, a volume setting and a screen at the end of Deep Sett |
| 45 | [Music](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/DeepSett/manual/README.md#music) for each place of Deep Sett, which changes in a fight, and a fade from one song to the next |
| 46 | [Deep Sett](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/DeepSett) as a download, and [parts for games seen from above](man/README.md#games-seen-from-above) that any game can use: walking, areas, saved games and conversations |
| 47 | A gray car that [drives around a test area](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/Roadworks) with hills, a banked curve, a ramp and walls, the first part of the racing game below |
| 48 | [Three tracks](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/Roadworks/manual/README.md#the-tracks) for it, with laps, a clock, checkpoints and best laps |
| 49 | [Races](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/Roadworks/manual/README.md#races) against three computer drivers, with a countdown, places and results. Things such as cars push each other |
| 50 | [The look of the racing game](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/Roadworks/manual/README.md#change-how-it-looks): buggies, the hero, scenery on three tracks and dust, and [a sky and a haze](man/AI-Guide.md#sky-and-haze) that any 3D game can use |
| 51 | [Menus and sounds](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/Roadworks) for the racing game: a title, car colors, results, best race times, a map, a speed dial, and engines that can be heard |
| 52 | [Music](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/Roadworks/manual/README.md#music) for the racing game that follows the menus, the race and the last lap |
| 53 | [Roadworks](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/Roadworks) as a download, and [parts for games with cars](man/README.md#cars-and-roads) that any game can use: cars, a camera behind them, and roads from a few points |
| 54 | A small battle on a grid in which one person [leads both sides](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/TurnedEarth) with the mouse, the first part of the strategy game |
| 55 | Ditches, heaps, special actions, raiders who come out of holes, and [hidden areas](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/TurnedEarth/manual/README.md#what-each-side-sees) in the strategy game |
| 56 | A [computer opponent](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/TurnedEarth/manual/README.md#the-raiders-turn) that plans ahead, on three levels, in the strategy game |
| 57 | A program that plays [thousands of battles](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/TurnedEarth/source/docs/balance.md) of the strategy game against itself, and new numbers for its people |
| 58 | The [giant honey badger](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/TurnedEarth/manual/README.md#the-giant-honey-badger) in the strategy game, on a test map |
| 59 | The [three battles](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/TurnedEarth/manual/README.md#the-three-battles) of the strategy game, on three levels |
| 60 | The strategy game [in pixel art](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/TurnedEarth/manual/README.md#what-the-marks-and-signs-mean), and ground that fits together at its edges for every game with a tile map |
| 60b | [Night, lamps, glow and color moods](man/AI-Guide.md#night-lamps-and-glow) for every game, and [the light](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/TurnedEarth/manual/README.md#change-the-light) of the three battles |
| 60c | [Particles and a view that shakes](man/AI-Guide.md#particles-and-shaking) for every game, and [flying earth, dust and fireflies](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/TurnedEarth/manual/README.md#change-what-flies) in the strategy game |
| 61 | The [story, menus, saving](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/TurnedEarth/manual/README.md#the-story-the-menus-and-saving) and sounds of the strategy game |
| 62 | [Music](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/TurnedEarth/manual/README.md#the-music) for the strategy game that follows the battle |
| 63 | [Turned Earth](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/TurnedEarth) as a download, and [parts for games with turns](man/README.md#games-with-turns) that any game can use: ways and sight on a grid, a view over a map, a computer opponent, and a tool that measures games |
| 64 | The rules of the card game and [cards that can be dragged](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/CallASpade) over a 3D table, on which one person plays both sides |
| 65 | [A computer opponent that guesses what is hidden](man/AI-Guide.md#guess-what-is-hidden) for any game with turns, and [three levels](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/CallASpade/manual/README.md#the-computer) of it in the card game |
| 66 | [An evening of five games](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/CallASpade/manual/README.md#the-evening) in the card game, with opponents who play in their own ways, and progress that saves itself |
| 67 | [Cards that move](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/CallASpade/manual/README.md#movement) like things on a table, [smaller copies of pictures](man/AI-Guide.md#draw) for what is far away, and [a value that follows a goal](man/AI-Guide.md#a-value-that-follows-a-goal), for any game |
| 68 | The [look of the card game](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/CallASpade/manual/README.md#the-evening): pixel art cards, a room on a winter evening, and five opponents whose faces react to what happens on the table |
| 69 | The [story](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/CallASpade/manual/README.md#the-story), menus, [sounds and music](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/CallASpade/manual/README.md#sounds-and-music) of the card game |
| 70 | [Call a Spade](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/CallASpade) as a download, and two parts that any game can use: [drag and drop](man/AI-Guide.md#drag-things-to-places), and [things that follow a goal softly](man/AI-Guide.md#a-value-that-follows-a-goal) with their place, turn and size |
| 71 | [Voices](man/AI-Guide.md#speak-with-a-voice) that are made while a game runs, for any game, and [a small program](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/Voices) in which the cast of the next game speaks. Echoes, sounds that can be stopped early, and music that gets quieter for a voice |
| 72 | The [first scene of "Well, Spoken"](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/WellSpoken) with plain figures. Words appear with the voice, and a player can go back, skip, look at everything said and continue at every line |
| 73 | The [whole story of "Well, Spoken"](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/WellSpoken/manual/README.md#the-story), still with plain figures: five chapters, three endings, and a jar that the next story begins with |
| 74 | The [people of "Well, Spoken"](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/WellSpoken/manual/README.md#look-at-the-people-and-places) as large pixel art. They breathe, look at each other, show feelings and move their mouths with the voices |
| 75 | The [places and jars of "Well, Spoken"](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/WellSpoken/manual/README.md#change-a-place), with light, weather and things that change with the story. Jars are opened by hand |
| 76 | The [menus, sounds and music of "Well, Spoken"](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/games/WellSpoken/manual/README.md#settings), with three saved stories, chapters and its own song |
| 77 | ["Well, Spoken"](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/WellSpoken) as a download, and two parts that any game can use: [scenes](man/AI-Guide.md#a-scene) and [large people with feelings](man/AI-Guide.md#a-person-with-two-feelings) |
| 78 | The start of [SFXEDTR](../editors/SFXEDTR/README.md), and [buttons, sliders and text fields](man/AI-Guide.md#buttons-sliders-and-text-fields) for any tool |
| 79 | [The library of SFXEDTR](../editors/SFXEDTR/docs/man/README.md), in which effects can be changed while they play, and [a way to play them](man/AI-Guide.md#play-an-effect-from-the-library) in any game |
| 80 | [Light that is brighter than white](man/AI-Guide.md#light-that-is-brighter-than-white), [a blurred background, and pictures that bend](man/AI-Guide.md#blur-the-background-and-bend-the-picture), for any game |
| 81 | [Lamps in a world with depth](man/AI-Guide.md#lamps-in-a-world-with-depth), to all sides or as a cone |
| 82 | [Fire, smoke, explosions and fireworks](../editors/SFXEDTR/docs/man/Fire-Hits-and-Magic.md#fire-smoke-and-blasts), in 2D and 3D, and SFXEDTR as a download |
| 82b | [A shelf of cartridges](../editors/Shelf/docs/man/README.md) that starts SFXEDTR or makes a new game, and [a page about AI agents](man/New-Game-Prompt.md) for beginners |
| 83 | [Building effects from parts](../editors/SFXEDTR/docs/man/Saving.md#begin-a-new-effect) in SFXEDTR, and nine variations of any effect |
| 84 | [Swings, shots and hits](../editors/SFXEDTR/docs/man/Fire-Hits-and-Magic.md#swings-shots-and-hits), and [a way to make a hit feel strong](man/AI-Guide.md#make-a-hit-feel-strong) in any game |
| 85 | [Beams, lightning, shields, portals and conditions](../editors/SFXEDTR/docs/man/Fire-Hits-and-Magic.md#magic), with patterns that can be mixed, and [a way to cast them](man/AI-Guide.md#cast-a-spell) in any game |
| 86 | [Things that break and dissolve, looks of the whole picture and scene changes](../editors/SFXEDTR/docs/man/Fire-Hits-and-Magic.md#break-and-dissolve), and [a way to use them](man/AI-Guide.md#break-dissolve-and-change-the-picture) in any game |
| 87 | [Rewards and signs](../editors/SFXEDTR/docs/man/Fire-Hits-and-Magic.md#rewards-and-signs), such as coins, confetti and a countdown |
| 87b | [A page on which players choose their keys](man/AI-Guide.md#let-players-choose-their-keys), for any game |
| 88 | [Water that mirrors the world](man/AI-Guide.md#water-that-mirrors-the-world), with rings, for any game with depth |
| 89 | [The sea, rivers, waterfalls and splashes, and things that float](man/AI-Guide.md#waves-rivers-and-things-that-float), for any game with depth |
| 90 | [Metal, glass, wood, stone and ground](man/AI-Guide.md#metal-glass-wood-and-ground) that mirror what is around them, for any game with depth |
| 91 | [Sun, moon, clouds, a time of day, fog on the ground and beams of light](man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day), for any game with depth |
| 92 | [Wind with gusts, grass, swaying trees and flags](man/AI-Guide.md#wind-grass-trees-and-flags), for any game with depth |
| 93 | [Rain, snow, hail, ash and thunderstorms](man/AI-Guide.md#rain-snow-and-thunderstorms), and a world that gets wet and white |
| 94 | [Footprints, wheel tracks, trodden grass and fog that parts](man/AI-Guide.md#footprints-tracks-and-fog-that-parts), for any game with depth |
| 95 | [Water, rain, snow, fog, slime and jelly in 2D](man/AI-Guide.md#water-weather-slime-and-jelly-in-2d), smoothly or in the pixels of the art |
| 96 | [Sounds of rain, wind, water, fire, thunder, blasts, steps, hits, magic and rewards](man/AI-Guide.md#sounds-that-are-made-while-they-play), which are made while a game runs and never repeat |
| 97 | [Sounds that come from a place](man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms), in 2D and 3D, with rooms that echo, doors, and filters such as behind a wall or under water. In [SFXEDTR](../editors/SFXEDTR/docs/man/Sounds.md#rooms-and-a-yard), a noise can be dragged from room to room |
| 98 | [A timeline](../editors/SFXEDTR/docs/man/Timeline-and-Curves.md) in SFXEDTR, on which the parts of an effect are moved and stretched, and [curves drawn by hand](../editors/SFXEDTR/docs/man/Timeline-and-Curves.md#curves) |
| 99 | [Scenes with several effects](../editors/SFXEDTR/docs/man/Scenes.md) and [a tour](../editors/SFXEDTR/docs/man/Scenes.md#the-tour) in SFXEDTR, a table of all effects for AI models, and the effects in the prompt for a new game |
| 100 | [A detailed manual of SFXEDTR](../editors/SFXEDTR/docs/man/README.md) with pictures, animations and four walkthroughs, for somebody who has never seen an editor |
| 101 | [A page for settings](man/AI-Guide.md#a-page-for-settings) in new games, [games that can be taken along](man/Exporting.md#a-game-that-can-be-taken-along) with their saves, and [manuals as web pages](man/Command-Line.md#manual) in every download |
| 102 | [The manual inside the game](man/AI-Guide.md#the-manual-inside-the-game), as "How to play" in new games, and with F1 in SFXEDTR and the shelf |
| 103 | [Fights and a crowd](man/AI-Guide.md#fights-and-enemies) for any game: health, swings, rolls and pushes from files, and hundreds of enemies that surround the player. The first Common Ground, our example game of that time, showed it |
| 104 | [Enemies that notice, warn, attack and give up](man/AI-Guide.md#fights-and-enemies), with shots and clouds, and [a view of the boxes of a fight](man/AI-Guide.md#see-the-boxes-of-a-fight). Rats, boars and toads attacked on the green in the first Common Ground |
| 105 | [Running and jumping](man/AI-Guide.md#run-and-jump) for any game, and [fights seen from the side](man/AI-Guide.md#fights-seen-from-the-side) with throwing, jumping on enemies, and enemies that walk to and fro, hop, fly or shoot. It had them on its hillside |
| 106 | [Waves, and bosses with stages](man/AI-Guide.md#waves-and-a-boss), [things to pick up](man/AI-Guide.md#things-to-pick-up-and-enemies-that-split), and [weapons that fire by themselves](man/AI-Guide.md#weapons-that-fire-by-themselves). In the first Common Ground, the green was a whole round with a badger at its end, and a boar guarded the flag of the hillside |
| 107 | [Battles in turns](man/AI-Guide.md#battles-in-turns) on a map, with a preview of every action and a computer opponent. It had one in its yard |
| 108 | [Music that follows the game](man/AI-Guide.md#music-that-follows-the-game) and [lists of the best results](man/AI-Guide.md#a-list-of-the-best-results) for any game, with a page for them. Common Ground has both, and eight finished games used them at the time |
| 109 | [Quests, doors, keys and chests](man/AI-Guide.md#quests-doors-keys-and-chests), and a check that a game can be finished. The lane in the first Common Ground led through the other three corners |
| 110 | [Which kind of game needs which parts](man/AI-Guide.md#fights-and-enemies), new games that start from a corner of Common Ground, until [`add`](man/Command-Line.md#add) took their place, and its cartridge on the shelf |
| 112b | Everything in Common Ground that another game could use is in the engine now: [maps with fences that join](man/AI-Guide.md#draw-a-map-seen-from-above), [heroes, enemies and hearts](man/AI-Guide.md#draw-heroes-enemies-and-hearts), and [battles in turns that show themselves](man/AI-Guide.md#show-a-battle) |
| 113 | [The engine's intro video](man/Exporting.md#show-the-engines-intro) at the start of a game, full or short, when the game asks for it. Any key skips it |
| 114 | [Pictures of people that stand upright](man/AI-Guide.md#sprites-that-stand-in-a-3d-world) in a 3D world and are not squashed when the camera looks down. The first step of [ActionRoguelite](../games/prototypes/ActionRoguelite/docs/man/README.md) shows it: a lit room and a heroine to walk around with |
| 115 | [People made of several sprites](man/AI-Guide.md#sprites-that-stand-in-a-3d-world) that count as one thing. In ActionRoguelite, the heroine runs, turns and swings at her joints, with a shovel or a pickaxe |
| 116 | [Signs on the ground of a 3D world](man/AI-Guide.md#show-the-warnings) that lie below everybody. In ActionRoguelite, she fights clods and rats in the lit room, rolls through them and digs holes that hold them |
| 117 | [Tunnels that are different every night](../games/prototypes/ActionRoguelite/docs/man/README.md#a-night-in-the-tunnels) in ActionRoguelite, with 25 rooms, ways to choose, resting places, and saving at each room. A check goes through all 10,000 nights |
| 118 | [Upgrades after each fight](../games/prototypes/ActionRoguelite/docs/man/README.md#upgrades) in ActionRoguelite, 20 of them on cards, with a third tool, three jars, bricks, and a boar, a toad and a lantern mole |
| 119 | [A bag, a storage chest and things to wear](../games/prototypes/ActionRoguelite/docs/man/README.md#the-bag-and-what-she-wears) in ActionRoguelite. For any game, keys and gamepads now go [up, down, left and right through a field of squares](man/AI-Guide.md#drag-things-to-places), and [saved games](man/AI-Guide.md#save-the-game) keep what lies in each square |
| 120 | [A village that grows](../games/prototypes/ActionRoguelite/docs/man/README.md#the-village) in ActionRoguelite, from the bricks and the lost things that the heroine brings home |
| 121 | [The Landlord](../games/prototypes/ActionRoguelite/docs/man/README.md#the-landlord) in ActionRoguelite, a boss with three stages whose walls move and whom only a bell dazes. Any game can now [put an enemy somewhere else](man/AI-Guide.md#fights-and-enemies) during a fight |
| 122 | [Everybody drawn and moving](../games/prototypes/ActionRoguelite/docs/man/README.md#the-bag-and-what-she-wears) in ActionRoguelite. The heroine wears the hats and boots that she finds, and the villagers look at her and talk |
| 123 | [Three kinds of tunnel and a finished village](../games/prototypes/ActionRoguelite/docs/man/README.md#the-lights) in ActionRoguelite, each place in its own light, and an effect for everything that happens. The library of SFXEDTR has four more effects from it: honey that splashes, something picked up, light from a chest, and flames on the ground |
| 124 | [The story](../games/prototypes/ActionRoguelite/docs/man/README.md#the-story) of ActionRoguelite: why she goes down and how it ends, the Landlord's letters, villagers with something new after each night, music, and sounds with the echo of each place. Only the middle view is left |
| 125 | [The new parts in the engine](man/AI-Guide.md#rooms-in-3d), for any game: rooms in 3D from a map, people with joints, rooms that are different each time, [a bag and a chest](man/AI-Guide.md#things-in-a-bag-and-a-chest), numbers and upgrades, warnings in 3D, and traps. [Common Ground](../games/Spaces/docs/man/README.md) shows them. ActionRoguelite is ready for its release |

All of it was made and tried on Windows.

All six rounds of SFXEDTR are complete, and with steps 101 and 102 they are released as 26.12.9.0. [Enemies and fights, and games whose files players can change](#after-that-the-next-games) are built. [ActionRoguelite](#actionroguelite), the first of [eleven games](#after-that-the-next-games), is built, and its code review is done. Version 27.1.0.0 has all of this. [The foundation round](#the-foundation-round) after it is done and released as 27.1.1.0. Now [three jobs](#after-that-the-next-games) run at the same time.

## The special effects editor

SFXEDTR is an editor for special effects. You open a library, pick an effect, change it while it plays, and save it or copy it into a game. You can also build one from parts. It takes the place of the planned "Demo Scenes".

Its first round is done: [the editor](../editors/SFXEDTR/README.md) can be downloaded and has a library with 326 effects, such as fire, explosions, fireworks, swings, shots, hits, magic, things that shatter or burn away, lamps, moods, scene changes and rewards. They can be changed, saved and copied into a game. The engine can now show light that is brighter than white, blur the background, bend the picture for hot air and shock waves, and light a world with depth with lamps. A shelf of cartridges starts it or makes a new game.

The second round is built: an effect can be built from nothing, out of parts that are ready, and there are swings, shots, hits, magic, things that break and dissolve, scene changes and rewards. The third round is built too: [water](../editors/SFXEDTR/docs/man/Water.md), with a lake, a pond, a pool and puddles, the sea, rivers with a waterfall, splashes, and things that float, and [materials](../editors/SFXEDTR/docs/man/Materials.md), such as metal, glass, wood, stone, lava and grass. The fourth round is built as well, with [skies](../editors/SFXEDTR/docs/man/Sky-and-Weather.md#skies), fog and beams of light, with [wind and grass](../editors/SFXEDTR/docs/man/Sky-and-Weather.md#wind-and-grass), with [rain and snow](../editors/SFXEDTR/docs/man/Sky-and-Weather.md#rain-and-snow), and with [footprints and tracks](../editors/SFXEDTR/docs/man/Sky-and-Weather.md#footprints-and-tracks). [Water and weather in 2D](../editors/SFXEDTR/docs/man/Flat-Games.md) are the last part of it. The fifth round is built, with [sounds](../editors/SFXEDTR/docs/man/Sounds.md) of weather, water, fire, thunder and steps, and with rooms for them. The sixth and last round has given [a timeline](../editors/SFXEDTR/docs/man/Timeline-and-Curves.md), curves drawn by hand, [scenes](../editors/SFXEDTR/docs/man/Scenes.md), a tour, and [a detailed manual](../editors/SFXEDTR/docs/man/README.md) with pictures and animations.

The six rounds left time after each one to try the effects and adjust them.

| Round | Steps | What it will give |
|---|---|---|
| 1 | 78 to 82b | The editor with its library, light brighter than white, lamps in 3D, fire, smoke, explosions and fireworks. And a menu with cartridges that starts the editor or makes a new game |
| 2 | 83 to 87b | Building effects from parts, hits, magic, things that break and dissolve, changes of scene, and rewards. Gamepads that vibrate, and keys that players choose |
| 3 | 88 to 90 | Lakes, rivers and the sea, metal, glass, polished wood and lava, and gravel and grass on the ground |
| 4 | 91 to 95 | Sky, wind, rain and snow, footprints, fog that parts, and water in 2D |
| 5 | 96 and 97 | Sounds of weather, water, fire and steps, all made by ourselves, rooms for them, and sounds that come from a place |
| 6 | 98 to 100 | A timeline, scenes with several effects, the finished editor, and a very detailed manual with pictures and animations of every page |

**Steps 101 and 102 come right after them, before the release.** Both are built. Step 101 has given new games three things:

- **One settings page from the engine,** with the parts Sound, Picture, Controls and Game. A game leaves out what it does not need, and adds its own lines under Game.
- **Portable mode.** When a folder `data/` is beside the game, saves and settings go in there, and the whole game can be moved with them. A button in the settings turns it on and off.
- **The manual as a web page, and a short `README.txt`,** beside the game in its download. The engine and the editors get their manuals as web pages too, also here in the repository.

Open `docs/index.html` for the engine and editor manuals and links to the games on GitHub. [The manual command](man/Command-Line.md#manual) makes this start page.

Step 102 has put the manual inside: a "How to play" page in new games, and the manual inside SFXEDTR and the shelf.

New games get the settings page, portable mode and **How to play** from [Blank](../games/Blank/docs/man/README.md). Starter, Common Ground and ActionRoguelite have them too. The games in the archive stay as they are. **Graphics quality** in low, medium and high comes soon after it. Without a date yet: window size, choice of screen, a limit for pictures per second, colors for color-blind players, stick sensitivity, and languages.

[The editors](dev/systems/Editors.md) and [Effects](dev/systems/Effects.md) say what holds today, and the plan [lists other work](dev/Plan.md#not-in-a-step-yet) that has no step yet.

An effect is something the engine can do, such as rain. A recipe is a file with values for it, such as a drizzle or hard rain. Four rules say how SFXEDTR grows together with the games:

1. **A game needs a new effect,** such as rain. The effect is added to the engine, the game uses it from there, and SFXEDTR is updated to use it too.
2. **A game needs a new recipe,** such as a drizzle. The recipe is added to the game, and SFXEDTR is updated to include it.
3. **A game needs an effect that exists.** It uses the one in the engine.
4. **A game needs a recipe that exists.** It copies the recipe from SFXEDTR.

## After that: the next games

Two things came first after 26.12.9.0.

1. **Enemies and fights in the engine,** in [nine steps](#enemies-and-fights), that any game can use. The first Common Ground grew along with them. All nine steps are built.
2. **Players can change a game's files,** in step 112, which is built. In a game that is not portable, the values it was exported with count, unless the player adds files to a folder `mods/`. A portable game puts everything that can be changed into `data/game/`, the story too, beside its saves and settings. The C# code and the shaders stay inside. An update keeps the files that the player really changed and renews the rest, and `mods/` counts before `data/`. When the game stops being portable, the saves and settings go back to their usual place, `data/` is packed into an archive beside the game, and only then deleted. Best scores are the same with and without changed files.

### Enemies and fights

| Step | What it gives | State |
|---|---|---|
| 103 | Health, moves, pushes, and a crowd of 300 | Built |
| 104 | Enemies that notice, warn, strike and give up, with shots and clouds | Built |
| 105 | Running, jumping and shooting seen from the side, and enemies for it | Built |
| 106 | Waves, bosses with stages, and things to pick up | Built |
| 107 | Battles in turns on a grid | Built |
| 108 | Music that follows the game, high scores and best times | Built |
| 109 | Quests, doors, keys and chests | Built |
| 110 | The guide, and new games that start from Common Ground | Built |
| 111 | A trial: another AI model makes three small games with all of it | Built |

These steps are released together with ActionRoguelite. Until then they get no review, refactoring or documentation round of their own, as csb decided on 2026-12-30. [Fights](dev/systems/Fights.md) says what holds today.

### The games

After [the foundation round](#the-foundation-round) come three jobs at the same time, as csb decided on 2027-01-01: [Aetherfall 2b](#aetherfall-2b), [the Soundtrack Editor](#the-soundtrack-editor) and [Survive This! 3](#survive-this-3). Then the list goes on with CarRacing2:

| # | Game | Kind | The big new thing | The little new things |
|---|---|---|---|---|
| 1 | ActionRoguelite | New | Dungeons that change, figures moved at the joints | True inventory, a village that grows |
| 2 | CarRacing2 | Sequel to Roadworks | Realistic 3D models | Engine sounds, rain on the road |
| 3 | Adventure3D | New | 3D characters that move | A camera that avoids walls, climbing |
| 4 | TurnBasedStrategy2 | Sequel to Turned Earth | XCOM style in 3D, with cover | Chance to hit, soldiers you keep between battles |
| 5 | CoopBrawler | New | Two players, two gamepads | Combos, picking up and throwing things |
| 6 | Platformer2 | Sequel to Spadework | Mega Man style, with weapons and big bosses | Weapons won from bosses, choosing the level order |
| 7 | EndlessWorld2D | New | A generated world you can dig anywhere | Flowing water and sand, placing blocks |
| 8 | CardGame2 | Sequel to Call a Spade | [Aetherfall 2b](#aetherfall-2b) takes its place | A map with a choice of paths is left for a later card game |
| 9 | ShopLife | New | Shops, crafting, daily routines | Growing crops, seasons |
| 10 | RolePlayingGame2 | Sequel to Deep Sett | A party of heroes and experience levels | Equipment, a world map |
| 11 | RealTimeStrategy | New | Hundreds of units, building a camp | Fog over unexplored land, a small overview map |

Only the first three are firm. The list is looked at again after each game. These rules hold for it:

- Sequels and new prototypes alternate.
- Each game gets one big new thing and one or two little ones. ActionRoguelite is the exception, because its look needs the new figures.
- The name of a prototype says what it is. A game can still have another title on its title screen.
- The originals stay as they are.
- Games 2, 3 and 4 stay in a row, because each needs the 3D models or characters of the one before. Game 7 needs the running and jumping of game 6, and game 10 needs the shops of game 9.

### ActionRoguelite

Formerly Not Sett in Stone. A dungeon game in the style of Cult of the Lamb. Its figures are 2D and stand in a 3D world. The dungeons are different each time, and between them a village grows. It uses much of what SFXEDTR brings, such as hits, magic, lamps in 3D and digging.

| Step | What it gives | State |
|---|---|---|
| 114 | One room in 3D, with light and shadows, and a heroine who is as tall as in a cartoon | Built, csb looks at it |
| 115 | People made of parts that move at their joints | Built, csb looks at it |
| 116 | A fight in the room with many clods, and digging | Built, csb plays it |
| 117 | Tunnels that are different every night | Built, csb plays it |
| 118 | Upgrades, three tools, jars and more enemies | Built, csb plays it |
| 119 | A bag, a chest and things to wear | Built, csb plays it |
| 120 | The village that grows | Built, csb plays it |
| 121 | The Landlord, a boss whose walls move | Built, csb plays it |
| 122 | The finished pictures of everybody | Built, csb looks at it |
| 123 | The finished tunnels, the village and all effects | Built, csb looks at it |
| 124 | The story, menus, sounds and music | Built, csb played it |
| 125 | Its new systems move into the engine, and the files of the release | Built, csb looks at the cellar |

csb played the whole game on 2026-12-31 and had nothing to correct. The code review found nine things, and all of them are fixed. Version 27.1.0.0 of the engine is made for its release, and csb publishes it. The refactoring and documentation rounds are a part of the foundation round after it.

[The old plan](dev/Engine-Design.md#the-history-of-the-steps) is in our archive.

### The foundation round

Before the next game, the ground under our games is made solid. Our ten older games and five test programs moved into [an archive of their own](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES). Common Ground was built anew, as [a map with a space for each system](../games/Spaces/docs/man/README.md). Races, cards, painted places, what each side has seen and first-time tips are in the engine now. Each name means one thing, a new game begins nearly empty and takes what it needs from Common Ground, and [IMGEDTR](#imgedtr) has the pictures for it. A code review, a round for all documents and version 27.1.1.0 closed the round. [The making-of files](dev/makingof/README.md#2027-the-foundation-round) have each step.

### IMGEDTR

[IMGEDTR](../editors/IMGEDTR/docs/man/README.md), the Image Editor, is finished since 2027-01-01, and has [a download](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/latest/download/IMGEDTR.zip) for Windows. [Its plan](dev/IMGEDTR-Plan.md) says how it was made. It is a library of pictures, sorted by kind and style. One can change their colors and size, try pieces on a small map, and copy them into a game. So an AI does not have to draw everything itself, and new games do not all look like Common Ground.

It began with [the 187 pictures that we already have](man/Pictures.md), which [the command `pictures`](man/Command-Line.md#pictures) can copy into a game. Its usual list has 181 pictures and `pictures --reserved` lists the other six. 2D comes first, which includes flat pictures in a 3D world. A page for looking at 3D models may follow after CarRacing2.

### Aetherfall 2b

A card game with one of csb's old experiments as its model: 370 cards, the same rules, and a new look. It is our first game in a folder and a repository of its own, beside the engine. What any card game can use goes into the engine, such as turns, abilities made from building blocks, and building a deck. Everything about Aetherfall stays with the game. It is finished since 2027-01-02, and its download comes with release 27.1.2.0. What is left before that release is in [the plan](dev/Plan.md#the-next-step).

### The Soundtrack Editor

It is built again with SHVLCHCK, next to SFXEDTR and looking like it. Today it is based on MonoGame (repository `SHVLCHCK_SNDTRKEDTR`), and we want to go on with SHVLCHCK only. It gets everything that the old one can do, and five things more, such as writing a song into a game with one button. Composing is in the engine already, with the command [`compose`](man/Command-Line.md#compose). SoundFonts come with it too, so that songs in a sampled style sound as intended. [NAudio](https://github.com/naudio/NAudio) (MIT) has a sampler to learn from.

### Survive This! 3

A game in the style of Vampire Survivors, with 7 characters, 15 kinds of enemies in three sizes, and 3 environments. It is the biggest of the three jobs. The engine gets elements that react with each other, a director that sends enemies by how the player is doing, and weapons that grow in many ways. Like Aetherfall 2b, it has a repository of its own.

### CarRacing2

It builds on Roadworks, which may be called CarRacing one day. Its cars look realistic. They are made up and not real brands, and use the materials and reflections from SFXEDTR. For them the engine learns to load 3D models, which it cannot do today, and later 3D games use that too.

## Games to look at again later

The goal is an engine that can make games as simple as Mega Man, Final Fantasy III, Streets of Rage and Vampire Survivors, and also larger ones in 2D and 3D like Cult of the Lamb, Armello and XCOM 2. The list covers most of them. These are left, and nothing about them is decided:

- **Larger 2D and 3D games,** such as one in the style of Armello.
- **EndlessWorld3D,** a sequel to EndlessWorld2D in 3D.

## To revisit

- **FixinRunPong.** New versions of Fixin' (formerly Breakout), Marble Run and Paddle Duel in one game, with a big makeover and many effects of SFXEDTR, such as fireworks when all blocks are broken. It has no plan yet.
- **Comparing Windows and Mac.** GitHub built and tested on a Mac after each push, and compared the physics with Windows. We stopped for now, because GitHub often had no free Mac. Find a long-term answer, so that nobody has to watch for differences between the two.
- **Turning obstacles for balls.** A surface that balls hit can slide but cannot turn, so there are no windmill blades, flippers or paddles. It would be a medium job in `Shvlchck.Physics`. The mini golf [example](man/New-Game-Prompt.md#example-a-mini-golf-game) uses a sliding gate in place of blades that hit.
- **Realistic engine sounds.** [firing-order](https://github.com/Meenic/firing-order) (MIT) makes the sound of an engine while it runs, from the order in which its cylinders fire, its exhaust pipe and where the listener is. CarRacing2 can use it, perhaps with split screen. We would take the ideas, not the code.
- **The voice synthesis editor.** csb is building a stand-alone one, called VCEDTR, and will show it when it is ready. So we do not build one of our own. The engine already [speaks with its voices](man/AI-Guide.md#speak-with-a-voice), and how the two fit together is decided then.
- **Names of the older prototypes.** They are in [the archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) now, where they stay as they are. If one of them comes back, its folder and project could get a name that says what it is. The titles inside the games can stay, and so can MarbleRun.

  | Game | New name |
  |---|---|
  | Fixin' | BrickBreaker |
  | Paddle Duel | PaddleGame |
  | Spadework | Platformer |
  | Deep Sett | RolePlayingGame |
  | Roadworks | CarRacing |
  | Turned Earth | TurnBasedStrategy |
  | Call a Spade | CardGame |
  | Well, Spoken | VisualNovel |

## Not planned for now

- An editor for whole games. SFXEDTR edits effects and IMGEDTR works with pictures.
- Linux, phones, consoles and browsers.
- Networking.
- C# mods for exported games.

***

❰ [Back to repository main page](../README.md)
