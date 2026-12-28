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
    private const int StepsPerSecond = 60;
    private const float StepSeconds = 1f / StepsPerSecond;

    /// <summary>After a change, an effect without an end is played for so long before it is shown. By then it looks as it always does.</summary>
    private const float MostSecondsToCatchUp = 8f;

    /// <summary>How long the focus of a blur rests before it moves again.</summary>
    private const float SecondsBetweenFocusMoves = 1.5f;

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
    private readonly EffectPlayer spacePlayer;
    private readonly ViewShake shake = new();
    private readonly ViewFlash flash = new();
    private readonly WorldEffects world = new();
    private readonly Camera flatCamera = new();
    private readonly SpaceView spaceView = new();
    private readonly BrightLight usualBrightLight = new();
    private EffectFile? file;
    private Effect? effect;
    private EffectMood? mood;
    private EffectSky? sky;
    private EffectBrightLight? brightLight;
    private EffectBlur? blur;
    private float seconds;
    private float pause;
    private float stepsForEyes;

    public EffectStage(Backdrops backdrops, GraphicsDevice graphics)
    {
        this.backdrops = backdrops;
        ViewHeight = backdrops.File.ViewHeight;
        flatPlayer = new EffectPlayer(graphics, ParticleView.Flat, MostThings);
        placePlayer = new EffectPlayer(graphics, ParticleView.FromAbove, MostThings);
        spacePlayer = new EffectPlayer(graphics, ParticleView.Space, MostThings);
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

    /// <summary>Whether something plays. The other families are only there.</summary>
    public bool CanPlay => effect is not null;

    private bool HasLamp { get; set; }

    /// <summary>What the effect wished for in the last step, for sounds.</summary>
    public ReadOnlySpan<EffectWish> Wishes => Player.Wishes;

    private EffectPlayer Player => Backdrop switch
    {
        BackdropKind.Place => placePlayer,
        BackdropKind.Dark or BackdropKind.Bright => flatPlayer,
        _ => spacePlayer,
    };

    /// <summary>The place with depth that is seen, or null for a flat backdrop.</summary>
    private SpaceEntry? Space => Backdrop switch
    {
        BackdropKind.Floor => backdrops.File.Floor,
        BackdropKind.Workshop => backdrops.File.Workshop,
        BackdropKind.LowSun => backdrops.File.LowSun,
        BackdropKind.ToyWorld or BackdropKind.CloseUp => backdrops.File.ToyWorld,
        _ => null,
    };

    /// <summary>Gives the backdrops in front of which an effect can be seen, with the best one first.</summary>
    public static IReadOnlyList<BackdropKind> FindBackdrops(EffectFile file)
    {
        // Nobody sees a plain wall bend.
        IEnumerable<BackdropKind> walls = Bends(file) ? [] : [BackdropKind.Dark, BackdropKind.Bright];
        IEnumerable<BackdropKind> flat = file.Views.Contains(EffectWorld.Flat) ? [.. walls, BackdropKind.Place] : [];
        IEnumerable<BackdropKind> deep = file.Views.Contains(EffectWorld.Space)
            ? [BackdropKind.Floor, BackdropKind.Workshop, BackdropKind.LowSun, BackdropKind.ToyWorld]
            : [];

        // The figure is so near that an effect in the middle would be hidden or behind the camera.
        IEnumerable<BackdropKind> near = file.Blur is null ? [] : [BackdropKind.CloseUp];
        BackdropKind best = FindBestBackdrop(file);
        BackdropKind[] fitting = [.. flat, .. deep, .. near];
        return [.. fitting.Where(kind => kind == best), .. fitting.Where(kind => kind != best)];
    }

    private static BackdropKind FindBestBackdrop(EffectFile file)
    {
        const float LongestCloseUp = 8f;

        return file switch
        {
            { Blur.SharpUntil: < LongestCloseUp } => BackdropKind.CloseUp,
            { Blur: not null } => BackdropKind.ToyWorld,
            { BrightLight.SunBrightness: > 0f } => BackdropKind.LowSun,
            { BrightLight: not null } => BackdropKind.Workshop,
            { Mood: not null } or { Style: ArtStyleName.PixelArt } => BackdropKind.Place,
            _ when Bends(file) => BackdropKind.Place,
            _ => BackdropKind.Dark,
        };
    }

    private static bool Bends(EffectFile file)
    {
        return file.Parts?.Any(part => part is BendPart) ?? false;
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

        if (effect is null)
        {
            return;
        }

        if (effect.Seconds is not float length)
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
        brightLight?.BrightLight.Eyes?.AdaptAtOnce();
        blur?.FocusAtOnce(blur.SharpUntil);

        foreach (EffectPlayer player in (ReadOnlySpan<EffectPlayer>)[flatPlayer, placePlayer, spacePlayer])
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
        spaceView.Step(StepSeconds * speed);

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

        if (Space is SpaceEntry space)
        {
            DrawSpace(frame, space);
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
        brightLight = adjusted.BrightLight is null ? null : new EffectBrightLight(adjusted, StepsPerSecond);
        blur = adjusted.Blur is null ? null : new EffectBlur(adjusted);
    }

    /// <summary>The pixels of an effect are as large as those of the place.</summary>
    private ArtStyle GetPlaceStyle(ArtStyle style)
    {
        return style with { PixelsPerUnit = backdrops.File.Place.PixelsPerUnit };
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
        StepSurroundings(stepSeconds);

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

    private void StepSurroundings(float stepSeconds)
    {
        // Eyes only know whole steps, so in slow motion some steps pass without one.
        stepsForEyes += stepSeconds * StepsPerSecond;

        if (stepsForEyes >= 1f)
        {
            stepsForEyes -= 1f;
            brightLight?.Step();
        }

        if (blur is not null)
        {
            blur.Step(stepSeconds);
            MoveFocus(blur, stepSeconds);
        }
    }

    /// <summary>Lets the focus go back and forth, when the effect has two places for it.</summary>
    private void MoveFocus(EffectBlur blur, float stepSeconds)
    {
        float round = (file!.Blur!.MoveSeconds ?? 1f) + SecondsBetweenFocusMoves;
        float before = MathF.Floor(((seconds - stepSeconds) / round) + 0.5f);
        float now = MathF.Floor((seconds / round) + 0.5f);

        if (blur.MovesTo is float other && now > before)
        {
            blur.FocusOn(now % 2f == 1f ? other : blur.SharpUntil);
        }
    }

    private Vector3 FindPlace()
    {
        SpotEntry place = backdrops.File.Place.Effect;

        return Backdrop switch
        {
            BackdropKind.Place => ParticleCloud.GetPlace(new Vector2(place.X, place.Y), place.Height ?? 0f),
            _ => new Vector3(0f, Space?.EffectHeight ?? backdrops.File.EffectHeight, 0f),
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
        brightLight?.Use(frame);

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

    private void DrawSpace(Frame frame, SpaceEntry space)
    {
        frame.Clear(space.Background);
        spaceView.UseCamera(frame, Backdrop == BackdropKind.CloseUp ? backdrops.File.CloseUp : space.Camera);
        frame.UseEffects(world);
        frame.ShakeView(shake.GetOffset(frame.Blend));

        if (sky is null)
        {
            spaceView.UseLight(frame, space, getsDark: brightLight?.BrightLight.Eyes is not null);
        }
        else
        {
            sky.Use(frame);
        }

        if (brightLight is not null)
        {
            brightLight.Use(frame);
        }
        else if (space.HasBrightLight ?? false)
        {
            frame.UseBrightLight(usualBrightLight);
        }

        blur?.Use(frame);
        backdrops.DrawSpace(frame, space);
        Player.Draw(frame, frame.Blend);
    }
}
