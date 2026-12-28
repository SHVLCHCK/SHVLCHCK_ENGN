// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Plays one effect in front of a backdrop, and draws both into a picture of any size.</summary>
internal sealed class EffectStage
{
    private const float StepSeconds = 1f / 60f;

    /// <summary>After a change, an effect without an end is played for so long before it is shown. By then it looks as it always does.</summary>
    private const float MostSecondsToCatchUp = 8f;

    /// <summary>When an effect without an end is a good picture of itself.</summary>
    private const float StillSecondsWithoutEnd = 5f;

    /// <summary>
    /// An effect with an end is a good picture of itself as soon as it paints this part of the most that it ever paints. Later it already
    /// fades.
    /// </summary>
    private const float StillPart = 0.6f;

    /// <summary>What begins all at once needs a moment until it has flown apart. A very short effect is shown at half its time.</summary>
    private const float LeastSecondsToStill = 0.15f;

    private const float SecondsBetweenRepeats = 0.5f;
    private const int MostThings = 6000;

    private readonly Backdrops backdrops;
    private readonly EffectPlayer flatPlayer;
    private readonly EffectPlayer placePlayer;
    private readonly EffectPlayer floorPlayer;
    private readonly ViewShake shake = new();
    private readonly ViewFlash flash = new();
    private readonly WorldEffects world = new();
    private readonly Camera flatCamera = new();
    private readonly Camera floorCamera = new() { View = CameraView.Perspective };
    private readonly Light floorLight = new() { Direction = new Vector3(-0.5f, -1f, -0.4f), Strength = 0.75f, AmbientStrength = 0.45f };
    private EffectFile? file;
    private Effect? effect;
    private EffectMood? mood;
    private EffectSky? sky;
    private float seconds;
    private float previousTurn;
    private float turn;
    private float pause;

    public EffectStage(Backdrops backdrops, GraphicsDevice graphics)
    {
        this.backdrops = backdrops;
        ViewHeight = backdrops.File.ViewHeight;
        flatPlayer = new EffectPlayer(graphics, ParticleView.Flat, MostThings);
        placePlayer = new EffectPlayer(graphics, ParticleView.FromAbove, MostThings);
        floorPlayer = new EffectPlayer(graphics, ParticleView.Space, MostThings);
    }

    public BackdropKind Backdrop { get; private set; }

    /// <summary>How long the effect has played since it began.</summary>
    public float Seconds => seconds;

    /// <summary>How much of a flat world is seen from top to bottom, in units.</summary>
    public float ViewHeight { get; init; }

    /// <summary>The number for chance. The same one shows the same effect.</summary>
    public int Chance { get; private set; } = 1;

    public bool IsRepeated { get; set; } = true;

    /// <summary>Whether each repeat takes another number for chance.</summary>
    public bool ChangesChance { get; set; }

    public bool IsCalm { get; set; }

    public int ThingCount => Player.ThingCount;

    public int MostThingsSoFar { get; private set; }

    /// <summary>The most that was painted at once so far. 1 is as much as the whole view once.</summary>
    public float MostPaintedSoFar { get; private set; }

    /// <summary>Whether something plays. A mood or a sky only is there.</summary>
    public bool CanPlay => effect is not null;

    private bool HasLamp { get; set; }

    /// <summary>What the effect wished for in the last step, for sounds.</summary>
    public ReadOnlySpan<EffectWish> Wishes => Player.Wishes;

    private EffectPlayer Player => Backdrop switch
    {
        BackdropKind.Place => placePlayer,
        BackdropKind.Floor => floorPlayer,
        _ => flatPlayer,
    };

    /// <summary>Gives the backdrops in front of which an effect can be seen, with the best one first.</summary>
    public static IReadOnlyList<BackdropKind> FindBackdrops(EffectFile file)
    {
        if (!file.Views.Contains(EffectWorld.Flat))
        {
            return [BackdropKind.Floor];
        }

        BackdropKind[] flat = file.Mood is not null || file.Style == ArtStyleName.PixelArt
            ? [BackdropKind.Place, BackdropKind.Dark, BackdropKind.Bright]
            : [BackdropKind.Dark, BackdropKind.Bright, BackdropKind.Place];
        return file.Views.Contains(EffectWorld.Space) ? [.. flat, BackdropKind.Floor] : flat;
    }

    /// <summary>Shows an effect from its beginning.</summary>
    /// <param name="adjusted">The effect in the style, with its controls used.</param>
    /// <param name="style">The style.</param>
    /// <param name="backdrop">What is behind it.</param>
    /// <param name="chance">The number for chance, or null to keep the last one.</param>
    public void Show(EffectFile adjusted, ArtStyle style, BackdropKind backdrop, int? chance = null)
    {
        Chance = chance ?? Chance;
        SetUp(adjusted, style, backdrop);
        Restart();
    }

    /// <summary>Shows a changed effect at the same moment, so that a slider shows what it does while it is dragged.</summary>
    public void ShowChange(EffectFile adjusted, ArtStyle style, BackdropKind backdrop)
    {
        float reached = seconds;
        SetUp(adjusted, style, backdrop);
        Restart();
        CatchUp(MathF.Min(reached, MostSecondsToCatchUp));
    }

    /// <summary>Goes to the moment that shows best what the effect is.</summary>
    public void GoToStill()
    {
        Restart();

        if (effect?.Seconds is not float length)
        {
            CatchUp(StillSecondsWithoutEnd);
            return;
        }

        CatchUp(MathF.Min(length, MostSecondsToCatchUp));
        float wantedArea = MostPaintedSoFar * StillPart;
        Restart();

        float leastSeconds = MathF.Min(LeastSecondsToStill, length / 2f);

        while (MostPaintedSoFar < wantedArea || seconds < leastSeconds)
        {
            StepEffect(StepSeconds);
        }
    }

    /// <summary>Plays it again from the beginning.</summary>
    public void Restart()
    {
        seconds = 0f;
        pause = 0f;
        MostThingsSoFar = 0;
        MostPaintedSoFar = 0f;
        shake.Stop();

        foreach (EffectPlayer player in (ReadOnlySpan<EffectPlayer>)[flatPlayer, placePlayer, floorPlayer])
        {
            player.Clear();
        }

        if (effect is not null)
        {
            Player.Start(effect, FindPlace(), Chance);
        }
    }

    /// <summary>Plays it with another number for chance.</summary>
    public void RestartWithNewChance()
    {
        Chance = (Chance % 9999) + 1;
        Restart();
    }

    /// <summary>Goes on.</summary>
    /// <param name="speed">1 for the usual speed, less for slow motion and 0 for standing still.</param>
    public void Step(float speed)
    {
        StepEffect(StepSeconds * speed);
        previousTurn = turn;
        turn += float.DegreesToRadians(backdrops.File.Floor.TurnDegreesPerSecond) * StepSeconds * speed;

        if (speed > 0f && effect is not null && Player.EffectCount == 0 && IsRepeated)
        {
            pause += StepSeconds * speed;

            if (pause >= SecondsBetweenRepeats)
            {
                Repeat();
            }
        }
    }

    /// <summary>Draws the effect in front of its backdrop.</summary>
    public void Draw(Frame frame)
    {
        if (file is null)
        {
            return;
        }

        UseMood(frame.Blend);

        if (Backdrop == BackdropKind.Floor)
        {
            DrawOnFloor(frame);
        }
        else
        {
            DrawFlat(frame);
        }
    }

    private void SetUp(EffectFile adjusted, ArtStyle style, BackdropKind backdrop)
    {
        file = adjusted;
        Backdrop = backdrop;
        HasLamp = adjusted.Parts?.Any(part => part is LampPart) ?? false;
        ArtStyle fitting = style.Name == ArtStyleName.PixelArt && backdrop == BackdropKind.Place
            ? GetPlaceStyle(style)
            : style;
        effect = adjusted.Parts is null ? null : new Effect(adjusted, fitting);
        mood = adjusted.Mood is null ? null : new EffectMood(adjusted);
        sky = adjusted.Sky is null ? null : new EffectSky(adjusted);
    }

    private ArtStyle? placeStyle;

    /// <summary>The pixels of an effect are as large as those of the place. It is kept, because each style has pictures of its own.</summary>
    private ArtStyle GetPlaceStyle(ArtStyle style)
    {
        return placeStyle ??= style with { PixelsPerUnit = backdrops.File.Place.PixelsPerUnit };
    }

    private void Repeat()
    {
        if (ChangesChance)
        {
            RestartWithNewChance();
        }
        else
        {
            Restart();
        }
    }

    private void CatchUp(float wantedSeconds)
    {
        while (seconds < wantedSeconds)
        {
            StepEffect(StepSeconds);
        }
    }

    private void StepEffect(float stepSeconds)
    {
        seconds += stepSeconds;
        Player.IsCalm = IsCalm;
        Player.Step(stepSeconds);
        shake.Step(stepSeconds);
        flash.Step(stepSeconds);

        foreach (ref readonly EffectWish wish in Player.Wishes)
        {
            if (wish.Kind == EffectWishKind.Shake)
            {
                shake.Begin(wish.Strength, wish.Seconds);
            }
            else if (wish.Kind == EffectWishKind.Flash)
            {
                flash.Begin(wish);
            }
        }

        Vector2 view = new(ViewHeight * 1.6f, ViewHeight);
        MostThingsSoFar = Math.Max(MostThingsSoFar, Player.ThingCount);
        MostPaintedSoFar = MathF.Max(MostPaintedSoFar, Player.MeasurePaintedArea() / (view.X * view.Y));
    }

    private Vector3 FindPlace()
    {
        SpotEntry place = backdrops.File.Place.Effect;

        return Backdrop switch
        {
            BackdropKind.Place => ParticleCloud.GetPlace(new Vector2(place.X, place.Y), place.Height ?? 0f),
            BackdropKind.Floor => new Vector3(0f, backdrops.File.Floor.EffectHeight, 0f),
            _ => new Vector3(0f, backdrops.File.EffectHeight, 0f),
        };
    }

    private void UseMood(float blend)
    {
        world.LightColor = FindLight();
        world.Mood = ColorMood.None;
        world.DarkCorners = 0f;
        world.Flash = flash.GetColor(blend);
        mood?.Apply(world);
    }

    private Color FindLight()
    {
        return Backdrop switch
        {
            BackdropKind.Dark when HasLamp => backdrops.File.Dark.Light,
            BackdropKind.Bright => backdrops.File.Bright.Light,
            BackdropKind.Place when HasLamp => backdrops.File.Place.DuskLight,
            _ => Color.White,
        };
    }

    private void DrawFlat(Frame frame)
    {
        frame.Clear(Color.Black);
        flatCamera.ViewHeight = FindViewHeight(frame.ScreenSize);
        frame.UseCamera(flatCamera);
        frame.UseEffects(world);
        frame.ShakeView(shake.GetOffset(frame.Blend));

        if (Backdrop == BackdropKind.Place)
        {
            backdrops.DrawPlace(frame);
            DrawLampOfPlace(frame);
        }
        else
        {
            backdrops.DrawWall(frame, Backdrop == BackdropKind.Dark ? backdrops.File.Dark : backdrops.File.Bright, isLit: HasLamp);
        }

        Player.Draw(frame, frame.Blend);
    }

    /// <summary>Pixel art looks right only when each of its pixels covers the same whole number of pixels of the screen.</summary>
    private float FindViewHeight(ScreenSize size)
    {
        float wanted = ViewHeight;

        if (Backdrop != BackdropKind.Place)
        {
            return wanted;
        }

        float pixelsPerUnit = backdrops.File.Place.PixelsPerUnit;
        float scale = MathF.Round(size.Height / (wanted * pixelsPerUnit));
        return scale < 1f ? wanted : size.Height / (scale * pixelsPerUnit);
    }

    private void DrawLampOfPlace(Frame frame)
    {
        if (mood is null)
        {
            return;
        }

        LampEntry lamp = backdrops.File.Place.Lamp;
        frame.Draw(new Lamp(lamp.Reach)
        {
            Position = new Vector3(lamp.X, lamp.Y, 0f),
            Color = lamp.Color,
            Strength = lamp.Strength * (1f - GetBrightness(world.LightColor)),
        });
    }

    /// <summary>By day, nobody needs a lamp.</summary>
    private static float GetBrightness(Color color)
    {
        return MathF.Max(color.Red, MathF.Max(color.Green, color.Blue));
    }

    private void DrawOnFloor(Frame frame)
    {
        FloorEntry floor = backdrops.File.Floor;
        (float sine, float cosine) = MathF.SinCos(float.Lerp(previousTurn, turn, frame.Blend));
        floorCamera.LookFrom(
            new Vector3(sine * floor.CameraDistance, floor.CameraHeight, cosine * floor.CameraDistance),
            new Vector3(0f, floor.TargetHeight, 0f));
        frame.Clear(floor.Background);
        frame.UseCamera(floorCamera);
        frame.UseEffects(world);
        frame.ShakeView(shake.GetOffset(frame.Blend));

        if (sky is null)
        {
            frame.UseLight(floorLight);
        }
        else
        {
            sky.Use(frame);
        }

        backdrops.DrawFloor(frame);
        Player.Draw(frame, frame.Blend);
    }
}
