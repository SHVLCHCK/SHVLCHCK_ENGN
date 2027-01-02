# To test

Tick what is fine, and write a note under what isn't. Claude adds new things here after each step.

Everything in SFXEDTR up to version 26.12.8.24 was tried on the PC and the Mac and is fine, so it isn't here.

| Place | What |
|---|---|
| [SFXEDTR on the PC](#sfxedtr-on-the-pc) | Library, sounds, rooms, timeline, scenes, manual |
| [A new game on the PC](#a-new-game-on-the-pc) | Settings, portable, download, gamepad, breakout |
| [ActionRoguelite on the PC](#actionroguelite-on-the-pc) | The first room: her look, the view, the light, how she moves, the fight, and the tunnels |
| [Common Ground on the PC](#common-ground-on-the-pc) | A quest in the lane, a round with a badger at its end, a large crowd, the hillside with a boar, and a battle in the yard |
| [The new Common Ground on the PC](#the-new-common-ground-on-the-pc) | The map, walking, jumping, a fight and a quest, all with blocks and lines. About ten minutes |
| [IMGEDTR on the PC](#imgedtr-on-the-pc) | The new Image Editor: above all, how it looks. About ten minutes |
| [The wooden shelf](#the-wooden-shelf) | Wood, cartridges that rise, the new Starter cartridge |
| [The AI agent page](#the-ai-agent-page) | The new design of the shelf's page, with your changes |
| [Start page](#start-page) | The page that links to all manuals |
| [On the Mac](#on-the-mac) | After you push |
| [Release 27.1.1.0](#release-27110) | After you publish. About ten minutes |
| [After the old games left](#after-the-old-games-left) | After you push version 27.1.0.12. About two minutes |
| [The archive of prototypes](#the-archive-of-prototypes) | After you push and publish: play each download once |
| [To decide](#to-decide) | No hurry |

## SFXEDTR on the PC

Start `D:\Repositories\SHVLCHCK\SFXEDTR-26.12.8.32\SFXEDTR.exe`.

### Library

- [ ] Choose **Everything** with nothing under **Show only**. Does the line at the top say "86 effects with 321 versions"?
- [ ] Does it feel like there are fewer versions than before? Write which one you miss.

### Sounds

Theme **Sounds**.

- [ ] Card **Rain that is heard**: play each one. Does it sound like rain, or like radio noise?
- [ ] Card **Hits that are heard**: **Hit on metal** (and **Step on metal** on **Steps**). Do they sound like metal?
- [ ] Card **Magic that is heard**: play the four spells.

### Rooms (use headphones)

Theme **Sounds**, card **Rooms**, version **Cave**. It opens the backdrop **Rooms and a yard**.

- [ ] Drag the orange noise through the doors. Does it get duller and come from the door?
- [ ] Drag the head through the doors. Does walking through sound right?
- [ ] At **Noise**, choose **Passing car**. Does it go from left to right and get lower as it passes? Does it sound like a toy?
- [ ] At **Noise**, choose a step. Listen to it in **Cave**, **Church**, **Small room**, **Forest**, **Long corridor** and **Fireplace**. Do they differ? Does an echo ring like metal?
- [ ] Card **Filters**: **Old radio**.
- [ ] **Telephone**.
- [ ] **Behind a wall**.
- [ ] **Under water**.

### Timeline

Open an effect and go to the page **Parts**. The timeline is below the view.

- [ ] **Big blast**: drag the bar of the smoke, then drag its end.
- [ ] **Big blast**: drag along the seconds, forward and backward.
- [ ] **Campfire**: press **End it**.
- [ ] **Campfire**: click the flames' **Size**, and at **Over time** choose **Draw a new one**. Bend the curve.
- [ ] Write what was hard to find.

### Scenes

Page **Scenes**.

- [ ] **Storm at the lake**: does thunder come after each flash? Does the torch have a stick?
- [ ] **Winter evening**: do the street lamps glow on their posts?
- [ ] **Night of fireworks**: do people hold the lanterns?
- [ ] **Cave with a torch**: can you hear the echo of a cave?
- [ ] **Play the tour**, and watch it to the end.

### Manual

`editors/SFXEDTR/docs/man/README.md`, or as a web page in `editors/SFXEDTR/docs/html/`.

- [ ] Read the start. Is it clear for somebody who has never seen the editor?
- [ ] Follow **Make a dragon sneeze** exactly as written.
- [ ] Is it clear what waits for what (**Begins** and **Wait**)?

### Manual inside SFXEDTR

- [ ] Press **F1** in the library, on an effect, on its **Parts**, on **Variations** and in **Scenes**. Does the right page open each time?
- [ ] Press **F1** again, or Escape. Is everything as it was?
- [ ] Press **Manual** at the top right, then **All pages**. Is it easy to find something among so many pages?
- [ ] Scroll with the wheel and with the bar. Is the text good to read?
- [ ] The shelf has **Manual** and **F1** too.

### After the code review (26.12.8.35)

Start `start\Windows\SFXEDTR.cmd`. A large file was split, so this is a quick look that nothing went missing.

- [ ] Open a few effects and change the backdrop. Is the picture as before?
- [ ] With the pointer in the view: touch water and the pond, pull the ball, draw marks and turn the camera.

### The page Sounds

Start `start\Windows\SFXEDTR.cmd` and go to **Sounds**, beside **Library**.

- [ ] Rest the mouse on a few cards. Do you hear each one, and does it stop when the mouse leaves?
- [ ] Move the mouse quickly over many cards. Is that pleasant, or should a card wait a moment before it is heard?
- [ ] Take **Sound** away. Is the page silent?
- [ ] Press **New sound**, choose one, give it a name and make it. Is it easy to understand?
- [ ] In the **Library**, search for `thunder hills`. Does it say that the page Sounds has something?
- [ ] Do you miss anything in the library that is now under **Sounds**?

## A new game on the PC

Make one on the shelf (`start\Windows\Shelf.cmd`, cartridge **Starter**, **Make the game**). Then, in the new game's folder:

```powershell
dotnet run --project engine -- export .
```

Unpack the zip from `release` into a folder of its own, and start the game there.

### The engine's intro (26.12.9.12)

Two small games with the intro are ready in `D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN\artifacts\intro-trial`. Start `Intro Trial.exe` in `Full` and in `Short`.

- [ ] Does the picture look as it should, in colors and sharpness, and does it run smoothly?
- [ ] Is the sound clean, loud enough, and together with the picture?
- [ ] Press **Enter** in the middle of the intro. Does the title screen come, and stay until you press **Enter** again?
- [ ] The same with a mouse button and with a gamepad.
- [ ] In the game's settings, change the main volume and turn on full screen. Does the intro follow both at the next start?
- [ ] Close the window during the intro. The game should close, and show the intro again at the next start.
- [ ] On the shelf, open **Use an AI Agent** and check **Include engine intro**. Does **Use short intro** appear below it?
- [ ] Publish the package with the decoders. [Video-Decoders.md](../../../docs/dev/Video-Decoders.md#publish-the-package-for-windows) has the six clicks.
- [ ] After your push, take the Mac package from GitHub, as [the same page](../../../docs/dev/Video-Decoders.md#add-the-package-for-the-mac) says, or ask Claude to do its part.

### Download

- [ ] Are the game, `README.txt` and `docs\manual.html` in it? Do both texts make sense to a player?

### Settings page

Title screen, **Settings**.

- [ ] **Text size**: try **Large** and **Largest**. Is any text cut off?
- [ ] **Silent in the background**: switch it on, and use another program.
- [ ] **Open the save folder**.
- [ ] **Original settings**: does everything go back, keys too?
- [ ] **Make portable**, close the game, move its folder and start it again. Are your settings and saves still there?
- [ ] **Stop being portable**. Are they still there?

### How to play

- [ ] Title screen, **How to play**: read all pages with the gamepad alone. Is it always clear what is chosen?
- [ ] The same from the pause menu. Does the game go on where it was?
- [ ] Give an action another key, and look at the page **Controls**. Is the new key in the table?
- [ ] Set **Text size** to **Largest**, and look at the tables on **Controls**.
- [ ] Bold words have a color. Do you like it?
- [ ] Put the program alone into an empty folder. Is **How to play** still there?

### Gamepad

- [ ] **Keys and buttons** with the 8BitDo gamepad: give an action a new button and use it. Skip if you did this already.

### Change its files (26.12.9.10)

Make the game anew and export it, because one from before cannot do this. Unpack the zip into a folder of its own.

- [ ] Choose **Make portable**. Are all files of the game in `data\game` beside it? Close the game, change something there, such as `title` in `game.json`, a text in `menus.json` or a picture, and start it again. Is the change there?
- [ ] Break a file, for example by deleting a comma in `data\game\menus.json`. Does the message make sense to a player, and does the game go on with its own file?
- [ ] Choose **Stop being portable**. Is a file such as `data-2026-12-31.zip` beside the game with everything in it, is `data` gone, and are your settings still there?
- [ ] Without portable mode: make a folder `mods` beside the game with only one changed file, with the same name and folder as in the zip. Is the change there after a start?
- [ ] Read **CHANGE THE GAME** in `README.txt`. Would a player understand it?

### Breakout from the new prompt

- [ ] Make a new breakout game with the prompt from the shelf (**Use an AI Agent**). Do the bricks really break into pieces?

## ActionRoguelite on the PC

Run this in `D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN`:

```powershell
dotnet run --project games/prototypes/ActionRoguelite/src -c Release
```

Walk with the arrow keys or W, A, S and D. **Space** swings the tool, **Q** changes it, **V** changes the view, and **L** changes the light.

### Publishing it (27.1.0.0)

The zip in `artifacts\release` is made with 27.1.0.0.

- [ ] Push `development`, wait until the build on GitHub is green, and merge it into `main`.
- [ ] Unpack `D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN\artifacts\release\ActionRoguelite.zip` into an empty folder, start `ActionRoguelite.exe` and play for a minute.
- [ ] Publish it with the steps under **Publish** in [GitHub-Release.md](../../../games/prototypes/ActionRoguelite/release/GitHub-Release.md).

### After the code review (26.12.9.25)

What a player notices is small, so a short look is enough. Use the new `artifacts\release\ActionRoguelite.zip` for the points under **The release**.

- [ ] Your saved game still loads, with the village, the bricks and all things.
- [ ] Build something that gives a tool or a jar. Is it in the bag, or on her belt?
- [ ] Close the game in the middle of a night with Alt and F4, and start it again. Is everything still there?
- [ ] Only if the bag and the chest are ever both full: does the text at the smithy tell you what to do?

### The release (26.12.9.24)

Nothing about how it plays should be different. Its parts are in the engine now.

- [ ] Play for ten minutes, with a fight, the bag and the village. Is anything different from before?
- [ ] Unpack `D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN\artifacts\release\ActionRoguelite.zip` into an empty folder and start `ActionRoguelite.exe`. It uses the same saved games as the source.
- [ ] Do you like the icon of the program, an angry clod?
- [ ] Read the text of the release in [GitHub-Release.md](../../../games/prototypes/ActionRoguelite/release/GitHub-Release.md). It also says what to click. **Publish only after ChatGPT's code review,** and export again before.
- [ ] The game is still called ActionRoguelite on its title screen. Should it get a real title before the release?

### The first room (26.12.9.13)

- [ ] Do you like her look, and the look of the clods and the room? Everything after this is drawn in that style.
- [ ] Press V a few times. Which view is best: 50 degrees (Claude's choice), 38 or 62?
- [ ] Press L. Torches (Claude's choice) or moonlight? Are the torches too orange?
- [ ] Does she stand on the ground, or does she float or look like cardboard?
- [ ] Walk behind the pillar and behind a clod. Is the line around her good, and is she always where she should be?
- [ ] Walk around with a gamepad. Nobody has tried it yet.

### She moves (26.12.9.14)

She is now made of parts that move at their joints. There is nothing to hit yet.

- [ ] Run in circles and zigzags. Does she move well, or like a paper doll? Do her feet slide?
- [ ] Swing the shovel and the pickaxe, standing and running, to all sides. Does a blow feel as if it has weight? Is it fast enough?
- [ ] Watch her ponytail and scarf. Too much, too little, or right?
- [ ] Stop and turn quickly. Does a part of her jump in a way that bothers you?
- [ ] Can you see the clods better now? They are lighter, and the ground is darker.

### The fight (26.12.9.15)

Swing with **Space**, roll with **Shift**, dig with **E** and change the tool with **Q**. On a gamepad: bottom button, right shoulder, left shoulder and right face button. Four waves come, and the last one is the largest.

- [ ] **Is it fun?** Would you play this room again? This matters more than everything below.
- [ ] Can you beat it, and is it too easy or too hard?
- [ ] Was each hit you took your own fault, because you had seen the warning?
- [ ] In the last wave, do you still see who attacks and where she is?
- [ ] Do the blows feel strong? Are shaking, flashing and the short stops right, or too much?
- [ ] Shovel or pickaxe: is there a reason to change between them?
- [ ] Do holes help, and does it look right when somebody falls into one and climbs out?
- [ ] Break the lighter wall at the back right, and get the hearts behind it.
- [ ] Try a gamepad. Does it vibrate well, and do the buttons lie well in the hand?
- [ ] Turn on **Calm effects** in the settings. Is it calm enough?
- [ ] Does everything stay smooth on your PC in full screen?

### Tunnels that change every night (26.12.9.16)

The same command. Walk through a way at the back of a room to go on. In a resting place, **Space** beside the rope climbs up. Upgrades, the village and the Landlord are still missing.

- [ ] Go down all three levels to the empty hall. An automatic player needs about four minutes. How long do you need, and is it too easy?
- [ ] Do the signs help you to choose, and can you see them well above the ways?
- [ ] Do the ways close and open clearly enough?
- [ ] Is going from room to room smooth, and is the fade too long or too short?
- [ ] Are the rooms different to fight in? Is there one that you do not like? The pause menu shows the number of the night, and the top right corner the level and the room.
- [ ] Break a wall of lighter earth in another room than the first. Did you notice it by yourself?
- [ ] Quit in the middle of a night, start again and choose **Play**. Does it go on where you were?
- [ ] Get beaten. Is it right that the next night begins at once?
- [ ] Choose **Choose a night** on the title screen, type 4711 and play it. Try the page with the mouse and a gamepad too.
- [ ] Look at the map in the pause menu. Can you follow the lines, although many cross?

### Upgrades (26.12.9.17)

The same command. New keys: **F** throws a jar, **R** changes the jar, **Q** has a third tool, the two trowels. On a gamepad: left face button throws, top button changes the jar, and right face button the tool. View and light are now on pressing the right and the left stick. After a won fight, choose a card with left and right and **Enter**, with a click, or with the bottom button.

- [ ] **Does a night feel different because of what you chose?** This matters more than everything below.
- [ ] Do you understand each card at once? Do you like how the cards look?
- [ ] Is there an upgrade that you always take, or never?
- [ ] An upgrade counts from the next room on. Is that all right, or does it feel wrong?
- [ ] Try the three tools. Are the trowels worth it?
- [ ] Try the three jars. Do you use them, and are two for each room right?
- [ ] On level 2 or 3, meet the boar, the toad and the lantern mole. Do you see what each one is about to do? Does the boar run into walls, and do you go for the mole first?
- [ ] There are more enemies in every room than before. Too many, too few, or right?
- [ ] Do you like the first drawings of the three new enemies? They are finished in step H.
- [ ] Get beaten, or begin a new night over a saved one. Half of the bricks are gone. Fair?
- [ ] Look at **What she has** in the pause menu.
- [ ] Quit in the middle of a night and go on. Are upgrades, bricks, tool and jar still there?

### The bag (26.12.9.18)

The same command. **I** or **Tab** opens the bag when a room is quiet. **C** eats a honey cake.

- [ ] Fill, sort and empty the bag with the mouse, and then with a gamepad. What feels slow?
- [ ] Put on other hats, boots and charms. Do you feel a difference when you fight?
- [ ] Are 12 squares too few?

### The village (26.12.9.19)

The same command, and **Play**. Walk with the arrow keys, or click the ground. **Space**, **Enter** or a click uses what you stand beside: the well, the chest, an empty place or a villager. **Escape** pauses. The chest is now only here, no longer at resting places.

- [ ] **Does the village make you want one more night?** This matters more than everything below.
- [ ] Find the oven (a house sign), climb the rope, and build the bakery. Do you feel the honey cake in the next night?
- [ ] Is it clear what each empty place wants, and what it gives?
- [ ] Does watching it rise feel good, or is it too short?
- [ ] Talk to the villagers before and after you build.
- [ ] Put things into the chest. Is it annoying that you must do this by hand, or a good choice?
- [ ] The enemies now attack a bit more often. Too hard, too easy, or right?
- [ ] Try the village with a gamepad.

### The Landlord (26.12.9.20)

To try him at once, without playing a night down to him, run this. Nothing of it is saved:

```bat
set "ACTIONROGUELITE_ROOM=landlords-hall" & dotnet run --project games/prototypes/ActionRoguelite/src -c Release & set "ACTIONROGUELITE_ROOM="
```

She has every tool and jar there, but no upgrades and only five hearts, so he is harder than at the end of a night. Blows count only while he is dazed: lure him to the bell and swing at it.

- [ ] **Is he fair?** Was each hit your own fault, because you had seen the sign? This matters more than everything below.
- [ ] Do you understand by yourself what the bell is for, and when it is ready again?
- [ ] Can you learn his attacks, because they come in the same order each time? Does each of the three stages feel different?
- [ ] Do the yellow arrows tell you in time how far a wall comes? Is it all right that walls push and do not hurt?
- [ ] He stands behind the bell, or very close to her. Do you still see enough?
- [ ] Is the fight too long or too short? An automatic player needs about a minute.
- [ ] Do you like how he looks and moves? He is finished in step H.
- [ ] Go down to him in a whole night, with upgrades. Is he still strong enough? Then climb the rope.
- [ ] Try him with a gamepad.

### Everybody is drawn (26.12.9.21)

Start the game as above, and **Play**.

- [ ] **Do they all belong together?** Is anybody still wrong?
- [ ] Is the heroine the one from the cartridge?
- [ ] Open the bag and put on each hat and each pair of boots. Do you see at once what she wears?
- [ ] Roll, throw a jar, dig and eat a honey cake (**C**) while you have lost a heart. Does each movement look right?
- [ ] Can you tell the big clod, the rat, the boar, the toad and the lantern mole apart at once in a crowd?
- [ ] Walk close to the villagers and talk to them. Do they look at you, and is the talking pleasant?
- [ ] The Landlord, with the command above: are his attacks easy to read from how he moves?

### Tunnels, village and effects (26.12.9.22)

Start the game as above, and **Play**. To go straight to a room, run this in the Command Prompt. The number after `@` is the level, 1 to 3:

```bat
set "ACTIONROGUELITE_ROOM=wide-hall@2" & dotnet run --project games/prototypes/ActionRoguelite/src -c Release & set "ACTIONROGUELITE_ROOM="
```

- [ ] **Which view should stay?** Press **V** in a fight: middle, low or high. I would keep the middle one.
- [ ] **Which light should stay in the tunnels?** Press **L**: each place its own, torches, or moonlight. I would keep each place its own.
- [ ] **Which light should stay in the village?** Press **L** there: evening, blue hour or golden afternoon. I would keep the evening.
- [ ] Do the three levels feel like three places? Is one of them too dark or too colorful?
- [ ] Do you always see her, every enemy and every orange sign at once? Look at the brown clods on the first level above all.
- [ ] Does anything that stands around look as if you could pick it up?
- [ ] In the village: do you see from the well what is built and what is missing?
- [ ] Do you like the moments when a building rises, a chest waits, an upgrade is chosen and only one heart is left?
- [ ] Confetti when the Landlord is beaten, deep under the ground: funny or wrong?
- [ ] Is it smooth in a large fight, at the size of your screen?
- [ ] Turn on **Calm effects**. Is anything still too restless?
- [ ] In SFXEDTR, look at the four new effects: **Honey splash**, **Picked up**, **Light from a chest** and **Flames on the ground**.

### The story, sounds and music (26.12.9.23)

Start it with headphones, in the Command Prompt:

```bat
dotnet run --project games/prototypes/ActionRoguelite/src -c Release
```

The beginning only comes in a new village. To see it again, move your saved game aside first (**Settings**, **Open the save folder**).

- [ ] **Read the four pages of the beginning.** Do you understand why she goes down? Is the Landlord funny or too much?
- [ ] **Listen to the music** in the village, in a tunnel, in a fight and in the hall. Is it the song you want? Is it too loud or too quiet? Set **Music** in the settings if it is.
- [ ] Listen to steps on the four kinds of ground, hits, earth and the walls of the hall. Does anything sound wrong or tiring?
- [ ] Can you hear the echo change from one level to the next?
- [ ] Do the murmurs fit the four villagers and the Landlord?
- [ ] Talk to each villager, also after a night. Are the lines good, and is any one repeated too soon?
- [ ] Read the Landlord's first letter after a night, and his words in the hall. Can you read them while you fight?
- [ ] After a night, does the page say what you need: what you found, how far you came, what is missing?
- [ ] When the bell tower stands: is the end a good one?
- [ ] **Which light should stay?** Press **L**. The view is settled: only the middle one is left.

## Common Ground on the PC

**Since 27.1.0.25, the commands with `games/CommonGround` and `--like` in this file no longer work,** because the old Common Ground is gone. It is in the archive as a download. The same things, as blocks, are in the new one: `dotnet run --project games/Spaces/src`.

The first eight of the nine steps for enemies and fights. Run this in `D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN`:

```powershell
dotnet run --project games/CommonGround/src -c Release -- green
```

Walk with the arrow keys or W, A, S and D. **X** swings, **Space** rolls, **E** and **Q** choose what comes: an easy, normal or hard round, or a crowd of rats. **X** begins it.

### The cellar (26.12.9.24)

The new corner, in 3D. Everything in it is plain blocks on purpose.

```powershell
dotnet run --project games/CommonGround/src -c Release -- cellar
```

- [ ] Find three yellow blocks and put them into the chest. Is it clear what to do?
- [ ] Open the bag, put on the large lamp and the red boots. Does the light grow, and is the person quicker?
- [ ] Walk around. Do the person's steps fit the ground?
- [ ] Start it a second time. Are the rooms different?
- [ ] Does the line at the bottom name the right keys, also with a gamepad?

### Systems in the engine, and the fence (26.12.9.11)

The code that draws the maps, fights and battles is in the engine now. Nothing should look or play differently.

- [ ] Play each corner for a minute: `-- green`, `-- hillside`, `-- yard` and `-- lane` at the end of the command above. Is anything different from before?
- [ ] See the new fence. In `games/CommonGround/src/data/lane/lane.json`, change the second, third and fourth line of `"rows"` to these, start `-- lane` and walk to the right of the well:

  ```text
      "T....b...::....ffff.PT",
      "P..xxxxx.::....f..f..T",
      "T..xxxxx.::....ffff..T",
  ```

  Do the corners and the sides look right? Put the old lines back afterward, or discard the change in GitHub Desktop.
- [ ] The Miller's Key keeps its old fence, because it was made before. Should it get the new one?

### Three games that a new AI made (26.12.9.9)

Sonnet 5.6 made them from the prompt alone. Start each with `dotnet run --project src` in its folder.

- [ ] `D:\SHVLCHCKGames\LanternLeap`, a platformer. Can you get to the boss with five hearts, and beat it?
- [ ] `D:\SHVLCHCKGames\BogNight`, five minutes against a crowd. Is it too hard or too easy?
- [ ] `D:\SHVLCHCKGames\MillersKey`, a village, a key and one fight in turns. Can you finish it?
- [ ] The real test: give one of the three descriptions with [the prompt](../../../docs/man/New-Game-Prompt.md#the-prompt) to ChatGPT, with a copy of the engine and an empty folder. [What to look at afterward](../../../docs/dev/Engine-Design.md#what-step-111-settled).

### A new game from a corner (26.12.9.8)

This makes a new game that starts with the green, in a folder of its own:

```powershell
dotnet run --project tools/Shvlchck.Cli -- new RatParty "C:/Games/Rat Party" --like green
```

```powershell
dotnet run --project "C:/Games/Rat Party/src"
```

- [ ] Does it start, with its own title and only the green?
- [ ] Open its **How to play**. Does anything there speak of the hillside, the yard or the lane?
- [ ] If you like, try `hillside`, `yard` or `lane` instead of `green`, each with another name and folder.
- [ ] Look at [which kind of game needs which parts](../../../docs/man/AI-Guide.md#fights-and-enemies) in the guide. Does it answer it for a game you have in mind?

### The lane (26.12.9.7)

```powershell
dotnet run --project games/CommonGround/src -c Release -- lane
```

Walk with the arrow keys or W, A, S and D. **E** talks and opens, **Q** shows what is to do.

- [ ] Talk to the baker. Is it clear what you have to do?
- [ ] Take the way west, win on the green (easy is fine), and see that you come back by yourself. Three seconds after the win: too fast or too slow?
- [ ] Do the same on the hillside (north) and in the yard (east). The best results page shows first on the green and the hillside.
- [ ] Try the chest before all three are won. Does it say why it stays shut?
- [ ] Open the chest, then the gate, and take the cake to the beekeeper. Do you hear the tune at the end?
- [ ] Close the game in the middle and start it again. Are you where you were, with your things and wins?
- [ ] Press **Q**, and also **What is to do** in the pause menu. Is the page clear, open and done?
- [ ] **Start the story again** and **Back to the lane** in the pause menus. Do they do what you expect?
- [ ] The same with a gamepad: bottom button talks and opens, top button shows what is to do.
- [ ] Do the baker, the chest, the gate and the beekeeper look right? The pictures are from Deep Sett and the green.

### Music and best results (26.12.9.6)

Start `dotnet run --project games/CommonGround/src` with the sound on.

- [ ] **The green,** easy round (press Q before you begin). Is the music calm at first, a fight when the rats come, and darker with the badger? Does it change too often between two waves?
- [ ] Win the round. Do you hear a short tune, and does a page show your time in yellow about a second later?
- [ ] Is that page in your way? Does it ever close by itself because you were still pressing a key?
- [ ] **Best results** on the title screen: go through the four lists with the arrow keys, the mouse and the gamepad.
- [ ] **The hillside:** does the music change when somebody sees you, and at the boar? Is your time in the list after the flag?
- [ ] **The yard:** the music is calm in your turn and a fight in theirs. Good, or annoying? Write it here.
- [ ] Is the forest song from Deep Sett right for all of it?
- [ ] **Fixin', Marble Run and Roadworks:** are your old best results still there?
- [ ] **Deep Sett, Spadework, Roadworks, Turned Earth, Call a Spade and "Well, Spoken":** the music should be as before. Write it here if something sounds different.

### A battle in turns (26.12.9.5)

```powershell
dotnet run --project games/CommonGround/src -c Release -- yard
```

**E** and **Q** choose easy, normal or hard, and a click begins. Point at a tile or at somebody, and click. **E** and **Q** then choose another action, **Tab** the next person, the right mouse button takes a step back, and **T** ends the turn.

- [ ] Do you find out how it goes without reading the manual?
- [ ] Is it clear before each click what will happen? And does exactly that happen?
- [ ] Win on **normal**, and lose once. Is it clear both times why, and how to go on?
- [ ] Try **hard**. A simple automatic player won only 3 of 20 battles there. Is it fair, or too hard?
- [ ] Do the others play sensibly? Do you ever wait for them?
- [ ] Is it too fast, too slow or right when they do something?
- [ ] Brace with the heroine, push a rat against a wall, and give a honey cake. Is it clear what each does?
- [ ] Do people who are taller than a tile hide something that you need to see?
- [ ] Play a battle only with the keys, and one with the gamepad: the bottom button does it, the right one goes back, the left one is the next person, the top one ends the turn, and the shoulder buttons change the action.

### A round and two bosses (26.12.9.4)

On the green, with the command above:

- [ ] Play a **normal** round up to the badger, and drive it off. It takes about four minutes. Is that too long, too short or right?
- [ ] Is it clear that the badger has to charge into a hole? The line at the bottom says it. Would you rather find it out alone?
- [ ] Can you see in time where it charges and where it comes out of the ground?
- [ ] Do hearts come often enough, and do you see them on the grass?
- [ ] Try **easy** and **hard**. Do they feel different enough?
- [ ] Lose all hearts, and win once. Is it clear both times how to go on?

On the hillside, with the command below:

- [ ] Go to the pit before the flag. Can you learn what the boar does, and drive it off?
- [ ] Its leap is shown as a row of dots, and the place where it lands as a box. Can you read that in time?
- [ ] Lose against the boar. Do you begin again at the small flag?
- [ ] Is it too easy, too hard or right?

### The hillside (26.12.9.3)

The same game, seen from the side:

```powershell
dotnet run --project games/CommonGround/src -c Release -- hillside
```

Run with the arrow keys or A and D. **Space** jumps, longer for higher. **X** throws.

- [ ] Run and jump to the flag. Does it feel as good as in Spadework?
- [ ] Throw while you stand, run and jump. She always shows the pose of somebody who stands. Does that bother you?
- [ ] Jump on a beetle, a frog and a bee. Do you bounce well, and higher when you hold **Space**?
- [ ] Touch a beetle from the side. Is it clear what happened?
- [ ] Wait in front of a toad. Can you see in time where it will spit, and jump over it?
- [ ] Lose all hearts, and reach the flag. Does a throw begin the hillside again both times?
- [ ] Is it too easy, too hard or right?
- [ ] The same with a gamepad: the bottom button jumps, the left one throws.
- [ ] Play a level of Spadework. Does everything feel as before?

### Enemies that attack (26.12.9.2)

- [ ] Let the rats come. Can you see in time where they will leap, and step aside?
- [ ] Find a boar (on the green, not at the start). Step aside when it charges. Is it stunned when it runs into a wall?
- [ ] Find a toad. Step aside from its spit, then swing at the spit. Does it go away?
- [ ] Run away from a boar. Does it give up and go home?
- [ ] Lose all hearts. Is it clear what happened, and does a swing begin the green again?
- [ ] Is it too easy, too hard or right? Is 10 a good number of rats to begin with?
- [ ] Are the orange warnings on the ground easy to see, also in a crowd? Do you like how they look?
- [ ] Are the sounds right? The leap and the charge themselves have none yet, only their warning.

This shows the boxes behind the picture:

```powershell
dotnet run --project games/CommonGround/src -c Release -- green --show-boxes
```

- [ ] Does what you see match the boxes when somebody is hit?

### The crowd (26.12.9.1)

Choose a crowd with **E** before you begin, and press **E** until the line at the top says 300. They attack now, but only two rats at a time.


- [ ] Wait until all rats are there. Do they surround her well, or do they tremble or queue?
- [ ] Walk around. Does the crowd follow in a believable way?
- [ ] Go into the walled room at the upper left, whose door is one tile wide. Do the rats get through the door?
- [ ] Swing into the crowd. Does it feel strong? Is the short stop after a hit too long, too short or right?
- [ ] Roll through the crowd. Does it get you out?
- [ ] Press **E** until there are 800 rats. Does it stay smooth?
- [ ] Try it with a gamepad: the left face button swings, the bottom one rolls.

## The new Common Ground on the PC

Version 27.1.0.3. Open the Command Prompt and type these two lines:

```cmd
cd /d D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN
dotnet run --project games/Spaces/src
```

You judge the look. All colors, sizes and words are in data files, so they are easy to change.

- [ ] The map: do you like it? Can you read everything, and is it clear what the dashed places mean?
- [ ] Click a place, and press Escape to come back. Try the arrow keys and Enter too, and a gamepad if one is near.
- [ ] **Moving**, **From above**: walk around. Does the small green block find its way to you?
- [ ] **Moving**, **Run and jump**: get onto the thin ledges. Does the jump feel right?
- [ ] **Moving**, **Between areas**: walk onto a colored tile.
- [ ] **Fights**, **From above**: J is the sword, K the arrow, L the fireball and I lightning. Can you tell them apart? Do you see in time where a red block will strike?
- [ ] **Quests and things**: open the first chest, the door and the second chest with E.
- [ ] The sounds are only plain stand-ins. Is one of them annoying?

### New in version 27.1.0.5

Thirteen more places, started with the same two lines. About fifteen minutes.

- [ ] The map: is it still easy to read with more solid lines?
- [ ] **Fights**, **From the side**: does jumping and striking feel right?
- [ ] **Fights**, **In a 3D room**: can you see well enough what happens?
- [ ] **Fights**, **On a grid**: try it with the mouse only, then with keys only. Q changes the attack, and T ends your turn.
- [ ] **Quests and things**, **Bag and things to wear**: take the boots, press B, and put them on. Do you notice that you are faster?
- [ ] **Quests and things**, **Upgrades**: take three yellow blocks and choose something.
- [ ] **Story**, **Talking**: talk to both green blocks, and then to the first one again.
- [ ] **Story**, **Large people**: tell the joke. Backspace goes back to the last choice.
- [ ] **Levels**: build a wall with E in **Maps from tiles**, press E in **Rooms in 3D**, and walk through a few doors in **Levels that change**.
- [ ] **Figures**: E waves, and in **With joints**, Q puts on the hat.
- [ ] **The computer's turn**, **Planning**: is the computer too strong, too weak or about right?

### New in version 27.1.0.6

Seven places in 3D, started with the same two lines. About fifteen minutes.

- [ ] **Racing**, **Driving**: drive once around. Is the car easy to steer, and does the camera follow well? E puts you back onto the road.
- [ ] **Physics**, **Balls and platforms**: bring the blue ball over the gap into the yellow field. Too hard, too easy or about right?
- [ ] **Physics**, **Floating**: drive the boat between the crates, and drop one with E. Does the boat feel like a boat?
- [ ] **Light and weather**, **Lamps and night**: E turns the lamps off, and C shows the flat map. Can you see enough in both?
- [ ] **Light and weather**, **Sky and weather**: C changes the weather, and holding E makes the day faster. Walk through the snow. Do you see your footprints?
- [ ] **Light and weather**, **Water**: swim, splash with E, and change the water with C.
- [ ] **Light and weather**, **Materials**: go along the row with the left and right arrow keys. E makes balls, and C makes things wet.

### New in version 27.1.0.7

Eight more places, started with the same two lines. About twenty minutes. You need to listen this time, because nobody has heard any of it yet. Headphones are best.

- [ ] The map: nearly everything has a solid line now. Is it still easy to read?
- [ ] **Sound**, **Music**: stand beside the blue, the yellow and the red block. Does the music change at a good moment and without a jump?
- [ ] **Sound**, **Sounds from a place**: walk around with your eyes closed. Do you hear where things are? Do the rain, the river and the rooms sound real?
- [ ] **Sound**, **Voices**: let all four blocks speak. Can you understand them and tell them apart?
- [ ] **Effects**: go through all ten with the left and right arrow keys. Do the sounds fit what you see?
- [ ] **Menus**, **Settings and keys**: change a key, and turn the music and the voices down. Is it all still there after a restart?
- [ ] **Menus**, **Saving and best results**: save, close the game and continue. Is it clear which saved game is which?
- [ ] **Menus**, **Buttons for editors**: this is "Try the controls" from SFXEDTR. Is anything missing that you had there?
- [ ] **The crowd**: go up to 1,000 blocks. Write down the two times at the bottom, and whether it still moves smoothly.
- [ ] Start the shelf and click **Common Ground**. Does the new one open?

### New in version 27.1.0.8

One more place. About ten minutes. To start right in the race, type this instead of the second line:

```cmd
dotnet run --project games/Spaces/src -- racing/a-race
```

- [ ] **Racing**, **A race**: race once against the easy red cars. Too easy, too hard or about right? After a victory they are better in the next race. How are medium and hard?
- [ ] Do the red cars drive like somebody who wants to win, and do they pass you in a fair way?
- [ ] Can you read the map, the dial and the place while you drive?
- [ ] Leave the road and press E. Turn around and drive the wrong way for a moment. Is it clear what happens?
- [ ] Two laps: too short, too long or about right?
- [ ] The sounds of the countdown, a lap and a hit are plain stand-ins. Is one of them annoying?

### New in version 27.1.0.9

Two more places. About ten minutes. To start right in one of them, type one of these instead of the second line:

```cmd
dotnet run --project games/Spaces/src -- cards/deck-and-hand
dotnet run --project games/Spaces/src -- cards/counting-cards
```

- [ ] **Cards**, **Deck and hand**: drag a card to a place where it fits, and one where it does not. Does it feel like a card? Is anything too slow or too fast?
- [ ] Click a card and then a place, instead of dragging. Then try only the arrow keys and Enter, and a gamepad if one is near.
- [ ] Press G a few times to deal anew. C makes all movements calm. Which one do you like more?
- [ ] **Cards**, **Counting cards**: play a few rounds of 21. F takes a card, T stops, and G is the next round. Is it always clear who won and why?
- [ ] The sounds of the cards are plain stand-ins. Is one of them annoying?

### New in version 27.1.0.10

Three more places. About ten minutes. To start right in one of them, type one of these instead of the second line:

```cmd
dotnet run --project games/Spaces/src -- story/painted-places
dotnet run --project games/Spaces/src -- story/first-time-tips
dotnet run --project games/Spaces/src -- the-computers-turn/what-each-side-has-seen
```

- [ ] **Story**, **Painted places**: press C a few times to go from place to place. Is the change from day to night too slow or too fast? Is it nice that it gets dark before the room comes?
- [ ] At night, walk to the wood and press E, then go through the door of the house. Light the candle too. Then do the same with clicks.
- [ ] **Story**, **First-time tips**: walk around and do what the tips say. Does any tip come at a bad moment, or go away too early? Close the game and start it again: no tip should come.
- [ ] **The computer's turn**, **What each side has seen**: play a game until all yellow blocks are taken. Is it clear what bright, dark and black tiles mean? Press Q to see what the computer knows.
- [ ] Try one of them with a gamepad if one is near.

## The library of pictures (27.1.0.11)

Open `docs/html/Pictures.html` in a browser. It shows all 161 pictures of our games that a new game can use.

- [ ] Is a picture missing that you would like to use again, or is one there that should not be?
- [ ] Do the sentences fit the pictures?
- [ ] The last part is Reserved: the heroine in four versions, the honey badger and the Landlord. Is that right? The villagers and the two small moles are free for any game.
- [ ] Type `dotnet run --project tools/Shvlchck.Cli -- pictures --kind plant --style pixel-art` in the Command Prompt, in the engine's folder. Is the list easy to read?
- [ ] Read **Where we stand after F11** in `docs/dev/Plan.md`. It ends with five questions for you.

## IMGEDTR on the PC

New in 27.1.0.18. Double-click `start\Windows\IMGEDTR.cmd`, or type this in the Command Prompt, in the engine's folder:

```bat
dotnet run --project editors/IMGEDTR/src
```

- [ ] **The look:** do you like the page as a whole? Write what bothers you.
- [ ] Are the cards large enough, and do the colors behind the pictures fit?
- [ ] Go through all pictures with the mouse wheel. Is it smooth?
- [ ] Rest the mouse on people and animals. Is it good that they move only then?
- [ ] Type `fence`. Click the fence, and choose a few of its **Pieces**.
- [ ] Click the **Baker**, and choose other **Movements** and another **Side**.
- [ ] Choose a **Style**, a kind and a place together. Do you find what you are looking for?
- [ ] Is the heroine only in the tab **Reserved**?
- [ ] Press **Copy the command** and **Open its folder**.
- [ ] Choose 150 % or 200 % at **Size**. Is everything still easy to use?

### Change colors

New in 27.1.0.20. Close IMGEDTR if it is open, and start it again as above.

- [ ] Search `red house`, click it, and press **Change colors**. Click **Roof** and make it blue. Does the shading look right?
- [ ] Press **Undo**, **Redo** and **Back to the first colors**.
- [ ] Press **Tones** beside **Walls**, and change one tone alone. Is it clear what that does?
- [ ] Write a **New name**, such as `House by the sea`, correct the sentence, and press **Save as a new picture**. Is it in the library at once? There is a **Blue house** already, so that name gets a message.
- [ ] Copy the new one into a game with **Copy**.
- [ ] Change the colors of the **Baker**, also by dragging in the color field. Does the new color show at once? The exact picture follows after a few seconds. Do you see a difference?
- [ ] Are the names of the colors easy to understand? Write which are not.
- [ ] Delete the folder of a picture that you saved only to try, in `editors/IMGEDTR/src/data/pictures`, or tell me to.

### The cartoon village

New in 27.1.0.21. Close IMGEDTR if it is open, and start it again as above. The whole village is in the picture `tests\Shvlchck.Graphics.Tests\Pictures\CartoonVillage.png`.

- [ ] Look at the village. Would you want it in a game? Write which picture does not fit, or looks wrong.
- [ ] Choose **Houses**, and compare the four cartoon houses with the **Red house**. Is the style right?
- [ ] Choose **Fences**, click each one, and look at its **Pieces**. Do you see a gap or a line between two pieces?
- [ ] Choose the style **Cartoon** and the view **from above**. Are the sizes right beside the baker?
- [ ] Press **Change colors** at the **Cartoon cottage**, and make the roof another color.
- [ ] What is missing most in the village? Cartoon people for such a map do not exist yet.

### The map for fences, and the bee

New in 27.1.0.22. Close IMGEDTR if it is open, and start it again as above.

- [ ] Search `wooden fence`, click it, and press **Try it on a map**. Do you see at once what to do?
- [ ] Draw with the left mouse button, and take away with the right one. Do the pieces change as you expect?
- [ ] Draw a **Gate, open** and a **Gate, shut** into a side that goes up and down. Do they look right?
- [ ] Choose the other sets and another **Ground**. Your drawing should stay. Which set looks best, and which looks wrong?
- [ ] Do the same with the **Cartoon high wall**. Is the person the right size beside it?
- [ ] Press **Undo**, **Redo**, **Clear** and **Yard with a gate**.

### Pictures of your own, and new ones

New in 27.1.0.23. Close IMGEDTR if it is open, and start it again as above.

- [ ] Drag a PNG of your own from its folder onto the window. Do you see at once what to do? Is what is filled in right?
- [ ] Press **Add to the library**, and copy the picture into a game. Is it there a minute later?
- [ ] Open the tab **New**. Press **Redo**, write a few words, and press **Write it down**.
- [ ] Press **Remove**, then **Take it back**. Then press **Keep**.
- [ ] Drag a file that is no PNG onto the window. Is the sentence clear?

### The cartridge, the download and the manual

New in 27.1.0.24. Close IMGEDTR if it is open. Double-click `start\Windows\Shelf.cmd`, or type that in the Command Prompt, in the engine's folder.

- [ ] Do you like the cartridge of IMGEDTR? Does it fit beside the others?
- [ ] Click it. Does IMGEDTR open?
- [ ] Press **F1**. Is the manual easy to follow, and are its pictures clear? Open **Change colors** and press **F1** again: it now opens that page.
- [ ] Unpack `editors\IMGEDTR\release\IMGEDTR.zip` into a folder outside the engine, and double-click `IMGEDTR.exe`. Search, copy a picture into a game, and change a color.
- [ ] In this download, open the tab **New**, and drag a PNG onto the window. Is the sentence clear?
- [ ] Would you want a picture of your own to stand on the map too? It is left out, because it needs two more questions.
- [ ] Search `bee` and rest the mouse on the **Cartoon bee**. Are the wings too fast or too slow, and does it hover nicely?

## The wooden shelf

Start the shelf with `start/Windows/Shelf.cmd`.

- [ ] Does it look like real wood, and like the drawing you approved?
- [ ] Point at both cartridges. Do they rise nicely, and is the sentence easy to read?
- [ ] New in 26.12.9.8: the cartridge of **Common Ground**. Does it look right between the others, and does a click start the game?
- [ ] Click **SFXEDTR**. Can you read the box that says it is being built?
- [ ] Use only the keyboard: **Tab**, the arrow keys and **Enter**. Do you always see where you are?
- [ ] Make the window very wide, very narrow and very low. Does the wood follow, and can you scroll in the low one?
- [ ] Is the wood sharp enough on your screen? With Windows at more than 100 percent it is a little soft.

## The AI agent page

Start the shelf with `start/Windows/Shelf.cmd` and choose **Use an AI Agent**, under the Starter cartridge.

- [ ] Does the page look like your sketch, with your changes?
- [ ] Does the title of the window say "SHVLCHCK: Create a new game", and go back when you leave the page?
- [ ] Make the window wider and narrower. Do the text boxes follow, with **Title** and **Subtitle** equal?
- [ ] Press the circle with the **i**. Is the popup right? Attach a file: does the number under **Resources** change?
- [ ] Press **Example game**, at the right of **Game**.
- [ ] Do the three links open the right pages: **here**, **.NET 11 SDK** and **export games**?
- [ ] Rest the mouse on the controls, also on a gray button. Are the tooltips right and short enough?
- [ ] Choose a location with the folder button. Do **Create** and **Open** wake up when you expect it?
- [ ] Press **Create**, wait, then **Open** and **Copy game generation prompt**.
- [ ] Close the shelf, start it again and fill in the same filename and location. Is **Create** gray, and can you still copy the prompt?

## Start page

Open `D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN\docs\index.html` in a browser.

- [ ] Click a few links of each part. Does every page open, and do you like the sentences on the cards?
- [ ] Make the window narrow, as on a phone. Is everything still easy to find?

## On the Mac

Push first. The steps for "Apple could not verify" are in the [shelf's manual](../../../editors/Shelf/docs/man/README.md#on-a-mac).

### Getting it

- [ ] Download the ZIP from GitHub. Start `start/MacOS/SFXEDTR.command` with the **Open Anyway** steps.
- [ ] The same for `start/MacOS/Shelf.command`.
- [ ] Clone with GitHub Desktop. Both files should open without the message.

### SFXEDTR

- [ ] Sounds.
- [ ] Rooms.
- [ ] Timeline.
- [ ] Scenes.
- [ ] The tour.
- [ ] The Command key works in place of Ctrl (**Command and S**, **Command and Z**).
- [ ] **F1** opens the manual. Many Macs need **fn and F1**. The button **Manual** does the same.
- [ ] Scroll the manual with the trackpad. Is the speed right?
- [ ] In the manual, open **Your first five minutes**, go to the page about starting on a Mac, and follow a link to a web page. Does it ask first, and then open Safari?

### Shelf

- [ ] On **Make it with an AI agent**, drop a file onto the form **Your game**.
- [ ] Press **Choose** beside **Location**, and pick a folder.

### An exported Starter game

- [ ] Is the zip complete: the app, `README.txt` and `docs`?
- [ ] Open `docs/manual.html` in Safari.
- [ ] In a freshly downloaded copy, what does **Make portable** say?
- [ ] Move the app with Finder and try **Make portable** again. Is the folder `data` beside the app?
- [ ] **Open the save folder**.
- [ ] **How to play** from the title screen and from the pause, with keys and with a gamepad.

## Release 27.1.1.0

Version 27.1.1.0. Claude started each download once and saw its first page. After you publish:

- [ ] On GitHub, under **Actions**, is the newest run of **Build and export** green?
- [ ] On [the releases page](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/latest), are there four zips: IMGEDTR, SFXEDTR, ActionRoguelite and Starter?
- [ ] Download [IMGEDTR.zip](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/latest/download/IMGEDTR.zip) and unpack it. Does it start, and can you copy a picture into a game?
- [ ] Read the top of [the release notes](../../../docs/rn/rn27.1.md). Do they say what is new so that you would understand it?
- [ ] Follow "A first trip around the map" in [the manual of Common Ground](../../../games/Spaces/docs/man/README.md#a-first-trip-around-the-map). It was written by ChatGPT. Is anything unclear?

## After the old games left

Version 27.1.0.12. The ten finished games and the five test programs are only in the archive now.

- [ ] On GitHub, under **Actions**, is the newest run of **Build and export** green?
- [ ] Look at [the list of games](../../../games/README.md) on GitHub. Is it easy to find the older games from there?

## Copy a picture into a game

Version 27.1.0.13. In the Command Prompt, in the engine's folder. The first line makes a game, and the second copies a house into it:

```
dotnet run --project tools/Shvlchck.Cli -- new TryPictures "D:\SHVLCHCKGames\TryPictures"
dotnet run --project tools/Shvlchck.Cli -- pictures red-house "D:\SHVLCHCKGames\TryPictures"
```

- [ ] Is it clear from what the command says how a game or an AI shows the house?
- [ ] Look at the picture of the small farm in the thread. Do the house, the child and the fence fit together?

## Menus after the merge (27.1.0.15)

Four games had their own code for menus, and now they share the engine's. Everything should work as before. In the Command Prompt, in the engine's folder, each line starts one of them:

```bat
dotnet run --project games/Starter/src
dotnet run --project games/Spaces/src
dotnet run --project games/prototypes/ActionRoguelite/src
```

- [ ] In one or two of them: open the settings, the keys and the manual, and go back with Esc. Is the line selected again that you came from?
- [ ] Do your old settings and your saved game of ActionRoguelite still open?

## The walk through the games (27.1.0.16)

A program now plays Common Ground and Starter like a person, before every release. In the Command Prompt, in the engine's folder:

```bat
dotnet run --project tools/Shvlchck.Walk
start artifacts\walk\walk.html
```

The first line takes about four minutes. Go on with your work meanwhile.

- [ ] Does it ever get in your way: the mouse, the keyboard, a sound, or a window that comes to the front?
- [ ] Look through the page. Does a picture look wrong to you? They are the ones that count as good from now on.

## A game from places of Common Ground (27.1.0.17)

In the Command Prompt, in the engine's folder. The folder of the game can be another one, but it must be new:

```bat
dotnet run --project tools/Shvlchck.Cli -- new TwoPlaces "C:\Games\TwoPlaces" --with music,best-times,pictures
cd /d "C:\Games\TwoPlaces"
dotnet run --project engine -- add fights/from-above
dotnet run --project engine -- add quests-and-things/quests-keys-and-chests
dotnet run --project src
```

- [ ] Does the title screen look fine, and is it clear what each line opens?
- [ ] Open the village. Does the walk look right?
- [ ] Listen to the song for a minute. Each game gets its own, composed from its name. Is it good enough to begin with?
- [ ] Play the fight with a gamepad. Are all attacks there?
- [ ] Run `dotnet run --project engine -- placeholders`. Is the list clear?
- [ ] Copy any WAV file of yours into `src\data\sounds` as `my-sword.wav`, run `dotnet run --project engine -- swap placeholder_sword sounds/my-sword.wav`, and play the fight again. Do you hear it?

## Copy with a button (27.1.0.19)

In the Command Prompt, in the engine's folder. This makes a game to try it in, so that none of ours changes, and opens IMGEDTR:

```bat
dotnet run --project tools/Shvlchck.Cli -- new TryPictures "C:\Games\TryPictures"
dotnet run --project tools/Shvlchck.Cli -- add figures/finished-pictures "C:\Games\TryPictures"
dotnet run --project editors/IMGEDTR/src
```

- [ ] Choose the red house, press **Another folder**, choose `C:\Games\TryPictures`, press **Copy**. Is it clear what happened, and where the picture is?
- [ ] Press **Copy** again. Does it say that the game has it already?
- [ ] Choose the smith, and under **Put it in the place of a stand-in** press **Swap it in**. Then run `dotnet run --project "C:\Games\TryPictures\src"`: is the smith in the place of the figure?
- [ ] Is the right side still easy to read, with all that is on it now?

## Three games by fresh AIs (27.1.0.25)

Each was made by an AI that knew only our guide. In the Command Prompt:

```bat
cd /d "D:\SHVLCHCKGames\Trial-27.1.0.25\HoneyRun"
dotnet run --project src
```

```bat
cd /d "D:\SHVLCHCKGames\Trial-27.1.0.25\LanternTricks"
dotnet run --project src
```

```bat
cd /d "D:\SHVLCHCKGames\Trial-27.1.0.25\ParcelRun"
dotnet run --project src
```

- [ ] **Honey Run:** is it fun for five minutes? Are the wasps too easy, and do they look too much like bees?
- [ ] **Lantern Tricks:** are the rules clear without the manual, and do the cards feel good with the mouse?
- [ ] **Parcel Run:** does the truck drive well, and do you always know where the next house is?
- [ ] Listen to all three. Nobody has heard them yet.
- [ ] Do the three feel like different games, or like the same one in other clothes?

## The archive of prototypes

After you have pushed and published the release **prototypes-1**. Download each program from [the archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) and play it for a few minutes. They are fresh builds, and each one started for a few seconds without sound. Nobody has played them.

- [ ] Does the page of the archive look right, and does a click on a cartridge open its page?
- [ ] Fixin' (`Breakout.zip`)
- [ ] Paddle Duel (`Pong.zip`)
- [ ] Marble Run
- [ ] Jukebox
- [ ] Spadework
- [ ] Deep Sett
- [ ] Roadworks
- [ ] Turned Earth
- [ ] Call a Spade
- [ ] Well, Spoken
- [ ] Window
- [ ] Mixed Scene
- [ ] Many Sprites
- [ ] Controls
- [ ] Voices
- [ ] Common Ground

If you publish the engine's release **27.1.0.0** too:

- [ ] Do `ActionRoguelite.zip`, `SFXEDTR.zip` and `Starter.zip` from its page start?

## The mini golf example

Start the shelf with `start/Windows/Shelf.cmd` and open **Make it with an AI agent**.

- [ ] Press **Example game**. Is the idea what you had in mind?
- [ ] Choose a location, press **Create**, then **Copy game generation prompt**, paste it into an AI agent in the new game's folder and let it make the game. Do the effects come at the right moments?


## A composed song

The engine can compose songs since 27.1.0.14, and nobody has listened to one yet. In the Command Prompt, in the engine's folder:

```bat
dotnet run --project tools/Shvlchck.Cli -- compose artifacts\song-7.SHVLCHCK_SNDTRK_project --seed 7
```

- [ ] Open `artifacts\song-7.SHVLCHCK_SNDTRK_project` in the old Soundtrack Editor. Does it open, and does it sound like a song of the editor?

## To decide

No hurry.

- [ ] Near copies: **Warning circle** and **Warning runes**. Keep both?
- [ ] **Blue night** and **Mill at night**. Keep both?
- [ ] **Heavy hit** and **Ground slam**. Keep both?
- [ ] **Falling ash** and **Ash from a far fire**. Keep both?
- [ ] Your own big review of all effects, with [SfxToImprove.md](SfxToImprove.md) as the list of weak spots.
- [ ] Step 129: the new way of starting a game was not better on the whole. Look at the four pictures in the thread. Go on with step 130 (F5)?
- [ ] A cartridge picture for Common Ground. Needed before the game's eighth step.
- [ ] Sort out your private roadmap, whose PC version was saved separately.
