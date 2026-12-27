// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Rules;

namespace Shvlchck.Games.CallASpade.Files;

/// <summary>Everything that the game reads from its data files, so that a key can read all of it again.</summary>
/// <param name="Setups">What a duel is played with, for each guest in <paramref name="Guests"/>.</param>
/// <param name="Guests">Who brings cards.</param>
internal sealed record GameFiles(
    IReadOnlyList<DuelSetup> Setups,
    IReadOnlyList<Guest> Guests,
    DraggingFile Dragging,
    TableFile Table,
    LookFile Look,
    HudFile Hud,
    MenusFile Menus,
    PlanningFile Planning)
{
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

        if (look.Boards.Count == 0 || look.HoleWalls.Count == 0)
        {
            throw DataMistake.In(LookFile.FileName, ["'boards' and 'holeWalls' need at least one color each."]);
        }

        return new GameFiles(
            [.. guests.Select(guest => DuelReader.Read(deck, treasures, guest))],
            guests,
            data.Read(DraggingFile.FileName, DraggingFile.Format),
            data.Read(TableFile.FileName, TableFile.Format),
            look,
            data.Read(HudFile.FileName, HudFile.Format),
            data.Read(MenusFile.FileName, MenusFile.Format),
            data.Read(PlanningFile.FileName, PlanningFile.Format));
    }
}
