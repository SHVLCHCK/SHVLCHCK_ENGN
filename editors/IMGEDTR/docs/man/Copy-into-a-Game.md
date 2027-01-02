# Copy a picture into a game

![The right side of the editor, with the game Star Catch chosen. Numbers 1 to 3 mark the choice of a game, the button for another folder, and the button that copies](Copy.png)

1. Choose your game under **Game**.
2. If it is not in the list, press **Another folder** and choose the folder of the game. IMGEDTR remembers it. On the first start of the download, use **Another folder**. For a game made with [the command `new`](../../../../docs/man/Command-Line.md#new), choose the folder that contains `src`.
3. Press **Copy**.

Look in `src/data/pictures` in a game made with `new`. Copying puts the files there. To show the picture, press **Copy the line** and paste the line from below the buttons into the game's code or data. [Pictures from the library](../../../../docs/man/AI-Guide.md#pictures-from-the-library) shows where the names go in a map.

When the game has a file with the same name that differs, IMGEDTR asks before it replaces it. A main character is copied only from the tab **Reserved**, and only after a question.

## Put it in the place of a stand-in

A new game has blocks, circles and other things that only stand in for real pictures. Those that are files can be swapped for a picture of the library.

![The smith is chosen. Number 1 marks the list with one stand-in, and number 2 the button that swaps](Stand-In.png)

1. Under **Put it in the place of a stand-in**, choose the one that should go.
2. Press **Swap it in**. The game's files that named the stand-in now name your picture.

Look at the game afterward, because the picture can have another size.

Blocks that the code draws have no file. When the game has some, a list below says which lines draw them.

## For an AI, or by hand

Further down on the right, **Copy the command** puts a command on the clipboard that copies the picture, with the chosen game at its end. Paste it into the Command Prompt in the engine's folder. [The page about commands](../../../../docs/man/Command-Line.md#pictures) says more. **Open its folder** shows the files of the picture.

Both need the engine's source, so the download does not have them.

***

❰ [Back to the manual](README.md)
