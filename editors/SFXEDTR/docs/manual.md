<div align="center">

  <img src="../img/SFXEDTR-Cartridge.png" alt="SFXEDTR" width="346">

</div>

SFXEDTR will be an editor for special effects, such as fire, smoke and rain. You will open a library, pick an effect, change it while it plays, and save it or copy it into a game.

It is at its very beginning. The page **Effects** shows the empty screens: the library on the left, the effect in the middle and its controls on the right. The page **Try the controls** has every kind of control that the editor will use, so that you can say whether they feel right.

There is no download yet. Start it from the folder of the repository:

```powershell
dotnet run --project editors/SFXEDTR/src
```

## With the mouse

| What you do | What happens |
|---|---|
| Click | Presses a button, opens a tab or a choice, or puts the cursor into a field |
| Drag a slider | Changes its value. You can also type the number beside it |
| Double-click a word in a field | Marks the word. Dragging marks any part of the text |
| Turn the wheel | Scrolls the list or the area under the mouse |
| Drag the line between two areas | Makes one larger and the other smaller. A double click brings back the first size |
| Rest on a control | Shows a hint, when there is one |

## With the keyboard

| Key | What it does |
|---|---|
| Tab, Shift and Tab | Go to the next or the previous control. A blue frame shows where you are |
| Arrow keys | Move a slider, a line between two areas or the choice in a list, or go to the control beside this one. With Shift, a slider moves ten times as far |
| Enter, space bar | Press a button, or open a choice |
| Escape | Closes what is open. In a field, it brings back the text from before |
| Home, End, Page up, Page down | Go to the start or the end, or a page further in a list |
| Ctrl and Z | Takes the last change back |
| Ctrl and Y, or Ctrl, Shift and Z | Does it again |
| Ctrl and C, X, V or A in a field | Copy, cut, paste, or mark everything |

On a Mac, use the Command key instead of Ctrl.

## The page for trying the controls

- Nothing on it is kept, and nothing can break.
- **Open** reads a file and says how large it is. **Save as** writes the name from the text field into a file that you choose.
- When you changed something and close the window, the editor asks first. **Count as saved** stops that.

## The size of everything

Texts and controls follow the size that is set in Windows. **Size** at the top right makes them larger or smaller on top of that.

***

❰ [Back to the editors](../../README.md)
