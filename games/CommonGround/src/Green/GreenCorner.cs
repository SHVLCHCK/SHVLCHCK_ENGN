// 261230_code
// 261230_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CommonGround.Green;

/// <summary>The green: rats, boars and toads who warn before they attack. It connects the rules to the player.</summary>
internal sealed class GreenCorner : ICorner
{
    private readonly CornerTools tools;
    private readonly LookFile look;
    private readonly GreenPicture picture;
    private readonly FightSounds sounds;

    /// <summary>The line at the top and the numbers in it. It is written again only when one of them changes.</summary>
    private (int Count, int Beaten, string Text) shownCount = (-1, -1, string.Empty);

    public GreenCorner(CornerTools tools)
    {
        this.tools = tools;
        Field = new GreenField(tools.Data, tools.Random, tools.StepsPerSecond);
        look = tools.Data.Read(LookFile.FileName, LookFile.Format);
        picture = new GreenPicture(tools, Field, look);
        sounds = new FightSounds(tools, look.Sounds);
    }

    public GreenField Field { get; }

    public void Step(InputState input)
    {
        GreenWish wish = new(
            ReadWay(input),
            input.WasPressed("swing"),
            input.WasPressed("roll"),
            (input.WasPressed("more") ? 1 : 0) - (input.WasPressed("fewer") ? 1 : 0));

        if (Field.Step(wish))
        {
            picture.Step(input.ScreenSize);
            sounds.Play(Field.Fight, Field.Heroine);
        }
    }

    public void Draw(Frame frame, float blend)
    {
        // While everybody stands still, there is nothing between the last two steps.
        picture.Draw(frame, Field.Fight.IsFrozen ? 1f : blend);
        tools.Help.Draw(frame, Field.IsOver ? tools.Help.NameControls(look.OverText) : GetCountText(), isAtTop: true);
        tools.Help.Draw(frame, tools.Help.NameControls(look.HelpText), isAtTop: false);
    }

    public void ReportState(GameState state)
    {
        GameState green = state.AddGroup("green");
        green.Add("rats", Field.RatCount);
        green.Add("wantedRats", Field.WantedCount);
        green.Add("drivenOff", Field.BeatenCount);
        green.Add("isOver", Field.IsOver);
        green.Add("isAnyoneAfterHeroine", Field.Enemies.IsAnyoneAfterGoal);
        Field.Fight.ReportState(green.AddGroup("fight"));
    }

    public void Dispose()
    {
        picture.Dispose();
    }

    private static Vector2 ReadWay(InputState input)
    {
        Vector2 way = new(
            input.GetStrength("move-right") - input.GetStrength("move-left"),
            input.GetStrength("move-up") - input.GetStrength("move-down"));
        return way.Length() > 1f ? Vector2.Normalize(way) : way;
    }

    private string GetCountText()
    {
        (int count, int beatenCount) = (Field.RatCount, Field.BeatenCount);

        if (shownCount.Count != count || shownCount.Beaten != beatenCount)
        {
            string text = look.CountText
                .Replace("{count}", count.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
                .Replace("{beaten}", beatenCount.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
            shownCount = (count, beatenCount, text);
        }

        return shownCount.Text;
    }
}
