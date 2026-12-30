// 261230_code
// 261230_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CommonGround.Green;

/// <summary>The green: hundreds of rats who go around everything and make room for each other. It connects the rules to the player.</summary>
internal sealed class GreenCorner : ICorner
{
    private readonly CornerTools tools;
    private readonly LookFile look;
    private readonly GreenPicture picture;
    private readonly RandomNumbers pitches = new(seed: 1);
    private readonly Sound swing;
    private readonly Sound roll;
    private readonly Sound hit;
    private readonly Sound beaten;

    /// <summary>The line at the top and the numbers in it. It is written again only when one of them changes.</summary>
    private (int Count, int Beaten, string Text) shownCount = (-1, -1, string.Empty);

    public GreenCorner(CornerTools tools)
    {
        this.tools = tools;
        Field = new GreenField(tools.Data, tools.Random, tools.StepsPerSecond);
        look = tools.Data.Read(LookFile.FileName, LookFile.Format);
        picture = new GreenPicture(tools, Field, look);
        swing = Sound.Load(tools.Data, look.Sounds.Swing);
        roll = Sound.Load(tools.Data, look.Sounds.Roll);
        hit = Sound.Load(tools.Data, look.Sounds.Hit);
        beaten = Sound.Load(tools.Data, look.Sounds.Beaten);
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
            PlaySounds();
        }
    }

    public void Draw(Frame frame, float blend)
    {
        // While everybody stands still, there is nothing between the last two steps.
        picture.Draw(frame, Field.Fight.IsFrozen ? 1f : blend);
        tools.Help.Draw(frame, GetCountText(), isAtTop: true);
        tools.Help.Draw(frame, tools.Help.NameControls(look.HelpText), isAtTop: false);
    }

    public void ReportState(GameState state)
    {
        GameState green = state.AddGroup("green");
        green.Add("rats", Field.Rats.All.Length);
        green.Add("wantedRats", Field.WantedCount);
        green.Add("drivenOff", Field.BeatenCount);
        green.Add("heroine", Field.Heroine.Feet);
        green.Add("move", Field.Heroine.Move);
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

    /// <summary>Plays each sound at most once in a step. Twenty rats that are hit at once would only be too loud.</summary>
    private void PlaySounds()
    {
        bool wasHit = false;
        bool wasBeaten = false;

        foreach (FightEvent happened in Field.Fight.Events)
        {
            wasHit |= happened.Kind == FightEventKind.Hit;
            wasBeaten |= happened.Kind == FightEventKind.Beaten;

            if (happened.Kind == FightEventKind.MoveBegan)
            {
                Play(happened.Move == GreenField.Roll ? roll : swing);
            }
        }

        if (wasHit)
        {
            Play(hit);
        }

        if (wasBeaten)
        {
            Play(beaten);
        }
    }

    private void Play(Sound sound)
    {
        tools.Mixer.PlayEffect(sound, pitch: 1f + pitches.NextFloat(-look.Sounds.PitchRange, look.Sounds.PitchRange));
    }

    private string GetCountText()
    {
        (int count, int beatenCount) = (Field.Rats.All.Length, Field.BeatenCount);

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
