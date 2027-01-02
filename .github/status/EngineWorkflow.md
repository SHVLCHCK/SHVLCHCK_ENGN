# SHVLCHCK: Engine workflow

Reviewed at 27.1.1.15 (`0c8bbfac`). The ten older games, five test programs and the first Common Ground are in [the archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES). [ActionRoguelite](../../games/prototypes/ActionRoguelite/README.md) is finished and still here. The new [Common Ground](../../games/Spaces/docs/man/README.md) shows how to use the engine. Its [recorded runs](../../docs/dev/DEVELOPMENT.md#the-recorded-runs-of-common-ground) check for changes in how the examples play.

## Like you're five

Imagine a big **box of toy bricks**.

- **The engine is the box of bricks.** You can build almost anything with it, but a box of bricks is not a toy car yet.
- **The prototypes are the models we built ourselves.** Sometimes we needed a brick that wasn't in the box, so we carved one by hand. When a carved brick turned out really good, we made a proper one and put it in the box for everybody.
- **Common Ground is the example model that comes with the box.** It is small and tidy, and shows how each kind of brick is used. You look at it and think: "Ah, *that's* how wheels go on!"

Other people get the box and the example. They build their own models, but they don't carve bricks. If one is missing, they ask us for it.

## A little deeper

| Piece | In the brick world | What it really is | Its one job |
|---|---|---|---|
| **Engine** | The box of bricks | The libraries in `src/`, the tools in `tools/`, and the shelf, IMGEDTR and SFXEDTR in `editors/` | Hold systems that work and that any game can use |
| **Prototypes** | Our own models | [ActionRoguelite](../../games/prototypes/ActionRoguelite/README.md) and the games in the archive | Find out what a game needs and try it in play |
| **Common Ground** | The example model | [A map](../../games/Spaces/docs/man/README.md) with 40 working places in `games/Spaces` | Show the right way to use each system, so that AI models copy from it |

The prototypes now live in `games/prototypes/`. [The shelf](../../editors/Shelf/docs/man/README.md) makes a separate game from `games/Blank` outside the engine. The [new command](../../docs/man/Command-Line.md#new) can also put a game beside `prototypes/`. The [add command](../../docs/man/Command-Line.md#add) copies a working place with its tests into either kind of game. [Starter](../../games/Starter/README.md) remains a separate example.

### What goes in the box, and what doesn't?

Ask one question: **could another game use the same thing, with other names, numbers and pictures?**

- **Yes: it is a system** and belongs in the engine. Examples are fighting, an inventory, or a camera that follows the hero.
- **No: it belongs to that one game.** Examples are its story, its pictures, how points count, and that touching the golden bell ends the level.

"Things can have health and be hit" is a brick. "The last boss is a giant honey badger" is part of one model.

## The flow

```mermaid
flowchart TD
    idea["We want something new"] --> prototype["PROTOTYPE<br/>invent it and prove it in a real game"]
    prototype -->|"it works, and other games need it"| engine["ENGINE<br/>a clean version for everybody"]
    engine --> common["COMMON GROUND<br/>a working place shows how to use it"]
    common --> others["GAMES BY OTHER PEOPLE<br/>and their AI models"]
    others -->|"a system is missing: stop and ask"| idea
    engine -.->|"does the same input still give the same result?"| tests["COMMON GROUND<br/>recorded runs"]
    tests -.->|"no: something broke, fix it"| engine
```

It is a circle. New things start in a prototype, move into the engine, and get shown in Common Ground. Other people use them, notice what is missing, and the circle starts again.

The dotted lines show [the recorded runs](../../tests/Shvlchck.Spaces.Tests/Recordings). Eight pairs of files cover movement, fights, physics and driving. For example, `moving.run-and-jump.keys.txt` holds the input and `moving.run-and-jump.txt` holds the expected results.

## A real example: Spadework

Spadework, now in the archive, is our game about a hero who runs, jumps and digs.

**The finished trip: levels made of tiles, and the camera**

1. **We needed them.** Spadework had to have levels with walls, slopes and ledges, and a camera that follows the hero calmly.
2. **We built them in the game** and improved them until the game was finished.
3. **We moved them into the engine.** Spadework then used the engine's version instead of its own.
4. **We checked that nothing changed.** We played the same recorded inputs before and after the move. All 677 pictures were the same.
5. **Other games got them too.** Deep Sett used the same tiles and camera, and Turned Earth used the tiles.

**Running and jumping today**

The engine now has [Shvlchck.Platforming](../../src/Shvlchck.Platforming). Follow [the running example](../../games/Spaces/src/Moving/RunAndJump/RunAndJumpSpace.cs) to see how it uses the tile map and the camera. To try it in a new game, run this in the game's own folder outside the engine.

```sh
dotnet run --project engine -- add moving/run-and-jump
```

[Run and jump](../../docs/man/AI-Guide.md#run-and-jump) explains the settings.

**Cards with powers**

[Aetherfall 2b](../../docs/ROADMAP.md#aetherfall-2b) lives in its own repository. In this one, [Cards with powers](../../games/Spaces/src/Cards/CardsWithPowers/CardMatchSpace.cs) loads a deck for both sides. `CardMatches` applies the rules, `CardOpponents` chooses for the computer and `CardTables` handles input and drawing. It uses `CardFaces` for the cards and `CardMatchViews` to play the effects and sounds in order. A game that lets players build their own decks can add [CardCollections](../../docs/man/AI-Guide.md#look-for-cards-and-build-a-deck). The example starts with a ready-made deck.

## Why we need all three

| If this is missing | What goes wrong | In the brick world |
|---|---|---|
| **The engine** | Every game starts from nothing. The same thing is built again and again, a little differently each time, and a mistake has to be fixed in every game | Everybody carves all their bricks by hand |
| **The prototypes, as a place to invent** | We guess what games need. Systems look good on paper but are awkward or no fun in a real game | We make bricks without ever building anything |
| **Recorded runs and tests** | A change breaks something, and nobody notices until a player does | We change a brick and never check whether the old models still hold together |
| **Common Ground** | AI models copy from whichever game they find, also its old or homemade parts. | The box has no example, so people copy a model with carved bricks in it |
| **The rule "only use what the engine has"** | An AI model builds its own fights and inventory. The game may run, but nobody else gets those parts, and we never hear that they were missing. **This happened with ChatGPT's game** | People carve bricks at home and never tell us |
| **The request for a missing system** | An AI model stops, and that is the end of it. We don't learn what to build next | Somebody needs a wheel, but nobody tells the brick maker |

## Who does what

| Who | What they do |
|---|---|
| **csb** | Decides which game and which system come next, tries things out, says whether they feel right, and pushes the work to GitHub |
| **Claude** | Builds the prototypes, moves proven systems into the engine, runs the tests, and builds the spaces of Common Ground |
| **Players** | Play the finished games. They never need to know that there is an engine |
| **People who make games with an AI model** | Describe their game, and choose what to do when a system is missing: make the game without it, or send us a request |
| **Their AI model** | Builds the game using only the engine's systems. If one is missing, it stops, says so and writes the request |

The rule for other people's games is in [What the engine has](../../docs/man/Engine-Systems.md) and in [the prompt for new games](../../docs/man/New-Game-Prompt.md).

Our prototypes are the only exception. They may carve new bricks, because that is what they are for.

## Where it isn't tidy yet

- **Five places are still outlines.** [The map's list](../../games/Spaces/src/SpaceList.cs) has no game to start for climbing and swimming, fights in turns without a map, shops, cards with powers or turning obstacles. The command `add` lists the working places.
- **The rule can be ignored.** No program can reliably spot a homemade inventory. That is why the AI model must list at the end every system that it wrote itself. The list should be empty.

## Two questions that come up

**Why keep recordings when we can play the spaces?**

A recording repeats the same steps after a change. A person can judge how the controls feel. [The walk through the games](../../docs/dev/DEVELOPMENT.md#walk-through-the-games-like-a-person) also opens the windows and saves pictures.

**What does a prototype still add?**

A prototype tries the systems together in a whole game. In ActionRoguelite the player takes things home from the tunnels. Common Ground lets you try [the bag and the upgrades](../../games/Spaces/src/QuestsAndThings/README.md) separately.

## If you remember only one thing

> **Prototypes find out what works. The engine keeps it. Common Ground shows it.**
