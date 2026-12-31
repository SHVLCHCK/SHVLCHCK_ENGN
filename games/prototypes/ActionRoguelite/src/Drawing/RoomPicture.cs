// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.FightViews;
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
    /// <summary>A number for the chance in effects that never end, so that every start of the game looks the same.</summary>
    private const int FirstChance = 1;

    /// <summary>A crowd that bursts needs more room than the usual effects.</summary>
    private const int MostThings = 4000;
    private const int MostEffects = 128;

    private const string HeartsFileName = "hearts.json";
    private const string SoundsFolder = "sounds/";

    private readonly Room room;
    private readonly RoomLookFile roomLook;
    private readonly RoomMeshes meshes;
    private readonly FigurePainter painter;
    private readonly HeroineFigure heroine;
    private readonly EnemyFigures enemies;
    private readonly HolesPicture holes;
    private readonly SoftWallsPicture softWalls;
    private readonly AttackSigns signs;
    private readonly Footprints footprints;
    private readonly HeartsPicture hearts;
    private readonly EffectPlayer effects;
    private readonly EffectSounds sounds;
    private readonly EffectFeel feel;
    private readonly FightShow show;
    private readonly PlayingEffect[] torches;
    private readonly WorldEffects worldEffects = new();
    private RoomVisit? shownVisit;
    private Func<Vector2, Vector2, bool>? isLineFree;

    /// <param name="room">The room.</param>
    /// <param name="roomLook">How rooms look.</param>
    /// <param name="look">How the figures look.</param>
    /// <param name="fightLook">How the fight looks.</param>
    /// <param name="files">What the files say about the fight.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="devices">What draws, sounds and vibrates.</param>
    /// <param name="words">The font of the numbers in the air.</param>
    public RoomPicture(Room room, RoomLookFile roomLook, LookFile look, FightLookFile fightLook, FightFiles files, GameData data, GameDevices devices, Font words)
    {
        this.room = room;
        this.roomLook = roomLook;
        GraphicsDevice graphics = devices.Graphics;
        
        meshes = new RoomMeshes(room, roomLook, data, graphics);
        painter = new FigurePainter(graphics);
        heroine = new HeroineFigure(look, files.Moves, data, graphics);
        enemies = new EnemyFigures(fightLook, files, data, graphics);
        holes = new HolesPicture(fightLook.Holes, files.Fight.Holes.TilesWide / 2f, data, graphics);
        softWalls = new SoftWallsPicture(room.SoftWalls, fightLook.SoftWalls, data, graphics);
        signs = new AttackSigns(new SignPainter(fightLook.Signs, RoomShapes.ToWorld));
        footprints = new Footprints(fightLook.Effects.Footprints, data);
        hearts = new HeartsPicture(data, HeartsFileName, graphics) { ToWorld = place => RoomShapes.ToWorld(place) };
        effects = new EffectPlayer(graphics, ParticleView.Space, MostThings, MostEffects) { WordFont = words };

        // The rules stand still after a hit by themselves, so that a recorded fight always goes on in the same way.
        feel = new EffectFeel { CanFreeze = false, Vibration = devices.Vibration };
        sounds = new EffectSounds(data, devices.Mixer);

        foreach (string sound in data.FileNames.Where(name => name.StartsWith(SoundsFolder, StringComparison.Ordinal)))
        {
            sounds.Prepare(sound);
        }

        show = new FightShow(fightLook, data, effects, heroine, enemies, softWalls);
        torches = StartTorches(data);
        effects.Start(
            Effect.Read(data, roomLook.Air), RoomShapes.ToWorld(room.Middle, roomLook.AirHeight), FirstChance);
    }

    /// <summary>Whether flashes and shaking are weak, because the player wants it.</summary>
    public bool IsCalm
    {
        get => effects.IsCalm;
        set => effects.IsCalm = value;
    }

    /// <summary>Moves the figures, flames, sparks and dust on by one step.</summary>
    /// <param name="visit">What happens in the room.</param>
    /// <param name="view">The camera and the light.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Step(RoomVisit visit, RoomView view, float seconds)
    {
        BeginIfNew(visit);

        // After a hit, everybody stands still, but what flies goes on.
        if (!visit.IsFrozen)
        {
            StepFight(visit, view, seconds);
        }

        foreach (PlayingEffect torch in torches)
        {
            torch.Adjust(size: roomLook.Torches.Size, strength: view.LightEntry.TorchStrength);
        }

        effects.Step(seconds);
        feel.Step(seconds, effects.Wishes);
        sounds.Play(effects.Wishes);
    }

    /// <summary>Draws everything.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="visit">What happens in the room.</param>
    /// <param name="view">The camera and the light.</param>
    /// <param name="blend">How far the drawn moment is between the last two steps.</param>
    public void Draw(Frame frame, RoomVisit visit, RoomView view, float blend)
    {
        BeginIfNew(visit);
        Camera camera = view.GetCamera(blend);
        worldEffects.DarkCorners = view.LightEntry.DarkCorners;
        frame.Clear(view.LightEntry.Background);
        frame.UseCamera(camera);
        feel.Show(frame, blend, worldEffects);
        frame.UseLight(view.Light);
        frame.UseEffects(worldEffects);
        frame.UseGroundMemory(footprints.Memory);

        // Whoever stands still must not tremble between the last two steps.
        FigureDrawing drawing = new(frame, view, camera, visit.IsFrozen ? 1f : blend);
        meshes.Draw(frame);
        softWalls.Draw(frame, visit.SoftWalls);
        holes.Draw(frame, drawing.Blend);
        signs.Draw(frame);
        hearts.DrawOnGround(frame, visit.Enemies.Things, drawing.Blend);
        enemies.Draw(drawing, painter, visit.Enemies.All);
        heroine.Draw(drawing, painter, visit);
        effects.Draw(frame, blend);
    }

    /// <summary>Draws her hearts on the screen.</summary>
    public void DrawHearts(Frame frame, RoomVisit visit)
    {
        hearts.Draw(frame, visit.Heroine.Health, visit.Heroine.MostHealth);
    }

    private void StepFight(RoomVisit visit, RoomView view, float seconds)
    {
        enemies.Forget(visit.Fight.Events);
        enemies.Step(visit.Enemies.All, seconds);
        heroine.Step(visit, seconds);
        holes.Step(visit.Holes.All, seconds);
        softWalls.Step(seconds);
        signs.Step(visit.Fight, visit.Enemies.All, isLineFree!);
        footprints.Step(visit, heroine.FootDown, seconds);
        show.Step(visit, view.GetCamera(1f));
    }

    /// <summary>Each visit begins with a room in which nothing happened yet.</summary>
    private void BeginIfNew(RoomVisit visit)
    {
        if (shownVisit == visit)
        {
            return;
        }

        shownVisit = visit;
        isLineFree = visit.Map.IsLineFree;
        enemies.Clear();
        signs.Clear();
        holes.Clear();
        softWalls.Restore();
        footprints.Memory.Clear();
        show.Clear();
        feel.Clear();
        effects.ClearMarks();
        heroine.Begin(visit);
    }

    private PlayingEffect[] StartTorches(GameData data)
    {
        Effect flame = Effect.Read(data, roomLook.Torches.Effect);

        return
        [
            .. room.Torches.Select((torch, index) =>
                effects.Start(flame, RoomMeshes.FindFlame(torch, roomLook.Torches), FirstChance + index)),
        ];
    }
}
