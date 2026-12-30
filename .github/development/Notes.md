# SHVLCHCK: Development notes

## Todo

### Saturday 5PM

Main things:

- Continue work on ActionRoguelite
- Continue work on SNDTRKEDTR

Any extra time

- Claude code review
- Claude code refactor
- Claude code review
- Claude documentation review/update
- Agent review, and create new?
  - `AGENTS.md`
  - `.github/agents/*`
  - `.github/copilot-instructions.md`

### Add to "Make with AI"

- Include intro video, and which version
- Make portable from the start

- Verify games are portable
    - Nothing outside of the .exe folder
    - `data/`
        - `data/config/*` <-- configuration files
        - `data/save/*` <--save files
    - `docs/`



Name the effects you want, and say that they must come from the engine's library. Our own prompt never mentions that library, which is probably why your breakout game missed the breaking bricks.

For a breakout game, paste this into the prompt, below RULES:

```text
SPECIAL EFFECTS:
- Use the engine's effect library for all special effects. Do not write your own versions of effects that it has.
- First read "Play an effect from the library", "Make a hit feel strong" and "Break, dissolve and change the picture" in docs/man/AI-Guide.md.
- In the engine's folder, list all effects:
  dotnet run --project tools/Shvlchck.Cli -- effects
- Copy each one you use into the game:
  dotnet run --project tools/Shvlchck.Cli -- effects <effect> "<folder for the game>"
- Use at least these:
  - A brick breaks: breaking-clay, shattering-glass or bursting-metal, depending on the brick. The brick itself must fall into pieces (ShowOn), not just vanish behind particles.
  - Points jump out of a broken brick: damage
  - Several bricks in a row: combo
  - An exploding brick: big-blast
  - The ball hits something hard: small-hit
  - The level is won: confetti
- Play their sounds, shakes and flashes too.
- When you are done, list which effect plays when, and which ones you left out and why.
```

For another game, change only the "Use at least these" list. For weather, for example, use `downpour-2d` in a flat game or `thunderstorm` in 3D. The names are the effects' file names, and the `effects` command lists them all. An AI can also add them to the breakout game you already have, if that game uses a current copy of the engine.

**Shall I build this into our prompt and the shelf's "Make it with an AI agent" page,** so that every new game gets it? I'd do it in step 99, after the timeline.



---

Two additions to `docs/man/New-Game-Prompt.md`. The shelf reads its prompt from that page, so it gets the first one by itself.

**1. In the prompt, between ONLY THE ENGINE'S SYSTEMS and RULES:**

```text
SPECIAL EFFECTS:
The engine has a library of finished effects with sounds: hits, things that break, explosions, fire, magic, damage numbers, rewards, weather, water, scene changes and more. Use it. Do not build an effect that it already has.
1. List all effects. Run this in the engine's folder:
   dotnet run --project tools/Shvlchck.Cli -- effects
2. Before you write code, make a list of the moments in the game that deserve an effect, such as a hit, something that breaks, points, a win and a loss, and choose one for each. Effects that the description names come first.
3. Copy each one into the game, also from the engine's folder:
   dotnet run --project tools/Shvlchck.Cli -- effects <effect> "<folder for the game>"
4. Play it as "Play an effect from the library" in docs/man/AI-Guide.md shows, with its sound, shake and flash.
- Something that breaks must fall into pieces of itself, not vanish behind particles. "Break, dissolve and change the picture" in the same guide shows how.
- Do not use everything at once. Small things get small effects, and the player must always see what is going on.
- If an effect is missing, use the closest one and say so at the end.
```

Under **WHEN YOU ARE DONE**, one more line: `- List which effect plays at which moment.`

**2. For people, a new section after the prompt:**

> ## Choosing special effects
>
> The AI agent picks effects that fit your game. To choose them yourself, open SFXEDTR, look around, and name the ones you like in the description: "Bricks of glass break with Shattering glass, and every hit shows a Damage number." To change one, edit it in SFXEDTR and copy it into your game.

With this, you wouldn't have to name any effects, but you could. **Shall I put it in like this, with step 99?**




