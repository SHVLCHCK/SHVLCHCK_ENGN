// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Shows water, weather, slime or jelly at the flat pond. It goes on without a jump while somebody drags a slider.</summary>
internal sealed class PondScene
{
    private const float SecondsBetweenJumps = 6f;
    private const float SecondsBetweenHops = 1.9f;
    private const float HopSpeed = 7f;
    private const float Gravity = 25f;
    private const float WidthOfJelly = 1.5f;
    private const float HeightOfJelly = 1.25f;
    private const float PebbleSpeed = 6f;
    private const float FarthestTurn = 9f;

    private readonly PondPlace place;
    private readonly PondEntry entry;
    private readonly PondFigure figure;
    private readonly Func<ArtStyle, EffectSideWater?> readUsualWater;
    private EffectFile file;
    private ArtStyle style;
    private EffectSideWater? water;
    private WaterLine line;
    private EffectFlatWeather? weather;
    private EffectSlime? slime;
    private EffectJelly? jelly;
    private Vector2 turned;
    private float secondsUntilJump;
    private float secondsUntilHop;
    private float jellyHeight;
    private float jellyHeightBefore;
    private float jellySpeed;

    /// <param name="place">What stands still.</param>
    /// <param name="readUsualWater">Gives the water of the pond for effects without one, or null when it is not in the library.</param>
    /// <param name="shown">The effect, with its controls used.</param>
    /// <param name="style">How it is drawn.</param>
    public PondScene(PondPlace place, Func<ArtStyle, EffectSideWater?> readUsualWater, EffectFile shown, ArtStyle style)
    {
        this.place = place;
        entry = place.Entry;
        this.readUsualWater = readUsualWater;
        file = shown;
        this.style = style;
        figure = new PondFigure(place);
        line = CreateLine();
        Create();
        Restart();
    }

    public WaterLine Line => line;

    public PondFigure Figure => figure;

    public EffectFlatWeather? Weather => weather;

    public EffectSlime? Slime => slime;

    public EffectJelly? Jelly => jelly;

    /// <summary>Whether a click changes something else than the pond.</summary>
    public PondTouch Touchable => slime is not null ? PondTouch.Slime : jelly is not null ? PondTouch.Jelly : PondTouch.Pond;

    /// <summary>The sound of thunder, in the steps in which one hears it.</summary>
    public ReadOnlySpan<EffectWish> Wishes => weather is null ? [] : weather.Wishes;

    /// <summary>How much of the place has to be seen, from top to bottom.</summary>
    public float ViewHeight => View.Height ?? 9f;

    /// <summary>Where the camera looks.</summary>
    public Vector2 Middle => new Vector2(View.X, View.Y) + turned;

    /// <summary>Splashes are what this water is for, so somebody jumps in again and again.</summary>
    private bool JumpsByItself => file.Water?.WaveHeight is not null || file.Spot == EffectSpot.UnderWater;

    private SpotEntry View => file switch
    {
        { Slime: not null } => entry.Views.Slime,
        { Jelly: not null } => entry.Views.Jelly,
        { Weather: not null } => entry.Views.Weather,
        { Spot: EffectSpot.UnderWater } => entry.Views.UnderWater,
        _ => entry.Views.Pond,
    };

    /// <summary>Uses changed numbers at once, and lets everything go on from where it is.</summary>
    public void Change(EffectFile shown, ArtStyle newStyle)
    {
        WaterLine lineBefore = line;
        EffectFlatWeather? weatherBefore = weather;
        EffectSlime? slimeBefore = slime;
        EffectJelly? jellyBefore = jelly;
        bool keepsWater = shown.Water is null && file.Water is null && newStyle == style;
        file = shown;
        style = newStyle;

        if (!keepsWater)
        {
            line = CreateLine();
            line.ContinueFrom(lineBefore);
        }

        Create();

        if (weather is not null && weatherBefore is not null)
        {
            weather.ContinueFrom(weatherBefore);
            weather.Settle();
        }

        if (slime is not null && slimeBefore is not null)
        {
            slime.ContinueFrom(slimeBefore);
        }

        if (jelly is not null && jellyBefore is not null)
        {
            jelly.Wobble.ContinueFrom(jellyBefore.Wobble);
        }
    }

    /// <summary>Begins again, with still water and nothing on the ground.</summary>
    public void Restart()
    {
        line = CreateLine();
        Create();
        figure.Restart();
        jellyHeight = 0f;
        jellyHeightBefore = 0f;
        jellySpeed = 0f;
        secondsUntilHop = 0.4f;
        secondsUntilJump = 0.1f;
    }

    /// <summary>Makes the ledges as white as the weather can.</summary>
    public void Settle()
    {
        weather?.Settle();
    }

    /// <summary>Goes on until it is a good picture of itself: right after a splash, or when jelly has just landed.</summary>
    /// <param name="step">Lets the whole stage go on by one step.</param>
    public void GoToGoodMoment(Action step)
    {
        const int MostSteps = 60 * 12;
        const int StepsUntilFlattest = 4;
        int steps = 0;

        while (steps < MostSteps && !IsGoodMoment(steps / 60f))
        {
            step();
            steps++;
        }

        for (int more = 0; jelly is not null && more < StepsUntilFlattest; more++)
        {
            step();
        }
    }

    /// <summary>Lets time go by. Do this before the player's step, which then shows lightning at once.</summary>
    public void Step(float seconds, Vector2 viewSize, EffectPlayer player, bool isCalm)
    {
        if (JumpsByItself && figure.IsStanding)
        {
            secondsUntilJump -= seconds;

            if (secondsUntilJump <= 0f)
            {
                secondsUntilJump = SecondsBetweenJumps - 3f;
                figure.JumpTo(-0.5f);
            }
        }

        if (seconds > 0f)
        {
            figure.Step(seconds, line);
        }

        if (weather is not null)
        {
            weather.IsCalm = isCalm;
            weather.Step(seconds, Middle, viewSize, player);
        }

        if (water is not null)
        {
            water.IsCalm = isCalm;
        }

        line.Step(seconds);
        slime?.Step(seconds);
        StepJelly(seconds);
    }

    /// <summary>Moves the camera, but not far away.</summary>
    public void Turn(Vector2 way)
    {
        turned = Vector2.Clamp(turned + way, new Vector2(-FarthestTurn, -FarthestTurn / 2f), new Vector2(FarthestTurn, FarthestTurn / 2f));
    }

    /// <summary>Touches what is at a spot: lets the figure jump into the water, throws in a pebble, or pushes the slime or the jelly.</summary>
    /// <returns>Whether something happened.</returns>
    public bool Touch(Vector2 spot)
    {
        if (slime is not null)
        {
            slime.Push(spot, reach: 1.6f, pushSpeed: 5f);
            return true;
        }

        if (jelly is not null)
        {
            Vector2 way = new Vector2(entry.Jelly.X, entry.Jelly.Y + (HeightOfJelly / 2f)) - spot;
            jelly.Wobble.Hit(way.LengthSquared() > 0.01f ? Vector2.Normalize(way) * 6f : new Vector2(6f, 0f));
            return true;
        }

        if (figure.JumpTo(spot.X))
        {
            return true;
        }

        line.Splash(spot.X, width: 0.4f, PebbleSpeed);
        return spot.X >= line.Left && spot.X <= line.Right;
    }

    /// <summary>Gives the light of the place in this weather.</summary>
    public Color FindLight(Color light)
    {
        return weather?.FindLight(light) ?? light;
    }

    public void Draw(Frame frame, Vector2 center, Vector2 size)
    {
        place.Draw(frame, center, size, line);
        figure.Draw(frame);
        slime?.Draw(frame, PondPlace.FigureLayer);
        DrawJelly(frame);

        if (water is not null)
        {
            water.Draw(frame, PondPlace.WaterLayer, entry.Water.Bottom);
        }

        weather?.Draw(frame);
    }

    private bool IsGoodMoment(float seconds)
    {
        const float SecondsOfSlime = 4f;
        const float SecondsOfWeather = 1.5f;

        return file switch
        {
            { Jelly: not null } => jelly!.Wobble.Stretch < -0.16f * MathF.Min(jelly.Wobble.Softness, 1f),
            { Slime: not null } => seconds >= SecondsOfSlime,
            _ when JumpsByItself => figure.IsInWater && line.DropCount > 0 && IsHighSplash(),
            _ => seconds >= SecondsOfWeather,
        };
    }

    /// <summary>Whether the drops of a splash are about as high as they get.</summary>
    private bool IsHighSplash()
    {
        const float DeepEnough = 1.5f;
        return figure.Position.Y < entry.Water.Height - DeepEnough;
    }

    private void StepJelly(float seconds)
    {
        if (jelly is null)
        {
            return;
        }

        jellyHeightBefore = jellyHeight;

        if (jellyHeight > 0f || jellySpeed > 0f)
        {
            jellySpeed -= Gravity * seconds;
            jellyHeight += jellySpeed * seconds;

            if (jellyHeight <= 0f)
            {
                jelly.Wobble.Land(-jellySpeed);
                jellyHeight = 0f;
                jellySpeed = 0f;
                secondsUntilHop = SecondsBetweenHops;
            }
        }
        else
        {
            secondsUntilHop -= seconds;

            if (secondsUntilHop <= 0f && seconds > 0f)
            {
                jellySpeed = HopSpeed;
                jelly.Wobble.Jump(HopSpeed);
            }
        }

        jelly.Step(seconds);
    }

    private void DrawJelly(Frame frame)
    {
        if (jelly is null)
        {
            return;
        }

        float up = float.Lerp(jellyHeightBefore, jellyHeight, frame.Blend);
        up = MathF.Round(up * entry.PixelsPerUnit) / entry.PixelsPerUnit;
        jelly.Draw(frame, new Sprite(place.Jelly)
        {
            Position = new Vector3(entry.Jelly.X, entry.Jelly.Y + up + (HeightOfJelly / 2f), 0f),
            Size = new Vector2(WidthOfJelly, HeightOfJelly),
            Layer = PondPlace.FigureLayer,
        });
    }

    private void Create()
    {
        weather = file.Weather is null ? null : new EffectFlatWeather(file, style);
        slime = file.Slime is null ? null : new EffectSlime(file, style) { Place = new Vector2(entry.Slime.X, entry.Slime.Y), Ceiling = entry.Slime.Height };
        jelly = file.Jelly is null ? null : new EffectJelly(file, style);

        if (weather is not null)
        {
            weather.Falling.SetLedges([.. place.Ledges]);
            weather.Falling.AddWater(line);
        }
    }

    /// <summary>Makes the pond of the effect, or the usual one.</summary>
    private WaterLine CreateLine()
    {
        const float Spacing = 0.0625f;
        water = file.Water is not null ? new EffectSideWater(file, style) : readUsualWater(style);
        PondWaterEntry pond = entry.Water;
        return water?.AddLine(pond.Left, pond.Right, pond.Height, Spacing) ?? new WaterLine(pond.Left, pond.Right, pond.Height, Spacing);
    }
}

/// <summary>What a click at the flat pond changes.</summary>
internal enum PondTouch
{
    Pond,
    Slime,
    Jelly,
}
