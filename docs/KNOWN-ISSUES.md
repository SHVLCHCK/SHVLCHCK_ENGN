❰ [Back to repository main page](../README.md)

<div align="center">

  <img src="../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Known Issues</h1>

</div>

SHVLCHCK is at an early stage. This page lists what is untested, what is awkward and what is missing. [The roadmap](ROADMAP.md) says what comes next.

| CONTENTS |
|---|
| [Platforms](#platforms) |
| [The shelf](#the-shelf) |
| [Making and testing games](#making-and-testing-games) |
| [Drawing](#drawing) |
| [Games seen from above](#games-seen-from-above) |
| [Sound](#sound) |
| [Voices](#voices) |
| [Input](#input) |
| [Data and player files](#data-and-player-files) |
| [Roadworks](#roadworks) |
| [Cars and roads](#cars-and-roads) |
| [Turned Earth](#turned-earth) |
| [Games with turns](#games-with-turns) |
| [Call a Spade](#call-a-spade) |
| [Drag and drop](#drag-and-drop) |
| [Well, Spoken](#well-spoken) |
| [Scenes and large figures](#scenes-and-large-figures) |
| [Menus](#menus) |
| [Physics](#physics) |
| [Exported games](#exported-games) |
| [Missing altogether](#missing-altogether) |

***

## Platforms

- **macOS is not supported yet.** On 2026-12-28 the editor SFXEDTR was exported and started on a real Mac, where it looked and sounded good. No game has been started on a real Mac. GitHub's Mac has also built and signed the Window sample and run it for a few seconds.
- Windows is tested on one computer with an NVIDIA graphics card. It has not been tried on a computer without developer tools.
- Linux, phones, consoles and browsers do not work.
- A game is not promised to give identical results on Windows and on a Mac.
- Nothing is built or tested on a Mac automatically, so a Mac problem shows only when someone builds there.

## The shelf

- [The shelf](../editors/Shelf/docs/man/README.md) is new. Its form for a game for an AI agent, and the files in `start`, have not been tried by a person yet.
- It is for the source of the engine, and has no download. On a Mac it was started on 2026-12-28, before its file moved into `start/MacOS`, and nobody has made a game with it there yet.
- The form changes only a game that it has just made. For an older game, the prompt tells the AI agent what to set.
- The title screen can show only the common English letters, so a title or subtitle with others is left to the AI agent.
- It can only play the game that it made last.

## Making and testing games

- **Nobody but a person can judge a sound.** `run` and tests list which sounds started, but not how they sound.
- **A script cannot react to the game.** To play like a person, a test has to play [one step at a time](man/AI-Guide.md#test).
- A game cannot add its own rules to `check`, such as a paddle that must fit the field or a map whose rows need the same length. Those mistakes are only found by the game's own tests, or when the game starts.
- A game made with `new` is a skeleton: its round has no goal, and its ball, sound and texts are there to be replaced.
- A game with [a folder of its own](man/README.md#where-a-game-can-be) builds a copy of the engine's libraries, about 15 seconds for the first build. An editor shows errors for the engine's names until then. Such games have not been tried on a Mac.
- The `sounds` command makes only simple sounds from tones and noise. There is no help with making pictures. Spadework and Deep Sett have programs that draw their people, creatures and landscapes from text files, but each one belongs to its game.

## Drawing

- No model files can be loaded.
- 3D shapes have one light from a direction, and lamps. Only the light from a direction throws shadows. See-through models throw no shadow.
- [Lamps](man/AI-Guide.md#lamps-in-a-world-with-depth) throw no shadows. In a world with depth, their light goes through walls and below things, so it can appear on the other side of a wall, and things that stand on the ground can seem to float a little. In a flat world, walls do not stop it either, and it does not light one side of a sprite more than the other.
- A world with depth shows 32 lamps at once. The others go out softly.
- Night, lamps, also those in a world with depth, glow, [bright light, background blur and bends](man/AI-Guide.md#light-that-is-brighter-than-white) have been tried on one computer with an NVIDIA card, and have not been checked on a Mac or a weak graphics card.
- With bright light, light and see-through colors of a file [look a little different](man/AI-Guide.md#light-that-is-brighter-than-white). Smooth edges still show small steps beside something very bright.
- Background blur does not blur what is closer than the sharp part, and see-through things are as blurred as what is behind them. Bends on the same layer do not bend each other.
- Something that glows does not light what is around it. Put a lamp at the same place.
- Shadows reach only so far around the place that the camera looks at. Behind that, they fade out.
- The light and shadows have not been checked on a Mac.
- Upright and camera-facing sprites that are very close to each other can be drawn in the wrong order.
- Two see-through things that pass through each other are drawn one after the other, so the overlap can look wrong.
- Text has no kerning, outlines or several colors in one text. Languages that join letters or are written from right to left do not work.
- [Smaller copies of textures](man/AI-Guide.md#draw) for faraway things are made only when a game asks for them, and only Call a Spade does so far. They have been tried only on an NVIDIA card. Pixelated textures with copies are not sharpened on surfaces that are seen at a slant.
- Smooth edges are only for 3D shapes, and a game has to [turn them on](man/AI-Guide.md#smooth-edges). The outlines inside the pictures of sprites and the edges of shadows are not smoothed. They have been tried only on an NVIDIA card.
- [Pixel art](man/AI-Guide.md#pixel-art) is enlarged only by whole numbers, so windows of different sizes show different amounts of the world. Sprites that are turned, or enlarged by other numbers, do not have pixels of one size.
- Pictures can differ slightly between graphics cards.
- [The parts for 2D levels](man/AI-Guide.md#2d-levels) have been used in one finished game, which is seen from the side. Levels that are seen from above are used in [Deep Sett](../games/prototypes/DeepSett/docs/man/README.md).
- Boxes in a tile map do not notice each other. A box that is wider than one tile works, but it rests on the highest ground below it, so on a slope its middle hangs in the air. A map has one layer, no walls between two tiles and no ceilings with a slope.
- All frames of an animation sheet have the same size and are in one picture. Backgrounds repeat only to the sides, and `LevelCamera` looks ahead only to the sides.

## Games seen from above

- [The parts for games seen from above](man/AI-Guide.md#games-seen-from-above) have been used in one game, [Deep Sett](../games/prototypes/DeepSett/docs/man/README.md).
- People who walk with `Shvlchck.TopDown` alone do not notice each other. There is no jumping over a gap, and no floor above another one.
- Finding a way knows only walls and one goal. It works for boxes that are smaller than a tile.
- A conversation has no faces or colors within a text, and cannot show a number such as a price. It has at most three choices.
- A saved game holds facts, whole numbers and tiles, but no texts. A slot can be saved again, but not emptied.
- [Quests, chests and keys](man/AI-Guide.md#quests-doors-keys-and-chests) have been used in one small place, the lane of [Common Ground](../games/CommonGround/docs/man/README.md#the-lane). What somebody carries is only names and numbers, and no map or arrow shows where to go.
- The check that a game can be finished believes what it is told about code, such as who can be beaten. It does not look at what a conversation forbids, or at the order in which its parts can begin, so it can miss a mistake there.
- To finish the quest of the lane, all three other corners have to be won, the green with all of its six waves and the badger.
- A game made with `--like lane` gets all five corners, because the quest leads through four of them and the menu names all. No game can start from two corners of your choice.

## Rooms in 3D, figures with joints and the inventory

- [These parts](man/AI-Guide.md#rooms-in-3d) have been used in [ActionRoguelite](#actionroguelite) and in the small cellar of [Common Ground](../games/CommonGround/docs/man/README.md#the-cellar), and in no other game.
- A room has no stairs, slopes or second floor, and its walls do not stop the light of a lamp.
- A figure with joints is made of flat pictures. It looks right from the side and up to 60 degrees from above. Its feet do not find uneven ground, and a hand does not reach for something by itself.
- One figure can have up to 8 MB of pictures. The heroine of ActionRoguelite is close to that.
- Every plan of rooms can be finished, but whether it is fair or fun depends on the rules in the file.
- The page with a bag does not scroll, and has no shop, no weights and no things that need more than one square.
- The page on which the player chooses an upgrade is drawn by the game. The engine only says what can be on it.
- Holes, soft walls, the bell and walls that close in, and warnings on the ground in 3D, are in no corner of Common Ground. [The guide](man/AI-Guide.md#holes-soft-walls-and-other-traps) has a small example of each.

## ActionRoguelite

[ActionRoguelite](../games/prototypes/ActionRoguelite/docs/man/README.md) is finished. csb played it on 2026-12-31 and had nothing to correct.

- It has not been started on a Mac.

- The villagers have six lines of gossip each, which come around again after six nights.
- A villager who is talked to more than three times in one evening says the same again.
- The quiet visitor still says single sentences, without a voice.
- Sounds made while they play get the echo of the place where she stands, not where they happen.
- Nobody has played it with a gamepad yet. Its numbers are one careful guess. The upgrades and the things to wear are not balanced against each other.
- The charm that she wears cannot be seen on her. Her boots can, but they are small.
- A pickaxe seen exactly from its edge is still thin.
- A part of a figure can jump from one drawn side to the next while somebody turns, for one picture.
- She climbs the rope behind the page that ends the night, which is dark, so she is hard to see there.
- In one long night, bricks can fill the bag. More of them then stay on the ground until she makes room, and are gone when she leaves the room.
- The storage chest stands only in the village. Things that she finds stay in her bag until she puts them there, and a bag full of things brings no bricks home.
- An automatic player that hesitates like a person beats the Landlord in 8 of 10 tries with an empty village, and in 9 of 10 with a finished one. Whether he is fair for a person is not known.
- The Landlord always repeats his attacks in the same order, and nothing on the screen says which one comes next before its sign shows.
- When the Landlord stands behind the bell or close to her, they cover each other for a moment. The bell gets fainter only when she is behind it.
- Clods are brown on the brown ground of the first level. Their line and their shadow set them apart.
- The smoke of the chimneys looks like a row of pink beads.
- The shapes that stay behind a roll are plain and blue, and easy to miss in a fight.
- A honey puddle and the glow of a lamp have nearly the same color.
- When a night is won, confetti falls although the hall is deep under the ground.
- The game takes about half a second longer to its first picture than before the finished tunnels and the village.
- The walls of the hall have no sound of their own yet. Their rumble was made for something else.
- The villagers and the quiet visitor breathe, look at her and talk, but never leave their places. All five share the same two movements.
- Walking with the mouse goes straight towards the click and does not go around things.
- The horseshoe changes how far hearts and bricks fly to her only from the next room on.
- Picking up, moving and eating have sounds that were made for something else.
- After quitting in the middle of a room, everything is as it was when she came in, also the bag.
- On the cards and in the list of what she has, only names, sentences and numbers tell upgrades apart that do similar things. No picture shows the change itself.
- The bees, the jars in the air, and the chairs and stools that he throws are single pictures.
- In deep rooms, the signs above the ways are at the upper edge of the picture while she stands at the front, and the hearts cover a part of the left one.
- Things that stand around are only at the walls, on them and on pillars. The ground of every room is empty.
- On the map of a night, many ways cross each other.
- A saved night goes on with the rooms that the game has now. After a room was added or changed, the rest of the night can be different.
- A clod that stands behind her or behind the pillar can warn without being seen well. The sign on the ground shows below them.
- She walks over the holes that she digs as if they were covered.
- An enemy that is pushed over a hole does not fall in. It has to walk there.
- With 1,000 enemies in the room, the picture is just about smooth on a fast graphics card, and with 2,000 it is not. The game needs about 80.
- For a moment in some turns, a part of her jumps from one drawn side to the next. Her head has seven sides, and most other parts have five.
- When she looks away from you, her head covers a part of the raised pickaxe.
- Where she shows behind the pillar, she is one flat color, and her arms cannot be told from her body.
- Pressed against the back of the pillar, a little too much of her head shows above it.
- The lamps throw no shadows. The shadows come from one weak light above.
- Nobody has tried it with a gamepad.

## Fights and enemies

- The part that draws a hero seen from above knows two moves, a swing and a roll.
- A boss that is wider than a tile finds no way around walls. It goes straight to the hero.
- Things that enemies leave cannot be kept, and the numbers of a weapon cannot change while the game runs.
- On the green of Common Ground, the badger covers its own warning when it stands on it.
- Seen from the side, nobody follows the hero through a level, and nobody makes room for others.
- A hero who jumps cannot climb ladders, swim or jump off walls, and fighters cannot ride on moving platforms.
- In the pictures of Common Ground, she throws as if she stood still, also while she runs or jumps.
- An enemy that dashes along a wall can slide a little beside the area that its warning showed.
- The warning of a shot that follows somebody shows it as if it flew straight.
- In a large crowd, those in front partly cover the warnings on the ground.
- A crowd follows one goal, and finds its way only in a view from above.
- In a crowd, those at the back shuffle a little until all have found a place.
- Through a door that is one tile wide go 4 to 5 enemies in a second.
- The speed of large crowds was measured on one fast computer only.

## Sound

- Only uncompressed WAV files work, not MP3 or OGG.
- Music fades into other music, but it cannot fade into silence.
- [Music that follows the game](man/AI-Guide.md#music-that-follows-the-game) changes with the next bar, so up to about two seconds after what caused it. A short tune begins with the next beat.
- [Lists of results](man/AI-Guide.md#a-list-of-the-best-results) have no names that players type, and no dates.
- An echo is a simple one, made for jars, rooms and caves. Only eight different places can echo at the same time.
- Music and loops follow only the first loop in a WAV file. A loop that is also played backward is an error.
- A change of a song waits for the next beat or bar, as in the Soundtrack Editor. A game cannot make it happen at once or wait for a phrase of four bars. The editor's own buttons for sections wait for such a phrase.
- A game stands still for a moment while it reads a song that was dragged onto the window. This was at most a few hundredths of a second for our songs, and longer for the first one. The music goes on.
- Songs in a sampled style play with synth sounds, because the engine has no SoundFonts.
- The bar and beat that a game gets are those of the sound that it has just handed to the computer. It is heard a moment later, and with wireless headphones much later.
- That a song sounds exactly as in the editor was checked only on Windows.
- The `sounds` command cannot write loop points, so its tunes repeat as a whole.
- The sounds of Marble Run were made from descriptions by an AI model that cannot hear. A person has to judge them.
- A sound with high tones gets false ones when it is played at a higher pitch. Sounds that change their pitch a lot should have few tones above about 2,000 vibrations in a second.

## Voices

- [Voices](man/AI-Guide.md#speak-with-a-voice) sound like a talking computer of the 1980s. Without the text beside it, only part of what they say can be understood.
- Feelings change only pitch, speed, breath and loudness, so real sadness or anger cannot be heard.
- Real words are only for English. A word that no list knows is spoken by spelling rules, which are often wrong. `check` lists such words.
- The times of words and the mouth follow the sound that was just handed to the computer. With wireless headphones, the voice is heard later than the text appears.
- Nobody has listened to [the voices of the next game](../games/prototypes/Voices/docs/man/README.md) yet. Their numbers were chosen by an AI model that cannot hear.
- That voices are the same as in the voice editor was checked only on Windows.

## Input

- There is no hiding or holding the mouse pointer.
- [The page for keys and buttons](man/AI-Guide.md#let-players-choose-their-keys) is only in the test program Controls. Keys and buttons have English names there. A player can replace what does an action on a device, but not remove it or add a second one. Escape cannot be chosen, and only a reset brings it back to an action that had it.
- Choosing buttons was tested with a gamepad that exists only inside the tests, and not yet with a real one.
- A file that is dragged onto the window can have at most 64 MB, and a game reads it as a whole. A folder cannot be dragged. The same size counts for a file that is chosen in a window of the system.
- A game does not see where on the window a file was dropped, or that one is being dragged over it.
- A recording holds only the paths of dragged files. It cannot be played when they are gone, and plays differently when they changed.
- All gamepads control the same player.
- The engine only tells a game that its window lost focus, and the game has to pause itself. Fixin', Paddle Duel, Marble Run, Spadework, Deep Sett, Turned Earth, Call a Spade and the Starter game do, and so do games made with `new`.
- On Windows, some old or uncommon gamepads are not found, because the engine leaves out DirectInput, a part of Windows that can hang. Xbox gamepads and those that act like one, PlayStation and Nintendo Switch gamepads and some others are looked for in other ways. [Troubleshooting](TROUBLESHOOTING.md#a-gamepad-does-not-work) says how a player can turn DirectInput on.

## Data and player files

- [Deep Sett](../games/prototypes/DeepSett/docs/man/README.md#saved-games) stands still for about 0.2 seconds when the hero enters another area, and up to 0.5 the first time, because it reads all its files again. The picture is covered meanwhile.
- While the hero of Deep Sett talks, the box covers the lower part of the picture. Somebody who stands near the lower edge of an area can be behind it. The conversations and the inventory can be used with the keyboard and a gamepad, but not with the mouse.
- [Deep Sett](../games/prototypes/DeepSett/docs/man/README.md#items-and-quests) saves only on entering an area, at a campfire and when the badger gives up, so somebody who quits right after finding something has to find it again. Its gates are one tile wide and cannot be turned.
- [The fight against the giant honey badger](../games/prototypes/DeepSett/docs/man/README.md#the-giant-honey-badger) in Deep Sett stops at the edge of its chamber, so she is safe in the passage at its entrance, also when a blow knocked her there. Its pictures are so many that going to its den takes about 0.6 seconds and needs about 210 MB of the graphics card's memory. When it stands high above her in the picture, its back is cut off at the upper edge, but its warning sign always shows. Whether the fight is fair and fun was tested only by an automatic player.
- How long [Deep Sett](../games/prototypes/DeepSett/docs/man/README.md) takes and whether its hints are enough were not tried by a person. An automatic player that knows where everything is finishes it in about 5 minutes. 
- [The sounds](../games/prototypes/DeepSett/docs/man/README.md#sounds-and-effects) of Deep Sett are simple ones made from descriptions, and nobody has listened to them in the game yet. Villagers, the fire and water are silent, and what happens far away is as loud as what happens beside her.
- Nobody has listened to [the songs](../games/prototypes/DeepSett/docs/man/README.md#music) of Deep Sett yet, neither alone nor in the game. For two seconds after a change of place, two songs with different speeds are heard together. A song that goes on after a while can still have the drums of a fight for up to one bar. An item, a hit and resting have a sound and a short tune at once.
- A game cannot list or delete the player's files, or read a very large file in parts.

## Roadworks

- Nobody has listened to the song of [Roadworks](../games/prototypes/Roadworks/docs/man/README.md) in the game, so it is not known whether the engines are easy to hear over it. The song has no fade when its volume changes between the menus and a drive.
- Its models have plain colors and no fine pattern, because the engine had no smaller copies of textures for far things when it was made, and a fine pattern would have flickered. Gravel, grass and the squares of the town look flat up close.
- Trees and the windmill stand still, and wheels leave no marks on the road.
- Every car has the same shape, and all three computer drivers wear the same clothes.
- Small things beside the road, such as posts, signs, cones, lamps and bushes, can be driven through.
- Nobody has raced in it yet. The computer drivers finish every race in the tests, which does not show whether they are fun, too easy or too hard.
- The computer drivers make no mistakes by themselves. They do not block, and do not make room for a faster car behind them.
- [Its sounds](../games/prototypes/Roadworks/docs/man/README.md#sounds) were made from descriptions by an AI model that cannot hear, and nobody has listened to them yet. The engine is made of plain tones, so it can sound more like an organ than like a car.
- The three other cars share one engine sound at different pitches, and only the player's car can be heard sliding and hitting something.
- Best race times are kept for each number of laps. The track list shows only those for the number that `race.json` has now.
- Its roads have no bridges and no crossings, and their corners do not lean.
- A best lap stays when its track is changed, also when it can no longer be reached.
- A car that jumps over the fence around the land falls and is put back on the road.

## Cars and roads

- [The parts for cars and roads](man/AI-Guide.md#cars-and-roads) have been used in [Roadworks](../games/prototypes/Roadworks/docs/man/README.md) and in [Common Ground](../games/Spaces/src/Racing/README.md). Nobody has said yet how their cars feel to drive.
- The races of the engine have been used only in Common Ground, where nobody has raced by hand yet. So it is not known whether the levels are too easy or too hard.
- The cards of the engine have been used only in Common Ground and in a small example. Nobody has dragged one with a real mouse or a gamepad yet. Flat cards like a fan need pictures, because texts cannot turn.
- A computer driver who creeps up behind a car that stands still can get stuck there, and is put back on the road after a few seconds.
- A car has four wheels, and its front wheels steer. There is no handbrake, no damage and no way to change gears by hand.
- Wheels stand only on ground that never moves, and not on platforms or other cars.
- A road always goes around once. It has no crossings, bridges, forks or loose ends, and its corners do not lean.
- The camera behind a car looks for walls, but not for other cars, so one can be in the way.

## Turned Earth

- [Turned Earth](../games/prototypes/TurnedEarth/docs/man/README.md) has only three battles.
- The lanterns shine through walls. The light of the three battles was judged only on saved pictures so far.
- Nobody has judged its music in the game yet. It changes at the next bar, so up to 2.6 seconds after what caused it.
- Nobody has listened to its sounds or read its conversations in the game yet. They were written and made without hearing them.
- The effects were judged only on saved pictures so far.
- People are two tiles tall. When two stand one above the other, the front one covers most of the other.
- The hearts are small, and the hearts of somebody who stands behind others can lie on their heads.
- Raiders appear on a hole without climbing out, and a ditch is there as soon as the digging begins.
- The game takes a few seconds to start, because it loads the pictures of everybody at once.
- Nobody has played it by hand yet, so it is not known whether choosing with the mouse is quick enough.
- The view cannot be made larger or smaller while playing, because the game does not use the mouse wheel yet. `camera.json` has the size.
- It is a test for the engine, so its battles are balanced only roughly. In a quick look at 50 battles of each between two computers, the villagers won 82 of 100 in the orchard and in the burrow, and 94 in the mill. So the mill is probably too easy.
- The computer opponent does not think of the player digging in its way, and it looks no farther than one answer of the player. Without anybody in sight, its raiders often arrive one after the other.
- The giant honey badger is not very dangerous. It sometimes digs itself in on the same spot again and again.
- A battle is saved at the start of each round, so what was done in a round is lost when the game is closed in it. The list of what happened in the raiders’ turn is not saved.
- A level that is chosen after somebody has acted changes who comes only when the battle begins again.
- When only a few are left on both sides, the raiders sometimes keep their distance until round 12. After that everybody dares more in every round.
- The level that is chosen in the pause menu is forgotten when the game closes. `planning.json` has the level that it starts with.
- The danger that the game marks is rather too much than too little. It does not know what the raiders can see, and takes unknown ground for easy ground. It is right for the first raider who does something, and a later one can reach more when the first has cleared the way.
- The panels at the edges can cover people and tiles. Moving the view helps.
- A strike and everything special cannot be taken back.

## Games with turns

- [The parts for games with turns](man/AI-Guide.md#games-with-turns-on-a-grid) have been used in one game, [Turned Earth](../games/prototypes/TurnedEarth/docs/man/README.md), and the computer opponent also in [Call a Spade](../games/prototypes/CallASpade/docs/man/README.md).
- Tiles are squares. There are no hexagons, no slanting steps and no floors above each other.
- Nobody can see farther than 12 tiles.
- [What each side has seen](man/AI-Guide.md#remember-what-each-side-has-seen) has been used only in Common Ground and in a small example. It does not remember where somebody was seen last.
- The view over a map cannot zoom or turn.
- The computer opponent is for two sides. It thinks one turn and one answer ahead, so it would be weak in chess. A game can let it try several guesses of what is hidden, but it plans its own turn as if the first guess were true, and draws no conclusions from what the other side did. It cannot count on chance.
- [Battles in turns](man/AI-Guide.md#battles-in-turns) have no chance, no cover, nobody who is hidden, no areas that hit several at once and no more than two sides, and they need a map.
- When the aim of a battle is to drive everybody off, the computer may keep its last one out of reach until the rounds run out.
- Nobody has listened to the music of Common Ground yet. It is the song of the forest in Deep Sett. Whether a fight in the turn of the others sounds good in the yard, a person has to judge.
- In the yard of Common Ground, the pictures of the figures can cover the tile behind them, because people are taller than a tile.
- The tool that measures games cannot be used by a game with [a folder of its own](man/README.md#where-a-game-can-be).

## Call a Spade

- Nobody has played [Call a Spade](../games/prototypes/CallASpade/docs/man/README.md) from start to end by hand. An automatic player has. Its sounds and music have not been heard by anybody yet, and nothing of it was tried on a Mac or with a gamepad.
- In very high windows, most of the picture is table and ceiling. The room and the opponents were looked at in windows from 720 by 1000 to 1720 by 720.
- Its five opponents have not been balanced. In one quick look of 30 games each against the computer without a character, they won between 9 (grandmother) and 17 (the smith). Nobody has played against them by hand.
- Whether the computer is fun to play against and seems fair has only been looked at with 500 games in which it played against itself. Nobody has played against it by hand yet.
- After its spectacles, the computer uses what it saw only until its turn is over. In its next turn it guesses your whole hand again, also the cards that it has seen.
- Nobody has said yet whether dragging feels good.
- Leaving the window with a card was tested only with a pretend mouse. A test shows that Windows keeps the mouse for the game while its button is held, but nobody has tried it with a real one.
- Whether its movements feel good, too slow or too strong is only a guess so far. They were looked at in single pictures.

## Drag and drop

- [Drag and drop](man/AI-Guide.md#drag-things-to-places) has been used in one game, [Call a Spade](../games/prototypes/CallASpade/docs/man/README.md), and in a small example with an inventory.
- One thing is carried at a time, and it goes to places from a list. Putting something down anywhere needs [a few lines of your own](man/AI-Guide.md#carry-something-with-the-mouse).
- Keys and a gamepad go through things and places in one row, to the next and to the one before. In a field of squares they cannot go up or down.
- A list does not scroll by itself while something is carried over its edge.
- [Things that move softly](man/AI-Guide.md#a-value-that-follows-a-goal) have no fixed end time and one size for all directions, and they hop only upward.

## Well, Spoken

- [The visual novel](../games/prototypes/WellSpoken/docs/man/README.md) was read from start to end only by an automatic player. Whether its story, its people and its places please, a person has to say, and nothing of it was tried on a Mac.
- Nobody has listened to it yet. Whether the words come at a good speed, and whether voices, music and sounds leave room for each other, a person has to judge. A gamepad was only tried in tests.
- Hands are drawn simply, and the toes of the badger look like beads. The floor and the wall of the badger's den are hard to tell apart.
- In a window that is much higher than it is wide, the room and the den have only one dark color above their pictures.
- A list of saved stories names each by the title of its scene, without the time it was saved.

## Scenes and large figures

- [Scenes and large figures](man/AI-Guide.md#stories-with-scenes-and-large-figures) have been used in one game, [Well, Spoken](../games/prototypes/WellSpoken/docs/man/README.md), and in a small example seen from above.
- [Painted places](man/AI-Guide.md#painted-places) and [tips](man/AI-Guide.md#tips-for-the-first-time) have been used only in Common Ground and in a small example. A painted place does not scroll through a wide picture, and nobody finds a way in it by themselves.
- A scene is told line by line. Two people cannot speak at once, a choice has at most three answers and no time limit, and a story is in one language.
- The game cannot set a fact in the middle of a scene. Facts come from the scenes, from rules, or from before the story began.
- The stage has five spots, and nobody walks from one to another.
- A large figure is seen from the front, stands at the lower edge and cannot walk with legs. Its pictures have to be drawn in parts, and the engine has no program for that.

## Menus

- A menu is one list of lines. There are no columns, pages or text fields. Text fields are in [a library for tools](#buttons-and-text-fields). A long list needs [a list that scrolls](man/AI-Guide.md#a-list-that-scrolls).
- The [page for settings](man/AI-Guide.md#a-page-for-settings) has no graphics quality, size of the window, choice of screen or languages yet. Only new games have the page. Our finished games keep the settings that they had.
- Larger texts change only what the engine's menus and conversations draw. A game has to ask for the size for texts that it draws itself.
- When a game is paused, moving things can tremble slightly on a fast screen. Fixin' does this. Marble Run does not.

## Buttons and text fields

- The controls for editors and tools work with the mouse and the keyboard, not with a gamepad.
- A text field has one line. There are no tables, progress bars or menus with a right click.
- The mouse pointer stays an arrow over fields and over the borders between areas.
- Fonts from `.ttf` files show only Latin, Greek and Cyrillic letters, from left to right. Others are kept, but an empty box is shown for them. When somebody types Chinese, Japanese or Korean, the small window of the system for choosing a character may be in the wrong place.
- On a tablet without a keyboard, no keyboard appears on the screen for typing.
- Windows for choosing files, copying and pasting were tried only on Windows.

## Special effects

- A scene of SFXEDTR cannot be used by a game: the sky, the water and the ground that it needs are set up by the editor. A game starts its effects itself.
- The scenes and the tour cannot be changed in the editor, only in their files.
- Some recipes are close to each other, such as the warning circle and the magic warning, blue night and the mill at night, or the heavy hit and the ground slam. They stay until the author has gone through the library.
- Things with a material mirror a picture that was taken once. They do not mirror each other or themselves as they move, and not at the exact place unless the game says how large the room is.
- Glass shows neither its back nor what is inside it, throws no shadow and no spot of light, and is not seen in water or in other mirrors. What is behind it but outside the picture cannot be seen through it.
- Frosted glass has fine grain from close by. Soil on a small ball looks a little like coffee beans, and stones, gravel and grass are only a surface: the outline of a thing stays smooth.
- The shaders of materials with patterns are large. The first time that something with a material is drawn, a game may stop for a moment. On a Mac, this was never tried.
- Large waves mirror only the sky, and not the boat on them. Waves do not break on a beach, and what floats makes no waves of its own.
- The foam of a sea and of rapids looks a little like threads from close by. A waterfall is one flat band, and is made for the size of the one in SFXEDTR.
- The sky over the stormy sea is as sunny as over the gentle one. A sky and a sea can be used together in a game, but the Effect page previews one effect at a time. [Scenes](../editors/SFXEDTR/docs/man/Scenes.md) can show several together.
- Clouds are painted on the sky: they throw no shadows, and nobody can fly through them. Northern lights do not color the ground.
- Fog and beams of light are not seen in mirrors, and something see-through gets the fog of what is behind it. Beams come only from the light that throws shadows, and only as far as shadows are drawn.
- [Wind](man/AI-Guide.md#wind-grass-trees-and-flags) is level and the same at every height, and hills and houses do not stop it. When it turns fast, ripples on water far from the middle of the world slide.
- Grass that a `GrassPush` pushes aside stands up again at once, and at most eight things push it. Grass stays down only where a [memory of the ground](man/AI-Guide.md#footprints-tracks-and-fog-that-parts) was pressed. Where the camera is close to the ground, the bright, flat ground is seen between the dark roots.
- Flags are formulas and no cloth: they go through poles and walls. Leaves of trees do not fall off in a storm.
- The waves of the sea do not get higher when the wind gets stronger.
- [Rain and snow](man/AI-Guide.md#rain-snow-and-thunderstorms) only know roofs from straight above: wind drives no rain in at the side. A roof that moves is found again only when the game asks.
- Glass, sprites, 2D figures and meshes that take no light get neither wet nor white. Rings of rain are seen on water under a bridge too.
- Puddles are hard to tell from wet paving, streaks of rain close to the camera are thick and blurred, and wet grass hardly looks different from dry grass.
- [Sounds that are made while they play](man/AI-Guide.md#sounds-that-are-made-while-they-play) were made by an AI model that cannot hear. They were compared with measurements of real rain, thunder, waves and steps, and csb has not listened to them yet.
- [Sounds that come from a place](man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms) are louder on one ear, but above, below and behind sound like in front. Hearing that needs measurements of human ears, which we do not have.
- Only the room of the listener echoes. Somebody who stands outside a cave hears a sound in it without the echo of the cave.
- A sound finds its way through doors, but it does not go through walls or bounce off single ones. A game that wants a sound behind a wall says so with a filter. Nobody has listened to rooms and filters yet.
- A sound that is made while it plays has no loop points. Only one with a place can change its pitch or follow slow motion.
- The notes of a reward or a spell cannot be changed in SFXEDTR, only in the file.
- [Marks in the ground](man/AI-Guide.md#footprints-tracks-and-fog-that-parts) are only seen. The ground keeps its shape for the physics, and from very low down one sees that a mark has no real depth. They lie on ground seen from above, so a steep slope stretches them, and a bridge has the same marks as the ground below it.
- [Water in a flat game](man/AI-Guide.md#water-weather-slime-and-jelly-in-2d) has straight ends and one height at rest, and nothing floats on it by itself. Its mirror shows only what is in the picture, so what is high above the view is missing in it.
- Rain and snow in a flat game do not know a ledge that moves until the game gives the ledges again. Snow lies on level ledges only, and not on slopes, plants or people. Nothing gets wet there.
- In pixel art, the light under flat water and thin fog are dots in a grid, and beams of light have hard edges.
- Slime does not know the walls beside it. It lies on level ground, and below a level ceiling.
- One picture has one memory of the ground, at most 1024 cells wide. A saved game does not keep the marks, and a `CopiedMesh` shows none.
- Wet mud in the distance looks much like water.
- When a day takes a minute, the edges of shadows crawl a little. In a day of several minutes they are calm.
- The skies are made for bright light. Without it, beams are only close to the right brightness, and the sun is no brighter than white.
- The sea mirrors the colors, the clouds and the sun or moon of a sky, but no stars, northern lights or rainbow. Materials without surroundings mirror only its colors.
- Marks on the ground, shields and bends are not seen in the mirror of water, and smoke has hard edges there. Lamps that glow have no halo in the mirror or through the water.
- Only the water at one height mirrors the world. Water at another height mirrors the sky.
- There is no haze under water.
- Clouds, bands and pieces throw no shadows, and lamps light a cloud only at its corners. Two clouds that pass through each other are drawn one after the other.
- In 2D and in games seen from above, a cloud does not fade where it meets something. Only a game with depth knows what is behind it.
- In pixel art with depth, each thing has straight pixels of its own, but those of two things do not lie on one grid.
- The sounds of fire, explosions, fireworks, hits, magic, breaking and scene changes are simple ones, made from descriptions by an AI model that cannot hear. Better ones come later.
- Fire, fireworks, magic and the looks of the whole picture have been measured on one computer with an NVIDIA card, and never on a weak graphics card.
- [Heat haze and shock waves](man/AI-Guide.md#blur-the-background-and-bend-the-picture) can hardly be seen in front of something plain, such as a clear sky. Above a fire at night, lit windows behind it show the heat well.
- Moods, skies, bright light and background blur are not changed by the art styles.
- SFXEDTR cannot say how long the graphics card needs for an effect, because the graphics library has no clock for it. It shows how many particles there are and how much they paint.
- The timeline of SFXEDTR does not know how long a sound file is, and shows only when it begins. What begins where something bursts or is hit is shown at the earliest moment. One can move through the first 20 seconds of an effect.
- A curve in SFXEDTR has at most 24 points with straight lines between them. A drawn curve stays in the file when its number gets another one.
- Skies, moods, bright light and blur have no parts, and begin as a copy of one that exists.
- Some effects read less well in one art style: the candle and the gem are only a small shape in pixel art, and the light of soft pulsing is a flat circle in cartoon and pixel art.
- The card shine and soft pulsing are for 2D only.
- Building with parts was tried only on Windows.
- [A mark on the ground](man/AI-Guide.md#make-a-hit-feel-strong), such as a scorch, needs a camera with a perspective view and solid ground in a game with depth. It also colors another solid thing close by that faces the same way, and does not move along with a thing. In a flat game, it does not know where a wall ends.
- An outline shows through walls only in a game with depth.
- [A beam](man/AI-Guide.md#cast-a-spell) goes through everything, unless the game says that it ends sooner. A figure that burns and is of stone at the same time shows mostly the fire.
- [A mesh that breaks](man/AI-Guide.md#break-dissolve-and-change-the-picture) must be closed and have no holes or dents. A game makes its pieces while it loads.
- During a change of scenes, the old picture stands still.
- An exported game has the shaders of all looks and changes for Windows and Mac, about 8 MB, also when it uses none.
- A key that is pressed for the first time while a hit freezes the game is lost, unless the game remembers it.

## Physics

- Only balls, and bodies made of balls, move freely. There are no exact boxes, no people that walk, no joints and no 2D physics. Cars are in [a library of their own](#cars-and-roads).
- Bodies touch only surfaces that never move, and each other. They go through balls, moving surfaces and areas.
- Two bodies touch with bars and balls and not with their exact shape. A small part that sticks out goes through the other body.
- Something that is thinner than the gap between two balls of a body can get into the gap.
- Platforms cannot turn, tilt or swing. They pass through the ground and through each other, and a ball never pushes them.
- Nothing can be removed from a world. A new level needs a new one.
- Areas are upright boxes that notice the center of a ball, not its edge.
- A game can look along a line, but not ask what is inside a space. The line finds only surfaces, and no balls, bodies or areas.
- A big heap of balls takes much time and never lies completely still.
- Nobody has compared the results of Windows and a Mac yet.

## Exported games

- Programs are not signed. Windows can warn players, and Smart App Control can block a game. [Exporting a game](man/Exporting.md#what-players-see-on-windows) explains it.
- The export does not notice a game that never lets the player read the licenses of the software inside it. Every game has to [offer that itself](man/Exporting.md#licenses).
- [Portable games](man/Exporting.md#a-game-that-can-be-taken-along) were tried only on Windows. On a Mac, nobody has checked where the folder `data` lands, or what happens in a freshly downloaded app.
- A portable game on a slow stick can take a moment to become portable, because everything is copied and read back first, and all files of the game are written beside it.
- [Files that players change](man/Exporting.md#files-that-players-can-change) are checked for mistakes, but not for sense. A number that is allowed and makes the game impossible to win, or so slow that it seems to hang, is used.
- When changed files only do not fit together, such as a map without the place where the hero begins, the game can begin again without all changed files that it had read, and not only without the wrong one.
- A changed picture of the manual is only looked at when its page is shown. If it is broken, the game begins again in the middle of playing.
- After **Stop being portable**, changed files that were already loaded count until the game is closed.
- Older downloads can contain just the program, with no manual as a web page and no page for settings. Those of the finished games are like this.
- The manual in a new download is as large as its pictures. That of SFXEDTR has about 15 MB of them, and 6 MB more are inside the program for F1.
- The manual inside a program shows only the first picture of an animation, and it cannot be searched. The web page in the download plays them.
- The page **How to play** and F1 in the editors were not tried on a Mac yet.
- [The engine's intro](man/Exporting.md#show-the-engines-intro) was tried only on Windows. For a Mac, the libraries that play it are not built yet.
- The libraries for the intro are not published yet. Until then, `decoders --build` has to build them once.
- When a game with the intro is closed by force while it plays, the intro stays away until the game's next version, although nothing was wrong with it.
- An exported program holds the paths of the folders it was built in.
- Each exported zip that is committed makes the repository larger for good.

## Missing altogether

Physics for anything but [balls and bodies on 3D ground](#physics), scenes and entities, shaders made by a game and networking. A game writes its own small version or does without.

***

❰ [Back to repository main page](../README.md)
