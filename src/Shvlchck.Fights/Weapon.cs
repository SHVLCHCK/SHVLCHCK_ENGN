// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>A weapon that fires by itself. <see cref="Fight.AddWeapon"/> makes one.</summary>
/// <remarks>
/// It runs its move beside whatever the fighter does, so it neither slows the fighter down nor waits for a swing. It goes on while the
/// fighter is dazed, and stops when the fighter is beaten.
/// </remarks>
public sealed class Weapon
{
    private readonly int stepsPerSecond;
    private readonly MovesFile moves;
    private readonly IReadOnlyList<MovePart> parts;
    private readonly AttackMarks marks = new();
    private int partStep;
    private int partSteps;
    private int stepsUntilNext;

    internal Weapon(string name, WeaponSettings settings, MovesFile moves, Fighter owner, int stepsPerSecond)
    {
        Name = name;
        Settings = settings;
        Owner = owner;
        OwnerNumber = owner.Number;
        this.moves = moves;
        this.stepsPerSecond = stepsPerSecond;
        parts = moves.GetMove(settings.Move);
        Aim = new Vector2(1f, 0f);
    }

    /// <summary>Gets the kind of weapon, which is its name in the file.</summary>
    public string Name { get; }

    /// <summary>Gets what the file says about it.</summary>
    public WeaponSettings Settings { get; }

    /// <summary>Gets who has it.</summary>
    public Fighter Owner { get; }

    /// <summary>Gets where it aims, one tile long.</summary>
    public Vector2 Aim { get; private set; }

    /// <summary>Gets whether its move goes on now.</summary>
    public bool IsFiring { get; private set; }

    /// <summary>Gets the part of the move that goes on, or null between two attacks.</summary>
    public MovePart? Part => IsFiring ? parts[PartIndex] : null;

    /// <summary>Gets which part of the move goes on, counted from 0.</summary>
    public int PartIndex { get; private set; }

    /// <summary>Gets how much of the part is over at the end of this step, from 0 to 1.</summary>
    public float PartProgress => IsFiring ? (float)partStep / partSteps : 0f;

    /// <summary>Gets the number of the owner, because the object can become somebody else.</summary>
    internal int OwnerNumber { get; }

    internal bool IsPartNew => partStep == 1;

    internal IReadOnlyList<MovePart> Parts => parts;

    internal Attack Attack => new(Owner, Aim, Settings.Move, moves, marks);

    /// <summary>Goes on by one step.</summary>
    internal void BeginStep(Fight fight)
    {
        stepsUntilNext = Math.Max(stepsUntilNext - 1, 0);

        if (Owner.IsBeaten)
        {
            IsFiring = false;
            return;
        }

        if (IsFiring)
        {
            GoOn();
        }

        if (!IsFiring && stepsUntilNext == 0 && !Owner.IsHidden && FindAim(fight) is Vector2 aim)
        {
            Aim = aim;
            IsFiring = true;
            stepsUntilNext = Math.Max(CountSteps(Settings.SecondsBetween), 1);
            BeginPart(0);
            fight.Note(new FightEvent(FightEventKind.WeaponFired, Owner, null, Settings.Move, 0, Owner.Middle, Name));
        }
        else if (Part is WarnPart warn && partSteps - partStep >= CountSteps(warn.StopsAimingBefore ?? 0f))
        {
            Aim = FindAim(fight) ?? Aim;
        }
    }

    private void GoOn()
    {
        if (partStep < partSteps)
        {
            partStep++;
        }
        else if (PartIndex + 1 < parts.Count)
        {
            BeginPart(PartIndex + 1);
        }
        else
        {
            IsFiring = false;
        }
    }

    private void BeginPart(int index)
    {
        PartIndex = index;
        partStep = 1;
        partSteps = Math.Max(CountSteps(parts[index].Seconds), 1);
        marks.Clear();
    }

    private Vector2? FindAim(Fight fight)
    {
        return Settings.Aims switch
        {
            WeaponAim.WhereSheLooks => Owner.Aim,
            WeaponAim.Nearest => fight.FindNearestOpponent(Owner, float.MaxValue) is Fighter nearest
                ? FightGround.FindDirection(Owner.Middle, nearest.Middle, otherwise: Owner.Aim)
                : null,
            _ => new Vector2(1f, 0f),
        };
    }

    private int CountSteps(float seconds)
    {
        return (int)MathF.Round(seconds * stepsPerSecond);
    }
}
