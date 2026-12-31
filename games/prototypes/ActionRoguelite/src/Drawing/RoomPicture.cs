// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Enemies;
using Shvlchck.Engine;
using Shvlchck.FightViews;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.GroundSigns;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;
using Shvlchck.Particles;
using Shvlchck.SoundMaking;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws a room with everybody in it, and lets it be heard and felt. It never changes the rules.</summary>
internal sealed class RoomPicture
{
    /// <summary>A crowd that bursts needs more room than the usual effects.</summary>
    private const int MostThings = 4000;
    private const int MostEffects = 128;

    private const string HeartsFileName = "hearts.json";
    private const string SoundsFolder = "sounds/";

    private const float WaySoundVolume = 0.7f;

    private readonly RoomLookFile roomLook;
    private readonly SoftWallsPicture softWalls;
    private readonly GraphicsDevice graphics;
    private readonly SoundMixer mixer;
    private readonly PictureShelf shelf;
    private readonly ModelShelf models;
    private readonly Dictionary<string, Effect> lastingEffects;
    private readonly Sound waySound;
    private readonly WaysPicture ways;
    private readonly ThingsPicture things;
    private readonly ShotsPicture shots;
    private readonly FigurePainter painter;
    private readonly HeroineFigure heroine;
    private readonly PersonFigure visitor;
    private readonly float secondsOfVisitorsWords;
    private readonly EnemyFigures enemies;
    private readonly HolesPicture holes;

    private readonly AttackSigns signs;
    private readonly Footprints footprints;
    private readonly HeartsPicture hearts;
    private readonly EffectPlayer effects;
    private readonly EffectSounds sounds;
    private readonly Acoustics acoustics;
    private readonly RoomLookFile roomLooks;
    private readonly EffectFeel feel;
    private readonly FightShow show;
    private readonly HallPicture hall;
    private readonly VisitShow visitShow;
    private readonly WorldEffects worldEffects = new();
    private RoomScene? scene;
    private RoomVisit? shownVisit;
    private bool wereWaysOpen;
    private Func<Vector2, Vector2, bool>? isLineFree;

    /// <param name="roomLook">How rooms look.</param>
    /// <param name="look">How the figures look.</param>
    /// <param name="fightLook">How the fight looks.</param>
    /// <param name="nightLook">How the ways and the things in the rooms look.</param>
    /// <param name="supply">How bricks look.</param>
    /// <param name="bagLook">How things on the ground look.</param>
    /// <param name="hallLook">How the hall of the Landlord looks.</param>
    /// <param name="hallRoom">That hall.</param>
    /// <param name="files">What the files say about the fight.</param>
    /// <param name="mostSoftWalls">How many tiles that break the room with the most of them has.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="devices">What draws, sounds and vibrates.</param>
    /// <param name="words">The font of the numbers in the air.</param>
    public RoomPicture(
        RoomLookFile roomLook,
        LookFile look,
        FightLookFile fightLook,
        NightLookFile nightLook,
        SupplyLook supply,
        BagLookFile bagLook,
        HallLookFile hallLook,
        Room hallRoom,
        FightFiles files,
        int mostSoftWalls,
        GameData data,
        GameDevices devices,
        Font words)
    {
        this.roomLook = roomLook;

        graphics = devices.Graphics;
        mixer = devices.Mixer;
        shelf = new PictureShelf(data, graphics);
        shelf.Prepare(roomLook.Tunnels.Values.SelectMany(tunnel => tunnel.Look.ListPictures()));
        ModelsFile modelsFile = data.Read(ModelsFile.FileName, ModelsFile.Format);
        shelf.Prepare(modelsFile.ListPictures());
        models = new ModelShelf(modelsFile, shelf, graphics);
        softWalls = new SoftWallsPicture(mostSoftWalls, fightLook.SoftWalls, shelf, graphics);
        ways = new WaysPicture(nightLook.Ways, nightLook.Signs, shelf, graphics);
        things = new ThingsPicture(nightLook.Things, shelf, graphics);
        waySound = Sound.Load(data, nightLook.Ways.Sound);
        shots = new ShotsPicture(fightLook, supply, bagLook.TilesOnGround, files, shelf, graphics);
        painter = new FigurePainter(graphics);
        heroine = new HeroineFigure(look, FigureModel.Load(data, look.Heroine.Figure, look.Heroine.Movements, graphics));
        visitor = new PersonFigure(
            nightLook.Visitor, FigureModel.Load(data, nightLook.Visitor.Figure, nightLook.Visitor.Movements, graphics), startsAt: 0f);
        secondsOfVisitorsWords = nightLook.Texts.Seconds;
        enemies = new EnemyFigures(fightLook, files, data, graphics);
        holes = new HolesPicture(fightLook.Holes, files.Fight.Holes.TilesWide / 2f, data, graphics);

        signs = new AttackSigns(new SignPainter(fightLook.Signs, RoomShapes.ToWorld));
        footprints = new Footprints(fightLook.Effects.Footprints, data);
        hearts = new HeartsPicture(data, HeartsFileName, graphics) { ToWorld = place => RoomShapes.ToWorld(place) };
        effects = new EffectPlayer(graphics, ParticleView.Space, MostThings, MostEffects) { WordFont = words };

        // The rules stand still after a hit by themselves, so that a recorded fight always goes on in the same way.
        feel = new EffectFeel { CanFreeze = false, Vibration = devices.Vibration };
        SoundMaker maker = new(devices.Mixer);
        sounds = new EffectSounds(data, devices.Mixer, maker);
        acoustics = new Acoustics(data, devices.Mixer, maker, roomLook.Tunnels.Values);
        roomLooks = roomLook;

        foreach (string sound in data.FileNames.Where(name => name.StartsWith(SoundsFolder, StringComparison.Ordinal)))
        {
            sounds.Prepare(sound);
        }

        show = new FightShow(fightLook, data, effects, devices.Mixer, heroine, enemies);
        hall = new HallPicture(hallLook, roomLook.FindTunnel(roomLook.Levels.Count, RoomKinds.Hall).Look, hallRoom, files.Hall, data, effects, enemies, shelf, devices, acoustics);
        visitShow = new VisitShow(nightLook.Effects, data, effects);
        lastingEffects = roomLook.ListEffects().ToDictionary(name => name, name => Effect.Read(data, name));

        foreach (Effect effect in lastingEffects.Values)
        {
            effects.Prepare(effect);
        }
    }

    /// <summary>The pictures that all rooms and the page with the map share.</summary>
    public PictureShelf Shelf => shelf;

    /// <summary>The models that the rooms and the village share.</summary>
    public ModelShelf Models => models;

    /// <summary>Whether flashes and shaking are weak, because the player wants it.</summary>
    public bool IsCalm
    {
        get => effects.IsCalm;
        set => effects.IsCalm = value;
    }

    /// <summary>Moves the figures, flames, sparks and dust on by one step.</summary>
    /// <param name="run">The night with the room in which she is.</param>
    /// <param name="view">The camera and the light.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Step(NightRun run, RoomView view, float seconds)
    {
        RoomVisit visit = run.Visit;
        RoomScene current = Enter(run);
        acoustics.Listen(roomLooks.FindTunnel(run.Place.Level, run.Place.Kind), visit.Feet);

        // After a hit, everybody stands still, but what flies goes on. It also does on the way to the next room.
        if (!visit.IsFrozen && visit.End == VisitEnd.None && run.Cover == 0f)
        {
            StepFight(visit, view, seconds);
        }

        current.Step(view.LightEntry);
        softWalls.Step(seconds);
        ways.Step(visit.Ways, seconds);

        if (visit.Ways.AreOpen != wereWaysOpen)
        {
            wereWaysOpen = visit.Ways.AreOpen;
            mixer.PlayEffect(waySound, WaySoundVolume);
        }

        effects.Step(seconds);
        feel.Step(seconds, effects.Wishes);
        sounds.Play(effects.Wishes, acoustics.FindPlace);
    }

    /// <summary>What shows what waits for her, for tests.</summary>
    internal VisitShow VisitShow => visitShow;

    /// <summary>Shows that she chose an upgrade.</summary>
    /// <param name="visit">Where she is.</param>
    /// <param name="name">The name of the upgrade.</param>
    public void ShowUpgrade(RoomVisit visit, string name)
    {
        visitShow.ShowUpgrade(visit, name);
    }

    /// <summary>Lets her climb the rope while the menu after a night is open.</summary>
    /// <param name="visit">The visit that ended at the rope.</param>
    /// <param name="view">The camera.</param>
    /// <param name="seconds">How long the step is.</param>
    public void StepClimbing(RoomVisit visit, RoomView view, float seconds)
    {
        if (visit == shownVisit && visit.Room.FindPlace(RoomKinds.RopeMark) is Vector2 rope)
        {
            heroine.Climb(visit, rope, FindViewer(view), seconds);
        }
    }

    /// <summary>Draws everything.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="run">The night with the room in which she is.</param>
    /// <param name="view">The camera and the light.</param>
    /// <param name="blend">How far the drawn moment is between the last two steps.</param>
    public void Draw(Frame frame, NightRun run, RoomView view, float blend)
    {
        RoomVisit visit = run.Visit;
        RoomScene current = Enter(run);
        Camera camera = view.GetCamera(blend);
        worldEffects.DarkCorners = view.LightEntry.DarkCorners;
        worldEffects.Mood = view.LightEntry.CreateMood();
        frame.Clear(view.LightEntry.Background);
        frame.UseCamera(camera);
        feel.Show(frame, blend, worldEffects);
        frame.UseLight(view.Light);
        frame.UseEffects(worldEffects);
        visitShow.UseScreen(frame);
        frame.UseGroundMemory(footprints.Memory);

        // Whoever stands still must not tremble between the last two steps.
        FigureDrawing drawing = new(frame, view.Away, camera, visit.IsFrozen || run.Cover > 0f || visit.End != VisitEnd.None ? 1f : blend);
        current.Draw(frame);
        softWalls.Draw(frame, visit.SoftWalls, visit.Files.Extras.SeesWalls ? visit.Seconds : null);
        ways.Draw(frame, visit.Ways, current.Kinds, camera);
        things.Draw(frame, visit, view, camera);
        hall.DrawGround(frame, visit, drawing.Blend);
        hall.Draw(frame, visit, view, camera, drawing.Blend);
        holes.Draw(frame, drawing.Blend);
        signs.Draw(frame);
        shots.DrawGround(drawing, visit);
        DrawHeartsOnGround(frame, visit.Enemies.Things, drawing.Blend);
        shots.Draw(drawing, visit);
        enemies.Draw(drawing, painter, visit.Enemies.All);

        if (FindVisitor(visit) is Vector2 place)
        {
            visitor.Draw(drawing, painter, place);
        }

        heroine.Draw(drawing, painter, visit);
        effects.Draw(frame, blend);
    }

    /// <summary>Draws her hearts on the screen.</summary>
    public void DrawHearts(Frame frame, NightRun run)
    {
        hearts.Draw(frame, run.Health, run.MostHealth);
    }

    /// <summary>Everything that lies around is a heart, apart from the bricks.</summary>
    private void DrawHeartsOnGround(Frame frame, ReadOnlySpan<DroppedThing> lying, float blend)
    {
        for (int index = 0; index < lying.Length; index++)
        {
            if (lying[index].Name != RoomVisit.Brick)
            {
                hearts.DrawOnGround(frame, lying.Slice(index, 1), blend);
            }
        }
    }

    private void StepFight(RoomVisit visit, RoomView view, float seconds)
    {
        enemies.Forget(visit.Fight.Events);
        enemies.Step(visit, seconds);
        heroine.Step(visit, seconds);

        if (FindVisitor(visit) is Vector2 place)
        {
            bool isTalking = visit.HasFoundThing && visit.SecondsSinceFound < secondsOfVisitorsWords;
            visitor.Step(place, visit.Feet, FindViewer(view), isTalking, seconds);
        }

        holes.Step(visit.Holes.All, seconds);

        signs.Step(visit.Fight, visit.Enemies.All, isLineFree!);
        footprints.Step(visit, heroine.FootDown, seconds);

        if (heroine.FootDown is not null)
        {
            acoustics.Step();
        }
        show.Step(visit, view.GetCamera(1f), softWalls);
        hall.Step(visit);
        visitShow.Step(visit, IsCalm, seconds);
    }

    /// <summary>Finds where the quiet visitor stands, or null in a room without one.</summary>
    private static Vector2? FindVisitor(RoomVisit visit)
    {
        return visit.Room.FindPlace(RoomKinds.Visitor);
    }

    /// <summary>Finds where the viewer is, as a direction on the map.</summary>
    private static Vector2 FindViewer(RoomView view)
    {
        return RoomShapes.ToMap(-view.Away);
    }

    /// <summary>
    /// Makes the shapes of the room when she has just come into it, and frees those of the room before. So only one room is ever on the graphics card.
    /// </summary>
    private RoomScene Enter(NightRun run)
    {
        RoomVisit visit = run.Visit;

        if (scene is not null && shownVisit == visit)
        {
            return scene;
        }

        shownVisit = visit;
        isLineFree = visit.IsLineFree;
        enemies.Clear();
        signs.Clear();
        holes.Clear();
        footprints.Memory.Clear();
        show.Clear();
        hall.Clear();
        visitShow.Clear();
        feel.Clear();
        effects.Clear();
        effects.ClearMarks();
        heroine.Begin(visit);
        ways.Begin(visit.Ways);
        wereWaysOpen = visit.Ways.AreOpen;
        softWalls.Enter(visit.Room.SoftWalls);
        scene?.Dispose();
        scene = CreateScene(run);
        return scene;
    }

    /// <summary>Is apart from <see cref="Enter"/>, because what finds the kinds would make garbage in every step there.</summary>
    private RoomScene CreateScene(NightRun run)
    {
        TunnelLook tunnel = roomLook.FindTunnel(run.Place.Level, run.Place.Kind);

        return new RoomScene(run.Visit, tunnel, lastingEffects[tunnel.Torches.Effect], lastingEffects[tunnel.Air], effects, shelf, models, graphics)
        {
            Kinds = [.. run.Place.LeadsTo.Select(place => run.Plan.Places[place].Kind)],
        };
    }
}
