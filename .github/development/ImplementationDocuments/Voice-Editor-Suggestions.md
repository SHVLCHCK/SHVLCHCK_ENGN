# What would help the voices most

Written on 2026-12-27 for csb's voice editor (`SHVLCHCK_VSYNTHEDTR`, version 0.1.3), for the visual novel that comes after Call a Spade. These are suggestions. **Nothing in the editor's folder was changed.** Everything was tried on a copy.

**In short:** the editor is the right base. Its format, its speed and its code fit the engine. The biggest step forward is a real word list: with it, a speech recognizer got about 43 of 100 words wrong instead of 66. The sounds of B, D, G, P, T, K and H come next.

## Listen first

The files are in `voice-trial/`. The first three say the same five lines, in five voices.

| File | What it is |
|---|---|
| `1-your-editor-today.m4a` | The editor's code as it is, with its built-in list of common words |
| `2-with-a-word-list.m4a` | The same code. The other words come from a free pronunciation dictionary |
| `3-with-my-trial-changes.m4a` | The word list and the rough changes to the sound from points 2 to 5 |
| `4-a-scene-from-the-novel.m4a` | How it could be used: villagers murmur, and voices in clay jars speak real words. The echo of the jar was added afterward |
| `novel-voices.json` | The seven voices with the word list. The editor's "Open..." should take it |

The words, in this order:

1. "If you can hear me, the water is gone again. Good. Then somebody is digging."
2. "We made a promise, down here in the dark. Honey for water. Every winter, one full jar."
3. "Is it on? Hello! I am not supposed to be down here. The badger let me sit on its back."
4. "You took the water. You forgot the honey. I did not forget."
5. "My name does not matter. I found the jars. This is what we did next."

**Claude cannot hear.** csb's ears decide, not the numbers below.

## What was measured

A speech recognizer (Whisper, its small "base.en" model) wrote down 12 lines in three voices, 36 recordings each time. The table says how many words it got wrong.

| Version | Words wrong |
|---|---|
| The editor today | 66 of 100 |
| With a word list | 41 to 43, in two runs |
| Word list, 25% slower | 42 |
| Word list, 50% slower | 51 |
| Word list and point 3 alone | 38 |
| Word list and points 4 and 5 together | 39 |
| Word list and all trial changes | 35 |

- **The step from 66 to 43 is clear.** The smaller steps are a few words each and could partly be chance.
- **Speaking slower did not help.**
- **Point 2 was not measured alone.** It is only in the last line of the table.
- **A recognizer is not a person.** It has learned from people and not from robots, and a player also reads the text. Use the numbers only to compare versions.
- **How good can this kind of voice get?** In a study from 1989, listeners who picked single words from a short list were wrong in about 3 of 100 cases with DECtalk's best voice, 27 with a cheap synthesizer and 1 with a real person ([Logan, Greene and Pisoni](https://pmc.ncbi.nlm.nih.gov/articles/PMC3507386)). That test is much easier than this one, so the numbers cannot be compared directly. But it shows that such voices can become clear, while still sounding like a machine.

## The list, most important first

### 1. A real word list

**Why:** spelling rules cannot know English. "Water", "honey" and "gone" come out wrong, and the built-in list has fewer than a hundred words.

**What to do**

- Use the [CMU Pronouncing Dictionary](https://github.com/cmusphinx/cmudict): about 135,000 lines, free to use, also in products, as long as its license text comes along. Put it into `THIRD-PARTY-NOTICES.md` and into the export's README.
- `PronunciationFixer.Fix` looks there after the built-in words. The built-in ones stay first, because their short forms of "the", "to" and "and" sound more natural.
- **Export only the words that a project uses.** The whole dictionary is 3.6 MB.
- Translating its sounds: `HH` is `H`, `AY` is `AA IY`, `EY` is `EH IY`, `AW` is `AA UW`, `OY` is `OW IY`, `CH` is `T SH`, `JH` is `D ZH`. `AO` becomes `OW` before R and otherwise `AA`, until point 4 adds a sound of its own. Stress 2 becomes no digit.
- Show a list of words that are still spoken by the spelling rules, for a whole text file at once.

**Done when** every word of a pasted text shows where its pronunciation comes from.

### 2. Clearer B, D, G, P, T, K and H

**Why:** these are the mistakes that stay. "Honey" was heard as "onion", "digging" as "dating", "bees" as "piece", "dark" as "thought".

**What to do**, in `FormantSynthesizer`

- **H** is noise at one fixed pitch today. A real H is breath through the mouth shape of the next vowel. Send the noise through the vowel's filters.
- **P, T and K** need a short puff of breath between the burst and the vowel, except after S. That is most of the difference between "pat" and "bat".
- **B, D and G** need a burst of their own each, and the vowel after them should begin at a different place for each. Today the filters glide with nearly the same speed for all. The trial did not touch this, and it is probably the largest gain that is left.
- `consonantHiss` is squared. At 0.6, only about a third of the noise is left, so voices for real words should stay near 1.

### 3. Vowels with their natural balance

**Why:** the five filters are added up side by side. The upper ones, which tell "ee" from "oo", come out weak or partly cancel each other.

**What to do:** try them one after the other, each with an amplification of 1 at 0 hertz, or keep them side by side and turn the sign of every second one. Both helped about equally in the trial. Listen to which is nicer.

### 4. The sound "aw", and a better "oh"

**Why:** today's `OW` uses the numbers of the vowel in "bought". The vowel in "go" does not exist.

**What to do:** add `AO` with the numbers that `OW` has now, and let `OW` begin near 480, 920 and 2,350 hertz and glide toward `UW`. This adds a name to the pronunciations in `voices.json`, so an older reader refuses such a file. Raise `version`, or do it before a game uses the format.

### 5. Gliding vowels as one sound

**Why:** "my" is two full vowels in a row, "mah-ee", which is too long.

**What to do:** when `IY` or `UW` follows `AA`, `EH` or `OW` in the same word, make it about half as long, slower to reach and less extreme.

### 6. Say when each word begins

**Why:** the novel shows words and moves mouths together with the voice. Only the synthesizer knows the times.

**What to do:** a method beside `Render` that gives, for each word, its place in the text and its first sample, and for each sound, how open the mouth is. A simple list is enough, without garbage for a normal line.

### 7. Moods and stressed words

**Why:** the same voice has to be able to whisper, hurry and be sad.

**What to do**

- Moods as small changes to a voice, such as "sad: 10% lower, 15% slower, less accent, more breath". They belong in `voices.json`, so that csb can tune them by ear in the editor.
- One mark in the text for a stressed word, such as `*honey*`.

### 8. Small things in the text

All four were tried on the copy.

| Text | What happens today | Better |
|---|---|---|
| I’ll, with a curly apostrophe | Becomes two words | Treat it like a straight one. `WordsIn` already does |
| Wait... | Three pauses, 0.7 seconds longer than "Wait." in the trial voice | One longer pause |
| 12 jars | "12" is silent | Say numbers, or warn in the editor |
| Come here! | Exactly the same as "Come here." | A little more accent, and a higher start |

## What to leave alone

- **The format and its limits.** `voices.json` with a version, seeds, undo in the editor and errors that name the voice are what the engine needs.
- **The speed.** 48 seconds of speech took about an eighth of a second on a small cloud computer.
- **No garbage for a line of up to 256 characters, and the same samples every time.** The engine's tests depend on both.
- **Babble.** It fits the villagers as it is.

## When to do what

Points 1 to 5 change how a voice sounds, so do them before the voices are tuned for good. Points 6 and 7 are needed when the novel is built (steps 71 and 72), and can also be done there. The novel comes after Turned Earth and Call a Spade, so there is no hurry.

**A way to compare versions:** speak `voice-trial/measured-lines.tsv`, let a recognizer write it down, and count wrong words. Change one thing at a time.

## A prompt for another AI model

```text
Improve how clearly the formant voices of this repository speak. Read AGENTS.md, README.md, docs/man/05-game-integration.md and the attached Voice-Editor-Suggestions.md first.

Do point 1 of the suggestions now, and nothing else: look words up in the CMU Pronouncing Dictionary after the built-in common words, export only the words that a project uses, and show in the WORDS tab which words of a pasted text are still spoken by the spelling rules. Add the dictionary's license to THIRD-PARTY-NOTICES.md and to the README inside an exported pack.

Keep voices.json at version 1 and readable by the current code. Keep SHVLCHCK.Voice.Core and SHVLCHCK.Voice.Synth free of outside packages, the same samples for the same input, and no garbage for a line of up to 256 characters. Existing words that were written by hand always win. Add tests, and run all of them.

In your report, write a WAV file of five lines from before and after, and say what I should listen for. Then stop, so that I can listen before point 2.
```

For the later points, change the second paragraph. `voice-trial/trial-changes.diff` shows what the trial did for points 2 to 5. It is rough, controlled by switches, and meant for ideas and not for copying.
