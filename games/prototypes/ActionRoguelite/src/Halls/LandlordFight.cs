// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Digging;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.ActionRoguelite.Halls;

/// <summary>
/// What only the fight against the Landlord has: he lets the walls of his hall come, digs in and comes up where she stands, and the bell dazes him.
/// Everything else about him is in the files for enemies and moves.
/// </summary>
internal sealed class LandlordFight
{
    /// <summary>His name in <c>enemies.json</c>, and the mark of the place where he begins.</summary>
    public const string LandlordName = "landlord";

    /// <summary>The part of a move with which the wall comes that is nearer to her.</summary>
    public const string OneWall = "one-wall";

    /// <summary>The part of a move with which both walls come.</summary>
    public const string BothWalls = "both-walls";

    /// <summary>The hidden part of a move while which he digs his way to her.</summary>
    public const string UnderGround = "under-ground";

    /// <summary>In tiles: how far around her he looks for a place to come up, and how far apart the places are that he tries.</summary>
    private const float FarthestFromHer = 3f;
    private const float BetweenPlaces = 0.25f;

    /// <summary>How far apart the bricks fall, in tiles, and by which angle each is farther around than the one before.</summary>
    private const float BetweenBricks = 0.35f;
    private const float AngleBetweenBricks = 2.4f;

    private readonly HallFile settings;
    private readonly Fight fight;
    private readonly EnemyGroup enemies;
    private readonly Fighter heroine;
    private readonly DugHoles holes;
    private readonly Enemy landlord;

    /// <param name="room">The hall.</param>
    /// <param name="settings">How it works.</param>
    /// <param name="fight">The fight.</param>
    /// <param name="enemies">Everybody who is against her.</param>
    /// <param name="map">The map of this visit, which the walls change.</param>
    /// <param name="heroine">The heroine.</param>
    /// <param name="holes">The holes that she digs.</param>
    /// <param name="secondsPerStep">How long one step is.</param>
    public LandlordFight(
        Room room, HallFile settings, Fight fight, EnemyGroup enemies, TileMap map, Fighter heroine, DugHoles holes, float secondsPerStep)
    {
        this.settings = settings;
        this.fight = fight;
        this.enemies = enemies;
        this.heroine = heroine;
        this.holes = holes;
        Walls = new PushingWalls(settings.Walls, map, secondsPerStep);
        Bell = new StruckBell(room.FindPlace(RoomKinds.BellMark)!.Value, settings.Bell, secondsPerStep);
        landlord = enemies.Add(LandlordName, room.FindPlace(LandlordName)!.Value);
    }

    public PushingWalls Walls { get; }

    public StruckBell Bell { get; }

    /// <summary>Whether he is beaten.</summary>
    public bool IsOver { get; private set; }

    /// <summary>Whether that happened in this step.</summary>
    public bool HasJustEnded { get; private set; }

    /// <summary>The Landlord, or null when he is beaten.</summary>
    public Fighter? Landlord => IsOver ? null : landlord.Fighter;

    /// <summary>Whether the bell dazes him right now, so that every blow counts.</summary>
    public bool IsDazed => Landlord?.Move == settings.Bell.Begins;

    /// <summary>How often the bell dazed him.</summary>
    public int DazedCount { get; private set; }

    /// <summary>Whether a blow on the bell would daze him now.</summary>
    public bool CanBeDazed => Bell.IsReady && Landlord is { IsHidden: false } him && him.Move != settings.Bell.Begins && Bell.IsNear(him);

    /// <summary>Finds what keeps a room from being the hall.</summary>
    public static string? FindMistake(TileMap map, HallFile settings)
    {
        return PushingWalls.FindMistake(map, settings.Walls.Tiles);
    }

    /// <summary>Checks what the files for fights have to say about him.</summary>
    /// <exception cref="ShvlchckException">Thrown when something is missing.</exception>
    public static void ThrowIfWrong(HallFile settings, EnemiesFile enemies, MovesFile moves, string enemiesFileName, string movesFileName)
    {
        if (!enemies.Enemies.TryGetValue(LandlordName, out EnemySettings? him) || him.Stages is null)
        {
            throw DataMistake.In(enemiesFileName, $"There has to be a boss '{LandlordName}' with 'stages'.");
        }

        if (him.GameBegins?.Contains(settings.Bell.Begins) != true)
        {
            throw DataMistake.In(enemiesFileName, $"'{LandlordName}' needs '{settings.Bell.Begins}' in 'gameBegins', because {HallFile.FileName} begins it with the bell.");
        }

        foreach ((string name, IReadOnlyList<MovePart> parts) in moves.Moves)
        {
            if (parts.Any(part => part is OwnPart { Name: UnderGround, IsHidden: not true }))
            {
                throw DataMistake.In(movesFileName, $"In '{name}', the part '{UnderGround}' needs 'isHidden', or he would slide over the ground.");
            }
        }
    }

    /// <summary>Lets time go on for the bell. Call it at the beginning of each step.</summary>
    public void BeginStep()
    {
        Bell.Step();
        HasJustEnded = false;
    }

    /// <summary>Lets one of her blows count for the bell.</summary>
    public void Strike(in HitArea area)
    {
        Bell.Strike(area, Landlord);

        if (Bell.HasDazed)
        {
            DazedCount++;
        }
    }

    /// <summary>Does what his moves ask for, and moves the walls with everybody who is in their way. Call it when everybody has walked.</summary>
    /// <param name="walker">What walks for her.</param>
    public void Step(Walker walker)
    {
        LetWallsCome();

        if (Landlord is { IsHidden: true })
        {
            FollowHer();
        }

        Walls.Step();
        bool hasRoom = Push(walker);

        foreach (Enemy enemy in enemies.All)
        {
            hasRoom &= Push(enemy);
        }

        holes.CloseOutside(Walls.LeftEdge, Walls.RightEdge);

        if (Walls.Settle(hasRoom))
        {
            enemies.UpdateAfterMapChange();
        }
    }

    /// <summary>Finds out whether he is beaten. Then the walls go back, his clods fall apart, and his pockets are empty. Call it after <see cref="Fight.EndStep"/>.</summary>
    public void EndStep()
    {
        if (IsOver || !landlord.Fighter.IsBeaten)
        {
            return;
        }

        IsOver = true;
        HasJustEnded = true;
        Walls.GoBack();

        foreach (Enemy enemy in enemies.All)
        {
            if (enemy != landlord && !enemy.Fighter.IsBeaten)
            {
                fight.Remove(enemy.Fighter);
            }
        }

        for (int brick = 0; brick < settings.Bricks; brick++)
        {
            (float sine, float cosine) = MathF.SinCos(brick * AngleBetweenBricks);
            Vector2 place = landlord.Fighter.Middle + (new Vector2(cosine, sine) * (BetweenBricks * MathF.Sqrt(brick)));
            _ = enemies.Drop(RoomVisit.Brick, Walls.IsLineFree(landlord.Fighter.Middle, place) ? place : landlord.Fighter.Middle);
        }
    }

    /// <summary>His stage, counted from 0.</summary>
    public int Stage => landlord.Fighter.Stage;

    /// <summary>Tells tools and models how the hall is.</summary>
    public void ReportState(GameState state)
    {
        state.Add("isOver", IsOver);
        state.Add("stage", landlord.Fighter.Stage + 1);
        state.Add("isDazed", IsDazed);
        state.Add("canBeDazed", CanBeDazed);
        state.Add("dazedCount", DazedCount);
        state.Add("bell", Bell.Place);
        state.Add("secondsUntilBell", Bell.SecondsUntilReady);
        state.Add("leftWall", Walls.Left.Phase);
        state.Add("rightWall", Walls.Right.Phase);
        state.Add("freeFrom", Walls.LeftEdge);
        state.Add("freeTo", Walls.RightEdge);
    }

    private void LetWallsCome()
    {
        foreach (FightEvent happened in fight.Events)
        {
            if (happened.Kind != FightEventKind.PartBegan || IsOver || happened.Fighter != landlord.Fighter || landlord.Fighter.Part is not OwnPart part)
            {
                continue;
            }

            if (part.Name == BothWalls)
            {
                _ = Walls.Begin(Walls.Left);
                _ = Walls.Begin(Walls.Right);
            }
            else if (part.Name == OneWall)
            {
                bool isSheLeft = heroine.Middle.X - Walls.LeftEdge < Walls.RightEdge - heroine.Middle.X;
                (PushingWall nearer, PushingWall farther) = isSheLeft ? (Walls.Left, Walls.Right) : (Walls.Right, Walls.Left);
                _ = Walls.Begin(nearer) || Walls.Begin(farther);
            }
        }
    }

    /// <summary>He comes up where she stands, or as near as there is room for him.</summary>
    private void FollowHer()
    {
        if (TryComeUp(heroine.Feet))
        {
            return;
        }

        const int Directions = 16;

        for (float tiles = BetweenPlaces; tiles <= FarthestFromHer; tiles += BetweenPlaces)
        {
            for (int direction = 0; direction < Directions; direction++)
            {
                (float sine, float cosine) = MathF.SinCos(direction * MathF.Tau / Directions);

                if (TryComeUp(heroine.Feet + (new Vector2(cosine, sine) * tiles)))
                {
                    return;
                }
            }
        }
    }

    private bool TryComeUp(Vector2 feet)
    {
        return Walls.FindPush(feet.X, landlord.Fighter.Body.X / 2f) == 0f && enemies.TryMoveTo(landlord, feet);
    }

    /// <returns>Whether there was room.</returns>
    private bool Push(Walker walker)
    {
        float push = Walls.FindPush(heroine.Feet.X, heroine.Body.X / 2f);

        if (push == 0f)
        {
            return true;
        }

        walker.MoveAside(new Vector2(push, 0f));
        heroine.MoveTo(walker.Feet);
        return Walls.FindPush(heroine.Feet.X, heroine.Body.X / 2f) == 0f;
    }

    private bool Push(Enemy enemy)
    {
        Fighter fighter = enemy.Fighter;
        float push = Walls.FindPush(fighter.Feet.X, fighter.Body.X / 2f);
        return push == 0f || fighter.IsGone || enemies.TryMoveTo(enemy, fighter.Feet + new Vector2(push, 0f));
    }
}
