// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Halls;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws what only the hall of the Landlord has, and lets it be heard. In every other room it does nothing.</summary>
internal sealed class HallPicture
{
    private const float SoundVolume = 0.8f;

    /// <summary>How far apart the dust is along the foot of a wall, in tiles, and how large it is.</summary>
    private const float BetweenDust = 2.2f;
    private const float DustSize = 0.6f;

    /// <summary>While he digs, earth flies this often.</summary>
    private const float SecondsBetweenEarth = 0.16f;

    /// <summary>In tiles above the ground: about where a blow meets him.</summary>
    private const float BlockedHeight = 0.8f;

    /// <summary>More than this many would only hide each other.</summary>
    private const int MostClodsShown = 12;

    private readonly PushingWallsPicture walls;
    private readonly BellPicture bell;
    private readonly EffectPlayer player;
    private readonly SoundMixer mixer;
    private readonly Effect bellRings;
    private readonly Effect wallMoves;
    private readonly Effect blocked;
    private readonly Effect digs;
    private readonly Effect clodFalls;
    private readonly Sound wallComes;
    private readonly Sound wallStops;
    private readonly Sound won;
    private readonly int rows;
    private float secondsUntilEarth;
    private PushingWallPhase leftPhase;
    private PushingWallPhase rightPhase;

    /// <param name="look">How the hall looks.</param>
    /// <param name="roomLook">How all rooms look.</param>
    /// <param name="hall">The hall.</param>
    /// <param name="settings">How the walls and the bell work.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="player">What plays the effects.</param>
    /// <param name="shelf">The pictures.</param>
    /// <param name="devices">What draws and sounds.</param>
    public HallPicture(
        HallLookFile look, RoomLook roomLook, Room hall, HallFile settings, GameData data, EffectPlayer player, PictureShelf shelf, Engine.GameDevices devices)
    {
        this.player = player;
        mixer = devices.Mixer;
        rows = (int)hall.Size.Y - 2;
        walls = new PushingWallsPicture(look.Walls, settings.Walls, roomLook, rows, shelf, devices.Graphics);
        bell = new BellPicture(look.Bell, settings.Bell, shelf, devices.Graphics);
        bellRings = Read(look.Effects.Bell);
        wallMoves = Read(look.Effects.WallMoves);
        blocked = Read(look.Effects.Blocked);
        digs = Read(look.Effects.Digs);
        clodFalls = Read(look.Effects.ClodFalls);
        wallComes = Sound.Load(data, look.Sounds.WallComes);
        wallStops = Sound.Load(data, look.Sounds.WallStops);
        won = Sound.Load(data, look.Sounds.Won);

        Effect Read(string fileName)
        {
            Effect effect = Effect.Read(data, fileName, ArtStyle.Cartoon);
            player.Prepare(effect);
            return effect;
        }
    }

    /// <summary>Forgets the last visit.</summary>
    public void Clear()
    {
        leftPhase = PushingWallPhase.Rests;
        rightPhase = PushingWallPhase.Rests;
        secondsUntilEarth = 0f;
    }

    /// <summary>Shows what happened in a step.</summary>
    public void Step(RoomVisit visit, float seconds)
    {
        if (visit.Hall is not LandlordFight hall)
        {
            return;
        }

        if (hall.Bell.WasStruck)
        {
            _ = player.Start(bellRings, RoomShapes.ToWorld(hall.Bell.Place));
        }

        ShowWall(hall.Walls.Left, hall.Walls.LeftEdge, ref leftPhase);
        ShowWall(hall.Walls.Right, hall.Walls.RightEdge, ref rightPhase);
        ShowDigging(hall.Landlord, seconds);
        ShowBlockedBlow(visit);

        if (hall.HasJustEnded)
        {
            mixer.PlayEffect(won, SoundVolume);
            ShowEnd(visit);
        }
    }

    /// <summary>Draws what lies on the ground. Call it before everybody.</summary>
    public void DrawGround(Frame frame, RoomVisit visit, float blend)
    {
        if (visit.Hall is LandlordFight hall)
        {
            walls.DrawGround(frame, hall.Walls, blend);

            if (!hall.IsOver)
            {
                bell.DrawGround(frame, hall.Bell, hall.CanBeDazed);
            }
        }
    }

    public void Draw(Frame frame, RoomVisit visit, RoomView view, Camera camera, float blend)
    {
        if (visit.Hall is LandlordFight hall)
        {
            walls.Draw(frame, hall.Walls, blend);
            bell.Draw(frame, hall.Bell, visit.Feet, view, camera);
        }
    }

    private void ShowWall(PushingWall wall, float edge, ref PushingWallPhase shown)
    {
        if (wall.Phase == shown)
        {
            return;
        }

        shown = wall.Phase;

        if (shown is PushingWallPhase.Warns or PushingWallPhase.Stays)
        {
            mixer.PlayEffect(shown == PushingWallPhase.Warns ? wallComes : wallStops, SoundVolume);

            for (float row = 1f + (BetweenDust / 2f); row < rows + 1f; row += BetweenDust)
            {
                player.Start(wallMoves, RoomShapes.ToWorld(new Vector2(edge, row))).Adjust(size: DustSize, strength: 1f);
            }
        }
    }

    /// <summary>Earth flies above him, so that she sees where he is and where he comes.</summary>
    private void ShowDigging(Fighter? landlord, float seconds)
    {
        if (landlord is not { IsHidden: true })
        {
            secondsUntilEarth = 0f;
            return;
        }

        secondsUntilEarth -= seconds;

        if (secondsUntilEarth <= 0f)
        {
            secondsUntilEarth += SecondsBetweenEarth;
            player.Start(digs, RoomShapes.ToWorld(landlord.Feet)).PointAlong(Vector3.UnitY);
        }
    }

    private void ShowBlockedBlow(RoomVisit visit)
    {
        foreach (ref readonly FightEvent happened in visit.Fight.Events)
        {
            if (happened.Kind == FightEventKind.Blocked && happened.Fighter == visit.Hall!.Landlord)
            {
                _ = player.Start(blocked, RoomShapes.ToWorld(happened.Place, BlockedHeight));
                return;
            }
        }
    }

    /// <summary>Without him, his clods are only earth.</summary>
    private void ShowEnd(RoomVisit visit)
    {
        int count = 0;

        foreach (Enemy enemy in visit.Enemies.All)
        {
            if (enemy.Name != LandlordFight.LandlordName && count++ < MostClodsShown)
            {
                _ = player.Start(clodFalls, RoomShapes.ToWorld(enemy.Fighter.Middle));
            }
        }
    }
}
