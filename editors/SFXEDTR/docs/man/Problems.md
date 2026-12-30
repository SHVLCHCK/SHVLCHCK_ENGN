# When something goes wrong

This page has the messages of the editor and what helps. Look for the words that you see. Three dots stand for a name, a number or a file.

## The editor doesn't start

| What you see | What helps |
|---|---|
| "Windows protected your PC", or the program is blocked | [What players see on Windows](../../../../docs/man/Exporting.md#what-players-see-on-windows) explains it. The program is not signed |
| "SFXEDTR cannot start, because it needs a graphics card that supports Direct3D 12." | Install the newest driver for your graphics card. It is on the page of Nvidia, AMD or Intel |
| "SFXEDTR cannot start, because it needs graphics that support Metal." | Update macOS |
| "SFXEDTR cannot start, because its file is damaged." | Download it again |
| "SFXEDTR had to stop because of a problem." | Start it again. It offers your unsaved changes. If it happens again, [tell us](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/issues) with the text of the message |
| "Apple could not verify", on a Mac | [Start it on a Mac](First-Steps.md#start-it-on-a-mac) shows what to do |

## You don't see or hear the effect

| What happens | What helps |
|---|---|
| The view stays empty | Press **Play (F3)**, and turn **Repeat** on. Look whether **Pause** or **Off** is pressed |
| Only one part is there | **Show alone** is on. Press it again |
| It is hard to see | Choose another **Backdrop**. Smoke needs something bright, and sparks something dark |
| It is not where you look | Double-click its handle in the view, which puts it back |
| It is too large for the view | Set **How high it is** under **Set up this page** |
| A band shows nothing | Choose **There and back** at **Moves**, because a band needs something that moves |
| There is no sound | Tick **Sound**. **Pause** makes it silent too |
| Nothing shakes or flashes | Tick **Freeze, shake**, and take **Calm** off |
| The gamepad doesn't vibrate | Connect it, tick **Vibration**, and take **Calm** off |
| Everything is slow | Look at the line in the view. When it says several hundred percent, make smoke and fire smaller or fewer |

## Messages when you look for an effect

| Message | What it means and what helps |
|---|---|
| "Nothing fits. Take away a word or a filter." | No effect has all of your words. Use only one, and set **Show only** back |
| "Nothing fits here, but something on the page Sounds does." | What you look for is only heard. Go to **Sounds** and type the same words |
| "Nothing fits here, but something on the page Library does." | What you look for can be seen. Go to **Library** and type the same words |
| "Open an effect in the library first." | You are on the page **Effect**, and none is open. Go to **Library** and click a card |

## Messages when you change an effect

| Message | What it means and what helps |
|---|---|
| "There is nothing yet. Add a part to begin." | Your effect is empty. Press **Add a part** |
| "Add a part on the left. Its numbers are then here." | The same, on the right side |
| "Each part gets a bar here." | The timeline is empty, because there is no part yet |
| "An effect can have 32 parts, and there is no room for more." | Delete a part that nobody sees. **Show alone** helps you find it |
| "You see another style than the one that the effect was made for. Numbers that you change here count only in this style." | Nothing is wrong. To change the numbers for all styles, choose the effect's own **Style** below the view |
| "There are four controls, and more would no longer be simple." | Press **Remove this control** at one of them, or let one control change more numbers with **Also changes** |
| "There is no other part into which it could burst." | Add the part first into which it should burst |
| "It begins wherever the effect is hit." | Nothing is wrong. Click on the effect in the view to hit it there |
| "It begins wherever one of … bursts." | Nothing is wrong. Another part [bursts into](Parts.md#parts-that-burst-into-others) this one, and says when it begins |
| "The weather begins these parts with each lightning, so there is no time to move through." | Nothing is wrong. Wait for the next lightning |
| "Only its own controls, its colors and its numbers change it." | Nothing is wrong. This effect has no **Size**, **Speed** and **Strength** |
| "It has one color and no pattern, so only its own controls change it." | The same, for a material |
| "It makes no sound itself. It is how others are heard, and only its own controls and its numbers change it." | The same, for a room or a filter. Choose what you hear at **Noise** |

## Messages when you save

The line beside the buttons for saving says how things are.

| Message | What it means and what helps |
|---|---|
| "Everything is saved." | Nothing is wrong |
| "It has no file yet." | The effect is new. Press **Save** to keep it |
| "Last change: …. Not saved yet." or "Not saved yet." | Press **Save** to keep your changes |
| "You see the saved version. F2 brings back yours." | You compare the two versions. Press **See saved (F2)** to go on with yours |
| "Saved in …." or "Saved as a new effect in …." | It worked. This is the file |
| "Saved until the editor closes." | The editor cannot write a file here, which happens only when a program tests it |
| "It cannot be saved like this. …" | Something in the effect doesn't fit. The rest of the message says what. [Every message about a mistake](Every-Mistake.md) lists them all. Often **Undo** is the fastest way out |
| "Not saved. …" | The file could not be written. The rest of the message says why. The next three lines are such reasons |
| "Could not write …" | Look whether the disk is full, or whether another program has the file open. Then save again |
| "Another effect has this name now. Save it as a new one." | Somebody made a file with the same name. Press **Save as a new one** and choose another name |
| "The name needs at least one letter from a to z or a digit." | The name becomes the name of a file. Add a letter or a number |
| "There is already an effect with this name, in "…". Choose another name." | Two effects cannot have the same name in one theme |
| "The file … has this name already, and it has a mistake. Choose another name." | A file that the editor cannot read has the name. The library says what is wrong with it. Correct that file, or choose another name |
| "There is a file with this name already. Choose another name." | Somebody made a file with this name after the editor looked last. Choose another name. The file stays as it is |
| "You already began an effect with this name. Choose another name." | The other one is not saved yet. You find it under **Not saved yet** in the library, or on the page **Sounds** |
| "It begins as a copy of this one:" | Choose the sound that yours begins with, in the list below |
| "Nothing is written into a file until you save it." | Nothing is wrong |

## Questions of the editor

| Question | What the answers do |
|---|---|
| "Close without saving?" | It says "These effects have changes that are not saved: …. They would be lost." **Close** throws them away. **Go on** brings you back. When it says "You changed something on the page for trying the controls. Nothing there is worth keeping.", you can always close |
| "Go on where you stopped?" | The program stopped before everything was saved. **Bring it back** opens your changes, **Throw it away** removes them for good, and **Ask me the next time** keeps them |
| "Replace the game's version?" | It says "… has other files with these names: … Replacing them cannot be undone here." **Replace it** writes over them. **Cancel** leaves the game as it is. When an agent or you changed the game's file, keep a copy of it first |

## Messages when you copy into a game

| Message | What it means and what helps |
|---|---|
| "Save your changes first. A game gets the saved version." | Press **Save**, then **Copy** |
| "Press Copy to put the effect into …." | The game is chosen. Press **Copy** |
| "Copied to …." | It worked. The game still has to [start the effect](Into-a-Game.md#start-it-in-the-game) |
| "The game's project does not use Shvlchck.Effects yet. The guide says how to add it." | The game cannot play effects yet. Tell your AI agent this sentence, or read [the guide](../../../../docs/man/AI-Guide.md#play-an-effect-from-the-library) |
| "… has this version." | The game is up to date |
| "… has a version that differs from this one." | One of the two was changed. **Copy** brings the version of the library into the game |
| "There is no game in '…'. Choose the folder of a game, which has game.json in its src/data folder." | Press **Another folder** and choose the folder that has the whole game in it |
| "The game in '…' has no effect.schema.json, so its engine is older than effects. Bring the engine up to date and build the game once. That also brings the game's schemas up to date." | The game was made with an older engine. Do what the message says, or let your AI agent do it |
| "Nothing is copied while the editor is only tested. It would go to …." | Only a program that tests the editor sees this |

## You want everything back as it was

- **Undo** goes back step by step, also after saving.
- To get an effect of the library back, delete your file of it. [Save](Saving.md#save) says where it is.

***

❰ [Back to the manual](README.md)
