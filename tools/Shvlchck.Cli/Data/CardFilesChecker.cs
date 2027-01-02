// 270102_code
// 270102_documentation
using System.Globalization;
using System.Text.RegularExpressions;
using Shvlchck.CardCollections;
using Shvlchck.CardMatches;
using Shvlchck.CardMatchViews;
using Shvlchck.CardOpponents;
using Shvlchck.CardTables;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Cli.Data;

/// <summary>Checks the files of a card game together, because most mistakes in cards, decks, words and opponents only show beside the others.</summary>
/// <remarks>The files of one game are those in the folder of its rules and below it. So a program can have several card games.</remarks>
internal sealed partial class CardFilesChecker
{
    private const string RulesFormat = "card-rules";
    private const string CardsFormat = "card-set";
    private const string WordsFormat = "card-words";
    private const string DecksFormat = "card-decks";
    private const string OpponentFormat = "card-opponent";
    private const string FillingFormat = "deck-filling";
    private const string EffectsFormat = "match-effects";
    private const string TableFormat = "card-table";

    private static readonly string[] FormatNames = [RulesFormat, CardsFormat, WordsFormat, DecksFormat, OpponentFormat, FillingFormat, EffectsFormat, TableFormat];

    /// <summary>The files that the effects of a match name. Mistakes in them are reported where they are.</summary>
    private static readonly string[] FormatsOfPictures = ["card-faces", "effect"];

    private readonly string dataFolder;
    private readonly List<CardFile> files = [];
    private bool havePicturesMistakes;

    /// <param name="dataFolder">The data folder.</param>
    public CardFilesChecker(string dataFolder)
    {
        this.dataFolder = dataFolder;
    }

    /// <summary>One file of a card game.</summary>
    private sealed record CardFile(string Name, string Format, bool HasMistakes)
    {
        public string Folder => Name[..(Name.LastIndexOf('/') + 1)];
    }

    /// <summary>Takes a data file. Every other kind of file is ignored.</summary>
    /// <param name="name">Its path from the data folder.</param>
    /// <param name="shape">What its schema says.</param>
    /// <param name="hasMistakes">Whether mistakes in it were reported already.</param>
    public void AddFile(string name, DataFileShape shape, bool hasMistakes)
    {
        havePicturesMistakes |= hasMistakes && FormatsOfPictures.Contains(shape.Name);

        if (FormatNames.Contains(shape.Name))
        {
            files.Add(new CardFile(name, shape.Name, hasMistakes));
        }
    }

    /// <summary>Looks at the card games, after all files were added.</summary>
    public IReadOnlyList<DataProblem> FindMistakes()
    {
        CardFile[] allRules = Find(files, RulesFormat);

        // With two files of rules in one folder, nobody can know which cards belong to which of them.
        IEnumerable<CardFile> rules = allRules.Where(file => allRules.Count(other => other.Folder == file.Folder) == 1);
        return rules.Any() ? [.. FindMistakes(GameData.OpenFolder(dataFolder), rules, allRules)] : [];
    }

    private IEnumerable<DataProblem> FindMistakes(GameData data, IEnumerable<CardFile> rules, CardFile[] allRules)
    {
        ILookup<string?, CardFile> filesByRules = files.ToLookup(file => FindRulesFolder(file, allRules));
        return rules.SelectMany(file => FindMistakes(data, file, [.. filesByRules[file.Folder]]));
    }

    /// <summary>Gives the folder of the closest rules above a file, or null when there are none.</summary>
    private static string? FindRulesFolder(CardFile file, CardFile[] allRules)
    {
        string? above = allRules.Select(rules => rules.Folder)
            .Where(folder => file.Folder.StartsWith(folder, StringComparison.Ordinal))
            .MaxBy(folder => folder.Length);

        // Effects and tables belong to the pictures of a game, so they often lie beside the folder with its cards.
        return above is null && (file.Format is EffectsFormat or TableFormat) && allRules.Length == 1 ? allRules[0].Folder : above;
    }

    private IReadOnlyList<DataProblem> FindMistakes(GameData data, CardFile rulesFile, CardFile[] group)
    {
        CardFile[] sets = Find(group, CardsFormat);

        // Mistakes in the rules or the cards would only lead to wrong ones in all files after them.
        if (rulesFile.HasMistakes || sets.Any(set => set.HasMistakes))
        {
            return [];
        }

        CardRulesFile? rules = null;
        CardCatalog? catalog = null;
        IReadOnlyList<DataProblem> problems = Try(() =>
        {
            rules = CardRulesFile.Load(data, rulesFile.Name);
            catalog = sets.Length == 0 ? null : CardCatalog.Load(data, rules, [.. sets.Select(set => set.Name)]);
        });

        return catalog is null
            ? problems
            : [
                .. Find(group, EffectsFormat).Where(file => !file.HasMistakes && !havePicturesMistakes)
                    .SelectMany(file => Try(() => MatchEffectsReader.Read(data, rules!, file.Name, style: null))),
                .. Find(group, TableFormat).Where(file => !file.HasMistakes).SelectMany(file => Try(() => CardTableCheck.Check(data, catalog, file.Name))),
                .. Find(group, WordsFormat).Where(file => !file.HasMistakes).SelectMany(file => Try(() => CardWords.Load(data, catalog, file.Name))),
                .. Find(group, DecksFormat).Where(file => !file.HasMistakes).SelectMany(file => Try(() => CardDecksFile.Load(data, catalog, file.Name))),
                .. Find(group, OpponentFormat).Where(file => !file.HasMistakes).SelectMany(file => Try(() => CardOpponentFile.Load(data, catalog, file.Name))),
                .. Find(group, FillingFormat).Where(file => !file.HasMistakes).SelectMany(file => Try(() => DeckFillingFile.Load(data, catalog, file.Name))),
            ];
    }

    private static CardFile[] Find(IEnumerable<CardFile> files, string format)
    {
        return [.. files.Where(file => file.Format == format)];
    }

    /// <summary>Reads files the way a game does it.</summary>
    private IReadOnlyList<DataProblem> Try(Action read)
    {
        try
        {
            read();
            return [];
        }
        catch (ShvlchckException exception)
        {
            return [.. exception.Message.Split(Environment.NewLine).Select(ToProblem)];
        }
    }

    /// <summary>The library gives one line of text for each mistake, with the file and its place in front.</summary>
    private DataProblem ToProblem(string mistake)
    {
        Match parts = MistakeWithPlace().Match(mistake);
        return parts.Success
            ? new DataProblem(
                Path.Combine(dataFolder, parts.Groups["file"].Value).Replace('\\', '/'),
                int.Parse(parts.Groups["line"].Value, CultureInfo.InvariantCulture),
                parts.Groups["message"].Value)
            : new DataProblem(dataFolder, null, mistake);
    }

    [GeneratedRegex(@"^(SHV\d+: )?(?<file>[^:]+), line (?<line>\d+), column \d+: (?<message>.+)$")]
    private static partial Regex MistakeWithPlace();
}
