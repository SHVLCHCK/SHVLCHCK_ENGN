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

Never build a missing system in the game, also not a small one, and also not when the description of the game asks for it. Never copy one from an older game. When the game is done, list every system that is in its own code. There should be none.

**The one game to copy from is [Common Ground](../../games/Spaces/docs/man/README.md).** It has a small space for each of the systems on this page, and none of its own, also none that draw. [The command `add`](Command-Line.md#add) copies a space into your game, where it works right away. [This table](AI-Guide.md#fights-and-enemies) says which parts each kind of game needs.

## A system or a rule of the game?

Ask this: **could another game use the same thing, with other names, numbers and pictures?** Then it is a system, and belongs in the engine. What makes this one game itself is a rule, and belongs in the game. When you are not sure, it is a system. Parts that draw something, play its sounds or show it on the screen count too, such as fences that join or the bar of a boss.

| A rule of the game: write it | A system: only from the engine |
|---|---|
| Each star is a point, and three missed stars end the game | Experience points, levels of a character and skills to unlock |
| When and where the next star falls, and how fast | Enemies that notice somebody, follow them and attack |
| A ghost goes back and forth, and touching it costs a life | Fighting, with health, damage, weapons or blocking |
| Touching the golden bell ends the level. What a piece of cheese does when somebody eats it | An inventory: things that are kept, looked at, used or worn |
| Which things stand on this map, and what the pictures look like | Drawing a map with things and people in the right order, and fences that join |
| Reaching the flag wins the level | Quests: tasks that are given, followed and finished. Doors, keys and chests |
| A gold coin counts ten points, a silver one five, and the best score is kept | Money and a shop to spend it in |
| What one card does, how a piece moves on the board, or a paddle that follows the ball | Computer drivers in general, or battles between groups on a map |
| How fast one kind of enemy is, and what a hit does to it, in `enemies.json` | Enemies in general |

Also part of the game: how it looks, its texts, its levels, and the few lines that connect parts of the engine, as the examples in [the guide](AI-Guide.md) do.

These change nothing: giving a system another name, building only a small part of it, or building it "only for this game". A `Wallet` that pays for things is money, and "the wolves have three hearts and bite" is fighting.

## Systems that the engine has

| The game needs | Library | Where to read | What it cannot do |
|---|---|---|---|
| A window, steps, the state for tests, runs without a window | `Shvlchck.Engine` | [The main ideas](AI-Guide.md#the-main-ideas) | |
| Data files, random numbers, and files that are kept for the player | `Shvlchck.Core` | [Data files](AI-Guide.md#data-files) · [What is kept for the player](AI-Guide.md#what-is-kept-for-the-player) | |
| Lists of the best scores and times, with a place for each new result, and one list for each course or level | `Shvlchck.Records`, shown by `Shvlchck.Menus` | [A list of the best results](AI-Guide.md#a-list-of-the-best-results) | Names that the player types, and lists on the internet |
| Keyboard, mouse and gamepad | `Shvlchck.Platform`, used through `InputState` | [Input](AI-Guide.md#input) | A gamepad for each player |
| 2D and 3D pictures, text, cameras, light, shadows, night, sky, clouds, the time of day, fog, wind, grass, swaying trees, flags, rain, snow and wet ground, footprints, tracks and trodden grass, lakes, rivers and the sea, water, rain, snow, fog, slime and jelly in flat games, metal, glass, wood and stone | `Shvlchck.Graphics` | [Draw](AI-Guide.md#draw) | [Limits of drawing](AI-Guide.md#what-the-engine-does-not-have) |
| Particles, also ones that burst, bounce, circle and follow the wind | `Shvlchck.Particles` | [Particles and shaking](AI-Guide.md#particles-and-shaking) | |
| Painted clouds of smoke and fire, glows, rings, stars, and bands behind what moves | `Shvlchck.Graphics` | [Things that burst, painted clouds and bands](AI-Guide.md#things-that-burst-painted-clouds-and-bands) | |
| Finished special effects, such as fire, smoke, explosions, fireworks, hits, moods and water | `Shvlchck.Effects` | [Play an effect](AI-Guide.md#play-an-effect-from-the-library) | |
| Raised frames, plates and gems that catch the light, signs from outlines, and letters that stay sharp at every size | `Relief`, `SignSheet` and `Font.LoadSharp` in `Shvlchck.Graphics` | [Metal, stone, gems and signs](AI-Guide.md#metal-stone-gems-and-signs) | |
| Painted pictures that move a little by themselves, for cards, title screens and portraits: a slow view, ripples, a breathing light, sparks or bubbles, glowing eyes, a shine | `LivingPictures` in `Shvlchck.Graphics` | [A picture that lives](AI-Guide.md#a-picture-that-lives) | The pictures themselves, and finding the eyes |
| A title or another page before one painting that fills the window and lives: depth, clouds, water, fog, lights, things that break and come together, sparks | `PaintedView` in `Shvlchck.PaintedPlaces` | [A title with a painting that lives](AI-Guide.md#a-title-with-a-painting-that-lives) | The painting and its guide, which says what is near |
| Hundreds of large pictures that load when they are drawn first, with a limit for memory | `TextureCache` in `Shvlchck.Graphics` | [Many large pictures](AI-Guide.md#many-large-pictures) | The same for sounds and 3D shapes |
| Animations from a picture with many frames | `Shvlchck.Animation` | [An animation](AI-Guide.md#an-animation) | |
| Sounds and music from files | `Shvlchck.Audio` | [Sound](AI-Guide.md#sound) | MP3 and OGG files |
| The sounds that effects ask for, from files or made while they play | `EffectSounds` in `Shvlchck.SoundMaking` | [Play an effect](AI-Guide.md#play-an-effect-from-the-library) | |
| Rain, wind, water, fire, thunder, blasts, steps, hits, magic and rewards that are made while they play and never repeat | `Shvlchck.SoundMaking` | [Sounds that are made while they play](AI-Guide.md#sounds-that-are-made-while-they-play) | Finding out which sounds a game needs |
| Sounds that come from a place, rooms with an echo, doors, and filters such as under water | `SoundMixer.Space` in `Shvlchck.Audio` | [Sounds that come from a place, and rooms](AI-Guide.md#sounds-that-come-from-a-place-and-rooms) | Finding rooms, doors and walls in a level. The game says where they are |
| Songs with states that the game can ask for | `Shvlchck.Music` | [Play a song](AI-Guide.md#play-a-song-of-the-soundtrack-editor) | Making a song. The Soundtrack Editor does that |
| Music that follows the game: moods, short tunes, a song for each place, and the volume in menus | `GameMusic` in `Shvlchck.Music` | [Music that follows the game](AI-Guide.md#music-that-follows-the-game) | Finding out what happens in the game. The game says which moods are true |
| Composing a song from a seed, before the game is built | `Shvlchck.Composing`, used by the command [compose](Command-Line.md#compose) | [The command](Command-Line.md#compose) | Composing while a game runs. Games cannot use this library |
| Voices | `Shvlchck.Voices` | [Speak with a voice](AI-Guide.md#speak-with-a-voice) | Recorded or human voices |
| Menus, lists that scroll | `Shvlchck.Menus` | [Menus](AI-Guide.md#menus) | Columns and pages |
| Menus and pages with a look of their own: raised letters, frames, plates, a mark | `MenuLook` in `Shvlchck.Menus`, `RaisedLetters` in `Shvlchck.Graphics` | [A title with a painting that lives](AI-Guide.md#a-title-with-a-painting-that-lives) | Movement in the menu itself |
| A page for settings, with lines of the game's own, and a page for keys and buttons | `Shvlchck.Menus` | [A page for settings](AI-Guide.md#a-page-for-settings) · [Let players choose their keys](AI-Guide.md#let-players-choose-their-keys) | Graphics quality, the size of the window, the choice of a screen, and languages |
| Keeping saves and settings beside the game, so that it can be taken along | `Shvlchck.Core` and the page for settings | [Files beside the game](AI-Guide.md#files-beside-the-game) | It works only in exported games |
| Files that players can change, such as pictures, levels, texts and numbers | `Shvlchck.Core`. Every new game has it without any code | [Files that players change](AI-Guide.md#files-that-players-change) | New C# code, a page that turns changes on and off, and changes while the game runs. It works only in exported games |
| The manual inside the game, as a page "How to play" with a list of contents and the player's own keys | `Shvlchck.Manuals`, shown by `Shvlchck.Menus` or `Shvlchck.Panels` | [The manual inside the game](AI-Guide.md#the-manual-inside-the-game) | Animations, searching and several languages |
| The manual as a web page in the download | The [export](Exporting.md#what-is-in-the-zip), from the game's `docs/man/` | [manual](Command-Line.md#manual) | |
| The engine's own intro video when a game starts, with skipping | `Shvlchck.Videos`, used by `Shvlchck.Engine`. One line in `game.json` turns it on | [Show the engine's intro](Exporting.md#show-the-engines-intro) | Playing a video of the game's own |
| Typing in a field that the game draws, with a selection, undo and redo | `TextEditor` in `Shvlchck.Core` | [Input](AI-Guide.md#input) | Drawing the text, cursor and selection |
| Buttons, sliders and text fields for editors and tools | `Shvlchck.Panels` | [Buttons, sliders and text fields](AI-Guide.md#buttons-sliders-and-text-fields) | [Limits](AI-Guide.md#what-the-controls-cannot-do), such as gamepads |
| Dragging things to places | `Shvlchck.Dragging` | [Drag things to places](AI-Guide.md#drag-things-to-places) | It moves things, but does not keep them. `Shvlchck.Inventory` does |
| Decks, hands and piles of cards, with shuffling and drawing, and what each side may see | `Shvlchck.Cards` | [Card games](AI-Guide.md#card-games) | [Limits](AI-Guide.md#what-the-parts-for-card-games-cannot-do), such as what a card does |
| A match between two sides as in a trading card game: turns, costs, attacks, blocks, reactions, keywords, tokens, cards with abilities made of building blocks, the text of each card, and ready-made decks, from data files | `Shvlchck.CardMatches` | [A match with rules](AI-Guide.md#a-match-with-rules) | [Limits](AI-Guide.md#what-the-parts-for-card-games-cannot-do), such as a game with more than two sides |
| A computer opponent for such a match, which plays any cards made of these building blocks, and cannot see what is hidden. What it likes is in a data file | `Shvlchck.CardOpponents` | [An opponent for a match](AI-Guide.md#an-opponent-for-a-match) | Levels of strength, and planning ahead |
| Looking for cards by kind, cost, keywords, words and traits of your own, changing a deck with undo, filling it with good cards, and saving the decks of the player beside ready-made ones | `Shvlchck.CardCollections`, and `CardGrid` in `Shvlchck.CardViews` for a grid that scrolls | [Look for cards and build a deck](AI-Guide.md#look-for-cards-and-build-a-deck) | The page itself, its buttons and words, and cards that a player has to own first |
| Showing cards, flat or on a table in 3D: dealing, turning over, moving softly, and finding the card below the mouse | `Shvlchck.CardViews` | [Show the cards](AI-Guide.md#show-the-cards) | The pictures of the cards. [Painted ones can live](AI-Guide.md#a-picture-that-lives) |
| The faces of cards: frames of metal and stone that catch the light, a picture, texts that fit by themselves, signs, changed numbers and marks, from a data file | `Shvlchck.CardFaces` | [Draw the face of a card](AI-Guide.md#draw-the-face-of-a-card) | The design of your cards |
| Showing a match so that one can follow it: what happened comes one after the other, attackers rush, cards burn and appear, and each group of cards has its own look of the effects. Sounds are heard when one sees what they belong to, and never too many at once. Which effect and which sound belong to what is in a data file | `Shvlchck.CardMatchViews` | [Show a match with effects](AI-Guide.md#show-a-match-with-effects) | The effects, the sound files, and the drawing of your table, if it is not the one below |
| A whole table for such a match: both sides with hands, rows, decks, graveyards and life, its buttons, targets, blocks, reactions, refusals, a log and a large card to read, with the mouse, keys and a gamepad. Where everything is, what it looks like and what it says are in a data file | `Shvlchck.CardTables` | [A whole table for a match](AI-Guide.md#a-whole-table-for-a-match), and [Cards with powers](../../games/Spaces/docs/man/README.md#a-first-trip-around-the-map) (`cards/cards-with-powers`) in Common Ground | The cards, their pictures, the texts, a page for choosing a deck, and more than one person at the table |
| Levels made of tiles, with walls, slopes and ledges | `Shvlchck.TileMaps` | [2D levels](AI-Guide.md#2d-levels) | [Limits](AI-Guide.md#what-the-parts-for-levels-cannot-do) |
| A hero who runs, jumps, falls and drops through ledges, seen from the side | `Shvlchck.Platforming` | [Run and jump](AI-Guide.md#run-and-jump) | Ladders, swimming, jumping off walls |
| Health, swings, rolls, leaps and other moves, hits, touches that hurt, jumping on enemies, warnings, shots, clouds, pushes and a short freeze | `Shvlchck.Fights` | [Fights and enemies](AI-Guide.md#fights-and-enemies) | Fights in which everybody waits for their turn: see `Shvlchck.Battles` |
| Weapons that fire by themselves, beside what the player does | `Shvlchck.Fights` | [Weapons that fire by themselves](AI-Guide.md#weapons-that-fire-by-themselves) | Choosing the upgrades by themselves. `Shvlchck.Numbers` counts them, and `Fight.Change` uses the new numbers |
| Enemies seen from above who go around walls and surround the player, up to several hundred at once, or who notice, warn, attack, wait for their turn and give up | `Shvlchck.Enemies` | [Fights and enemies](AI-Guide.md#fights-and-enemies) | Ways around walls for somebody wider than a tile |
| Enemies seen from the side who walk to and fro, hop, fly, or stand and shoot | `Shvlchck.Enemies` | [Fights seen from the side](AI-Guide.md#fights-seen-from-the-side) | Following the hero [through a level](#systems-that-are-missing) |
| Waves of enemies, with easy and hard | `Shvlchck.Enemies` | [Waves and a boss](AI-Guide.md#waves-and-a-boss) | |
| Bosses with stages, whose moves can be learned, and who call others | `Shvlchck.Enemies` | [Waves and a boss](AI-Guide.md#waves-and-a-boss) | Bosses that find a way around walls |
| Things that beaten enemies leave, such as hearts, and enemies that split | `Shvlchck.Enemies` | [Things to pick up](AI-Guide.md#things-to-pick-up-and-enemies-that-split) | They work at once. For things that are kept, lay them down with `GroundThings` of `Shvlchck.Inventory` |
| A crowd that always has as many enemies as the player wants, and enemies who live at a place and come back | `Shvlchck.Enemies` | [A crowd, and enemies with a home](AI-Guide.md#a-crowd-and-enemies-with-a-home) | |
| Pictures of heroes, enemies, attacks, hearts and the bar of a boss, from above and from the side, and the sounds of a fight | `Shvlchck.FightViews` | [Draw heroes, enemies and hearts](AI-Guide.md#draw-heroes-enemies-and-hearts) | The pictures themselves. The game brings them, or copies those of Common Ground |
| The boxes of a fight above the picture, and warnings on the ground | `Shvlchck.FightViews` | [See the boxes of a fight](AI-Guide.md#see-the-boxes-of-a-fight) | |
| Drawing a map seen from above: the ground, walls, things, fences that join by themselves, and everybody in the right order. The ground of a level seen from the side | `Shvlchck.MapViews` | [Draw a map seen from above](AI-Guide.md#draw-a-map-seen-from-above) | The pictures themselves. [The library](Pictures.md) has some |
| 187 pictures for any game: people, animals, houses, plants, fences and walls, things and grounds, and a command that copies one into your game | `PicturePieces` in `Shvlchck.Graphics`, and `Shvlchck.MapViews` for maps | [Pictures from the library](AI-Guide.md#pictures-from-the-library) | Realistic pictures, and cartoons seen from above |
| Somebody from the library who stands and walks on a map seen from above | `WalkingPicture` in `Shvlchck.MapViews` | [A picture instead of a block](AI-Guide.md#a-picture-instead-of-a-block) | Swings and hits. `Shvlchck.FightViews` shows those |
| Blocks, lines, plain cards and plain worlds, until the game has pictures | `Shvlchck.Placeholders` | [Take places from Common Ground](AI-Guide.md#take-places-from-common-ground) | Looking finished. [`placeholders`](Command-Line.md#placeholders) lists where a game still uses them |
| Rooms in 3D from a tile map, with pillars, pits, models and things along the walls | `Shvlchck.MapRooms` | [A room from a map](AI-Guide.md#a-room-from-a-map) | [Limits](AI-Guide.md#what-the-parts-for-rooms-in-3d-cannot-do), such as stairs |
| People and animals of parts that move at their joints and look in every direction, and a command that makes plain ones from blocks | `Shvlchck.JointedFigures` | [Somebody with joints](AI-Guide.md#somebody-with-joints) | Figures as one mesh, and feet that find uneven ground |
| Pictures that stand in a lit world, and soft shadows below them | `Sprite.CreateStanding` and `SoftSpot` in `Shvlchck.Graphics` | [Sprites that stand in a 3D world](AI-Guide.md#sprites-that-stand-in-a-3d-world) | |
| Levels that are put together from rooms, different each time, with ways to choose | `Shvlchck.LevelPlans` | [Rooms that are different each time](AI-Guide.md#rooms-that-are-different-each-time) | Making up the rooms themselves |
| Warnings of attacks on the ground of a 3D world | `AttackSigns` in `Shvlchck.FightViews` | [Warnings on the ground in 3D](AI-Guide.md#warnings-on-the-ground-in-3d) | |
| Holes that hold enemies, walls that break, a bell that dazes, and walls that close in | `Shvlchck.Traps` | [Holes, soft walls and other traps](AI-Guide.md#holes-soft-walls-and-other-traps) | |
| Pictures of these four in a 3D world | `Shvlchck.TrapViews` | [Holes, soft walls and other traps](AI-Guide.md#holes-soft-walls-and-other-traps) | Pictures of them for flat games |
| Walking seen from above, and finding a way around walls | `Shvlchck.TopDown` | [Games seen from above](AI-Guide.md#games-seen-from-above) | [Limits](AI-Guide.md#what-the-parts-for-games-seen-from-above-cannot-do) |
| Going from one area to another | `Shvlchck.Travel` | [Go to another area](AI-Guide.md#go-from-one-area-to-another) | |
| Talking to people, with answers to choose | `Shvlchck.Conversations` | [Talk to people](AI-Guide.md#talk-to-people) | |
| Quests with steps, which can be done in any order, and a page with what is open and done | `Shvlchck.Quests`, shown by `Shvlchck.Menus` | [Quests, doors, keys and chests](AI-Guide.md#quests-doors-keys-and-chests) | Arrows or a map that show the way to the goal |
| Chests, doors and keys, things that somebody carries, and a check that the game can be finished | `Shvlchck.Finds` | [Quests, doors, keys and chests](AI-Guide.md#quests-doors-keys-and-chests) | What is carried is only names and numbers, without a page. For squares and things to wear, take `Shvlchck.Inventory` |
| An inventory: bags, chests, shelves and what somebody wears, with stacks, sorting, and things that lie on the ground | `Shvlchck.Inventory` | [Things in a bag and a chest](AI-Guide.md#things-in-a-bag-and-a-chest) | Weights, and things that need more than one square |
| A page for it, for the mouse, the keyboard and a gamepad | `Shvlchck.InventoryViews` | [The page with the bag](AI-Guide.md#the-page-with-the-bag) | Pages of a shop |
| Numbers that worn things and upgrades change, and upgrades to choose from | `Shvlchck.Numbers` | [Numbers that things and upgrades change](AI-Guide.md#numbers-that-things-and-upgrades-change) | The page with the choice, which the game draws. Experience |
| Somebody to talk to on a map, and a check of a whole story with people, chests, doors and quests | `Shvlchck.StoryMaps` | [Check that the game can be finished](AI-Guide.md#check-that-the-game-can-be-finished) | Several maps in one check. `FindsCheck` can do that |
| Lines above and below the game with the names of keys, and messages that stay for a while | `Shvlchck.Menus` | [Lines above and below the game](AI-Guide.md#lines-above-and-below-the-game) | |
| Tips that each player sees only once, when they need them | `Shvlchck.Tips` | [Tips for the first time](AI-Guide.md#tips-for-the-first-time) | Finding out when a tip is needed. The game says it |
| Saved games, and remembering facts and numbers | `Shvlchck.SavedGames` | [Save the game](AI-Guide.md#save-the-game) | It remembers what the game tells it. An inventory gives it its list |
| Stories in scenes, with choices | `Shvlchck.Scenes` | [Stories](AI-Guide.md#stories-with-scenes-and-large-figures) | [Limits](AI-Guide.md#what-the-parts-for-stories-cannot-do) |
| Large people with feelings | `Shvlchck.Figures` | [A person with two feelings](AI-Guide.md#a-person-with-two-feelings) | The same limits |
| Places that are painted in one piece, with a light, things to click on, lamps, rain and a soft way from one to the next | `Shvlchck.PaintedPlaces` | [Painted places](AI-Guide.md#painted-places) | The pictures themselves. Nobody finds a way through a picture by themselves |
| Reach, sight and pointing on a grid, and the view over a map | `Shvlchck.Grids` | [Games with turns on a grid](AI-Guide.md#games-with-turns-on-a-grid) | [Limits](AI-Guide.md#what-the-parts-for-games-with-turns-cannot-do), such as hexagons |
| What each side sees now, has seen before or never saw, without giving a secret away | `SideView` in `Shvlchck.Grids` | [Remember what each side has seen](AI-Guide.md#remember-what-each-side-has-seen) | Where somebody was seen last, and lamps |
| Battles in turns on a map: steps, blows, throws, charges, pushes, conditions, aims, and an opponent that plays by itself | `Shvlchck.Battles` | [Battles in turns](AI-Guide.md#battles-in-turns) | [Limits](AI-Guide.md#what-the-parts-for-games-with-turns-cannot-do), such as chance and cover |
| Showing a battle in turns: figures, marks on tiles, what an action would do, sentences and sounds | `Shvlchck.BattleViews` | [Show a battle](AI-Guide.md#show-a-battle) | The pictures themselves |
| A computer opponent for games with turns | `Shvlchck.TurnPlanning` | [A computer opponent](AI-Guide.md#a-computer-opponent) | More than two sides, and good chess |
| Balls and turning bodies on 3D ground | `Shvlchck.Physics` | [Physics](AI-Guide.md#physics) | [Limits](AI-Guide.md#what-the-physics-cannot-do), such as 2D physics and surfaces that turn |
| Cars | `Shvlchck.Cars` | [A car](AI-Guide.md#a-car) | [Limits](AI-Guide.md#what-the-parts-for-cars-and-roads-cannot-do) |
| A camera behind a car or something else that turns | `Shvlchck.ChaseCameras` | [A camera behind the car](AI-Guide.md#a-camera-behind-the-car) | |
| Things that float on water: crates, logs, boats and balls | `Shvlchck.Floating` | [Waves, rivers and things that float](AI-Guide.md#waves-rivers-and-things-that-float) | Boats that steer or fill with water, and people that swim |
| Roads, the land beside them, and where on the road something is | `Shvlchck.Roads` | [A road from a few points](AI-Guide.md#a-road-from-a-few-points) | Crossings, bridges and tunnels |
| Trees, signs, posts and other things beside a road, never on it or in the way of the view | `Shvlchck.Roadsides` | [Things beside the road](AI-Guide.md#things-beside-the-road) | How the things look. The game draws them |
| Races against computer drivers, with a countdown, laps, places, overtaking, levels and a finish | `Shvlchck.Races` | [A race against computer drivers](AI-Guide.md#a-race-against-computer-drivers) | [Limits](AI-Guide.md#what-the-parts-for-cars-and-roads-cannot-do), such as more than one player |
| A map of the track, a speed dial, and the place, lap, time and warnings on the screen | `Shvlchck.RaceViews` | [Show a race](AI-Guide.md#show-a-race) | Maps of anything but a road |
| A clock with laps and checkpoints, for cars, balls and people who run, and beginning again at a flag | `Shvlchck.Courses` | [A clock with checkpoints for any game](AI-Guide.md#a-clock-with-checkpoints-for-any-game) | Finding out who touched a checkpoint. Counting lives is [a rule of the game](#a-system-or-a-rule-of-the-game) |

## Systems that are missing

The engine has none of these. A game that needs one stops here. This list has the ones that are asked for most, and **a system that is in neither table is missing too.**

| Missing system | Also called | Closest parts of the engine | A game that works without it |
|---|---|---|---|
| Shops and money | Trading, currency, upgrades to buy | `Shvlchck.Inventory`, `Shvlchck.Menus`, `Shvlchck.Conversations` | Points that only count |
| Experience, levels of a character and skills | Leveling up, skill trees, attributes | `Shvlchck.Numbers`, `Shvlchck.SavedGames` | Levels that get harder |
| Crafting, building and farming | Recipes, base building, growing plants | `Shvlchck.Grids`, `Shvlchck.TileMaps` | Levels that are finished from the start |
| Battles with chance, cover, hidden people, or more than two sides | Hit chances, fog of war in a battle, overwatch | `Shvlchck.Battles`. `SideView` in `Shvlchck.Grids` knows what each side has seen, but these battles do not use it | A battle in which everything can be foreseen |
| A party of heroes, and battles in turns without a map | A row of heroes against a row of monsters, as in many role-playing games | `Shvlchck.Battles`, which needs a map | One hero, or a battle on a small map |
| Fights in a street with depth, seen from the side | Beat 'em ups, walking up and down as well as left and right | `Shvlchck.Fights`, from above or from the side | A fight on a green, or on a hillside |
| A finished page for choosing and building a deck, and cards that ask something while they take place | Deck builders, "choose one of two", "look at three cards and take one". The page is planned | `Shvlchck.CardMatches`, `Shvlchck.Cards`, `Shvlchck.Numbers` | Decks from a data file, and [abilities with one target](AI-Guide.md#a-match-with-rules) |
| 2D physics | Falling and stacked boxes, ropes, ragdolls | `Shvlchck.TileMaps`, `Shvlchck.Physics` for balls in 3D | Boxes that stop at walls, or balls in 3D |
| Turning things that balls hit | Windmill blades, pinball flippers, rotating paddles | `MovingSurface` in `Shvlchck.Physics`, which only slides | A gate or a platform that slides in time. Blades that are only drawn |
| Finding a way in a level seen from the side | Platformer AI | `Shvlchck.TileMaps` | Things that turn around at an edge |
| Ladders, ropes and swimming | Climbing, swinging, diving | `Shvlchck.Platforming` | Ledges and slopes |
| Several players | Networks, online play, split screen, two gamepads | `Shvlchck.Platform` | Players who take turns |

Some of our older games in [the archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) have such systems of their own, because [the engine grew through them](#the-engines-own-games). They are not part of the engine, so do not use or copy them. Deep Sett, Spadework and Turned Earth also have fights of their own, which are older than `Shvlchck.Fights`, `Shvlchck.Enemies` and `Shvlchck.Battles`.

## Ask for a missing system

Fill in one of these for each missing system and give it to the user. The user decides whether to send it to us, as [an issue on GitHub](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/issues). Do not send it yourself.

```text
MISSING SYSTEM: <its name, such as "shop">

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

The best way is not to copy a whole game. Make a nearly empty one with [`new`](Command-Line.md#new), and copy the places of Common Ground that it needs with [`add`](Command-Line.md#add). All of them have only the engine's systems.

The rule is the same for a game that somebody starts by copying another one from `games/`. A prototype that is copied to `games/<Name>` ends up one folder less deep, so every path in it that leads out of the game's folder needs one `../` less. A copy may keep what the copied game has, and you may change its rules, data, levels, texts and pictures. Do not add a system that the engine does not have, do not bring one over from another game, and do not grow one that came with the copy. In the list at the end, name the systems that came with the copy.

## The engine's own games

There is one exception. The games with which we grow the engine build new systems first, and what proves itself moves into the engine later. This is only for a game with steps of its own in [the plan of the engine](../dev/Plan.md#steps), which its owner has agreed to. [How we add a game](../dev/Adding-a-Game.md) describes that. When a system moves into the engine, Common Ground gets a space that shows it in the same step.

A game in a folder of its own is never one of them. Neither is a game only because it is in `games/`, or because its description asks for something new.

***

❰ [Back to the manual](README.md)
