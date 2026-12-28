// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Rules;

namespace Shvlchck.Games.CallASpade.Files;

/// <summary>Everything that the game reads from its data files, so that a key can read all of it again.</summary>
/// <param name="Setups">What a duel is played with, for each guest in <paramref name="Guests"/>.</param>
/// <param name="Guests">The guests of the evening.</param>
/// <param name="Lesson">The prepared first game.</param>
/// <param name="Room">The room behind the table.</param>
/// <param name="Pictures">The pictures with movements.</param>
/// <param name="LentSetups">What a duel is played with when a second guest lends cards, by the places of both.</param>
internal sealed record GameFiles(
    IReadOnlyList<DuelSetup> Setups,
    IReadOnlyList<Guest> Guests,
    DraggingFile Dragging,
    TableFile Table,
    LookFile Look,
    HudFile Hud,
    MenusFile Menus,
    PlanningFile Planning,
    MotionFile Motion,
    LessonFile Lesson,
    RoomFile Room,
    MovingPictures Pictures,
    IReadOnlyDictionary<(int Guest, int Lender), DuelSetup> LentSetups)
{
    /// <summary>Gives what a duel is played with.</summary>
    /// <param name="cards">The place of the guest whose cards are in the deck.</param>
    /// <param name="lender">The place of the guest who lends cards too, or null.</param>
    public DuelSetup GetSetup(int cards, int? lender)
    {
        return lender is int other ? LentSetups[(cards, other)] : Setups[cards];
    }

    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake.</exception>
    public static GameFiles Read(GameData data)
    {
        DeckFile deck = data.Read(DeckFile.FileName, DeckFile.Format);
        TreasuresFile treasures = data.Read(TreasuresFile.FileName, TreasuresFile.Format);
        IReadOnlyList<Guest> guests = data.Read(GuestsFile.FileName, GuestsFile.Format).Guests;

        if (guests.Count == 0)
        {
            throw DataMistake.In(GuestsFile.FileName, ["'guests' is empty, but the first game needs the cards of the first guest."]);
        }

        LookFile look = data.Read(LookFile.FileName, LookFile.Format);

        if (look.Table.Boards.Count == 0 || look.HoleWalls.Count == 0)
        {
            throw DataMistake.In(LookFile.FileName, ["'boards' and 'holeWalls' need at least one entry each."]);
        }

        Dictionary<(int Guest, int Lender), DuelSetup> lentSetups = [];

        for (int guest = 0; guest < guests.Count; guest++)
        {
            for (int lender = 0; lender < guests.Count; lender++)
            {
                if (lender != guest)
                {
                    lentSetups[(guest, lender)] = DuelReader.Read(deck, treasures, guests[guest], guests[lender]);
                }
            }
        }

        RoomFile room = data.Read(RoomFile.FileName, RoomFile.Format);
        LessonFile lesson = data.Read(LessonFile.FileName, LessonFile.Format);
        List<DuelSetup> setups = [.. guests.Select(guest => DuelReader.Read(deck, treasures, guest))];

        // A mistake in the prepared game must stop the game at the start, and not when it is dealt.
        _ = PreparedDeal.Deal(setups[0], lesson);

        return new GameFiles(
            setups,
            guests,
            data.Read(DraggingFile.FileName, DraggingFile.Format),
            data.Read(TableFile.FileName, TableFile.Format),
            look,
            data.Read(HudFile.FileName, HudFile.Format),
            data.Read(MenusFile.FileName, MenusFile.Format),
            data.Read(PlanningFile.FileName, PlanningFile.Format),
            data.Read(MotionFile.FileName, MotionFile.Format),
            lesson,
            room,
            MovingPictures.Load(data, guests, room),
            lentSetups);
    }
}
