# SHVLCHCK: Engine workflow

**Since 27.1.0.12, the finished prototypes are in [an archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES), and Common Ground exists.** [Common Ground's recorded runs](../../docs/dev/DEVELOPMENT.md#the-recorded-runs-of-common-ground) now notice what the old games noticed before. The rest of this page is from before that, and is brought up to date for the next release.

Reviewed for 26.12.9.0. Common Ground is **planned** and does not exist yet. Everything else here exists today, unless it says otherwise.

## Like you're five

Imagine a big **box of toy bricks**.

- **The engine is the box of bricks.** You can build almost anything with it, but a box of bricks is not a toy car yet.
- **The prototypes are the models we built ourselves.** Sometimes we needed a brick that wasn't in the box, so we carved one by hand. When a carved brick turned out really good, we made a proper one and put it in the box for everybody.
- **Common Ground is the example model that will come with the box.** It is small and tidy, and shows how each kind of brick is used. You look at it and think: "Ah, *that's* how wheels go on!"

Other people get the box and the example. They build their own models, but they don't carve bricks. If one is missing, they ask us for it.

## A little deeper

| Piece | In the brick world | What it really is | Its one job |
|---|---|---|---|
| **Engine** | The box of bricks | The libraries in `src/`, the tools in `tools/`, and the shelf and the editor SFXEDTR in `editors/` | Hold systems that work and that any game can use |
| **Prototypes** | Our own models | Our [16 programs](../../games/README.md) in `games/prototypes/`: 11 games, such as Spadework and Deep Sett, and 5 small test programs | Invent new systems, prove them, and later warn us when something breaks |
| **Common Ground** (planned) | The example model | One example game: a village with a small corner for each system | Show the right way to use each system, so that AI models copy from it |

The prototypes now live in `games/prototypes/`. [The shelf](../../editors/Shelf/docs/man/README.md) makes a separate game from Starter outside the engine. The [new command](../../docs/man/Command-Line.md#new) can also put a game beside `prototypes/`.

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
    engine --> common["COMMON GROUND (planned)<br/>a small corner shows how to use it"]
    common --> others["GAMES BY OTHER PEOPLE<br/>and their AI models"]
    others -->|"a system is missing: stop and ask"| idea
    engine -.->|"after each change: do the old games still look and play the same?"| tests["FINISHED PROTOTYPES<br/>used as tests"]
    tests -.->|"no: something broke, fix it"| engine
```

It is a circle. New things start in a prototype, move into the engine, and get shown in Common Ground. Other people use them, notice what is missing, and the circle starts again.

The dotted lines are the safety check. A finished prototype should not change. If it suddenly looks or plays differently, we probably bent a brick.

## A real example: Spadework

Spadework is our game about a hero who runs, jumps and digs. It shows a trip that is finished and one that is only half done.

**The finished trip: levels made of tiles, and the camera**

1. **We needed them.** Spadework had to have levels with walls, slopes and ledges, and a camera that follows the hero calmly.
2. **We built them in the game** and improved them until the game was finished.
3. **We moved them into the engine.** Spadework then used the engine's version instead of its own.
4. **We checked that nothing changed.** We played the same recorded inputs before and after the move. All 677 pictures were the same.
5. **Other games got them too.** Deep Sett uses the same tiles and camera, and Turned Earth uses the tiles.

**The half-done trip: running and jumping**

1. **We built it in the game,** with the small tricks that make a jump feel good, such as still being able to jump a moment too late.
2. **It is still there today.** It works, but it is a carved brick: another game can't simply take it out of the box.
3. **The plan:** it moves into the engine together with enemies and fights. Spadework then uses the engine's version and must feel exactly the same.
4. **After that,** Common Ground gets a corner where you run and jump, so that an AI model can see how it is done.

## Why we need all three

| If this is missing | What goes wrong | In the brick world |
|---|---|---|
| **The engine** | Every game starts from nothing. The same thing is built again and again, a little differently each time, and a mistake has to be fixed in every game | Everybody carves all their bricks by hand |
| **The prototypes, as a place to invent** | We guess what games need. Systems look good on paper but are awkward or no fun in a real game | We make bricks without ever building anything |
| **The prototypes, as tests** | A change breaks something, and nobody notices until a player does | We change a brick and never check whether the old models still hold together |
| **Common Ground** | AI models copy from whichever game they find, also its old or homemade parts. **This is where we are today** | The box has no example, so people copy a model with carved bricks in it |
| **The rule "only use what the engine has"** | An AI model builds its own fights and inventory. The game may run, but nobody else gets those parts, and we never hear that they were missing. **This happened with ChatGPT's game** | People carve bricks at home and never tell us |
| **The request for a missing system** | An AI model stops, and that is the end of it. We don't learn what to build next | Somebody needs a wheel, but nobody tells the brick maker |

## Who does what

| Who | What they do |
|---|---|
| **csb** | Decides which game and which system come next, tries things out, says whether they feel right, and pushes the work to GitHub |
| **Claude** | Builds the prototypes, moves proven systems into the engine, runs the tests, and will build the corners of Common Ground |
| **Players** | Play the finished games. They never need to know that there is an engine |
| **People who make games with an AI model** | Describe their game, and choose what to do when a system is missing: make the game without it, or send us a request |
| **Their AI model** | Builds the game using only the engine's systems. If one is missing, it stops, says so and writes the request |

The rule for other people's games is in [What the engine has](../../docs/man/Engine-Systems.md) and in [the prompt for new games](../../docs/man/New-Game-Prompt.md).

Our prototypes are the only exception. They may carve new bricks, because that is what they are for.

## Where it isn't tidy yet

- **Fights are in three games and not in the engine.** Deep Sett, Turned Earth and Spadework each have their own. The plan is a new system in the engine, with one half for real-time fights and one for battles in turns.
- **Those three games will keep their old fights.** Normally a game switches to the engine's version. Here that would replace thousands of lines, and players would see no difference. Instead, we rebuild their enemies in our tests to prove that the new system can do the same.
- **Common Ground doesn't exist yet.** It comes after SFXEDTR, together with enemies and fights. Until then, a new game begins as a copy of our small game Starter, and AI models learn from the written guide.
- **The rule can be ignored.** No program can reliably spot a homemade inventory. That is why the AI model must list at the end every system that it wrote itself. The list should be empty.

## Two questions that come up

**Why not only Common Ground, instead of 16 programs?**
Because they do opposite jobs. Common Ground keeps growing, so it always changes. A good test must *not* change, or you can't tell what broke. Inventing is also messy, and an example should be tidy.

**Do we still make new prototypes once Common Ground exists?**
Yes. Each time, we make a game, its best new system moves into the engine, and Common Ground gets a small corner for it.

## If you remember only one thing

> **Prototypes find out what works. The engine keeps it. Common Ground shows it.**
