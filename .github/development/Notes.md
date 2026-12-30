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

---

## Updating games to a new engine version

Keep a copy of 26.12.9.0 in its own folder, such as SHVLCHCK_ENGN-26.12.9.0, make the game from there, and leave that copy as it is.

You can still move a game to a newer engine when you want something new from it:

Make a copy of the game's folder first.
Put the new engine's path into engine-folder.txt.
Build the game and try it. Something may behave differently or need a small fix, which your agent can do.

Each game also has engine-version.json, which tells you the version it was started with.