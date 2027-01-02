// 270102_code
// 270102_documentation
using Shvlchck.Audio;
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.CardMatchViews.Tests;

/// <summary>A folder with a few plain effects, and a file that says where they belong. A test replaces a part of it to make a mistake or another match.</summary>
internal sealed class TestEffects : IDisposable
{
    public const string FileName = "match-effects.json";

    private const string Faces =
        """
        {
          "formatVersion": 1,
          "colors": { "plain": "#808080" },
          "groups": {
            "oak": { "colors": { "plain": "#208020" } },
            "ash": { "colors": { "plain": "#d04010" } },
            "none": {}
          },
          "grades": { "rare": {} }
        }
        """;

    private const string MatchFile =
        """
        {
          "formatVersion": 1,
          "cardFaces": "card-faces.json",
          "colors": { "main": "plain" },
          "usualGroup": "none",
          "pace": { "hurryFrom": 30, "mostSpeed": 3, "attackStep": 0.2, "blockGap": 1.5, "blockSpacing": 0.9 },
          "movement": {
            "lungeSeconds": 0.2, "lungeBackSeconds": 0.2, "lungeGap": 0.5, "lungeLift": 0.5, "landSeconds": 0.3, "landLift": 0.6,
            "recoilSeconds": 0.3, "recoilDistance": 0.2, "appearSeconds": 0.3, "stepSeconds": 0.05, "calmShare": 0.25
          },
          "effects": {
            "ring": { "file": "ring.json", "groups": { "ash": { "changes": { "numbers": { "ring.seconds": 0.3 } } } } },
            "burn": { "file": "burn.json", "groups": { "ash": { "file": "burn-fast.json" } } },
            "word": { "file": "word.json" },
            "tail": { "file": "tail.json" }
          },
          "events": {
            "cardEntered": { "seconds": 0.2, "shows": [{ "effect": "ring", "at": "card" }] },
            "attacked": { "seconds": 0.2 },
            "blocked": { "seconds": 0.1 },
            "cardDamaged": { "seconds": 0.3, "shows": [{ "effect": "ring", "at": "card", "groupOf": "other" }, { "effect": "word", "at": "card", "says": "loss" }] },
            "playerDamaged": { "seconds": 0.3, "shows": [{ "effect": "word", "at": "player", "says": "loss" }] },
            "destroyed": { "seconds": 0.5, "secondsToSame": 0.1, "shows": [{ "effect": "burn", "at": "card", "actsOnCard": true }] },
            "sacrificed": { "seconds": 0.5, "shows": [{ "effect": "burn", "at": "card", "actsOnCard": true }] },
            "returnedToHand": { "seconds": 0.5, "shows": [{ "effect": "ring", "at": "card" }] },
            "cardDiscarded": { "seconds": 0.1, "shows": [{ "effect": "burn", "at": "card", "to": "graveyard", "flySeconds": 0.3, "grows": 0.5, "actsOnCard": true }] },
            "tokenMade": { "seconds": 0.2, "shows": [{ "effect": "ring", "at": "card" }] },
            "abilityBegan": { "seconds": 0.1, "shows": [{ "effect": "ring", "at": "card", "to": "target", "flySeconds": 0.2 }] },
            "shardSpent": { "shows": [{ "effect": "ring", "at": "shard" }] },
            "shardReady": { "shows": [{ "effect": "ring", "at": "shard" }] }
          },
          "keywords": {
            "Wings": { "seconds": 0.1, "shows": [{ "effect": "word", "at": "card", "says": "keyword" }] },
            "Ward": { "seconds": 0.1, "shows": [{ "effect": "word", "at": "card", "says": "keyword" }] }
          }
        }
        """;

    private const string Sounds =
        """
        {
          "most": 3, "secondsToSame": 0.1, "panPerUnit": 0.1,
          "named": {
            "knock": { "files": ["knock.wav", "tap.wav"], "groups": { "ash": ["crackle.wav"] }, "volume": 0.5, "pitchRange": 0.1 },
            "horn": { "files": ["horn.wav"], "importance": 5 }
          }
        }
        """;

    private readonly TestFolder folder = new();

    public TestEffects()
    {
        folder.Write("card-faces.json", Faces);
        folder.Write("ring.json", WriteEffect("Ring", """{ "id": "ring", "kind": "shape", "form": "ring", "color": "main", "size": ["grow", 1], "seconds": 0.4 }"""));
        folder.Write("burn.json", WriteEffect("Burn", """{ "id": "burn", "kind": "look", "form": "dissolve", "color": "main", "seconds": 0.6 }"""));
        folder.Write("burn-fast.json", WriteEffect("Fast", """{ "id": "burn", "kind": "look", "form": "dissolve", "color": "main", "seconds": 0.3 }"""));
        folder.Write("tail.json", WriteEffect("Tail", """{ "id": "tail", "kind": "ribbon", "color": "main", "width": 0.2, "life": 0.2 }"""));
        folder.Write("word.json", WriteEffect("Word", """{ "id": "word", "kind": "word", "text": "?", "color": "main", "size": 0.5, "seconds": 0.5 }"""));
    }

    /// <summary>Loads the effects.</summary>
    /// <param name="replaced">A part of the file that is replaced.</param>
    /// <param name="by">What is there instead.</param>
    public MatchEffects Load(string replaced = "", string by = "")
    {
        Assert.True(replaced.Length == 0 || MatchFile.Contains(replaced, StringComparison.Ordinal), $"The file has no '{replaced}'.");
        folder.Write(FileName, replaced.Length == 0 ? MatchFile : MatchFile.Replace(replaced, by, StringComparison.Ordinal));
        using GameData data = GameData.OpenFolder(folder.Path);
        return MatchEffects.Load(data, TestGames.Forest.Rules, FileName);
    }

    /// <summary>Loads the effects with sounds for one kind of event. Each sound is half a second long.</summary>
    /// <param name="beat">What is heard and seen then, as the file says it for an event.</param>
    /// <param name="replaced">A part of the sounds that is replaced.</param>
    /// <param name="by">What is there instead.</param>
    /// <param name="happened">The event.</param>
    public MatchEffects LoadWithSounds(string beat, string replaced = "", string by = "", string happened = "cardEntered")
    {
        string sounds = replaced.Length == 0 ? Sounds : Sounds.Replace(replaced, by, StringComparison.Ordinal);
        Assert.True(replaced.Length == 0 || sounds != Sounds, $"The sounds have no '{replaced}'.");

        foreach (string file in (string[])["knock.wav", "tap.wav", "crackle.wav", "horn.wav"])
        {
            WriteSound(file, seconds: 0.5f);
        }

        // Each event has a line of its own in the file.
        string events = MatchFile[MatchFile.IndexOf("\"events\"", StringComparison.Ordinal)..MatchFile.IndexOf("\"keywords\"", StringComparison.Ordinal)];
        string line = events.Split('\n').Single(text => text.Contains($"\"{happened}\":", StringComparison.Ordinal));
        return Load(events, $"\"sounds\": {sounds},\n  " + events.Replace(line, $"    \"{happened}\": {beat},", StringComparison.Ordinal));
    }

    public MatchSounds LoadSounds(MatchEffects effects, SoundMixer mixer)
    {
        using GameData data = GameData.OpenFolder(folder.Path);
        return MatchSounds.Load(data, effects, mixer);
    }

    /// <summary>Reads the effects as they are in the files, for each name and group.</summary>
    public IReadOnlyDictionary<(string Name, string Group), EffectFile> Read()
    {
        folder.Write(FileName, MatchFile);
        using GameData data = GameData.OpenFolder(folder.Path);
        return MatchEffectsReader.Read(data, TestGames.Forest.Rules, FileName, style: null).Effects;
    }

    public void Write(string fileName, string text)
    {
        folder.Write(fileName, text);
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    /// <summary>Writes a plain WAV file with one channel of 16 bits.</summary>
    private void WriteSound(string fileName, float seconds)
    {
        const int SamplesPerSecond = 48_000;
        int byteCount = (int)(seconds * SamplesPerSecond) * sizeof(short);
        using BinaryWriter writer = new(File.Create(Path.Combine(folder.Path, fileName)));
        writer.Write("RIFF"u8);
        writer.Write(36 + byteCount);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(SamplesPerSecond);
        writer.Write(SamplesPerSecond * sizeof(short));
        writer.Write((short)sizeof(short));
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(byteCount);
        writer.Write(new byte[byteCount]);
    }

    private static string WriteEffect(string name, string part)
    {
        return $$"""
            {
              "formatVersion": 1, "name": "{{name}}", "about": "For a test.", "theme": "hits", "group": "Tests", "tags": ["test"], "views": ["2d"],
              "style": "realistic", "colors": { "main": "#ffffff" }, "parts": [{{part}}]
            }
            """;
    }
}
