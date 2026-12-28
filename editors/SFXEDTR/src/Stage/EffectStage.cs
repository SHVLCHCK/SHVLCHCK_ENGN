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

    /// <summary>How much more than an effect is seen of a flat world, for its height.</summary>
    private const float RoomAround = 1.4f;

    /// <summary>How far above the lower edge of a flat wall the ground is, for the height of the view.</summary>
    private const float GroundShare = 0.14f;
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
    private PlayingEffect playing;

    /// <summary>Where somebody moved the effect, or null while it is where the backdrop wants it.</summary>
    private Vector3? movedPlace;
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

    /// <summary>Whether the effect has a lamp that shines in front of this backdrop, and can be moved.</summary>
    public bool CanMoveLamp => HasLamp && effect is not null;

    /// <summary>Whether the lamp can be raised too. A flat world has no height for it.</summary>
    public bool CanRaiseLamp => CanMoveLamp && Space is not null;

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
        BackdropKind.Street => backdrops.File.Street,
        BackdropKind.Stage => backdrops.File.Stage,
        BackdropKind.Night => backdrops.File.Night,
        _ => null,
    };

    private EffectSpot Spot => file?.Spot ?? EffectSpot.Air;

    /// <summary>How much of a flat world has to be seen for this effect.</summary>
    private float FittingViewHeight => file?.Height is float height ? height * RoomAround : ViewHeight;

    private Vector3 Place => movedPlace ?? FindUsualPlace();

    /// <summary>Gives the backdrops in front of which an effect can be seen, with the best one first.</summary>
    public static IReadOnlyList<BackdropKind> FindBackdrops(EffectFile file)
    {
        // Nobody sees a plain wall bend.
        IEnumerable<BackdropKind> walls = Bends(file) ? [] : [BackdropKind.Dark, BackdropKind.Bright];
        IEnumerable<BackdropKind> flat = file.Views.Contains(EffectWorld.Flat) ? [.. walls, BackdropKind.Place] : [];
        IEnumerable<BackdropKind> deep = file.Views.Contains(EffectWorld.Space)
            ? [BackdropKind.Floor, BackdropKind.Workshop, BackdropKind.LowSun, BackdropKind.ToyWorld, BackdropKind.Street, BackdropKind.Stage,
                BackdropKind.Night]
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
            { Theme: EffectTheme.FireAndBlasts } when file.Views.Contains(EffectWorld.Space) && (file.Spot is not null || HasLampPart(file)) =>
                HasLampPart(file) ? BackdropKind.Night : file.Spot == EffectSpot.Chimney ? BackdropKind.LowSun : BackdropKind.ToyWorld,
            _ when Bends(file) => BackdropKind.Place,
            _ when CountCones(file) > 1 => BackdropKind.Stage,
            _ when HasLampOnlyInSpace(file) => BackdropKind.Street,
            _ => BackdropKind.Dark,
        };
    }

    private static int CountCones(EffectFile file)
    {
        return file.Parts?.Count(part => part is LampPart { ConeDegrees: not null }) ?? 0;
    }

    private static bool HasLampOnlyInSpace(EffectFile file)
    {
        return !file.Views.Contains(EffectWorld.Flat) && HasLampPart(file);
    }

    private static bool HasLampPart(EffectFile file)
    {
        return file.Parts?.Any(part => part is LampPart) ?? false;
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
            playing = Player.Start(effect, Place, Chance);
        }
    }

    /// <summary>Puts the effect back to where the backdrop wants it.</summary>
    public void PutBack()
    {
        movedPlace = null;
        playing.MoveTo(Place);
    }

    /// <summary>Whether the camera of a place with depth stands still.</summary>
    public bool IsCameraHeld
    {
        get => spaceView.IsCameraHeld;
        set => spaceView.IsCameraHeld = value;
    }

    /// <summary>Finds the lamp of the effect in the view. When there are several, it is the middle of them.</summary>
    /// <param name="view">The size of the view.</param>
    /// <param name="isOnGround">Whether to find the spot on the ground below it instead.</param>
    /// <returns>The place in pixels, or null when it is behind the camera.</returns>
    public Vector2? FindLampInView(ScreenSize view, bool isOnGround = false)
    {
        Vector3 lamp = Place + FindLampOffset();

        if (Space is null)
        {
            return AimFlatCamera(view).WorldToScreen(Backdrop == BackdropKind.Place ? new Vector3(lamp.X, lamp.Z + lamp.Y, 0f) : lamp, view);
        }

        return AimSpaceCamera().WorldToScreen(isOnGround ? lamp with { Y = 0f } : lamp, view);
    }

    /// <summary>Moves the effect so that its lamp is above a spot of the ground, or at a spot of a flat world.</summary>
    /// <param name="spot">The spot in the view, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    public void MoveLampTo(Vector2 spot, ScreenSize view)
    {
        Vector3 offset = FindLampOffset();

        if (Space is not null)
        {
            if (AimSpaceCamera().ScreenToGround(spot, view) is Vector3 ground)
            {
                MoveTo(new Vector3(ground.X - offset.X, Place.Y, ground.Z - offset.Z));
            }

            return;
        }

        if (AimFlatCamera(view).ScreenToWorld(spot, view) is Vector3 point)
        {
            Vector3 wanted = point - offset;
            MoveTo(Backdrop == BackdropKind.Place
                ? ParticleCloud.GetPlace(new Vector2(wanted.X, wanted.Y - Place.Y), Place.Y)
                : wanted);
        }
    }

    /// <summary>Moves the effect along the axes of its world.</summary>
    public void MoveLampBy(Vector3 way)
    {
        MoveTo(Place + (Backdrop == BackdropKind.Place ? new Vector3(way.X, 0f, way.Y - way.Z) : Space is null ? new Vector3(way.X, way.Y - way.Z, 0f) : way));
    }

    /// <summary>Raises the lamp in a place with depth, or lowers it.</summary>
    /// <param name="pixels">How far up in the view.</param>
    /// <param name="view">The size of the view.</param>
    public void RaiseLamp(float pixels, ScreenSize view)
    {
        Vector3 lamp = Place + FindLampOffset();
        Camera camera = AimSpaceCamera();

        if (Space is not null && camera.WorldToScreen(lamp, view) is Vector2 here
            && camera.WorldToScreen(lamp + Vector3.UnitY, view) is Vector2 above && here.Y - above.Y > 1f)
        {
            MoveTo(Place + new Vector3(0f, pixels / (here.Y - above.Y), 0f));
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
        if (backdrop != Backdrop)
        {
            movedPlace = null;
        }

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

        Vector2 view = new(FittingViewHeight * 1.6f, FittingViewHeight);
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

    /// <summary>Keeps the effect near the middle, so that nobody loses it, and its lamp above the ground.</summary>
    private void MoveTo(Vector3 place)
    {
        const float LowestLamp = 0.1f;
        const float HighestLamp = 12f;
        float farthest = backdrops.File.FarthestMove;
        Vector3 usual = FindUsualPlace();
        Vector3 distance = Vector3.Clamp(place - usual, new Vector3(-farthest), new Vector3(farthest));
        Vector3 moved = usual + distance;

        if (Space is not null)
        {
            float offset = FindLampOffset().Y;
            moved.Y = Math.Clamp(place.Y + offset, LowestLamp, HighestLamp) - offset;
        }

        movedPlace = moved;
        playing.MoveTo(moved);
    }

    private Vector3 FindLampOffset()
    {
        Vector3 sum = Vector3.Zero;
        int count = 0;

        foreach (EffectPart part in file?.Parts ?? [])
        {
            if (part is LampPart)
            {
                sum += new Vector3(part.Right ?? 0f, part.Up ?? 0f, 0f);
                count++;
            }
        }

        return count == 0 ? Vector3.Zero : sum / count * (file!.Size ?? 1f);
    }

    private Camera AimFlatCamera(ScreenSize view)
    {
        flatCamera.ViewHeight = FindViewHeight(view);
        flatCamera.Target = FindFlatMiddle();
        return flatCamera;
    }

    private Camera AimSpaceCamera(float blend = 1f)
    {
        if (Space is SpaceEntry space)
        {
            (float, float)? seen = file?.Height is float height ? (FindBottom(height), height) : null;
            spaceView.Aim(Backdrop == BackdropKind.CloseUp ? backdrops.File.CloseUp : space.Camera, blend, seen);
        }

        return spaceView.Camera;
    }

    private Vector3 FindUsualPlace()
    {
        SpotEntry place = backdrops.File.Place.Effect;
        PropsEntry props = backdrops.File.Props;

        // Something in the air has a height for each place. Everything else is as high above the ground as what it stands on.
        (Vector2 aside, float? height) = Spot switch
        {
            EffectSpot.Ground or EffectSpot.House => (Vector2.Zero, 0f),
            EffectSpot.Post => (Vector2.Zero, props.Post.Height),
            EffectSpot.Chimney => (new Vector2(props.Chimney.X, props.Chimney.Z), (props.Chimney.Bottom ?? 0f) + props.Chimney.Height),
            _ => (Vector2.Zero, (float?)null),
        };

        if (Backdrop == BackdropKind.Place)
        {
            return ParticleCloud.GetPlace(new Vector2(place.X + aside.X, place.Y), height ?? place.Height ?? 0f);
        }

        return Space is SpaceEntry space
            ? new Vector3(aside.X, height ?? MathF.Max(space.EffectHeight, (file?.Height ?? 0f) / 2f), aside.Y)
            : new Vector3(aside.X, height is float above ? FlatGround + above : backdrops.File.EffectHeight, 0f);
    }

    /// <summary>Something in the air reaches as far down as up. Everything else begins at its place.</summary>
    private float FindBottom(float height)
    {
        return FindUsualPlace().Y - (Spot == EffectSpot.Air ? height / 2f : 0f);
    }

    /// <summary>Where the camera of a flat world looks. For an effect with a height, that is its middle.</summary>
    private Vector3 FindFlatMiddle()
    {
        if (file?.Height is not float height || Backdrop is not (BackdropKind.Place or BackdropKind.Dark or BackdropKind.Bright))
        {
            return Vector3.Zero;
        }

        const float Middle = 0.46f;
        Vector3 place = FindUsualPlace();
        float pixelsPerUnit = backdrops.File.Place.PixelsPerUnit;
        float up = (Backdrop == BackdropKind.Place ? place.Y + place.Z : place.Y) + (height * (Spot == EffectSpot.Air ? 0f : Middle));

        // The camera stays at whole pixels of the art.
        return new Vector3(MathF.Round(place.X * pixelsPerUnit), MathF.Round(up * pixelsPerUnit), 0f) / pixelsPerUnit;
    }

    /// <summary>Where the ground is on a flat wall, which has none of its own.</summary>
    private float FlatGround => FittingViewHeight * (GroundShare - 0.5f) - (Spot is EffectSpot.Post ? backdrops.File.Props.Post.Height * 0.7f : 0f);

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
        frame.UseCamera(AimFlatCamera(frame.ScreenSize));
        frame.UseEffects(world);
        frame.ShakeView(shake.GetOffset(frame.Blend));
        brightLight?.Use(frame);

        if (Backdrop == BackdropKind.Place)
        {
            backdrops.DrawPlace(frame);
            backdrops.DrawFlatProps(frame, Spot, new Vector2(backdrops.File.Place.Effect.X, backdrops.File.Place.Effect.Y));
            DrawLampOfPlace(frame);
        }
        else
        {
            backdrops.DrawWall(frame, Backdrop == BackdropKind.Dark ? backdrops.File.Dark : backdrops.File.Bright, isLit: HasLamp);
            backdrops.DrawFlatProps(frame, Spot, new Vector2(0f, FlatGround));
        }

        Player.Draw(frame, frame.Blend);
    }

    /// <summary>Pixel art looks right only when each of its pixels covers the same whole number of pixels of the screen.</summary>
    private float FindViewHeight(ScreenSize size)
    {
        float wanted = FittingViewHeight;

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
        frame.UseCamera(AimSpaceCamera(frame.Blend));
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
        backdrops.DrawSpace(frame, space, isBlurred: blur is not null, hasLamps: !((space.LampsMakeRoom ?? false) && CountCones(file!) > 0));
        backdrops.DrawSolidProps(frame, Spot);
        Player.Draw(frame, frame.Blend);
    }
}
