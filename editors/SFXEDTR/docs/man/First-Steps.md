# Your first five minutes

This page starts the editor and changes a first effect. You need nothing else to begin.

## Start it on Windows

1. Download [SFXEDTR.zip](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/latest/download/SFXEDTR.zip).
2. Click the file with the right mouse button and choose "Extract All", so that the program is in a folder of its own.
3. Double-click `SFXEDTR.exe` in that folder. Nothing has to be installed.

You need 64-bit Windows 10 or newer, and a graphics card with Direct3D 12. The download is version 27.1.1.0.

The program is not signed, which means that Windows does not know who made it. So Windows can [warn you or block it](../../../../docs/man/Exporting.md#what-players-see-on-windows).

## Start it on a Mac

There is no download for Macs yet. You start the editor from the source of the engine:

1. Install the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). The editor is built with it.
2. Get the engine with [GitHub Desktop](https://desktop.github.com). This way, macOS does not block its files.
3. In the engine's folder, double-click `start/MacOS/SFXEDTR.command`. The first start takes a while.

Files that came as a ZIP from a browser are marked. macOS says that it could not verify them, and does not open them. Then:

1. Double-click the file once, and close the message.
2. Open "System Settings", then "Privacy & Security". Scroll down to "Security" and click "Open Anyway". The button is there for about an hour after the try.
3. Confirm, with your password if it asks. From then on the file opens with a double-click.

[Apple explains it here](https://support.apple.com/en-us/102445). Do this only for files that you trust, and never turn off the protection as a whole.

## Start it from the source on Windows

Double-click `start/Windows/SFXEDTR.cmd` in the engine's folder. This needs the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0).

To change the library of the engine itself, start the editor from the folder of the repository. It then saves into the library:

```powershell
dotnet run --project editors/SFXEDTR/src
```

## Open an effect

The editor begins with the page **Library**. Each card is a group of effects.

1. Rest the mouse on a card. The effect plays.
2. Click the card **Fire**.

![The mouse rests on the card Fire, which plays, and then clicks it](First-Click.gif)

## The window

You are now on the page **Effect**. All other pages of this manual use these places:

![The window with a big blast, and six numbered places](Window.png)

1. The pages of the editor. You are on **Effect**.
2. The versions of this effect. Below them, you copy it into a game.
3. The view, in which the effect plays.
4. How you look at it: slow motion, another backdrop, and more. Nothing here changes the effect.
5. The controls that change the effect.
6. Undo and saving.

## Change it

1. Drag the slider **Size** to the right. The fire grows while you drag.
2. Press **Undo**. The fire is as before.

![The slider Size is dragged, and the campfire grows](First-Slider.gif)

To compare your fire with the saved one, press F2. Press it again to return to yours. **Undo** takes back your changes. **Save** writes the effect. [Saving](Saving.md) explains where it goes and how to get back unsaved work after a crash.

## Go on

- Try the other sliders, and then the colors below them. [Simple controls](Simple-Controls.md) explains them.
- Go back to the **Library** and open something else, such as **Lightning** or **Fireworks**.
- Build your own: [Make a dragon sneeze](Make-a-Dragon-Sneeze.md) shows how, in six steps.

The size of everything can be changed too. **Size** at the top right makes all texts and controls larger or smaller. It comes on top of the size that is set in Windows. **Licenses** beside it shows whose work is in the program.

**Manual** at the top right opens this manual inside the editor. The key F1 opens it at the page about what is on the screen now. Press F1 again to return. To see an animation move, open the web page of the manual. The editor shows its first picture.

***

❰ [Back to the manual](README.md)
