// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.SoundMaking;
using Shvlchck.Particles;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The points of an effect that somebody can move in the view.</summary>
internal enum StagePoint
{
    /// <summary>Where it starts. When it has lamps, this is the middle of them.</summary>
    Place,

    /// <summary>Where it flies or shines to.</summary>
    Second,
}

/// <summary>From where somebody hears a place.</summary>
/// <param name="Position">Where the head is.</param>
/// <param name="Forward">The direction in which it looks.</param>
internal readonly record struct Ear(Vector3 Position, Vector3 Forward);

/// <summary>Plays one effect in front of a backdrop, and draws both into a picture of any size.</summary>
internal sealed class EffectStage
{
    private const int StepsPerSecond = 60;
    private const float StepSeconds = 1f / StepsPerSecond;

    /// <summary>After a change, an effect without an end is played for so long before it is shown. By then it looks as it always does.</summary>
    private const float MostSecondsToCatchUp = 8f;

    /// <summary>The same when somebody moves through the time. Few effects are longer.</summary>
    private const float MostSecondsToGoTo = 20f;

    /// <summary>How long the focus of a blur rests before it moves again.</summary>
    private const float SecondsBetweenFocusMoves = 1.5f;

    /// <summary>When an effect without an end is a good picture of itself.</summary>
    private const float StillSecondsWithoutEnd = 5f;

    /// <summary>
    /// An effect with an end is a good picture of itself as soon as it paints this part of the most that it ever paints. Later it already
    /// fades.
    /// </summary>
    private const float StillPart = 0.6f;

    /// <summary>How much is seen on both sides together, beside the way from the feet of a figure to its post.</summary>
    private const float RoomBesideTraining = 1.9f;

    /// <summary>What begins all at once needs a moment until it has flown apart. A very short effect is shown at half its time.</summary>
    private const float LeastSecondsToStill = 0.15f;

    /// <summary>By then, drops run down the lens and a film has scratches.</summary>
    private const float SecondsToStillOfScreen = 2f;

    /// <summary>By then, the waterfall has reached the river and the boat lies on its wave.</summary>
    private const float SecondsToStillOfSky = 4f;
    private const float SecondsToStillOfWater = 1.5f;

    private const float SecondsBetweenRepeats = 0.5f;

    /// <summary>How fast an effect moves that follows a path, in units each second.</summary>
    private const float PathSpeed = 6f;

    /// <summary>Two points at the same place would have no direction.</summary>
    private const float LeastSecondWay = 0.1f;
    private static readonly Vector3 UsualSecondWay = new(3f, 0f, 0f);

    /// <summary>How much more than an effect is seen of a flat world, for its height.</summary>
    private const float RoomAround = 1.4f;

    private const float LightOnFigures = 0.35f;
    private const int TrainingLayer = -1;

    /// <summary>How far to the side something begins that reaches to the right, so that all of it is seen.</summary>
    private const float PlaceOfWarnings = -1.8f;

    /// <summary>How far above the lower edge of a flat wall the ground is, for the height of the view.</summary>
    private const float GroundShare = 0.14f;
    private const int UsualMostThings = 6000;

    /// <summary>How much of a place with depth is seen above the ground when a figure uses a weapon.</summary>
    private const float HeightOfTraining = 3f;

    private readonly Backdrops backdrops;
    private readonly GraphicsDevice graphics;
    private readonly int mostThings;

    /// <summary>One for each way to look at the world. Each needs much memory, so it is made when it is needed first.</summary>
    private readonly Dictionary<ParticleView, EffectPlayer> players = [];
    private readonly EffectFeel feel = new();
    private readonly TrainingScene scene;
    private readonly DuelScene duel;
    private readonly BrickScene bricks;
    private readonly ShopScene shop;
    private readonly ChangeShow changeShow;
    private readonly Action<Frame> draw;
    private readonly Action<Frame> drawBefore;
    private readonly WorldEffects world = new();
    private readonly Camera flatCamera = new();
    private readonly SpaceView spaceView = new();
    private readonly BrightLight usualBrightLight = new();
    private EffectFile? file;

    /// <summary>The scene that plays, or null while it is one effect.</summary>
    private SceneShow? show;
    private Effect? effect;
    private EffectMood? mood;
    private EffectSky? sky;
    private EffectBrightLight? brightLight;
    private EffectBlur? blur;
    private EffectScreen? screen;
    private EffectChange? change;

    /// <summary>The water of the place that is seen, or null. It stays when a slider changes the effect.</summary>
    private WaterScene? water;

    /// <summary>What wears a material in the place that is seen, or null.</summary>
    private MaterialScene? wearing;

    /// <summary>Each place is made once, because its meshes and its mirror take memory on the graphics card.</summary>
    private readonly Dictionary<SpaceMaterialEntry, MaterialScene> materialScenes = new(ReferenceEqualityComparer.Instance);

    /// <summary>The meadow of the place that is seen, or null. It stays when a slider changes the effect.</summary>
    private MeadowScene? meadow;

    /// <summary>The weather of the effect, or null when it brings none.</summary>
    private WeatherScene? weather;

    /// <summary>What went over the ground of the place that is seen, or null for a place that forgets it.</summary>
    private MarksScene? marks;

    /// <summary>The flat pond with its water, weather, slime or jelly, or null at another place.</summary>
    private PondScene? pond;

    /// <summary>The picture of the tones, or null while something else is seen.</summary>
    private TonesScene? tones;

    /// <summary>The house with the rooms, or null while something else is seen.</summary>
    private RoomsScene? rooms;

    /// <summary>How many footprints there were after the last step.</summary>
    private long footprintsSoFar;

    /// <summary>Whether the effect began since the last step, and its sound did not yet.</summary>
    private bool beginsSoundNext;

    /// <summary>Whether the water, the wind and what else belongs to the place stand still while an effect is played again.</summary>
    private bool isPlaceHeld;
    private PlayingEffect playing;

    /// <summary>When the effect ends as if a game ended it, in its own time, or null for never.</summary>
    private float? endsAt;

    /// <summary>Where somebody moved the effect, or null while it is where the backdrop wants it.</summary>
    private Vector3? movedPlace;

    /// <summary>The way from the place to the second point, or null while it is as the backdrop wants it.</summary>
    private Vector3? movedSecondWay;
    private EffectPathKind path;
    private ArtStyle usedStyle = ArtStyle.Realistic;
    private float seconds;
    private float pause;
    private float stepsForEyes;

    /// <summary>How much of the flat pond the last picture showed, or null before the first one.</summary>
    private Vector2? pondView;

    public EffectStage(Backdrops backdrops, GraphicsDevice graphics, int mostThings = UsualMostThings)
    {
        this.backdrops = backdrops;
        this.graphics = graphics;
        this.mostThings = mostThings;
        scene = new TrainingScene(backdrops.Training);
        duel = new DuelScene(backdrops.Training);
        bricks = new BrickScene(backdrops.Bricks, backdrops.Training);
        shop = new ShopScene(backdrops.Shop);
        changeShow = new ChangeShow(graphics);
        draw = Draw;
        drawBefore = frame => DrawPicture(frame, Before);
        ViewHeight = backdrops.File.ViewHeight;
        Player = GetPlayer(BackdropKind.Dark);
    }

    public BackdropKind Backdrop { get; private set; }

    /// <summary>How long the effect has played since it began.</summary>
    public float Seconds => seconds;

    /// <summary>
    /// How far the effect is in its own time, in which its file is written, or null before it begins and when it is over. Its speed makes no
    /// difference, and figures can need a while until they hit.
    /// </summary>
    public float? OwnSeconds => PlayingNow?.Seconds;

    /// <summary>The effect while it plays, or null before it begins and when it is over.</summary>
    internal PlayingSlot? PlayingNow => effect is null ? null : Player.FindLast(effect);

    /// <summary>Whether somebody can move through the time of the effect. Weather with lightning lets its bolt begin whenever one strikes.</summary>
    public bool HasMoments => effect is not null;

    /// <summary>When the effect was ended, in its own time, or null. Somebody can do that, and also what is around it, such as when it arrives.</summary>
    public float? EndedAt => PlayingNow is PlayingSlot slot ? slot.EndedAt : endsAt;

    /// <summary>Whether somebody can end the effect here. Figures decide themselves how long theirs goes on.</summary>
    public bool CanEnd => effect is { Seconds: null } && Figures is null;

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

    /// <summary>Whether something plays, comes or goes. The other families are only there.</summary>
    public bool CanPlay => effect is not null || IsChange || screen is not null || HasWater || HasMaterial || HasMeadow || HasMovingSky || HasWeather || HasMarks || HasPond || HeardFile is not null;

    /// <summary>Whether there is water, into which a click throws something and around which somebody can turn the camera.</summary>
    public bool HasWater => water is not null;

    /// <summary>Whether things wear a material, around which somebody can turn the camera.</summary>
    public bool HasMaterial => wearing is not null;

    /// <summary>Whether there is a meadow with a ball that somebody can roll, around which they can turn the camera.</summary>
    public bool HasMeadow => meadow is not null;

    /// <summary>The meadow, or null.</summary>
    public MeadowScene? Meadow => meadow;

    /// <summary>Whether the effect leaves marks in the ground, which somebody can do with the mouse too.</summary>
    public bool HasMarks => marks?.HasMarks ?? false;

    /// <summary>Whether the flat pond is seen, in which a click does something.</summary>
    public bool HasPond => pond is not null;

    /// <summary>The flat pond, or null at another place.</summary>
    public PondScene? Pond => pond;

    /// <summary>What went over the ground, or null for a place that forgets it.</summary>
    public MarksScene? Marks => marks;

    /// <summary>Gets whether the effect brings a weather.</summary>
    public bool HasWeather => weather is not null;

    /// <summary>Gets that weather, or null.</summary>
    public WeatherScene? Weather => weather;

    /// <summary>Whether the effect is a sky, under which somebody can turn the camera.</summary>
    public bool HasSky => sky is not null;

    /// <summary>The time of the day of the sky that is seen, in hours, or null when it has none.</summary>
    public float? SkyHour => sky?.Day?.Hours;

    /// <summary>Whether the clouds, the stars, the fog or the time of the sky go on.</summary>
    private bool HasMovingSky => file?.Sky is { Moves: true };

    /// <summary>The material that the things wear, or null when the effect is none.</summary>
    public EffectSurface? Surface => wearing?.Surface;

    /// <summary>Whether a click throws a ball into the water that floats. Otherwise it makes a ring.</summary>
    public bool HasBalls => water?.HasBalls ?? false;

    /// <summary>Finds the water at an X and Z, or null where there is none.</summary>
    public WaterPoint? FindWater(Vector2 place)
    {
        return water?.FindWater(place);
    }

    /// <summary>Whether rings run on the water.</summary>
    public bool HasRings => water?.HasRings ?? false;

    /// <summary>What floats on the water, or null when nothing does.</summary>
    public FloatingThings? FloatingThings => water?.Things;

    /// <summary>Whether it has parts, which cost time.</summary>
    public bool HasParts => effect is not null;

    /// <summary>Whether it is a change from one picture to the next.</summary>
    public bool IsChange => change is not null;

    /// <summary>Gets or sets from what a change comes, or null for a menu. It is never the backdrop itself.</summary>
    public BackdropKind? ChangesFrom { get; set; } = BackdropKind.Street;

    /// <summary>Gets or sets how far a change has come, from 0 to 1.</summary>
    public float ChangeShare
    {
        get => changeShow.Share;
        set => changeShow.Share = value;
    }

    /// <summary>Whether a look of the whole picture is seen together with texts of a game, to see whether they stay readable.</summary>
    public bool ShowsTexts { get; init; } = true;

    /// <summary>The sound of a change that began in the last step, or null.</summary>
    public string? NewSound { get; private set; }

    /// <summary>Whether something can be moved: the effect, or what makes a noise and who hears it.</summary>
    public bool CanMove => CanMoveEffect || rooms is not null;

    /// <summary>Whether the effect can be moved. A mood or a sky is everywhere, and in water a click throws something in instead.</summary>
    public bool CanMoveEffect => effect is not null && Figures is null && water is null && Spot != EffectSpot.Viewer;

    /// <summary>Whether it can be raised too. A flat world has no height for it.</summary>
    public bool CanRaise => CanMove && Space is not null;

    /// <summary>Whether it needs a second point: it moves, or some of it flies or shines in the direction of the effect. In a house, that is the listener.</summary>
    public bool HasSecondPoint => rooms is not null ? !rooms.MovesByItself : CanMoveEffect && (path != EffectPathKind.StandsStill || NeedsDirection);

    /// <summary>How the effect moves. It belongs only to this view.</summary>
    public EffectPathKind Path
    {
        get => path;
        set
        {
            path = value;
            Restart();
        }
    }

    /// <summary>Whether a figure uses a weapon, or is changed by the effect.</summary>
    public bool IsTraining => file is not null && effect is not null && TrainingScene.IsFor(file);

    /// <summary>Whether two figures stand opposite each other, because the effect goes from one to the other.</summary>
    public bool IsDuel => file is not null && effect is not null && DuelScene.IsFor(file);

    /// <summary>Whether a click in the view hits the effect, such as a shield.</summary>
    public bool CanBeHit => IsDuel && duel.CanBeHit;

    /// <summary>Whether a ball breaks a row of bricks.</summary>
    public bool HasBricks => file is not null && effect is not null && BrickScene.IsFor(file);

    /// <summary>The row of bricks.</summary>
    public BrickScene Bricks => bricks;

    /// <summary>Whether it is shown in the small shop.</summary>
    public bool IsInShop => file is not null && effect is not null && ShopScene.IsFor(file);

    /// <summary>The figures that play the effect, or null when it is there by itself.</summary>
    private IEffectScene? Figures => IsTraining ? scene : IsDuel ? duel : HasBricks ? bricks : IsInShop ? shop : null;

    /// <summary>What a change comes from in this round, or null for a menu.</summary>
    private BackdropKind? Before => changeShow.GoesBack ? Backdrop : ChangesFrom;

    /// <summary>Where a change goes to in this round, or null for a menu.</summary>
    private BackdropKind? After => changeShow.GoesBack ? ChangesFrom : Backdrop;

    /// <summary>What the post is made of, as a place in the list of the backdrops.</summary>
    public int PostMaterial
    {
        get => scene.OwnMaterial ?? scene.Material;
        set
        {
            scene.Material = value;

            if (file is not null && effect is not null)
            {
                scene.SetUp(file, effect, usedStyle);
                Restart();
            }
        }
    }

    /// <summary>What the figure and its post need.</summary>
    public TrainingGround Training => backdrops.Training;

    /// <summary>Whether somebody can choose what the post is made of.</summary>
    public bool CanChooseMaterial => IsTraining && !scene.ShowsFigure && scene.OwnMaterial is null && (scene.Weapon.ShowsMaterial ?? false);

    /// <summary>Gets or sets what makes the gamepad vibrate while the effect plays, or null to let it rest.</summary>
    public GamepadVibration? Vibration { get; set; }

    /// <summary>Whether the view does what the effect wishes for: it freezes, shakes, zooms, flashes and vibrates.</summary>
    public bool HasFeel { get; set; } = true;

    public bool HasLamp { get; private set; }

    private bool NeedsDirection { get; set; }

    /// <summary>What the effect wished for in the last step, for sounds.</summary>
    public ReadOnlySpan<EffectWish> Wishes => Player.Wishes;

    /// <summary>What the splashes and the waterfall of the place wished for in the last step, for sounds.</summary>
    public ReadOnlySpan<EffectWish> WaterWishes => water is null ? [] : water.Wishes;

    /// <summary>Gets the thunder that one hears since the last step.</summary>
    public ReadOnlySpan<EffectWish> WeatherWishes => weather is not null ? weather.Wishes : pond is not null ? pond.Wishes : [];

    /// <summary>The effect when it has a sound that is made while it plays, or null.</summary>
    public EffectFile? HeardFile => rooms is not null ? rooms.Noise : file?.Sound is null ? null : file;

    /// <summary>Whether that sound begins in this step, when it plays once: with the effect, or with each footprint.</summary>
    public bool BeginsSound { get; private set; }

    /// <summary>Finds from where the place is heard, or null for a flat picture that has no places for sounds.</summary>
    public Ear? FindEar()
    {
        const float InFrontOfPicture = 6f;

        if (Space is not null)
        {
            Camera camera = AimSpaceCamera();
            return new Ear(spaceView.Eye, camera.Target - spaceView.Eye);
        }

        return IsInCave ? new Ear(new Vector3(pond!.Middle, InFrontOfPicture), -Vector3.UnitZ) : null;
    }

    /// <summary>Finds where the sound of the effect itself comes from, or null when it is everywhere, such as rain.</summary>
    public Vector3? FindPlaceOfSound()
    {
        if (file?.Sound is not SoundValues sound || sound.Kind is SoundKind.Rain or SoundKind.Wind or SoundKind.Waves)
        {
            return null;
        }

        return IsInCave ? new Vector3(pond!.Middle, 0f)
            : sound.Kind == SoundKind.Step && marks?.Walker is MarkWalker walker ? new Vector3(walker.Place.X, 0f, walker.Place.Y)
            : water is not null ? water.Fall?.Position
            : effect is not null ? FindOnPath(seconds) : null;
    }

    /// <summary>Whether the tones of the effect are seen, because it is only heard.</summary>
    public bool ShowsTones => tones is not null;

    /// <summary>The house with the rooms, or null.</summary>
    public RoomsScene? Rooms => rooms;

    /// <summary>How sounds echo in the place that is seen, or null when they do not.</summary>
    public RoomValues? Echo => show?.Room ?? Space?.Echo ?? (IsInCave ? backdrops.File.Pond.CaveEcho : null);

    /// <summary>Whether the cave of the flat pond is seen, because the effect is slime.</summary>
    private bool IsInCave => pond is not null && file?.Slime is not null;

    /// <summary>The picture of the tones, or null.</summary>
    public TonesScene? Tones => tones;

    /// <summary>How much there is of that sound compared to its file. The gusts that one sees are heard too.</summary>
    public float SoundShare => file?.Sound?.Kind == SoundKind.Wind && Wind is { Speed: > 0f } wind
        ? Math.Clamp(wind.FindSpeed(Vector3.Zero) / wind.Speed, 0f, OngoingSound.MostShare)
        : 1f;

    /// <summary>The wind that is seen, or null.</summary>
    private Wind? Wind => meadow?.Wind ?? weather?.Wind ?? pond?.Weather?.Wind?.Wind;

    private EffectPlayer Player { get; set; }

    /// <summary>The place with depth that is seen, or null for a flat backdrop.</summary>
    internal SpaceEntry? Space => FindSpace(Backdrop);

    private SpaceEntry? FindSpace(BackdropKind? kind) => kind switch
    {
        BackdropKind.Floor => backdrops.File.Floor,
        BackdropKind.Workshop => backdrops.File.Workshop,
        BackdropKind.LowSun => backdrops.File.LowSun,
        BackdropKind.ToyWorld or BackdropKind.CloseUp => backdrops.File.ToyWorld,
        BackdropKind.Street => backdrops.File.Street,
        BackdropKind.Stage => backdrops.File.Stage,
        BackdropKind.Night => backdrops.File.Night,
        BackdropKind.Yard => backdrops.File.Yard,
        BackdropKind.Ruins => backdrops.File.Ruins,
        BackdropKind.Bricks => backdrops.File.BrickHall,
        BackdropKind.ShopRoom => backdrops.File.ShopRoom,
        BackdropKind.Lake => backdrops.File.Lake,
        BackdropKind.Pool => backdrops.File.Pool,
        BackdropKind.Puddles => backdrops.File.Puddles,
        BackdropKind.Sea => backdrops.File.Sea,
        BackdropKind.River => backdrops.File.River,
        BackdropKind.Workbench => backdrops.File.Workbench,
        BackdropKind.WorkbenchLamp => backdrops.File.WorkbenchLamp,
        BackdropKind.WorkbenchNight => backdrops.File.WorkbenchNight,
        BackdropKind.Ground => backdrops.File.Ground,
        BackdropKind.Clearing => backdrops.File.Clearing,
        BackdropKind.DustyRoom => backdrops.File.DustyRoom,
        BackdropKind.Meadow => backdrops.File.Meadow,
        BackdropKind.DryPlain => backdrops.File.DryPlain,
        BackdropKind.SnowField => backdrops.File.SnowField,
        _ => null,
    };

    private EffectSpot Spot => file?.Spot ?? EffectSpot.Air;

    /// <summary>How much of a flat world has to be seen for this effect.</summary>
    private float FittingViewHeight => show?.Scene.ViewHeight is float ofScene ? ofScene : file?.Height is float height
        ? height * RoomAround
        : Figures is not null ? backdrops.File.Training.ViewHeight : ViewHeight;

    /// <summary>Whether it is a slice or a strip that reaches from its place to the right.</summary>
    private bool BeginsAtItsPlace => file?.Parts?.Any(part => part is ShapePart { Form: ShapeForm.Slice or ShapeForm.Strip }) ?? false;

    private Vector3 Place => movedPlace ?? FindUsualPlace();

    private Vector3 SecondWay => movedSecondWay ?? FindUsualSecondWay();

    /// <summary>Whether it is something that falls into water, for which the place makes a ring.</summary>
    private bool FallsIntoWater => effect is not null && water is not null && IsWaterSpot(file?.Spot) && Spot != EffectSpot.Waterfall;

    /// <summary>Gives the backdrops in front of which an effect can be seen, with the best one first.</summary>
    public static IReadOnlyList<BackdropKind> FindBackdrops(EffectFile file)
    {
        if (file.IsOnlyHeard)
        {
            // Only a sound has tones of its own. What moves is heard best where it moves.
            return file.Sound is null ? [BackdropKind.Rooms]
                : file.Movement is not null ? [BackdropKind.Rooms, BackdropKind.Tones] : [BackdropKind.Tones, BackdropKind.Rooms];
        }

        if (TrainingScene.IsFor(file) || DuelScene.IsFor(file))
        {
            return FindTrainingBackdrops(file);
        }

        if (BrickScene.IsFor(file))
        {
            return FindBrickBackdrops(file);
        }

        if (ShopScene.IsFor(file))
        {
            return FindShopBackdrops(file);
        }

        if (IsForPond(file))
        {
            return file.Views.Contains(EffectWorld.Space) ? [BackdropKind.Pond, .. FindBackdrops(file with { Views = [EffectWorld.Space] })] : [BackdropKind.Pond];
        }

        if (file.Marks is not null)
        {
            return FindBackdropsForMarks(file);
        }

        if (file.Sky is not null)
        {
            return FindSkyBackdrops(file.Sky, file.Spot);
        }

        if (file.Weather is not null)
        {
            return FindWeatherBackdrops(file.Spot);
        }

        if (file.Water is not null || IsWaterSpot(file.Spot))
        {
            return FindWaterBackdrops(file);
        }

        if (file.Material is not null)
        {
            return FindMaterialBackdrops(file);
        }

        if (file.Wind is not null || file.Grass is not null || file.Spot == EffectSpot.Meadow)
        {
            // Sand would be strange above green grass, and grass is hard to see where hardly any grows.
            return file.Wind?.Haze is not null ? [BackdropKind.DryPlain, BackdropKind.Meadow]
                : file.Grass is not null ? [BackdropKind.Meadow] : [BackdropKind.Meadow, BackdropKind.DryPlain];
        }

        // Nobody sees a plain wall bend, or what happens to a picture of it.
        IEnumerable<BackdropKind> walls = Bends(file) || file.Screen is not null || file.Change is not null ? [] : [BackdropKind.Dark, BackdropKind.Bright];
        IEnumerable<BackdropKind> flat = file.Views.Contains(EffectWorld.Flat) ? [.. walls, BackdropKind.Place] : [];
        IEnumerable<BackdropKind> deep = file.Views.Contains(EffectWorld.Space)
            ? [BackdropKind.Floor, BackdropKind.Workshop, BackdropKind.LowSun, BackdropKind.ToyWorld, BackdropKind.Street, BackdropKind.Stage,
                BackdropKind.Night, BackdropKind.Yard, BackdropKind.Ruins, BackdropKind.DustyRoom]
            : [];

        // The figure is so near that an effect in the middle would be hidden or behind the camera.
        IEnumerable<BackdropKind> near = file.Blur is null ? [] : [BackdropKind.CloseUp];
        BackdropKind best = FindBestBackdrop(file);
        BackdropKind[] fitting = [.. flat, .. deep, .. near];
        return [.. fitting.Where(kind => kind == best), .. fitting.Where(kind => kind != best)];
    }

    /// <summary>Whether it is something that only the pond shows in a flat view.</summary>
    private static bool IsForPond(EffectFile file)
    {
        return file.Views.Contains(EffectWorld.Flat) && file is { Water: not null } or { Weather: not null } or { Slime: not null } or { Jelly: not null };
    }

    /// <summary>Gives the places in which somebody walks and whose ground can show it.</summary>
    private static IReadOnlyList<BackdropKind> FindBackdropsForMarks(EffectFile file)
    {
        return file.Weather is not null ? [BackdropKind.SnowField, BackdropKind.Meadow]
            : file.Grass is not null ? [BackdropKind.Meadow]
            : file.Sky is not null ? [BackdropKind.Clearing, BackdropKind.Meadow]
            : [BackdropKind.Ground];
    }

    /// <summary>Gives the places with a small shelter, below which it stays dry.</summary>
    private static IReadOnlyList<BackdropKind> FindWeatherBackdrops(EffectSpot? spot)
    {
        BackdropKind best = spot switch
        {
            EffectSpot.Meadow => BackdropKind.Meadow,
            EffectSpot.Lake => BackdropKind.Lake,
            _ => BackdropKind.Street,
        };
        BackdropKind[] fitting = [BackdropKind.Street, BackdropKind.Lake, BackdropKind.Meadow, BackdropKind.SnowField];
        return [best, .. fitting.Where(kind => kind != best)];
    }

    /// <summary>Waves are only on a sea, and only a river flows. What falls into water can do so anywhere.</summary>
    private static IReadOnlyList<BackdropKind> FindWaterBackdrops(EffectFile file)
    {
        if (file.Water?.WaveHeight is not null)
        {
            return [BackdropKind.Sea];
        }

        if (file.Water?.FlowSpeed is not null || file.Spot == EffectSpot.Waterfall)
        {
            return [BackdropKind.River];
        }

        BackdropKind best = file.Spot switch
        {
            EffectSpot.Puddles => BackdropKind.Puddles,
            EffectSpot.Pool => BackdropKind.Pool,
            EffectSpot.Sea when file.Water is null => BackdropKind.Sea,
            EffectSpot.River when file.Water is null => BackdropKind.River,
            _ => BackdropKind.Lake,
        };
        BackdropKind[] moving = file.Water is null ? [BackdropKind.Sea, BackdropKind.River] : [];
        BackdropKind[] flat = file.Views.Contains(EffectWorld.Flat) ? [BackdropKind.Dark, BackdropKind.Bright, BackdropKind.Place] : [];
        BackdropKind[] waters = [BackdropKind.Lake, BackdropKind.Pool, BackdropKind.Puddles, .. moving, .. flat];
        return [best, .. waters.Where(kind => kind != best)];
    }

    /// <summary>A sky is seen best above water, beams of light below trees, and dust in a room.</summary>
    private static IReadOnlyList<BackdropKind> FindSkyBackdrops(SkyValues sky, EffectSpot? spot)
    {
        BackdropKind best = sky switch
        {
            _ when spot == EffectSpot.Sea => BackdropKind.Sea,
            { BeamDust: > 0f } => BackdropKind.DustyRoom,
            { Sunbeams: not null } => BackdropKind.Clearing,
            { IsPainted: true } => BackdropKind.Lake,
            _ => BackdropKind.LowSun,
        };
        BackdropKind[] fitting =
        [
            BackdropKind.Lake, BackdropKind.Sea, BackdropKind.Clearing, BackdropKind.DustyRoom, BackdropKind.LowSun, BackdropKind.ToyWorld,
            BackdropKind.Yard, BackdropKind.Ruins, BackdropKind.Ground, BackdropKind.Meadow,
        ];
        return [best, .. fitting.Where(kind => kind != best)];
    }

    /// <summary>Nothing is below a floor of glass, so glass is only on the bench.</summary>
    private static IReadOnlyList<BackdropKind> FindMaterialBackdrops(EffectFile file)
    {
        BackdropKind[] benches = [BackdropKind.Workbench, BackdropKind.WorkbenchLamp, BackdropKind.WorkbenchNight];
        return file.Material!.Clearness > 0f ? benches
            : file.Spot == EffectSpot.Floor ? [BackdropKind.Ground, .. benches]
            : [.. benches, BackdropKind.Ground];
    }

    private static bool IsWaterSpot(EffectSpot? spot)
    {
        return spot is EffectSpot.Lake or EffectSpot.Pool or EffectSpot.Puddles or EffectSpot.Sea or EffectSpot.River or EffectSpot.Waterfall;
    }

    private static IReadOnlyList<BackdropKind> FindBrickBackdrops(EffectFile file)
    {
        BackdropKind[] flat = file.Views.Contains(EffectWorld.Flat) ? [BackdropKind.Dark, BackdropKind.Bright, BackdropKind.Place] : [];
        BackdropKind[] deep = file.Views.Contains(EffectWorld.Space) ? [BackdropKind.Bricks, BackdropKind.Yard, BackdropKind.Floor] : [];
        return file.Style == ArtStyleName.PixelArt ? [.. flat, .. deep] : [.. deep, .. flat];
    }

    private static IReadOnlyList<BackdropKind> FindShopBackdrops(EffectFile file)
    {
        BackdropKind[] flat = file.Views.Contains(EffectWorld.Flat) ? [BackdropKind.Shop, BackdropKind.Dark, BackdropKind.Bright] : [];
        BackdropKind[] deep = file.Views.Contains(EffectWorld.Space) ? [BackdropKind.ShopRoom, BackdropKind.Floor] : [];
        return [.. flat, .. deep];
    }

    /// <summary>Gives the places with enough room for a figure and a post.</summary>
    private static IReadOnlyList<BackdropKind> FindTrainingBackdrops(EffectFile file)
    {
        // By day, everything would be seen, and not only what is in the light of a lamp.
        if (file.Spot == EffectSpot.Figure && (file.Parts?.Any(part => part is LookPart { Form: LookForm.Light }) ?? false))
        {
            return
            [
                .. file.Views.Contains(EffectWorld.Space) ? (BackdropKind[])[BackdropKind.Night, BackdropKind.Ruins] : [],
                .. file.Views.Contains(EffectWorld.Flat) ? (BackdropKind[])[BackdropKind.Dark, BackdropKind.Place] : [],
            ];
        }

        BackdropKind[] flat = file.Views.Contains(EffectWorld.Flat) ? [BackdropKind.Place, BackdropKind.Dark, BackdropKind.Bright] : [];
        BackdropKind[] deep = file.Views.Contains(EffectWorld.Space) ? [BackdropKind.Yard, BackdropKind.Ruins, BackdropKind.Floor, BackdropKind.LowSun] : [];
        deep = file.Theme == EffectTheme.MagicAndEnergy ? [.. deep.OrderBy(kind => kind != BackdropKind.Ruins)] : deep;
        return file.Style == ArtStyleName.PixelArt ? [.. flat, .. deep] : [.. deep, .. flat];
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
            { Screen: ScreenValues shown } when file.Views.Contains(EffectWorld.Space) => FindBestBackdrop(shown.Form),
            { Mood: not null } or { Screen: not null } or { Change: not null } or { Style: ArtStyleName.PixelArt } => BackdropKind.Place,
            { Theme: EffectTheme.FireAndBlasts } when file.Views.Contains(EffectWorld.Space) && (file.Spot is not null || HasLampPart(file)) =>
                HasLampPart(file) ? BackdropKind.Night : file.Spot == EffectSpot.Chimney ? BackdropKind.LowSun : BackdropKind.ToyWorld,
            { Theme: EffectTheme.MagicAndEnergy } when file.Views.Contains(EffectWorld.Space) => BackdropKind.Ruins,
            _ when Bends(file) => BackdropKind.Place,
            _ when LiesOnGround(file) && file.Views.Contains(EffectWorld.Space) => BackdropKind.Yard,
            _ when CountCones(file) > 1 => BackdropKind.Stage,
            _ when HasLampOnlyInSpace(file) => BackdropKind.Street,
            _ => BackdropKind.Dark,
        };
    }

    private static BackdropKind FindBestBackdrop(ScreenForm form)
    {
        return form switch
        {
            ScreenForm.Tv => BackdropKind.Place,
            ScreenForm.Film or ScreenForm.Fisheye or ScreenForm.Signal => BackdropKind.Yard,
            ScreenForm.Danger => BackdropKind.Ruins,
            ScreenForm.NightVision => BackdropKind.Night,
            ScreenForm.BigPixels or ScreenForm.Frost => BackdropKind.ToyWorld,
            _ => BackdropKind.Street,
        };
    }

    private static int CountCones(EffectFile file)
    {
        return file.Parts?.Count(part => part is LampPart { ConeDegrees: not null } && !EffectTimes.IsOff(part)) ?? 0;
    }

    private static bool HasLampOnlyInSpace(EffectFile file)
    {
        return !file.Views.Contains(EffectWorld.Flat) && HasLampPart(file);
    }

    private static bool HasLampPart(EffectFile file)
    {
        return file.Parts?.Any(part => part is LampPart && !EffectTimes.IsOff(part)) ?? false;
    }

    /// <summary>Whether it needs ground, because it leaves marks there or warns of a hit.</summary>
    private static bool LiesOnGround(EffectFile file)
    {
        return file.Parts?.Any(part => part is MarkPart or ShapePart { Form: ShapeForm.Circle or ShapeForm.Slice or ShapeForm.Strip }) ?? false;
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
        show = null;
        SetUp(adjusted, style, backdrop);
        Restart();
        SettlePlace();
    }

    /// <summary>Shows a scene from its beginning: several effects in one place.</summary>
    /// <param name="shown">The scene.</param>
    public void ShowScene(SceneShow shown)
    {
        // Every scene gets its place anew, also when another one was in the same kind of place.
        Backdrop = shown.Scene.Backdrop == BackdropKind.Dark ? BackdropKind.Bright : BackdropKind.Dark;
        water = null;
        weather = null;
        pond = null;
        marks = null;
        meadow = null;
        show = shown;
        SetUp(shown.Main, ArtStyle.Get(shown.Main.Style), shown.Scene.Backdrop);
        Restart();
        SettlePlace();
    }

    /// <summary>The scene that plays, or null.</summary>
    public SceneShow? Scene => show;

    /// <summary>What is only heard in the scene that plays.</summary>
    public IReadOnlyList<SceneSound> SceneSounds => show?.Sounds ?? [];

    /// <summary>Gives the style in which something is drawn in a place. Pixel art has larger pixels in a flat place of its own.</summary>
    public ArtStyle FitStyle(ArtStyle style, BackdropKind backdrop)
    {
        return style.Name != ArtStyleName.PixelArt ? style : backdrop switch
        {
            BackdropKind.Place => style with { PixelsPerUnit = backdrops.File.Place.PixelsPerUnit },
            BackdropKind.Pond => style with { PixelsPerUnit = backdrops.File.Pond.PixelsPerUnit },
            _ => style,
        };
    }

    /// <summary>Shows a changed effect at the same moment, so that a slider shows what it does while it is dragged.</summary>
    public void ShowChange(EffectFile adjusted, ArtStyle style, BackdropKind backdrop)
    {
        float reached = seconds;
        float reachedOfSky = sky?.Seconds ?? 0f;
        SetUp(adjusted, style, backdrop);

        if (tones is not null)
        {
            if (!tones.GoesOn)
            {
                tones.Step(reached);
            }

            return;
        }

        if (rooms is not null)
        {
            // What moves by itself goes on from where it is.
            return;
        }

        float? end = endsAt;
        RestartEffect();
        endsAt = end;

        // The water never went back, so it must not go ahead either.
        isPlaceHeld = true;
        CatchUp(MathF.Min(reached, MostSecondsToCatchUp));
        isPlaceHeld = false;
        sky?.GoTo(reachedOfSky);
    }

    /// <summary>Ends the effect softly, as a game does with one that goes on by itself.</summary>
    public void EndEffect()
    {
        if (CanEnd)
        {
            endsAt = OwnSeconds;
        }
    }

    /// <summary>Goes to a moment of the effect, also backward. What is around it stays as it is.</summary>
    /// <param name="moment">The moment on the timeline, in seconds.</param>
    /// <param name="times">What the timeline shows. The effect ends at its line when nothing else ended it before.</param>
    public void GoTo(float moment, PartTimes times)
    {
        const float Tolerance = 0.0001f;

        if (effect is null)
        {
            return;
        }

        float? end = CanEnd && moment > times.GameEnd ? times.GameEnd : null;

        if (end != endsAt || FindMoment() is not float now || now > moment)
        {
            RestartEffect();
            endsAt = end;
        }

        // What is skipped over is not felt, and the water never goes back.
        feel.Vibration = null;
        isPlaceHeld = true;
        bool hasBegun = OwnSeconds is not null;

        while (seconds < MostSecondsToGoTo && !(FindMoment() >= moment - Tolerance) && !(hasBegun && OwnSeconds is null))
        {
            hasBegun |= OwnSeconds is not null;
            StepEffect(StepSeconds);
        }

        isPlaceHeld = false;

        float? FindMoment()
        {
            return OwnSeconds is float own ? times.FindShown(own, EndedAt) : null;
        }
    }

    /// <summary>Goes to the moment that shows best what the effect is.</summary>
    public void GoToStill()
    {
        Restart();
        SettlePlace();
        changeShow.Share = 0.5f;

        if (tones is not null)
        {
            tones.GoToStill();
            return;
        }

        if (rooms is not null)
        {
            return;
        }

        if (pond is not null)
        {
            feel.Vibration = null;
            pond.GoToGoodMoment(() => StepEffect(StepSeconds));
            return;
        }

        if (screen is not null)
        {
            CatchUp(SecondsToStillOfScreen);
        }

        if (effect is null)
        {
            CatchUp(water is not null || meadow is not null || weather is not null || HasMarks ? SecondsToStillOfWater : HasMovingSky ? SecondsToStillOfSky : 0f);
            return;
        }

        if (Figures is IEffectScene figures)
        {
            GoToGoodMoment(figures);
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

        float leastSeconds = MathF.Max(MathF.Min(LeastSecondsToStill, length / 2f), FindWhenItLands());

        while (MostPaintedSoFar < wantedArea || seconds < leastSeconds)
        {
            StepEffect(StepSeconds);
        }
    }

    /// <summary>What falls onto a marked area, such as a meteor, is seen best right after it has landed.</summary>
    private float FindWhenItLands()
    {
        const float SecondsAfterLanding = 0.2f;
        bool falls = file!.Parts!.Any(part => part is FlyingPart { BurstInto.Count: > 0 } && !EffectTimes.IsOff(part));
        float landsAt = file.Parts!
            .Where(part => part is ShapePart { Form: ShapeForm.Circle or ShapeForm.Slice or ShapeForm.Strip } && !EffectTimes.IsOff(part))
            .Select(EffectTimes.GetLength)
            .DefaultIfEmpty(0f)
            .Max();
        return falls && landsAt > 0f && float.IsFinite(landsAt) ? landsAt + SecondsAfterLanding : 0f;
    }

    /// <summary>Goes on until a weapon has hit and the sparks have come a little way.</summary>
    private void GoToGoodMoment(IEffectScene figures)
    {
        const float SecondsForSparks = 0.18f;

        while (!figures.HasGoodMoment && seconds < MostSecondsToCatchUp)
        {
            StepEffect(StepSeconds);
        }

        // A picture in black and white lasts only for a moment.
        bool hasBlackAndWhite = file!.Parts!.Any(part => part is FeelPart { BlackAndWhite: not null });
        CatchUp(seconds + (file.Spot == EffectSpot.Hit && !hasBlackAndWhite ? SecondsForSparks : 0f));
    }

    /// <summary>Plays it again from the beginning. Water is calm again.</summary>
    public void Restart()
    {
        water?.Restart();
        wearing?.Restart();
        meadow?.Restart();
        marks?.Restart();
        weather?.Restart();
        pond?.Restart();

        if (HasMarks)
        {
            // Without snow there would be no footprints to see for the first half a minute.
            weather?.Settle();
        }

        LetWindBlow();
        sky?.GoTo(0.0);
        BeginAgain();
    }

    private void BeginAgain()
    {
        RestartEffect();
        MakeRingOfEffect();
        tones?.Restart(Chance);
        rooms?.Restart();
        beginsSoundNext = marks?.Walker is null;
    }

    /// <summary>Makes the world as wet and as white as the weather can, and lets somebody go around once who leaves marks.</summary>
    private void SettlePlace()
    {
        weather?.Settle();
        pond?.Settle();
        marks?.Settle();
    }

    private void RestartEffect()
    {
        seconds = 0f;
        pause = 0f;
        endsAt = null;
        MostThingsSoFar = 0;
        MostPaintedSoFar = 0f;
        feel.Clear();
        brightLight?.BrightLight.Eyes?.AdaptAtOnce();
        blur?.FocusAtOnce(blur.SharpUntil);
        screen?.HideAtOnce();
        screen?.Show();
        changeShow.Restart();
        NewSound = null;

        foreach (EffectPlayer player in players.Values)
        {
            player.Clear();
        }

        show?.Restart();

        if (Figures is IEffectScene figures)
        {
            figures.Restart(Player, Chance, FindTrainingSpot());
        }
        else if (effect is not null)
        {
            Player.WordFont = backdrops.Training.Words;
            playing = Player.Start(effect, FindOnPath(0f), Chance);
            FollowPath();
        }
    }

    private void MakeRingOfEffect()
    {
        if (FallsIntoWater)
        {
            water!.MakeRing(new Vector2(Place.X, Place.Z), strength: 1f);
        }
    }

    /// <summary>Puts a point back to where it was at first.</summary>
    public void PutBack(StagePoint point = StagePoint.Place)
    {
        if (rooms is not null)
        {
            rooms.PutBack(IsListener(point));
            return;
        }

        if (point == StagePoint.Second)
        {
            movedSecondWay = null;
        }
        else
        {
            movedPlace = null;
        }

        FollowPath();
    }

    /// <summary>Whether the camera of a place with depth stands still.</summary>
    public bool IsCameraHeld
    {
        get => spaceView.IsCameraHeld;
        set => spaceView.IsCameraHeld = value;
    }

    /// <summary>Finds a point of the effect in the view.</summary>
    /// <param name="point">The point.</param>
    /// <param name="view">The size of the view.</param>
    /// <param name="isOnGround">Whether to find the spot on the ground below it instead.</param>
    /// <returns>The place in pixels, or null when it is behind the camera.</returns>
    public Vector2? FindInView(StagePoint point, ScreenSize view, bool isOnGround = false)
    {
        Vector3 place = FindPoint(point);

        if (Space is null)
        {
            return AimFlatCamera(view).WorldToScreen(Backdrop == BackdropKind.Place ? new Vector3(place.X, place.Z + place.Y, 0f) : place, view);
        }

        return AimSpaceCamera().WorldToScreen(isOnGround ? place with { Y = 0f } : place, view);
    }

    /// <summary>Moves a point above a spot of the ground, or to a spot of a flat world.</summary>
    /// <param name="point">The point.</param>
    /// <param name="spot">The spot in the view, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    public void MoveTo(StagePoint point, Vector2 spot, ScreenSize view)
    {
        Vector3 before = FindPoint(point);

        if (Space is not null)
        {
            if (AimSpaceCamera().ScreenToGround(spot, view) is Vector3 ground)
            {
                SetPoint(point, ground with { Y = before.Y });
            }

            return;
        }

        if (AimFlatCamera(view).ScreenToWorld(spot, view) is Vector3 place)
        {
            SetPoint(point, Backdrop == BackdropKind.Place
                ? ParticleCloud.GetPlace(new Vector2(place.X, place.Y - before.Y), before.Y)
                : place);
        }
    }

    /// <summary>Moves a point along the axes of the world.</summary>
    public void MoveBy(StagePoint point, Vector3 way)
    {
        SetPoint(point, FindPoint(point)
            + (Backdrop == BackdropKind.Place ? new Vector3(way.X, 0f, way.Y - way.Z) : Space is null ? new Vector3(way.X, way.Y - way.Z, 0f) : way));
    }

    /// <summary>Raises a point in a place with depth, or lowers it.</summary>
    /// <param name="point">The point.</param>
    /// <param name="pixels">How far up in the view.</param>
    /// <param name="view">The size of the view.</param>
    public void Raise(StagePoint point, float pixels, ScreenSize view)
    {
        Vector3 place = FindPoint(point);
        Camera camera = AimSpaceCamera();

        if (Space is not null && camera.WorldToScreen(place, view) is Vector2 here
            && camera.WorldToScreen(place + Vector3.UnitY, view) is Vector2 above && here.Y - above.Y > 1f)
        {
            SetPoint(point, place + new Vector3(0f, pixels / (here.Y - above.Y), 0f));
        }
    }

    /// <summary>Takes over where another stage has its effect, and how it moves.</summary>
    public void TakePlace(EffectStage other)
    {
        movedPlace = other.movedPlace;
        movedSecondWay = other.movedSecondWay;
        path = other.path;

        if (rooms is not null && other.rooms is not null)
        {
            rooms.TakeOver(other.rooms);
        }

        Restart();
        SettlePlace();
    }

    /// <summary>Plays it with another number for chance.</summary>
    public void RestartWithNewChance()
    {
        TakeNewChance();
        Restart();
    }

    private void TakeNewChance()
    {
        Chance = (Chance % 9999) + 1;
    }

    /// <summary>Goes on.</summary>
    /// <param name="speed">1 for the usual speed, less for slow motion and 0 for standing still.</param>
    public void Step(float speed)
    {
        feel.Vibration = Vibration;
        NewSound = null;
        StepEffect(StepSeconds * speed);
        FindBeginningOfSound(speed);
        tones?.MakePicture(TonesScene.MostSecondsInOneStep);
        spaceView.Step(StepSeconds * speed);

        if (IsChange && speed > 0f && changeShow.IsOver && IsRepeated)
        {
            RepeatChange();
        }

        bool isOver = tones is not null ? tones.IsOver : rooms is not null ? rooms.IsOver : effect is not null && Player.EffectCount == 0 && (Figures?.IsOver ?? true);

        if (speed > 0f && isOver && IsRepeated)
        {
            pause += StepSeconds * speed;

            if (pause >= SecondsBetweenRepeats)
            {
                Repeat();
            }
        }
    }

    private void FindBeginningOfSound(float speed)
    {
        long footprints = marks?.Walker?.FootprintCount ?? 0;
        BeginsSound = speed > 0f && (beginsSoundNext || footprints > footprintsSoFar);
        beginsSoundNext &= speed == 0f;
        footprintsSoFar = footprints;
    }

    /// <summary>Draws the effect in front of its backdrop into a picture.</summary>
    /// <param name="picture">The picture.</param>
    /// <param name="blend">How far the moment is between the last two steps.</param>
    public void DrawInto(DrawnPicture picture, float blend = 1f)
    {
        TakeMirrorOfRoad(Backdrop);

        if (IsChange)
        {
            TakeMirrorOfRoad(ChangesFrom);
            changeShow.Prepare(new ScreenSize(picture.Texture.Width, picture.Texture.Height), Chance, drawBefore);
        }

        picture.Draw(draw, blend);
    }

    /// <summary>Takes what a wet road mirrors. It has to be done before the picture of the effect is begun.</summary>
    private void TakeMirrorOfRoad(BackdropKind? place)
    {
        if (FindSpace(place) is SpaceEntry space && backdrops.FindRoad(space) is StreetRoad road && !road.IsMirrorTaken(HasWeather))
        {
            road.TakeMirror(CreateDrawing(space), HasWeather);
        }
    }

    /// <summary>Gives what draws a place without an effect.</summary>
    private Action<Frame> CreateDrawing(SpaceEntry space)
    {
        return frame =>
        {
            frame.UseCamera(new Camera { View = CameraView.Perspective });
            frame.UseBrightLight(usualBrightLight);
            spaceView.UseLight(frame, space, getsDark: false, HasWeather);
            backdrops.DrawSpace(frame, space, hasLamps: true, HasWeather);
        };
    }

    /// <summary>Draws the effect in front of its backdrop. For a change, call <see cref="DrawInto"/>.</summary>
    public void Draw(Frame frame)
    {
        if (file is null)
        {
            return;
        }

        DrawPicture(frame, !IsChange ? Backdrop : changeShow.IsBefore ? Before : After);

        if (IsChange)
        {
            changeShow.Use(frame);
        }

        if (screen is not null)
        {
            screen.Use(frame);

            if (ShowsTexts)
            {
                SampleTexts.DrawGame(frame, backdrops.Training.Words);
            }
        }
    }

    /// <summary>Draws a backdrop and everything in front of it, or a menu for null.</summary>
    private void DrawPicture(Frame frame, BackdropKind? kind)
    {
        if (kind is not BackdropKind shown)
        {
            SampleTexts.DrawMenu(frame, backdrops.Training.Words);
            return;
        }

        BackdropKind chosen = Backdrop;
        Backdrop = shown;
        UseMood();

        if (Space is SpaceEntry space)
        {
            DrawSpace(frame, space);
        }
        else
        {
            DrawFlat(frame);
        }

        Backdrop = chosen;
    }

    private void SetUp(EffectFile adjusted, ArtStyle style, BackdropKind backdrop)
    {
        bool isNewPlace = backdrop != Backdrop;

        if (isNewPlace)
        {
            movedPlace = null;
            movedSecondWay = null;
            pond = null;
            tones = backdrop == BackdropKind.Tones ? new TonesScene() : null;
            rooms = backdrop == BackdropKind.Rooms ? new RoomsScene(backdrops.File.Rooms, backdrops.RoomPictures) : null;
            spaceView.PutBack();
        }

        file = adjusted;
        Backdrop = backdrop;
        Player = GetPlayer(backdrop);
        HasLamp = show?.HasLamp ?? HasLampPart(adjusted);
        NeedsDirection = adjusted.Parts?.Any(FollowsDirection) ?? false;
        ArtStyle fitting = FitStyle(style, backdrop);
        usedStyle = fitting;

        // The parts of a thunderstorm are one strike of lightning, which the weather starts.
        // In a scene, the parts of every effect are started by the scene.
        bool playsParts = show is null && adjusted.Parts is { Count: > 0 } && adjusted.Weather?.Lightning is null;
        effect = playsParts ? new Effect(adjusted, fitting) : null;

        Figures?.SetUp(adjusted, effect!, fitting);

        mood = adjusted.Mood is null ? null : new EffectMood(adjusted);
        sky = adjusted.Sky is null ? null : new EffectSky(adjusted);
        brightLight = adjusted.BrightLight is null ? null : new EffectBrightLight(adjusted, StepsPerSecond);
        blur = adjusted.Blur is null ? null : new EffectBlur(adjusted);
        screen = adjusted.Screen is null ? null : new EffectScreen(adjusted);
        change = adjusted.Change is null ? null : new EffectChange(adjusted);
        SetUpWater(isNewPlace, adjusted, fitting);
        SetUpMaterial(adjusted);
        SetUpWeather(isNewPlace, adjusted);
        SetUpMeadow(isNewPlace, adjusted);
        SetUpMarks(isNewPlace, adjusted);
        SetUpPond(adjusted, fitting);
        tones?.SetUp(adjusted, Chance);
        rooms?.SetUp(adjusted);

        if (change is not null)
        {
            changeShow.SetUp(change);
            ChangesFrom = ChangesFrom != backdrop ? ChangesFrom : backdrop == BackdropKind.Place ? BackdropKind.Street : BackdropKind.Place;
        }
    }

    private void SetUpWater(bool isNewPlace, EffectFile adjusted, ArtStyle style)
    {
        if (Space?.Water is not SpaceWaterEntry entry)
        {
            water = null;
            return;
        }

        water = isNewPlace || water is null ? new WaterScene(backdrops, entry, graphics) : water;
        water.SetUp(adjusted, effect, style);
    }

    private void SetUpPond(EffectFile adjusted, ArtStyle style)
    {
        if (Backdrop != BackdropKind.Pond)
        {
            pond = null;
        }
        else if (pond is null)
        {
            string usual = backdrops.File.Pond.Water.Usual;
            pond = new PondScene(backdrops.Pond, wanted => backdrops.ReadSideWater(usual, wanted), adjusted, style);
        }
        else
        {
            pond.Change(adjusted, style);
        }
    }

    private void SetUpMaterial(EffectFile adjusted)
    {
        if (Space?.Material is not SpaceMaterialEntry entry)
        {
            wearing = null;
            return;
        }

        if (!materialScenes.TryGetValue(entry, out wearing))
        {
            wearing = new MaterialScene(entry, graphics);
            materialScenes.Add(entry, wearing);
        }

        wearing.SetUp(adjusted);
    }

    private void SetUpWeather(bool isNewPlace, EffectFile adjusted)
    {
        if (adjusted.Weather is null || Space is not SpaceEntry space)
        {
            weather = null;
            return;
        }

        if (isNewPlace || weather is null)
        {
            weather = new WeatherScene(adjusted);
        }
        else
        {
            weather.Change(adjusted);
        }

        // Only one place can mirror the world itself, and the road is flat.
        weather.MirrorArea = backdrops.FindRoad(space)?.Area;
    }

    private void SetUpMeadow(bool isNewPlace, EffectFile adjusted)
    {
        meadow = Space?.Meadow is not SpaceMeadowEntry entry ? null
            : isNewPlace || meadow is null ? new MeadowScene(backdrops, entry) : meadow;
        meadow?.SetUp(adjusted);
        LetWindBlow();
    }

    private void SetUpMarks(bool isNewPlace, EffectFile adjusted)
    {
        if (meadow is null && adjusted.Marks is null)
        {
            marks = null;
            return;
        }

        marks = isNewPlace || marks is null ? new MarksScene(Space?.Walk, meadow) : marks;
        marks.SetUp(adjusted);
    }

    /// <summary>Takes what flies along with the wind of the place, or with none.</summary>
    private void LetWindBlow()
    {
        if (meadow is not null)
        {
            Player.UseWind(meadow.Wind);
            weather?.BlowWith(meadow.Wind);
        }
        else if ((weather?.Wind ?? pond?.Weather?.Wind?.Wind) is Wind wind)
        {
            Player.UseWind(wind);
        }
        else
        {
            Player.UseWind(Vector3.UnitX, 0f);
        }
    }

    private EffectPlayer GetPlayer(BackdropKind backdrop)
    {
        ParticleView view = backdrop switch
        {
            BackdropKind.Place => ParticleView.FromAbove,
            BackdropKind.Dark or BackdropKind.Bright or BackdropKind.Shop or BackdropKind.Pond => ParticleView.Flat,
            _ => ParticleView.Space,
        };

        if (!players.TryGetValue(view, out EffectPlayer? player))
        {
            player = new EffectPlayer(graphics, view, mostThings);
            players.Add(view, player);
        }

        return player;
    }

    private void Repeat()
    {
        if (ChangesChance)
        {
            TakeNewChance();
        }

        // Rings and what floats go on.
        BeginAgain();
    }

    private void RepeatChange()
    {
        bool goesBack = !changeShow.GoesBack;
        Repeat();
        changeShow.Restart(goesBack);
    }

    private void CatchUp(float wantedSeconds)
    {
        // What is skipped over is not felt.
        feel.Vibration = null;

        while (seconds < wantedSeconds)
        {
            StepEffect(StepSeconds);
        }
    }

    private void StepEffect(float stepSeconds)
    {
        seconds += stepSeconds;

        if (Figures is IEffectScene figures)
        {
            figures.Step(feel.IsFrozen ? 0f : stepSeconds);
        }
        else
        {
            FollowPath();
        }

        if (endsAt is float end && OwnSeconds >= end)
        {
            playing.End();
        }

        Player.IsCalm = IsCalm;
        show?.Step(Player, seconds, FindGroundOfScene(), Chance);
        StepWeather(stepSeconds);
        tones?.Step(stepSeconds);
        rooms?.Step(stepSeconds);
        Player.Step(stepSeconds);
        feel.Step(stepSeconds, HasFeel ? Player.Wishes : []);
        StepSurroundings(stepSeconds);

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

        if (!isPlaceHeld)
        {
            meadow?.Step(stepSeconds);
            marks?.Step(stepSeconds);
            water?.Step(stepSeconds, IsCalm);
            wearing?.Step(stepSeconds);
            StepSky(stepSeconds);
        }

        if (screen is not null)
        {
            screen.IsCalm = IsCalm;
            screen.Step(stepSeconds);
        }

        if (IsChange && changeShow.Step(stepSeconds))
        {
            NewSound = change!.SoundName;
        }

        if (blur is not null)
        {
            blur.Step(stepSeconds);
            MoveFocus(blur, stepSeconds);
        }
    }

    private void StepWeather(float stepSeconds)
    {
        if (weather is not null && !isPlaceHeld)
        {
            Camera camera = AimSpaceCamera();
            weather.Step(stepSeconds, spaceView.Eye, camera.Target, Player, IsCalm);
        }

        if (!isPlaceHeld)
        {
            pond?.Step(stepSeconds, pondView ?? new Vector2(pond.ViewHeight * 1.8f, pond.ViewHeight), Player, IsCalm);
        }
    }

    private void StepSky(float stepSeconds)
    {
        if (sky is not null)
        {
            sky.IsCalm = IsCalm;
            sky.Step(stepSeconds);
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
        FollowPath();
    }

    private static bool FollowsDirection(EffectPart part)
    {
        return !EffectTimes.IsOff(part)
            && part is FlyingPart { ForwardSpeed: not null } or LampPart { RaisedDegrees: not null, AimDegrees: null } or BeamPart or ShapePart { OnWall: true };
    }

    private Vector3 FindOnPath(float moment)
    {
        return EffectPath.Find(path, Place, SecondWay, PathSpeed, moment, isUpright: Space is null && Backdrop != BackdropKind.Place);
    }

    /// <summary>Moves the effect along its path, and points it where it goes or to the second point.</summary>
    private void FollowPath()
    {
        const float Moment = 0.01f;

        if (Spot == EffectSpot.Viewer && Space is not null)
        {
            AimSpaceCamera();
            playing.MoveTo(spaceView.Eye);
            return;
        }

        Vector3 here = FindOnPath(seconds);
        Vector3 ahead = path == EffectPathKind.StandsStill ? SecondWay : FindOnPath(seconds + Moment) - here;
        playing.MoveTo(here);

        // At a turning point, the two moments can be at the same place.
        if (ahead.LengthSquared() > 0f)
        {
            playing.PointAlong(ahead);
        }

        if (path == EffectPathKind.StandsStill)
        {
            playing.ReachTo(here + SecondWay);
        }
    }

    /// <summary>Hits the effect in the middle of the side that looks to the other figure.</summary>
    public void HitMiddle()
    {
        if (CanBeHit)
        {
            duel.HitMiddle();
        }
    }

    /// <summary>Throws something into the water: a ball that floats, or what makes a ring. Where there is no water, nothing happens.</summary>
    /// <param name="spot">The spot in the view, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    /// <returns>Whether there was water.</returns>
    public bool TouchWaterAt(Vector2 spot, ScreenSize view)
    {
        return water?.FindClicked(AimSpaceCamera(), spot, view) is Vector2 place && water.Touch(place);
    }

    /// <summary>Throws something into the water where the camera looks.</summary>
    public bool TouchWaterInMiddle()
    {
        return water?.Touch(FindMiddleOfWater()) ?? false;
    }

    /// <summary>Touches something at the flat pond, such as the water into which the figure then jumps.</summary>
    /// <param name="spot">The spot in the view, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    /// <returns>Whether something happened.</returns>
    public bool TouchPondAt(Vector2 spot, ScreenSize view)
    {
        return pond is not null && AimFlatCamera(view).ScreenToWorld(spot, view) is Vector3 place && pond.Touch(new Vector2(place.X, place.Y));
    }

    /// <summary>Touches what the camera of the flat pond looks at.</summary>
    public void TouchPondInMiddle()
    {
        pond?.Touch(pond.Middle - Vector2.UnitX);
    }

    /// <summary>Holds the ball of the meadow, when it is there.</summary>
    /// <param name="spot">The spot in the view, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    /// <returns>Whether the ball was there.</returns>
    public bool HoldBall(Vector2 spot, ScreenSize view)
    {
        bool isThere = meadow?.IsOnBall(AimSpaceCamera(), spot, view) ?? false;

        if (isThere)
        {
            meadow!.PullBall(AimSpaceCamera(), spot, view);
        }

        return isThere;
    }

    /// <summary>Pulls the ball to a spot of the view.</summary>
    public void PullBall(Vector2 spot, ScreenSize view)
    {
        meadow?.PullBall(AimSpaceCamera(), spot, view);
    }

    /// <summary>Lets the ball go, which rolls on.</summary>
    public void LetBallGo()
    {
        if (meadow is not null)
        {
            meadow.Ball.Target = null;
        }
    }

    /// <summary>Pushes the ball away from the camera, for somebody without a mouse.</summary>
    public void KickBall()
    {
        const float Speed = 5f;

        if (meadow is not null)
        {
            AimSpaceCamera();
            Vector3 way = meadow.Ball.Position - spaceView.Eye;
            meadow.Ball.Kick(Vector2.Normalize(new Vector2(way.X, way.Z)) * Speed);
        }
    }

    /// <summary>Begins to leave marks in the ground with the mouse.</summary>
    /// <param name="spot">The spot in the view, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    /// <returns>Whether there is ground that can show them.</returns>
    public bool BeginMarks(Vector2 spot, ScreenSize view)
    {
        return marks?.BeginDrawing(AimSpaceCamera(), spot, view) ?? false;
    }

    /// <summary>Leaves marks up to a spot of the view. Call it once in every step.</summary>
    public void DrawMarks(Vector2 spot, ScreenSize view)
    {
        marks?.DrawTo(AimSpaceCamera(), spot, view);
    }

    /// <summary>Turns the camera around the water or the things that wear a material.</summary>
    /// <param name="way">How far the mouse went, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    public void TurnCamera(Vector2 way, ScreenSize view)
    {
        const float DegreesForWholeHeight = 120f;

        if (pond is not null)
        {
            float unitsPerPixel = FindViewHeight(view) / view.Height;
            pond.Turn(new Vector2(-way.X, way.Y) * unitsPerPixel);
            return;
        }

        Vector2 degrees = way / view.Height * DegreesForWholeHeight;
        spaceView.Turn(-degrees.X, degrees.Y);
    }

    /// <summary>Gives the X and Z of the spot at which the camera looks.</summary>
    private Vector2 FindMiddleOfWater()
    {
        return new Vector2(Space!.Camera.TargetX ?? 0f, Space.Camera.TargetZ ?? 0f);
    }

    /// <summary>Hits the effect at a place of the view, as something in a game would hit a shield.</summary>
    /// <param name="spot">The spot in the view, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    /// <returns>Whether something was there.</returns>
    public bool HitAt(Vector2 spot, ScreenSize view)
    {
        if (!CanBeHit)
        {
            return false;
        }

        if (Space is not null)
        {
            // Any two points of the line below the mouse do, as long as the first one is nearer.
            const float NearZ = 0.5f;
            Camera camera = AimSpaceCamera();
            Vector3? near = camera.ScreenToWorld(spot, view, NearZ);
            Vector3? far = camera.ScreenToWorld(spot, view, -NearZ);

            return near is Vector3 first && far is Vector3 second
                && (camera.GetDistance(first, view) < camera.GetDistance(second, view) ? duel.HitAlong(first, second) : duel.HitAlong(second, first));
        }

        if (AimFlatCamera(view).ScreenToWorld(spot, view) is not Vector3 place)
        {
            return false;
        }

        // Seen from above, height goes up the picture as well.
        float depth = Backdrop == BackdropKind.Place ? FindTrainingSpot().Y : 0f;
        Vector3 found = new(place.X, place.Y - depth, depth);
        return duel.HitAlong(found, found);
    }

    /// <summary>Whether a point of the house is the listener. When the noise moves by itself, that is the only one.</summary>
    private bool IsListener(StagePoint point)
    {
        return point == StagePoint.Second || rooms!.MovesByItself;
    }

    private Vector3 FindPoint(StagePoint point)
    {
        if (rooms is not null)
        {
            return new Vector3(IsListener(point) ? rooms.ListenerPlace : rooms.NoisePlace, 0f);
        }

        return Place + (point == StagePoint.Second ? SecondWay : FindLampOffset());
    }

    private void SetPoint(StagePoint point, Vector3 place)
    {
        if (rooms is not null)
        {
            rooms.Move(IsListener(point), new Vector2(place.X, place.Y));
            return;
        }

        if (point == StagePoint.Place)
        {
            MoveTo(place - FindLampOffset());
            return;
        }

        float farthest = backdrops.File.FarthestMove;
        Vector3 way = Vector3.Clamp(place - Place, new Vector3(-farthest), new Vector3(farthest));
        movedSecondWay = way.Length() < LeastSecondWay ? movedSecondWay : way;
        FollowPath();
    }

    private Vector3 FindLampOffset()
    {
        Vector3 sum = Vector3.Zero;
        int count = 0;

        foreach (EffectPart part in file?.Parts ?? [])
        {
            if (part is LampPart && !EffectTimes.IsOff(part))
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

    /// <summary>How much of the width must be seen, so that a weapon that shoots far fits into a narrow view, or null when there is none.</summary>
    private float? WidthOfTraining => Figures?.Width + RoomBesideTraining;

    /// <summary>Gives the camera of the place that is seen.</summary>
    internal Camera AimSpaceCamera(float blend = 1f)
    {
        if (Space is SpaceEntry space)
        {
            (float, float)? seen = file?.Height is float height ? (FindBottom(height), height) : Figures is not null ? (0f, HeightOfTraining) : null;
            spaceView.Camera.MinimumViewWidth = null;
            spaceView.Aim(FindCamera(space), blend, seen);
            spaceView.Camera.MinimumViewWidth = WidthOfTraining;
        }

        return spaceView.Camera;
    }

    private CameraEntry FindCamera(SpaceEntry space)
    {
        return Backdrop == BackdropKind.CloseUp ? backdrops.File.CloseUp
            : file?.Marks is not null && space.Walk is WalkEntry walk ? walk.Camera
            : file?.Sky is { IsPainted: true } || file?.Weather?.Lightning is not null ? space.SkyCamera ?? space.Camera
            : space.Camera;
    }

    /// <summary>Gives the spot on the ground between a figure and a post. In a flat world without a ground of its own, the second number is its height.</summary>
    private Vector2 FindTrainingSpot()
    {
        SpotEntry place = backdrops.File.Place.Effect;
        return Backdrop == BackdropKind.Place ? new Vector2(place.X, place.Y) : new Vector2(0f, Space is null ? FlatGround : 0f);
    }

    /// <summary>A waterfall falls the way that the river goes.</summary>
    private Vector3 FindUsualSecondWay()
    {
        return Spot == EffectSpot.Waterfall && water?.Fall is RiverPlace fall
            ? new Vector3(fall.Direction.X, 0f, fall.Direction.Y) * UsualSecondWay.Length()
            : UsualSecondWay;
    }

    /// <summary>What falls into water begins on its surface, and a waterfall at its foot.</summary>
    private Vector3 FindPlaceOnWater(WaterScene scene)
    {
        if (Spot == EffectSpot.Waterfall && scene.Fall is RiverPlace fall)
        {
            return fall.Position;
        }

        Vector2 middle = FindMiddleOfWater();
        return new Vector3(middle.X, scene.FindWater(middle)?.Height ?? 0f, middle.Y);
    }

    private Vector3 FindUsualPlace()
    {
        if (water is not null)
        {
            return FindPlaceOnWater(water);
        }

        SpotEntry place = backdrops.File.Place.Effect;
        PropsEntry props = backdrops.File.Props;

        // Something in the air has a height for each place. Everything else is as high above the ground as what it stands on.
        (Vector2 aside, float? height) = Spot switch
        {
            EffectSpot.Ground when BeginsAtItsPlace => (new Vector2(PlaceOfWarnings, 0f), 0f),
            EffectSpot.Ground or EffectSpot.House or EffectSpot.Meadow => (Vector2.Zero, 0f),
            _ when IsWaterSpot(Spot) => (Vector2.Zero, 0f),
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
        if (show is not null && pond is null)
        {
            return Vector3.Zero;
        }

        if (rooms is not null)
        {
            return new Vector3(rooms.Middle, 0f);
        }

        if (pond is not null)
        {
            float pixels = backdrops.File.Pond.PixelsPerUnit;
            return new Vector3(MathF.Round(pond.Middle.X * pixels), MathF.Round(pond.Middle.Y * pixels), 0f) / pixels;
        }

        if (Figures is not null && Backdrop == BackdropKind.Place)
        {
            const float MiddleOfFigure = 1.25f;
            Vector2 spot = FindTrainingSpot();
            float grid = backdrops.File.Place.PixelsPerUnit;
            return new Vector3(MathF.Round(spot.X * grid), MathF.Round((spot.Y + MiddleOfFigure) * grid), 0f) / grid;
        }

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

    /// <summary>The spot from which a scene counts where its effects are.</summary>
    private Vector3 FindGroundOfScene()
    {
        if (pond is not null)
        {
            return new Vector3(pond.Middle, 0f);
        }

        return Space is null ? new Vector3(0f, FlatGround, 0f) : Vector3.Zero;
    }

    /// <summary>Where the ground is on a flat wall, which has none of its own.</summary>
    private float FlatGround => FittingViewHeight * (GroundShare - 0.5f) - (Spot is EffectSpot.Post ? backdrops.File.Props.Post.Height * 0.7f : 0f);

    private void UseMood()
    {
        world.LightColor = FindLight();
        world.Mood = sky?.Mood ?? ColorMood.None;
        world.DarkCorners = 0f;
        mood?.Apply(world);
    }

    private Color FindLight()
    {
        return Backdrop switch
        {
            // Figures must be seen before a lamp shines on them.
            BackdropKind.Dark when HasLamp => Color.Blend(backdrops.File.Dark.Light, Color.White, Figures is null ? 0f : LightOnFigures),
            BackdropKind.Pond when pond is not null => pond.FindLight(Color.White),
            BackdropKind.Bright => backdrops.File.Bright.Light,
            BackdropKind.Shop when HasLamp => Color.Blend(backdrops.File.Shop.Wall.Light, Color.White, Figures is null ? 0f : LightOnFigures),
            BackdropKind.Place when HasLamp => backdrops.File.Place.DuskLight,
            _ => Color.White,
        };
    }

    private void DrawFlat(Frame frame)
    {
        if (tones is not null)
        {
            tones.Draw(frame, backdrops, hasWords: ShowsTexts);
            return;
        }

        if (rooms is not null)
        {
            frame.UseCamera(AimFlatCamera(frame.ScreenSize));
            rooms.Draw(frame, backdrops, hasWords: ShowsTexts);
            return;
        }

        frame.Clear(Color.Black);
        frame.UseCamera(AimFlatCamera(frame.ScreenSize));
        feel.Show(frame, frame.Blend, world);
        frame.UseEffects(world);
        brightLight?.Use(frame);

        if (Backdrop == BackdropKind.Place)
        {
            backdrops.DrawPlace(frame, hasFigure: Figures is null);
            backdrops.DrawFlatProps(frame, Spot, new Vector2(backdrops.File.Place.Effect.X, backdrops.File.Place.Effect.Y));
            DrawLampOfPlace(frame);
        }
        else if (pond is not null)
        {
            float height = flatCamera.ViewHeight;
            pondView = new Vector2(height * frame.ScreenSize.Width / frame.ScreenSize.Height, height);
            pond.Draw(frame, new Vector2(flatCamera.Target.X, flatCamera.Target.Y), pondView.Value);
        }
        else if (Backdrop == BackdropKind.Shop)
        {
            backdrops.DrawShop(frame, FlatGround, isLit: HasLamp);
        }
        else
        {
            backdrops.DrawWall(frame, Backdrop == BackdropKind.Dark ? backdrops.File.Dark : backdrops.File.Bright, isLit: HasLamp);
            backdrops.DrawFlatProps(frame, Spot, new Vector2(0f, FlatGround));

            if (show?.Scene.Crowd is SceneCrowdEntry crowd)
            {
                Vector2 ground = new(0f, FlatGround);
                float viewWidth = flatCamera.ViewHeight * frame.ScreenSize.AspectRatio;
                backdrops.Crowd.Draw(frame, crowd, ground.Y, show.Lanterns.Select(lantern => ground + lantern), viewWidth);
            }
        }

        Figures?.Draw(frame, backdrops, TrainingLayer);

        Player.Draw(frame, frame.Blend);
    }

    /// <summary>Pixel art looks right only when each of its pixels covers the same whole number of pixels of the screen.</summary>
    internal float FindViewHeight(ScreenSize size)
    {
        if (rooms is not null)
        {
            return rooms.FindViewHeight(size);
        }

        float wanted = pond?.ViewHeight ?? FittingViewHeight;

        if (Backdrop != BackdropKind.Place && pond is null)
        {
            return wanted;
        }

        float pixelsPerUnit = pond is not null ? backdrops.File.Pond.PixelsPerUnit : backdrops.File.Place.PixelsPerUnit;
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
        feel.Show(frame, frame.Blend, world);
        frame.UseEffects(world);

        if (sky is null && space is { Meadow: not null, Sky: SkyEntry usualSky } && meadow is not null)
        {
            meadow.UseSky(frame, spaceView.FindLight(space, getsDark: false), usualSky, HasWeather);
            weather?.Use(frame, meadow.Sky.Sky, meadow.Sky.Haze, meadow.Sky.Light);
        }
        else if (sky is null)
        {
            spaceView.UseLight(frame, space, getsDark: brightLight?.BrightLight.Eyes is not null, HasWeather, show?.Scene.IsEvening ?? false);
            weather?.Use(frame, spaceView.Sky, spaceView.Haze, spaceView.Light);
        }
        else
        {
            sky.Light.ShadowDistance = space.Sun.ShadowDistance;
            sky.Use(frame);
        }

        if (brightLight is not null)
        {
            brightLight.Use(frame);
        }
        else if ((space.HasBrightLight ?? false) || file?.Sky is { IsPainted: true })
        {
            frame.UseBrightLight(usualBrightLight);
        }

        blur?.Use(frame);

        // While a change shows two places, the marks belong only to the one that was chosen.
        bool showsMarks = marks is not null && (space.Meadow is not null || space.Walk is not null);

        if (showsMarks)
        {
            frame.UseGroundMemory(marks!.Memory);
        }

        backdrops.DrawSpace(frame, space, hasLamps: !((space.LampsMakeRoom ?? false) && CountCones(file!) > 0), HasWeather);
        backdrops.DrawSolidProps(frame, Spot);

        foreach (SolidEntry thing in show?.Scene.Things ?? [])
        {
            backdrops.DrawSolid(frame, thing);
        }

        // While a change shows two places, the water belongs only to the one that was chosen.
        if (space.Water is not null)
        {
            water?.DrawGround(frame);
            water?.Draw(frame);
        }

        if (space.Material is not null)
        {
            wearing?.Draw(frame, HasMarks ? GroundMarks.InGround : GroundMarks.None);
        }

        if (space.Meadow is not null)
        {
            meadow?.Draw(frame, Spot == EffectSpot.Meadow && Player.EffectCount > 0 ? FindOnPath(seconds) : null, HasWeather);
        }

        if (showsMarks)
        {
            marks!.Draw(frame, backdrops, spaceView.Eye);
        }

        Figures?.Draw(frame, backdrops, layer: 0);

        Player.Draw(frame, frame.Blend);
    }
}
