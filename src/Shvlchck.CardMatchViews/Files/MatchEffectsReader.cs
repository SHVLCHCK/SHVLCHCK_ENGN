// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.CardMatchViews;

/// <summary>Reads the file with the effects of a match, and each effect for each group. It finds all mistakes that one file alone does not show.</summary>
internal sealed class MatchEffectsReader
{
    /// <summary>A shard of a side was used.</summary>
    public const string ShardSpent = "shardSpent";

    /// <summary>A shard of a side became ready.</summary>
    public const string ShardReady = "shardReady";

    private const string EffectsPath = "effects";
    private const string SoundsPath = "sounds.named";

    private readonly GameData data;
    private readonly CardRulesFile rules;
    private readonly string fileName;
    private readonly ArtStyleName? style;
    private readonly byte[] contents;
    private readonly CardGroupColors groups;
    private readonly List<string> mistakes = [];
    private readonly Dictionary<(string Name, string Group), EffectFile> effects = [];

    private MatchEffectsReader(GameData data, CardRulesFile rules, string fileName, ArtStyleName? style)
    {
        this.data = data;
        this.rules = rules;
        this.fileName = fileName;
        this.style = style;
        File = data.Read(fileName, MatchEffectsFile.Format);
        contents = data.ReadBytes(fileName);
        groups = CardGroupColors.Read(data, File.CardFaces);
    }

    public MatchEffectsFile File { get; }

    /// <summary>The effects by their names and groups. Groups without anything of their own share one.</summary>
    public IReadOnlyDictionary<(string Name, string Group), EffectFile> Effects => effects;

    public IReadOnlyCollection<string> Groups => groups.Groups;

    /// <summary>The names that events can have in the file.</summary>
    public static IReadOnlyList<string> EventNames { get; } = [.. Enum.GetValues<MatchEventKind>().Select(WriteName), ShardSpent, ShardReady];

    public static string WriteName(MatchEventKind kind)
    {
        string name = kind.ToString();
        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    /// <exception cref="ShvlchckException">Thrown with every mistake in a line of its own.</exception>
    public static MatchEffectsReader Read(GameData data, CardRulesFile rules, string fileName, ArtStyleName? style)
    {
        return data.ReadChecked(() =>
        {
            MatchEffectsReader reader = new(data, rules, fileName, style);
            reader.ReadEffects();
            reader.CheckSounds();
            reader.CheckBeats("events", reader.File.Events, EventNames, "event");
            reader.CheckBeats("keywords", reader.File.Keywords ?? new Dictionary<string, MatchBeat>(), [.. rules.Keywords?.Keys ?? []], "keyword");
            return reader.mistakes.Count == 0
                ? reader
                : throw new ShvlchckException(CardMatchViewErrorCodes.WrongEffects, string.Join(Environment.NewLine, reader.mistakes));
        });
    }

    private void ReadEffects()
    {
        if (!groups.Groups.Contains(File.UsualGroup))
        {
            AddUnknown(JsonPlaceFinder.FindValue(contents, "usualGroup"), "group", File.UsualGroup, groups.Groups, File.CardFaces);
            return;
        }

        bool areColorsRight = true;

        foreach ((string inEffect, string inGroup) in File.Colors)
        {
            string[] without = [.. groups.Groups.Where(group => groups.Find(group, inGroup) is null)];

            if (without.Length > 0)
            {
                string list = string.Join(", ", without.Select(group => $"'{group}'"));
                Add(JsonPlaceFinder.FindName(contents, "colors", inEffect), $"There is no color '{inGroup}' in {File.CardFaces} for {list}.");
                areColorsRight = false;
            }
        }

        if (!areColorsRight)
        {
            return;
        }

        foreach ((string name, MatchEffectEntry entry) in File.Effects)
        {
            ReadEffect(name, entry);
        }
    }

    private void ReadEffect(string name, MatchEffectEntry entry)
    {
        foreach (string group in entry.Groups?.Keys.Where(group => !groups.Groups.Contains(group)) ?? [])
        {
            AddUnknown(JsonPlaceFinder.FindName(contents, $"{EffectsPath}.{name}.groups", group), "group", group, groups.Groups, File.CardFaces);
        }

        EffectFile? usual = ReadEffect(name, group: null, entry.File, new EffectVariant());

        if (usual is null)
        {
            return;
        }

        foreach (string group in groups.Groups)
        {
            MatchEffectOfGroup? own = entry.Groups?.GetValueOrDefault(group);
            string file = own?.File ?? entry.File;
            EffectFile? plain = own?.File is null ? usual : ReadEffect(name, group, file, new EffectVariant());

            if (plain is null)
            {
                continue;
            }

            EffectVariant changes = UseColors(group, plain, own?.Changes ?? new EffectVariant());
            bool isPlain = own?.Changes is null && changes.Colors!.Count == 0;

            if ((isPlain ? plain : ReadEffect(name, group, file, changes)) is EffectFile ready)
            {
                effects.Add((name, group), ready);
            }
        }
    }

    /// <summary>Gives an effect the colors of a group, unless the file says another color for it.</summary>
    private EffectVariant UseColors(string group, EffectFile effect, EffectVariant changes)
    {
        Dictionary<string, Color> colors = new(changes.Colors ?? new Dictionary<string, Color>());

        foreach ((string inEffect, string inGroup) in File.Colors)
        {
            if (effect.Colors.ContainsKey(inEffect))
            {
                _ = colors.TryAdd(inEffect, groups.Find(group, inGroup)!.Value);
            }
        }

        return changes with { Colors = colors };
    }

    private EffectFile? ReadEffect(string name, string? group, string file, EffectVariant changes)
    {
        try
        {
            EffectFile effect = EffectReader.Read(data, file, style, changes);

            if (effect.Parts is not null && effect.Views.Contains(EffectWorld.Flat))
            {
                return effect;
            }

            Add(FindEffect(name, group), $"The effect {file} needs parts and \"2d\" in its views, because a table with cards is a flat picture.");
        }
        catch (ShvlchckException exception)
        {
            string problem = exception.Message.Replace(Environment.NewLine, " ", StringComparison.Ordinal);
            Add(FindEffect(name, group), $"The effect {file} cannot be used{(group is null ? "" : $" for '{group}'")}. {problem}");
        }

        return null;
    }

    private FilePlace FindEffect(string name, string? group)
    {
        return group is not null && File.Effects[name].Groups?.ContainsKey(group) == true
            ? JsonPlaceFinder.FindName(contents, $"{EffectsPath}.{name}.groups", group)
            : JsonPlaceFinder.FindName(contents, EffectsPath, name);
    }

    private void CheckBeats(string path, IReadOnlyDictionary<string, MatchBeat> beats, IReadOnlyList<string> names, string what)
    {
        foreach ((string name, MatchBeat beat) in beats)
        {
            if (!names.Contains(name))
            {
                AddUnknown(JsonPlaceFinder.FindName(contents, path, name), what, name, names, what == "event" ? "a match" : "the rules");
                continue;
            }

            for (int index = 0; index < (beat.Shows?.Count ?? 0); index++)
            {
                CheckUse(JsonPlaceFinder.FindValue(contents, $"{path}.{name}.shows[{index}]"), beat.Shows![index]);
            }

            for (int index = 0; index < (beat.Plays?.Count ?? 0); index++)
            {
                CheckUse(JsonPlaceFinder.FindValue(contents, $"{path}.{name}.plays[{index}]"), beat.Plays![index]);
            }
        }
    }

    private void CheckUse(FilePlace place, MatchEffectUse use)
    {
        if (!File.Effects.ContainsKey(use.Effect))
        {
            AddUnknown(place, "effect", use.Effect, File.Effects.Keys, "'effects'");
            return;
        }

        CheckConditions(place, use);

        if (use.FlySeconds is not null && use.To is null)
        {
            Add(place, "An effect with 'flySeconds' needs 'to', so that it knows where to fly.");
        }

        if (use.Grows is not null && (use.ActsOnCard != true || use.FlySeconds is null))
        {
            Add(place, "'grows' makes the card larger on its way, so it needs 'actsOnCard' and 'flySeconds'.");
        }

        EffectFile[] found = [.. effects.Where(effect => effect.Key.Name == use.Effect).Select(effect => effect.Value)];

        if (use.FlySeconds is null && found.Any(GoesOn))
        {
            Add(place, $"The effect '{use.Effect}' goes on until something ends it. Let it fly with 'to' and 'flySeconds', or give each of its parts an end.");
        }

        if (use.Says is not null && found.Any(effect => effect.Parts?.Any(part => part is WordPart) != true))
        {
            Add(place, $"The effect '{use.Effect}' has no part of the kind 'word', so 'says' does nothing. Add one, or remove 'says'.");
        }

        if (use.ActsOnCard == true && !found.All(ChangesCard))
        {
            Add(place, $"The effect '{use.Effect}' has no part of the kind 'look', so it cannot act on a card. Add one, or remove 'actsOnCard'.");
        }
    }

    private void CheckUse(FilePlace place, MatchSoundUse use)
    {
        if (File.Sounds is null)
        {
            Add(place, $"The sound '{use.Sound}' cannot be played, because the file has no 'sounds'. Add them, or remove 'plays'.");
        }
        else if (!File.Sounds.Named.ContainsKey(use.Sound))
        {
            AddUnknown(place, "sound", use.Sound, File.Sounds.Named.Keys, "'sounds.named'");
        }

        CheckConditions(place, use);
    }

    private void CheckConditions(FilePlace place, MatchUse use)
    {
        foreach (string kind in use.Kinds?.Where(kind => !rules.Kinds.ContainsKey(kind)) ?? [])
        {
            AddUnknown(place, "kind", kind, rules.Kinds.Keys, "the rules");
        }

        foreach (string grade in use.Grades?.Where(grade => !groups.Grades.Contains(grade)) ?? [])
        {
            AddUnknown(place, "grade", grade, groups.Grades, File.CardFaces);
        }
    }

    /// <summary>Finds groups that do not exist, and sounds without a file.</summary>
    private void CheckSounds()
    {
        foreach ((string name, MatchSoundEntry entry) in File.Sounds?.Named ?? new Dictionary<string, MatchSoundEntry>())
        {
            string path = $"{SoundsPath}.{name}";

            if (entry.Files.Count == 0)
            {
                Add(JsonPlaceFinder.FindName(contents, SoundsPath, name), $"The sound '{name}' needs at least one file.");
            }

            foreach ((string group, IReadOnlyList<string> files) in entry.Groups ?? new Dictionary<string, IReadOnlyList<string>>())
            {
                FilePlace place = JsonPlaceFinder.FindName(contents, $"{path}.groups", group);

                if (!groups.Groups.Contains(group))
                {
                    AddUnknown(place, "group", group, groups.Groups, File.CardFaces);
                }
                else if (files.Count == 0)
                {
                    Add(place, $"The sound '{name}' needs at least one file for '{group}'. Without this group it has the usual ones.");
                }
            }
        }
    }

    /// <summary>Says whether an effect never ends by itself, such as one with a tail of light. One that flies is ended when it arrives.</summary>
    private static bool GoesOn(EffectFile effect)
    {
        return effect.Parts is not null && float.IsInfinity(EffectTimes.FindLatestEnd(effect.Parts));
    }

    /// <summary>Says whether an effect has a part that burns, breaks or colors a whole card.</summary>
    internal static bool ChangesCard(EffectFile effect)
    {
        return effect.Parts?.Any(part => part is LookPart) == true;
    }

    private void AddUnknown(FilePlace place, string what, string name, IEnumerable<string> known, string where)
    {
        Add(place, $"There is no {what} '{name}' in {where}. It has these: {string.Join(", ", known)}.");
    }

    private void Add(FilePlace place, string message)
    {
        mistakes.Add($"{fileName}, {place}: {message}");
    }
}
