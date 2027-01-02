// 270102_code
// 270102_documentation
using Shvlchck.CardFaces;
using Shvlchck.CardMatches;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardTables;

/// <summary>What is printed on a card beside what the rules know about it.</summary>
public readonly record struct MatchCardPrint
{
    /// <summary>Gets how special the card is, as the file with the faces names it, such as rare. Null is a plain card.</summary>
    public string? Grade { get; init; }

    /// <summary>Gets the line that says what the card is, such as "Creature - Wolf". Null writes the name of its kind.</summary>
    public string? KindLine { get; init; }

    /// <summary>Gets the small text below the rules that only tells something, or null.</summary>
    public string? Flavor { get; init; }
}

/// <summary>Gives each card of a match its small and its large face, and says how it looks at the moment.</summary>
/// <remarks>
/// The file with the faces needs three of them: <c>small</c> for the table and the hand, <c>large</c> for reading, and <c>back</c>. The sign of a
/// keyword has the name of the keyword in lowercase letters. Give it to a <see cref="CardMatchTable"/>, and free it after the table.
/// </remarks>
public sealed class MatchCardLooks : IDisposable
{
    private const string SmallName = "small";
    private const string LargeName = "large";
    private const string BackName = "back";

    private readonly CardWords words;
    private readonly IReadOnlyDictionary<string, CardKeyword> keywords;
    private readonly Dictionary<CardKeyword, string> keywordNames;
    private readonly Dictionary<PrintedCard, CardFace> small = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<PrintedCard, CardFace> large = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<KeywordSet, IReadOnlyList<string>> signs = [];
    private readonly Dictionary<KeywordSet, string> explanations = [];

    /// <summary>Initializes a new instance of the <see cref="MatchCardLooks"/> class.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="catalog">The cards and the rules.</param>
    /// <param name="words">The words of the cards.</param>
    /// <param name="facesFileName">The file with the faces, such as <c>card-faces.json</c>.</param>
    /// <param name="graphics">The graphics card, or null only to measure the texts, such as in a test.</param>
    /// <exception cref="ShvlchckException">Thrown when the file with the faces is missing or has a mistake.</exception>
    public MatchCardLooks(GameData data, CardCatalog catalog, CardWords words, string facesFileName, GraphicsDevice? graphics)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(words);
        this.words = words;
        keywords = catalog.Rules.Keywords ?? new Dictionary<string, CardKeyword>();
        keywordNames = keywords.ToDictionary(entry => entry.Value, entry => entry.Key);
        Faces = CardPainter.Load(data, facesFileName, graphics);
    }

    /// <summary>Gets what draws the faces.</summary>
    public CardPainter Faces { get; }

    /// <summary>Gets the group in the file with the faces for cards that have none, and for the back of all cards.</summary>
    public required string UsualGroup { get; init; }

    /// <summary>Gets the grade that the back of all cards looks like, or null for a plain one.</summary>
    public string? BackGrade { get; init; }

    /// <summary>Gets what says more about a card than the rules know, or null when there is nothing more.</summary>
    public Func<PrintedCard, MatchCardPrint>? Describe { get; init; }

    /// <summary>Gets what gives the picture of a card, or null when the cards have none. It can give null for a picture that is not loaded yet.</summary>
    public Func<PrintedCard, LivingPicture?>? FindPicture { get; init; }

    /// <summary>Gets the other side of every card.</summary>
    public CardFace Back => field ??= Faces.Create(BackName, new CardFaceContent("") { Group = UsualGroup, Grade = BackGrade });

    /// <summary>Gives the face that a card has on the table and in the hand.</summary>
    /// <param name="card">The card.</param>
    /// <returns>The face. It is the same each time.</returns>
    public CardFace GetSmall(PrintedCard card)
    {
        return Get(small, SmallName, card);
    }

    /// <summary>Gives the face that a card has when somebody reads it.</summary>
    /// <param name="card">The card.</param>
    /// <returns>The face. It is the same each time.</returns>
    public CardFace GetLarge(PrintedCard card)
    {
        return Get(large, LargeName, card);
    }

    /// <summary>Gives the signs of some keywords.</summary>
    /// <param name="set">The keywords.</param>
    /// <returns>The names of the signs. The list is the same each time.</returns>
    public IReadOnlyList<string> GetSigns(KeywordSet set)
    {
        if (!signs.TryGetValue(set, out IReadOnlyList<string>? names))
        {
            names = [.. set.ToList().Select(keyword => keywordNames[keyword].ToLowerInvariant())];
            signs.Add(set, names);
        }

        return names;
    }

    /// <summary>Says what some keywords mean, one in each line.</summary>
    /// <param name="set">The keywords.</param>
    /// <returns>The text. It is the same each time.</returns>
    public string Explain(KeywordSet set)
    {
        if (!explanations.TryGetValue(set, out string? text))
        {
            text = string.Join('\n', keywords.Where(entry => set.Contains(entry.Value)).Select(entry => $"{entry.Key}: {words.Explain(entry.Value)}"));
            explanations.Add(set, text);
        }

        return text;
    }

    /// <summary>Gives a card of a match the numbers and keywords that it has now. Numbers that changed have another color.</summary>
    /// <param name="card">The card in the match.</param>
    /// <param name="now">Where the card is, and everything else that the match does not know.</param>
    /// <returns>The same with the numbers and the signs.</returns>
    public CardFaceNow Show(in MatchCard card, CardFaceNow now)
    {
        PrintedCard printed = card.Printed;
        return now with
        {
            Cost = new CardNumber(card.Cost, card.Cost < printed.Cost ? CardNumberState.Better : card.Cost > printed.Cost ? CardNumberState.Worse : CardNumberState.Usual),
            Attack = new CardNumber(card.Attack, Compare(card.Attack, printed.Attack)),
            Health = new CardNumber(card.HealthLeft, card.Damage > 0 ? CardNumberState.Damaged : Compare(card.Health, printed.Health)),
            Signs = GetSigns(card.Keywords),
        };
    }

    /// <summary>Frees the faces and their signs.</summary>
    public void Dispose()
    {
        Faces.Dispose();
    }

    internal string? FindGrade(PrintedCard card)
    {
        return Describe?.Invoke(card).Grade;
    }

    private static CardNumberState Compare(int now, int printed)
    {
        return now > printed ? CardNumberState.Better : now < printed ? CardNumberState.Worse : CardNumberState.Usual;
    }

    private CardFace Get(Dictionary<PrintedCard, CardFace> faces, string face, PrintedCard card)
    {
        if (!faces.TryGetValue(card, out CardFace? made))
        {
            made = Faces.Create(face, Print(card));
            faces.Add(card, made);
        }

        return made;
    }

    private CardFaceContent Print(PrintedCard card)
    {
        MatchCardPrint print = Describe?.Invoke(card) ?? default;
        bool doesFight = card.KindRules.Fights == true;
        return new CardFaceContent(card.Title)
        {
            Group = card.Group ?? UsualGroup,
            Grade = print.Grade,
            Kind = card.Kind,
            KindLine = print.KindLine ?? char.ToUpperInvariant(card.Kind[0]) + card.Kind[1..],
            Rules = words.Describe(card),
            Flavor = print.Flavor,
            Cost = card.IsToken ? null : card.Cost,
            Attack = doesFight ? card.Attack : null,
            Health = doesFight ? card.Health : null,
            Signs = GetSigns(card.Keywords),
        };
    }
}
