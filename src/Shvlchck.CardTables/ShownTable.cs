// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardFaces;
using Shvlchck.CardMatches;
using Shvlchck.CardMatchViews;
using Shvlchck.Graphics;

namespace Shvlchck.CardTables;

/// <summary>Tells the show of a match where things are on this table, and draws its cards.</summary>
internal sealed class ShownTable(CardTableFile file, TableMap map, MatchView view, MatchCardLooks looks) : IMatchTable
{
    public Vector3 FindPlayer(int side)
    {
        return file.GetBar(side).Life.Middle;
    }

    public Vector3 FindShard(int side, int index)
    {
        return file.GetBar(side).Shards is TableArea all
            ? map.FindShard(all, index, view.Cards.Count(view.Places.GetShards(side))).Middle
            : FindPlayer(side);
    }

    public Vector3 FindPile(int place)
    {
        return map.FindPile(place);
    }

    public Vector3 FindMiddle()
    {
        return map.FindMiddle();
    }

    public string? GetGrade(PrintedCard card)
    {
        return looks.FindGrade(card);
    }

    public void DrawCard(Frame frame, MatchCard card, Pose pose)
    {
        looks.Faces.Draw(frame, looks.GetSmall(card.Printed), looks.Show(card, new CardFaceNow(pose, file.CardSize.Width)
        {
            Picture = looks.FindPicture?.Invoke(card.Printed),
        }));
    }
}
