// 261231_code
// 261231_documentation
using Shvlchck.TrapViews;
using Shvlchck.Traps;
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Halls;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;
using Shvlchck.SoundMaking;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws what only the hall of the Landlord has, and lets it be heard. In every other room it does nothing.</summary>
internal sealed class HallPicture
{
    private const float SoundVolume = 0.8f;

    /// <summary>How far apart the dust is along the foot of a wall, in tiles, and how large it is.</summary>
    private const float BetweenDust = 2.2f;
    private const float DustSize = 0.6f;

    /// <summary>In tiles: he is this high, and a figure in the effects is two tiles high.</summary>
    private const float HeightOfLandlord = 2.3f;
    private const float HeightOfEffectFigure = 2f;

    /// <summary>He is wider than what digs in the library.</summary>
    private const float SizeOfMound = 1.4f;

    /// <summary>How large the paper is that flies when he is beaten.</summary>
    private const float SizeOfVictory = 1.2f;

    /// <summary>In tiles above the ground: about where a blow meets him.</summary>
    private const float BlockedHeight = 0.8f;

    /// <summary>More than this many would only hide each other.</summary>
    private const int MostClodsShown = 12;

    private readonly PushingWallsPicture walls;
    private readonly StruckBellPicture bell;
    private readonly EffectPlayer player;
    private readonly SoundMixer mixer;
    private readonly Effect bellRings;
    private readonly Effect wallMoves;
    private readonly Effect blocked;
    private readonly EnemyFigures enemies;
    private readonly Effect digs;
    private readonly Effect dazed;
    private readonly Effect nextStage;
    private readonly Effect beaten;
    private readonly Effect clodFalls;
    private readonly Acoustics acoustics;
    private readonly SoundRecipe wallComes;
    private readonly SoundRecipe wallStops;
    private readonly Sound won;
    private readonly int rows;
    private PlayingEffect mound;
    private PlayingEffect stars;
    private PushingWallPhase leftPhase;
    private PushingWallPhase rightPhase;

    /// <param name="look">How the hall looks.</param>
    /// <param name="roomLook">How all rooms look.</param>
    /// <param name="hall">The hall.</param>
    /// <param name="settings">How the walls and the bell work.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="player">What plays the effects.</param>
    /// <param name="enemies">The figures of the enemies.</param>
    /// <param name="shelf">The pictures.</param>
    /// <param name="devices">What draws and sounds.</param>
    /// <param name="acoustics">How it sounds below the ground.</param>
    public HallPicture(
        HallLookFile look, RoomLook roomLook, Room hall, HallFile settings, GameData data, EffectPlayer player, EnemyFigures enemies, PictureShelf shelf, Engine.GameDevices devices, Acoustics acoustics)
    {
        this.player = player;
        this.enemies = enemies;
        mixer = devices.Mixer;
        this.acoustics = acoustics;
        rows = (int)hall.Size.Y - 2;
        walls = new PushingWallsPicture(look.Walls, settings.Walls, roomLook, rows, shelf, devices.Graphics);
        bell = new StruckBellPicture(look.Bell, settings.Bell, shelf, devices.Graphics);
        bellRings = Read(look.Effects.Bell);
        wallMoves = Read(look.Effects.WallMoves);
        blocked = Read(look.Effects.Blocked);
        digs = Read(look.Effects.Digs);
        dazed = Read(look.Effects.Dazed);
        nextStage = Read(look.Effects.NextStage);
        beaten = Read(look.Effects.Won);
        clodFalls = Read(look.Effects.ClodFalls);
        wallComes = SoundRecipe.Read(data, look.Sounds.WallComes);
        wallStops = SoundRecipe.Read(data, look.Sounds.WallStops);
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
        mound.Stop();
        stars.Stop();
        mound = default;
        stars = default;
    }

    /// <summary>Shows what happened in a step.</summary>
    public void Step(RoomVisit visit)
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
        ShowDigging(hall.Landlord);
        ShowDazed(hall);
        ShowEvents(visit);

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
            bell.Draw(frame, hall.Bell, visit.Feet, view.Away, camera);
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
            acoustics.Play(shown == PushingWallPhase.Warns ? wallComes : wallStops, SoundVolume);

            for (float row = 1f + (BetweenDust / 2f); row < rows + 1f; row += BetweenDust)
            {
                player.Start(wallMoves, RoomShapes.ToWorld(new Vector2(edge, row))).Adjust(size: DustSize, strength: 1f);
            }
        }
    }

    /// <summary>A mound of earth runs above him, so that she sees where he is and where he comes.</summary>
    private void ShowDigging(Fighter? landlord)
    {
        if (landlord is not { IsHidden: true })
        {
            mound.End();
            mound = default;
            return;
        }

        Vector3 place = RoomShapes.ToWorld(landlord.Feet);

        if (!mound.IsPlaying)
        {
            mound = player.Start(digs, place);
            mound.Adjust(size: SizeOfMound);
        }

        mound.MoveTo(place);
    }

    /// <summary>Stars go around his head for as long as every blow counts.</summary>
    private void ShowDazed(LandlordFight hall)
    {
        if (!hall.IsDazed)
        {
            stars.End();
            stars = default;
            return;
        }

        Fighter landlord = hall.Landlord!;
        Vector3 middle = RoomShapes.ToWorld(landlord.Feet, HeightOfLandlord / 2f);

        if (!stars.IsPlaying)
        {
            stars = player.Start(dazed, middle);
            stars.Adjust(size: HeightOfLandlord / HeightOfEffectFigure);

            if (enemies.Find(landlord) is EnemyFigure figure)
            {
                stars.ShowOn(figure.Look);
            }
        }

        stars.MoveTo(middle);
    }

    private void ShowEvents(RoomVisit visit)
    {
        bool hasShownBlocked = false;

        foreach (ref readonly FightEvent happened in visit.Fight.Events)
        {
            if (happened.Fighter != visit.Hall!.Landlord)
            {
                continue;
            }

            if (happened.Kind == FightEventKind.StageBegan)
            {
                _ = player.Start(nextStage, RoomShapes.ToWorld(happened.Fighter.Feet));
            }
            else if (happened.Kind == FightEventKind.Blocked && !hasShownBlocked)
            {
                hasShownBlocked = true;
                _ = player.Start(blocked, RoomShapes.ToWorld(happened.Place, BlockedHeight));
            }
        }
    }

    /// <summary>Without him, his clods are only earth.</summary>
    private void ShowEnd(RoomVisit visit)
    {
        int count = 0;

        foreach (Enemy enemy in visit.Enemies.All)
        {
            if (enemy.Name == LandlordFight.LandlordName)
            {
                player.Start(beaten, RoomShapes.ToWorld(enemy.Fighter.Feet)).Adjust(size: SizeOfVictory);
            }
            else if (count++ < MostClodsShown)
            {
                _ = player.Start(clodFalls, RoomShapes.ToWorld(enemy.Fighter.Middle));
            }
        }
    }
}
