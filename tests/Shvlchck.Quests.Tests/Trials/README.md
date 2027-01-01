# The formats, tried on paper

Before the code of `Shvlchck.Finds` and `Shvlchck.Quests` was written, the formats were tried on three games. The files are here, and
`TrialsTests.cs` reads them, so they stay right.

- `deep-sett`: the main quest with its ten steps, the side quest, the three keys, the doors, the chests and what people give. The maps and
  conversations are copies of Deep Sett's own, from the day before the game moved to [the archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES).
- `choice`: a quest where one of two facts finishes a step, and which can fail.
- `dungeon`: small keys that fit any door and are used up, and a large key that is kept. Its map is drawn in the test.

## What did not fit, and what changed because of it

- **One of two facts.** A step could only ask for facts that must all be set. A choice needs `doneWithOneOf`.
- **Failing.** A quest had no way to fail. It now has `failsWith` and `failed`.
- **What a chest or a door asks for.** A chest, not only a door, needs `needsThing` or `needsFacts`, or a locked chest could not be said.
- **Buried things** are chests here. Digging is a part of Deep Sett and stays in it, so the test treats earth as open ground.
- **Honey cakes** are a thing that nothing needs, which is only a hint. So taking one of the honey cake chests away is no mistake, while
  every key, comb and gift that something needs is found to be missing.
- **What only the code does,** such as entering an area or driving off the badger, is given to the check as facts with a place.
