// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.Music;

namespace Shvlchck.CardTables;

/// <summary>
/// Tells the music what a match is like at the moment. It looks at what is shown and not at what the rules know already, so the music never tells
/// what comes next. What the music then does is in the file of the music.
/// </summary>
internal sealed class MatchMusic(TableMusicLimits? limits)
{
    private const string Over = "over";
    private const string LastStand = "lastStand";
    private const string LowLife = "lowLife";
    private const string Fight = "fight";
    private const string Tense = "tense";
    private const string Won = "won";
    private const string Lost = "lost";

    private string? tune;
    private bool isNew;

    public static IReadOnlyCollection<string> Moods { get; } = [Over, LastStand, LowLife, Fight, Tense];

    public static IReadOnlyCollection<string> Tunes { get; } = [Won, Lost];

    /// <summary>A new match begins calmly, whatever the last one was like.</summary>
    public void Begin()
    {
        (tune, isNew) = (null, true);
    }

    /// <summary>Remembers the end of the match, when it is shown.</summary>
    public void End(int? winner)
    {
        tune = winner switch
        {
            CardMatchTable.OwnSide => Won,
            CardMatchTable.OtherSide => Lost,
            _ => null,
        };
    }

    /// <summary>Says what is true in this step.</summary>
    /// <param name="music">The music.</param>
    /// <param name="shown">The match as it is shown now.</param>
    public void Lead(GameMusic music, MatchView shown)
    {
        if (isNew)
        {
            isNew = false;
            music.CalmDown();
        }

        bool isLow = shown.GetLife(CardMatchTable.OwnSide) <= limits?.LowLife;
        bool isFight = shown.Attackers.Length > 0;
        int fighters = CountFighters(shown, CardMatchTable.OwnSide) + CountFighters(shown, CardMatchTable.OtherSide);
        music.SetMood(Over, shown.IsOver);
        music.SetMood(LastStand, isLow && isFight);
        music.SetMood(LowLife, isLow);
        music.SetMood(Fight, isFight);
        music.SetMood(Tense, fighters >= limits?.FullTable);

        if (tune is string ending)
        {
            tune = null;
            music.Play(ending);
        }
    }

    private static int CountFighters(MatchView shown, int side)
    {
        int count = 0;

        foreach (string kind in TableRows.ListFighting(shown.Catalog.Rules))
        {
            count += shown.Cards.Count(shown.Places.GetRow(side, kind));
        }

        return count;
    }
}
