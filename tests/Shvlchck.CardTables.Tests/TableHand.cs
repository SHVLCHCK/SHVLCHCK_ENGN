// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardMatches;
using Shvlchck.CardOpponents;

namespace Shvlchck.CardTables.Tests;

/// <summary>Presses what is on the table, only with the mouse or only with keys. A gamepad has the same actions as the keys.</summary>
internal sealed class TableHand
{
    private readonly TestTable test;
    private readonly bool usesMouse;
    private readonly CardOpponent adviser;

    public TableHand(TestTable test, bool usesMouse)
    {
        this.test = test;
        this.usesMouse = usesMouse;
        adviser = new CardOpponent(test.Table.View.Catalog);
        Player = new CardTablePlayer(test.Table, Choose, spot => Press(spot), () => test.Step());
    }

    /// <summary>Plays whole matches with this hand.</summary>
    public CardTablePlayer Player { get; }

    /// <summary>How many of the choices had a target.</summary>
    public int Targets { get; private set; }

    private CardMatchTable Table => test.Table;

    /// <summary>Does what the computer opponent would do.</summary>
    private MatchChoice Choose(MatchView view)
    {
        MatchChoice choice = adviser.Choose(view);
        Targets += choice.Target is null ? 0 : 1;
        return choice;
    }

    public TableWish Press(TableSpot spot)
    {
        if (!usesMouse)
        {
            PointWithKeys(spot);
            return test.Step(new TableInput { IsUsed = true });
        }

        Vector2 place = FindFree(spot);
        TableWish wish = test.Step(new TableInput { MousePosition = place, IsPressed = true });
        TableWish later = test.Step(new TableInput { MousePosition = place, IsReleased = true });
        return wish == TableWish.None ? later : wish;
    }

    public TableWish Press(string button)
    {
        return Press(new TableSpot(button));
    }

    /// <summary>Drags a card with the mouse to a place in the picture.</summary>
    public void Drag(TableSpot card, Vector2 place)
    {
        Vector2 from = FindFree(card);
        test.Step(new TableInput { MousePosition = from, IsPressed = true });
        test.Step(new TableInput { MousePosition = (from + place) / 2f, HasMouseMoved = true });
        test.Step(new TableInput { MousePosition = place, HasMouseMoved = true });
        test.Step(new TableInput { MousePosition = place });
        test.Step(new TableInput { MousePosition = place, IsReleased = true });
    }

    public void PointWithKeys(TableSpot spot)
    {
        for (int press = 0; press < 100 && Table.Pointed != spot; press++)
        {
            test.Step(new TableInput { StepsToNext = 1 });
        }

        Assert.True(Table.Pointed == spot, $"{spot} cannot be reached with the keys. {Describe()}");
    }

    /// <summary>Moves the mouse to where a card is not covered by another one.</summary>
    public Vector2 FindFree(TableSpot spot)
    {
        test.Step();
        Vector2 middle = Table.FindOnScreen(spot);

        for (int aside = 0; aside < 60; aside += 4)
        {
            foreach (Vector2 place in new[] { middle - new Vector2(aside, 0f), middle + new Vector2(aside, 0f) })
            {
                test.Step(new TableInput { MousePosition = place, HasMouseMoved = true });

                if (Table.Pointed == spot)
                {
                    return place;
                }
            }
        }

        throw new InvalidOperationException($"Nothing of {spot} can be reached with the mouse. {Describe()}");
    }

    private string Describe()
    {
        return $"The table says: {Table.Message} The buttons are: {string.Join(", ", Table.Page.Buttons.Select(button => button.Text))}. Pointed at: {Table.Pointed}.";
    }
}
