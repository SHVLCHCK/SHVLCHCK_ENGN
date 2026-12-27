# Call a Spade

A small card game that is not finished yet. Two sides dig for treasures in four holes on a wooden table. So far one person plays both sides, with plain cards. There is no computer opponent, no story and no sound. [The plan](../../../docs/dev/Engine-Design.md#the-card-game) says what comes next.

## Start the game

There is no download yet. Run this in the folder of the repository. [Build and run](../../../docs/dev/DEVELOPMENT.md#build-and-run) says what you need first:

```sh
dotnet run --project games/CallASpade/src
```

## Controls

The game is made for dragging with the mouse. Clicking, the keyboard and a gamepad can do everything too.

| | Mouse | Keyboard | Gamepad |
|---|---|---|---|
| Play a card | Drag it into a hole. Or click it, and then click a hole | | |
| Choose a card, a hole or a number | Point at it | Left and right arrow keys, or A and D | Left stick or direction buttons |
| Pick up a card, or put it down | Left button | Enter or Space | Bottom button |
| Put a card back into the hand | Right button, or let go beside the holes | Escape or Backspace | Right face button |
| Hide or show the hand of the side that waits | **Hide other hand** | H | Top button |
| Pause | **Menu** | P, or Escape when no card is picked up | Start button |
| Read the data files again | | F5 | |

A card also goes back when the mouse leaves the window, when the game pauses, and when you switch to another window. F5 is for making the game and does nothing in an exported one.

The pause menu can begin again, change the special cards, switch to full screen and show the licenses. With **Play again** or **Begin again**, the other side begins.

## A turn

1. **The blue field** says who plays: the front hand or the back hand. The cards of the other side are darker.
2. **Drag a card over a hole.** The game shows what it will do: how deep the hole will be, "Yours!", "Caves in!" or "One more card".
3. **Let go.** The card is played, and cannot be taken back.
4. Your hand is filled up to four cards when your turn is over. Then the other side plays.

Behind each hole lies its treasure, with its depth and its honey. In front of it stand the tool that dug there last, and how deep the hole is.

## The rules

- There are 36 digging cards: the numbers 1 to 6 for the shovel, the pick and the hoe, two of each. There are also 3 heaps and 3 special cards. Both sides draw from the same deck.
- **Exactly right:** when a hole reaches the depth of its treasure, you get the honey.
- **Too deep:** the hole caves in, and the other side gets the honey.
- In both cases the next treasure comes to that place, and its hole begins at 0.
- **The same tool again:** if your card has the same tool as the last one in that hole, you must play one more card, into any hole. This also counts when the card finishes the hole.
- **A heap** throws earth back: the treasure lies 4 deeper than before.
- Heaps and special cards have no tool. They do not change which tool was last.
- If a side can play nothing, its turn is skipped.
- **The end:** when all cards are played, or no treasure is left. Whoever has more honey wins. If both have the same, whoever began wins.

**The special cards.** One kind is in the deck at a time. **Play with other cards** in the menu chooses it:

| Card | What it does |
|---|---|
| Honey cake | One treasure is worth 3 more honey |
| Bees | The other side cannot use one hole in their next turn |
| Hammer | Digs 2 deep in all holes at once. Put it into any hole. Holes with bees are left out |
| Spectacles | Show the other hand for this turn, and then you play one more card. Put them into any hole |
| Claw | Digs 1 to 6 deep. After you let go, choose the number |

## Change the game

All numbers, texts and colors are in `games/CallASpade/src/data`. Change a file, save it and press F5 in the game. The game goes on, unless its cards or treasures have changed. When a file has a mistake, the game says so at the top and keeps the old numbers.

| File | What it changes |
|---|---|
| `deck.json` | How many cards there are, the size of a hand, and the numbers of the heap and the special cards |
| `treasures.json` | The name, depth and honey of each treasure |
| `guests.json` | The special cards that can be chosen, and how many of each |
| `dragging.json` | How far the mouse can move in a click, and how high and how tilted a card is carried |
| `table.json` | Where everything lies on the table, and the camera |
| `look.json` | Colors, light, and where each card is in the picture `art/cards.png` |
| `hud.json` | Texts, panels and buttons |
| `menus.json`, `input.json` | The menus, and the keys and buttons |

This command checks the files without starting the game:

```sh
dotnet run --project tools/Shvlchck.Cli -- check games/CallASpade
```

The cards are drawn by a program. Change it in `games/CallASpade/art`, and then run this in the folder of the repository:

```sh
dotnet run --project games/CallASpade/art -- games/CallASpade/src/data/art
```

The 4 of the shovel is already pixel art, to see how it looks on the tilted table. All other cards are plain for now.
