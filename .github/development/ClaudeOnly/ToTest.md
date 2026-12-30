# To test

Tick what is fine, and write a note under what isn't. Claude adds new things here after each step.

Everything in SFXEDTR up to version 26.12.8.24 was tried on the PC and the Mac and is fine, so it isn't here.

| Place | What |
|---|---|
| [SFXEDTR on the PC](#sfxedtr-on-the-pc) | Library, sounds, rooms, timeline, scenes, manual |
| [A new game on the PC](#a-new-game-on-the-pc) | Settings, portable, download, gamepad, breakout |
| [Common Ground on the PC](#common-ground-on-the-pc) | A round with a badger at its end, a large crowd, the hillside with a boar, and a battle in the yard |
| [The AI agent page](#the-ai-agent-page) | The new design of the shelf's page, with your changes |
| [Start page](#start-page) | The page that links to all manuals |
| [On the Mac](#on-the-mac) | After you push |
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

## A new game on the PC

Make one on the shelf (`start\Windows\Shelf.cmd`, cartridge **Starter**, **Make the game**). Then, in the new game's folder:

```powershell
dotnet run --project engine -- export .
```

Unpack the zip from `release` into a folder of its own, and start the game there.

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

### Breakout from the new prompt

- [ ] Make a new breakout game with the prompt from the shelf (**Use an AI Agent**). Do the bricks really break into pieces?

## Common Ground on the PC

The first five of the nine steps for enemies and fights. Run this in `D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN`:

```powershell
dotnet run --project games/CommonGround/src -c Release -- green
```

Walk with the arrow keys or W, A, S and D. **X** swings, **Space** rolls, **E** and **Q** choose what comes: an easy, normal or hard round, or a crowd of rats. **X** begins it.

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

## The mini golf example

Start the shelf with `start/Windows/Shelf.cmd` and open **Make it with an AI agent**.

- [ ] Press **Example game**. Is the idea what you had in mind?
- [ ] Choose a location, press **Create**, then **Copy game generation prompt**, paste it into an AI agent in the new game's folder and let it make the game. Do the effects come at the right moments?


## To decide

No hurry.

- [ ] Near copies: **Warning circle** and **Warning runes**. Keep both?
- [ ] **Blue night** and **Mill at night**. Keep both?
- [ ] **Heavy hit** and **Ground slam**. Keep both?
- [ ] **Falling ash** and **Ash from a far fire**. Keep both?
- [ ] Your own big review of all effects, with [SfxToImprove.md](SfxToImprove.md) as the list of weak spots.
- [ ] A cartridge picture for Common Ground. Needed before the game's eighth step.
- [ ] Sort out your private roadmap, whose PC version was saved separately.
