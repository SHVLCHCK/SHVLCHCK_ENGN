// 270101_code
// 261231_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>Something that somebody sent off, and that flies by itself. A <c>shoot</c> part makes one.</summary>
/// <remarks>The fight uses the object again for another shot after this one has ended, so do not keep it beyond the step.</remarks>
public sealed class Shot
{
    /// <summary>Whom it has reached already while they were safe, so that the game hears of each only once.</summary>
    private readonly List<int> avoidedBy = [];

    internal Shot()
    {
    }

    /// <summary>Gets a number that no other shot of this fight ever has.</summary>
    public int Number { get; private set; }

    /// <summary>Gets the kind of shot, which is its name in the file.</summary>
    public string Name { get; private set; } = "";

    /// <summary>Gets what the file says about it.</summary>
    public ShotSettings Settings { get; private set; } = null!;

    /// <summary>Gets who sent it off.</summary>
    public Fighter Owner { get; private set; } = null!;

    /// <summary>Gets whom it fights for.</summary>
    public FightSide Side { get; private set; }

    /// <summary>Gets the move that sent it off.</summary>
    public string Move { get; private set; } = "";

    /// <summary>Gets its middle, in tiles.</summary>
    public Vector2 Place { get; private set; }

    /// <summary>Gets where its middle was before this step, for smooth drawing.</summary>
    public Vector2 PreviousPlace { get; private set; }

    /// <summary>Gets where it flies, one tile long.</summary>
    public Vector2 Direction { get; private set; }

    internal MovesFile Moves { get; private set; } = null!;

    internal float TilesLeft { get; private set; }

    internal bool HasEnded { get; set; }

    /// <summary>Gets whom it follows, or null when it flies straight.</summary>
    internal Fighter? Target { get; private set; }

    /// <summary>Gets the number of the one whom it follows, because the object can become somebody else.</summary>
    internal int TargetNumber { get; private set; }

    internal float Radius => Settings.Size / 2f;

    internal void Begin(
        int number, string name, ShotSettings settings, Fighter owner, MovesFile moves, string move, Vector2 place, Vector2 direction, Fighter? target)
    {
        Number = number;
        Name = name;
        Settings = settings;
        Moves = moves;
        Owner = owner;
        Side = owner.Side;
        Move = move;
        Place = place;
        PreviousPlace = Place;
        Direction = direction;
        TilesLeft = Settings.Tiles;
        HasEnded = false;
        Target = target;
        TargetNumber = target?.Number ?? 0;
        avoidedBy.Clear();
    }

    internal void StandStill()
    {
        PreviousPlace = Place;
    }

    internal void Fly(float tiles)
    {
        Place += Direction * tiles;
    }

    internal void UseUp(float tiles)
    {
        TilesLeft -= tiles;
    }

    /// <summary>Turns toward its target as far as it can.</summary>
    /// <param name="mostTurn">The direction to which one turns from the right side in one step, one tile long.</param>
    internal void TurnToTarget(Vector2 mostTurn)
    {
        if (Target is null || Target.Number != TargetNumber || Target.IsBeaten || Target.IsGone)
        {
            Target = null;
            return;
        }

        Vector2 way = Target.Center - Place;
        float length = AreaCheck.GetLength(way);

        if (length > 0f)
        {
            Direction = Turning.Toward(Direction, way / length, mostTurn);
        }
    }

    /// <returns>False when the game has heard already that this one avoided the shot.</returns>
    internal bool NoteAvoided(int fighterNumber)
    {
        if (avoidedBy.Contains(fighterNumber))
        {
            return false;
        }

        avoidedBy.Add(fighterNumber);
        return true;
    }
}
