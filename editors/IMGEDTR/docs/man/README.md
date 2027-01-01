❰ [Back to the editors](../../../README.md)

# IMGEDTR

IMGEDTR is the Image Editor. It shows every picture of our library, which any game can copy: people, animals, houses, plants, fences and walls, things and ground. It can copy them into games, save a picture in other colors as a new one, try fences and walls on a small map, and take in pictures of your own.

## Start it

Double-click `start/Windows/IMGEDTR.cmd` in the engine's folder, or `start/MacOS/IMGEDTR.command` on a Mac. Or type this in the Command Prompt, in the engine's folder:

```sh
dotnet run --project editors/IMGEDTR/src
```

It needs the engine's source and the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). There is no download yet.

## Find a picture

- **The tabs at the top:** **All** has the pictures for every game. **Reserved** has our main characters, which only our own stories use. **New** has the pictures that you added or saved in other colors, until you say whether they stay.
- **Search** looks in names, sentences and tags. With several words, all of them have to fit. Names come first.
- **Kinds** has people, animals, houses and so on, each with the number of pictures that fit.
- **Show only** has the style, from where a picture is seen, and the places into which it fits. Everything works together.
- **Take the filters away** brings all pictures back.

People and animals move while the mouse is on their card.

## Look at one

Click a card. The picture is then large on the right, with what is known about it. A baker stands beside pixel art, so that you see how large it is. Cartoons have no fixed size, because each game chooses one. Only those for a map, which are seen from above, have one.

Below are its **Movements**, with the **Side** to which somebody looks, or its **Pieces**. Choose one to see it. The names are those in the files, which a game uses too. Scroll down if the list is not in sight.

## Copy it into a game

Below the large picture is **Copy into a game**. Choose your game under **Game** and press **Copy**. The games in the engine's folder are in the list. For a game somewhere else, press **Another folder** once and choose its folder. IMGEDTR remembers it.

The picture is then in the folder `data/pictures` of the game. Below the buttons is one line that shows it in the game, and **Copy the line** puts this line on the clipboard. When the game has a file with the same name that differs, IMGEDTR asks before it replaces it. A main character is copied only from the **Reserved** tab, and only after a question.

## Change its colors

Press **Change colors** on the right. The picture is then large in the middle, and its colors are on the right, the largest first.

1. Click a color, such as **Roof**, and choose another one. The dark and light tones of it change too, so the shading stays.
2. **Tones** beside a color shows each of its tones, to set one alone.
3. **Undo** and **Redo** go back and forward, and **Back to the first colors** takes everything back. That can be undone too.
4. Write a **New name**, and what the picture shows in **It shows**. Then press **Save as a new picture**.

The new picture is in the library at once, and the first one stays as it is. It is marked as new, so it is in the **New** tab too. You can copy it into a game like any other.

Movements and pieces are on the left and show the new colors. You see a new color at once. It comes close at first, and then the exact picture is drawn, which takes some seconds for one with many movements. The line below the picture says which one you see. **Back to the library** keeps your colors until you close IMGEDTR.

Eight cartoon plants and stones are drawn by code. Their colors cannot be changed here, and a line says so.

**The page is old** appears on the left after you saved a picture. [The page with all pictures](../../../../docs/man/Pictures.md) does not show it yet. The command there makes that page again. Run it in the Command Prompt in the engine's folder.

## Add a picture of your own

Drag a PNG file from its folder onto the window of IMGEDTR, in any tab. A page opens with your picture large, and with what its card will say already filled in, from the name of the file and from the picture:

- **Name** and **It shows:** what it is called, and one sentence about what can be seen. The sentence may stay empty.
- **What it is:** a person, an animal or creature, a house, a plant, a fence, a thing, ground or a wall, or something far away.
- **Style** and **Seen:** pixel art or a cartoon, and from where it is seen.
- **Fits into:** the places where it belongs. Choose at least one.

Change what is wrong and press **Add to the library**. **Cancel** forgets it. Your file is only read, and stays where it is. IMGEDTR takes one PNG file at a time, up to 4096 pixels in each direction, and says in a sentence why it cannot take a file.

The picture is then in the library, in the **New** tab, and you can copy it into a game like any other. It is one finished picture, so its colors cannot be changed, and it has no pieces to stand on a map.

## Sort new pictures

A picture that is new has three buttons on the right, in the **New** tab:

- **Keep** takes the mark away. The picture stays in the library.
- **Redo** asks what should be different, such as "roof too bright", and writes it on the card of the picture. The next AI that draws pictures reads it there.
- **Remove** takes it out of the library, after a question. **Take it back** at the top of the tab brings it back, until you close IMGEDTR.

Only new pictures can be removed here. Games that copied one keep their copy. A new picture that is a main character is sorted in the **Reserved** tab.

## Try it on a map

Choose a fence, a hedge or a wall, or a ground that is seen from above, and press **Try it on a map**. A small map opens, with a yard, a gate and a person who shows the size.

1. Choose what to draw under **Draw on the map**, such as the fence, its gate or a path.
2. Hold the left mouse button and move over the map. The right piece for each side and corner appears by itself, as in a game. A gate turns by itself where the fence goes up and down.
3. Hold the right mouse button to take things away.

**Fences and walls** has the other sets of the same style, and **Ground** below the map the other grounds. What you drew stays when you change them. Three of the seven sets have a gate. With the others, the fence goes on where the gate was.

**Undo** and **Redo** go back and forward, **Clear** empties the map, and **Yard with a gate** brings back the first yard. Nothing of the map is saved. It stays until you close IMGEDTR, also when you go **Back to the library**.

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
| Arrow keys, space bar and Delete on the map | Choose a tile, draw there, and take away |
| Ctrl and Z | Takes back the last change of a color or on the map |
| Ctrl and Y, or Ctrl, Shift and Z | Does it again |
| F1 | Opens this manual, and closes it again |

**Size** at the top makes all texts and controls larger or smaller.

***

❰ [Back to the editors](../../../README.md)
