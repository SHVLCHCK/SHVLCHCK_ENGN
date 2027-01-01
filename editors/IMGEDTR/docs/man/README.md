❰ [Back to the editors](../../../README.md)

# IMGEDTR

IMGEDTR is the Image Editor. It shows every picture of our library, which any game can copy: people, animals, houses, plants, a fence, things and ground. It can copy them into games, but it changes no picture yet. Changing colors, sets and your own pictures come later, as [the plan](../../../../docs/dev/IMGEDTR-Plan.md) says.

## Start it

Double-click `start/Windows/IMGEDTR.cmd` in the engine's folder, or `start/MacOS/IMGEDTR.command` on a Mac. Or type this in the Command Prompt, in the engine's folder:

```sh
dotnet run --project editors/IMGEDTR/src
```

It needs the engine's source and the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). There is no download yet.

## Find a picture

- **The tabs at the top:** **All** has the pictures for every game. **Reserved** has our main characters, which only our own stories use. **New** is empty. Later, pictures that are added come there first.
- **Search** looks in names, sentences and tags. With several words, all of them have to fit. Names come first.
- **Kinds** has people, animals, houses and so on, each with the number of pictures that fit.
- **Show only** has the style, from where a picture is seen, and the places into which it fits. Everything works together.
- **Take the filters away** brings all pictures back.

People and animals move while the mouse is on their card.

## Look at one

Click a card. The picture is then large on the right, with what is known about it. A baker stands beside pixel art, so that you see how large it is. Cartoons have no fixed size, because each game chooses one.

Below are its **Movements**, with the **Side** to which somebody looks, or its **Pieces**. Choose one to see it. The names are those in the files, which a game uses too. Scroll down if the list is not in sight.

## Copy it into a game

Below the large picture is **Copy into a game**. Choose your game under **Game** and press **Copy**. The games in the engine's folder are in the list. For a game somewhere else, press **Another folder** once and choose its folder. IMGEDTR remembers it.

The picture is then in the folder `data/pictures` of the game. Below the buttons is one line that shows it in the game, and **Copy the line** puts this line on the clipboard. When the game has a file with the same name that differs, IMGEDTR asks before it replaces it. A main character is copied only from the **Reserved** tab, and only after a question.

## Put it in the place of a stand-in

A new game has blocks, circles and other things that only stand in for real pictures. For a chosen game, **Put it in the place of a stand-in** lists those that are files. Choose one, choose the picture on the left, and press **Swap it in**. The game's files that named the stand-in now name your picture. Look at the game afterward, because the picture can have another size.

Blocks that the code draws have no file. The list below says which lines draw them.

## For an AI, or by hand

Further down on the right, **Copy the command** puts a command on the clipboard that copies the picture, with the chosen game at its end. Paste it into the Command Prompt in the engine's folder. [The page about commands](../../../../docs/man/Command-Line.md#pictures) says more.

**Open its folder** shows the files of the picture.

## Keys

| Key | What it does |
|---|---|
| Tab, Shift and Tab | Go to the next or the previous control. A blue frame shows where you are |
| Arrow keys | Go to the control beside this one, or move in a list |
| Enter, space bar | Press a button or choose a card |
| Escape | Closes an open choice |
| F1 | Opens this manual, and closes it again |

**Size** at the top makes all texts and controls larger or smaller.

***

❰ [Back to the editors](../../../README.md)
