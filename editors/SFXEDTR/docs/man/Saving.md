# Saving and new effects

This page is about keeping your work, and about beginning an effect of your own.

![The place at the lower right, with four numbered buttons](Saving.png)

1. **Undo** takes back the last change. **Redo** beside it does it again.
2. **See saved (F2)** jumps between the saved version and yours.
3. **Save** keeps your changes.
4. **Save as a new one** makes a second effect and leaves the first one as it was.

The line in the middle says what you changed last, and whether it is saved.

## Undo and compare

**Undo** goes back as far as you like, one change after the other, also after saving.

**See saved (F2)** shows how the effect was before. Press it again to come back to yours. Nothing is lost, and you see at once whether it got better.

![See saved is pressed, and the fire changes between orange and blue](See-Saved.gif)

## Save

Nothing is saved by itself. When you press **Save**, the editor writes the effect into a file on your computer, and you see your version from then on.

- The downloaded program writes into the folder `%APPDATA%\Shovelchick\sfxedtr\effects`. Type this into the address line of a folder window to go there. To get the first version of an effect back, delete your file there.
- Started from the repository, the editor writes into the library itself, in `editors/SFXEDTR/src/data/effects`. Git keeps the older versions.

**Save as a new one** asks for a **New name**. Then press **Save the new one**. Your new effect is on the same card as the first one.

## Begin a new effect

In the library, press **New effect**.

![The page for a new effect, with seven numbered places](New-Effect.png)

1. **Name** is what you call it.
2. **Begin with** has three ways to begin.
3. **Kind** says what the first part is. [The kinds of parts](Parts.md#the-kinds-of-parts) explains them.
4. Parts that are ready. The sentence below the list says what the chosen one is.
5. **Theme** says where it is in the library.
6. **Card** puts it on a card of its own or on one that is there already.
7. **Make it** begins, and the effect plays.

| Begin with | What you get |
|---|---|
| **A part that is ready** | Something that looks good at once. This is the best way for a first effect |
| **Nothing** | An empty effect, to which you add parts |
| **A copy of an effect** | Everything that another effect of the library has |

**Style** and **For** say for which art style and which games you make it. **What it is** has one sentence about it, and you can write it later.

A sound of your own begins on the page **Sounds** with [**New sound**](Sounds.md#find-a-sound).

Nothing is written into a file until you save it. Until then, the effect is in the library under **Not saved yet**, or a sound on the page **Sounds**. An effect without parts cannot be saved.

## When you close the window

When something is not saved, the editor asks first.

![The question Close without saving, with the buttons Close and Go on](Closing.png)

**Close** throws the changes away. **Go on** brings you back, and you can save them.

## When the program stops unexpectedly

The power can go out. So the editor keeps a copy of your unsaved changes, two seconds after each one. At the next start it asks "Go on where you stopped?".

- **Bring it back** opens your changes as they were. They are still not saved.
- **Throw it away** removes the copy for good.
- **Ask me the next time** keeps it and goes on without it.

***

❰ [Back to the manual](README.md)
