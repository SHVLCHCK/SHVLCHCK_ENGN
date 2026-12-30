# To test

Tick what is fine, and write a note under what isn't. Claude adds new things here after each step.

Everything in SFXEDTR up to version 26.12.8.24 was tried on the PC and the Mac and is fine, so it isn't here.

| Place | What |
|---|---|
| [SFXEDTR on the PC](#sfxedtr-on-the-pc) | Library, sounds, rooms, timeline, scenes, manual |
| [A new game on the PC](#a-new-game-on-the-pc) | Settings, portable, download, gamepad, breakout |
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

- [ ] Make a new breakout game with the prompt from the shelf (**Make it with an AI agent**). Do the bricks really break into pieces?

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

## To decide

No hurry.

- [ ] Near copies: **Warning circle** and **Warning runes**. Keep both?
- [ ] **Blue night** and **Mill at night**. Keep both?
- [ ] **Heavy hit** and **Ground slam**. Keep both?
- [ ] **Falling ash** and **Ash from a far fire**. Keep both?
- [ ] Your own big review of all effects, with [SfxToImprove.md](SfxToImprove.md) as the list of weak spots.
- [ ] A cartridge picture for Common Ground. Needed before the game's eighth step.
- [ ] Sort out your private roadmap, whose PC version was saved separately.
