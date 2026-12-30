// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Fights;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies;

/// <summary>What an enemy is about.</summary>
public enum EnemyActivity
{
    /// <summary>It strolls around its home or stands there, and has not noticed anybody.</summary>
    AtHome,

    /// <summary>It is after somebody: it follows, waits for its turn, or attacks.</summary>
    Following,

    /// <summary>It has given up and goes back to its home. On the way it can notice somebody again.</summary>
    GoingHome,
}

/// <summary>One enemy in a group.</summary>
/// <remarks>
/// <see cref="EnemyGroup.Add"/> makes one. The group uses the object again for somebody else after the <see cref="Fighter"/> is gone, so do
/// not keep it any longer than that.
/// </remarks>
public sealed class Enemy
{
    internal Enemy(string name, EnemySettings settings, MovesFile? moves, Walker? walker, SideMovement? side)
    {
        Name = name;
        Settings = settings;
        FighterSettings = settings.CreateFighterSettings();
        Walker = walker;
        Side = side;
        Fighter = null!;
        HasMind = NeedsMind(settings);
        TilesOfLongestAttack = settings.Attacks is { Count: > 0 } attacks ? attacks.Max(attack => attack.WithinTiles) : 0f;
        DashesInAttack = [.. (settings.Attacks ?? []).Select(attack => moves!.GetMove(attack.Move).Any(part => part is DashPart))];
        ShotsInAttack = [.. (settings.Attacks ?? []).Select(attack => moves!.GetMove(attack.Move).Any(part => part is ShootPart))];
        JumpsInAttack = [.. (settings.Attacks ?? []).Select(attack => moves!.GetMove(attack.Move).Any(part => part is JumpPart))];
    }

    /// <summary>Gets the kind of enemy, which is its name in the file.</summary>
    public string Name { get; }

    /// <summary>Gets what the file says about it.</summary>
    public EnemySettings Settings { get; }

    /// <summary>Gets its place in the fight: where it is, how much health it has, and what it does.</summary>
    public Fighter Fighter { get; internal set; }

    /// <summary>Gets how fast it really went in the last step, in tiles per second, such as for choosing a picture.</summary>
    public Vector2 Velocity { get; internal set; }

    /// <summary>
    /// Gets what its body does in a game that is seen from the side, such as for choosing a picture. During an attack, look at
    /// <see cref="Fighter.Part"/> first. Seen from above, it always stands.
    /// </summary>
    public EnemyPosture Posture => Side?.Posture ?? EnemyPosture.Standing;

    /// <summary>Gets whether it looks to the right in a game that is seen from the side. Seen from above, <see cref="Fighter.Aim"/> says it.</summary>
    public bool FacesRight => Side?.FacesRight ?? Fighter.Aim.X > 0f;

    /// <summary>Gets what it is about. Somebody without <see cref="EnemySettings.Notices"/> follows from the beginning.</summary>
    public EnemyActivity Activity { get; internal set; } = EnemyActivity.Following;

    /// <summary>Gets whether it noticed somebody in this step, such as for a sound.</summary>
    public bool HasJustNoticed { get; internal set; }

    /// <summary>Gets whether it gave up in this step.</summary>
    public bool HasJustGivenUp { get; internal set; }

    /// <summary>Gets where it lives, which is where it was brought into the fight.</summary>
    public Vector2 Home { get; internal set; }

    /// <summary>Gets whether it does more than follow. Those without a mind cost nothing for it.</summary>
    internal bool HasMind { get; }

    internal float TilesOfLongestAttack { get; }

    /// <summary>Gets for each attack whether it carries the enemy along, which needs a way that is wide enough for its body.</summary>
    internal bool[] DashesInAttack { get; }

    /// <summary>Gets for each attack whether it shoots, so that it can aim up and down in a view from the side.</summary>
    internal bool[] ShotsInAttack { get; }

    /// <summary>Gets for each attack whether it leaps, so that it can reach somebody who stands higher.</summary>
    internal bool[] JumpsInAttack { get; }

    /// <summary>Gets or sets whether the attack that goes on aims up and down too, in a view from the side.</summary>
    internal bool AimsFreely { get; set; }

    internal int StepsUntilAttack { get; set; }

    internal bool WasAttacking { get; set; }

    internal Vector2? StrollGoal { get; set; }

    internal int StepsOfRest { get; set; }

    internal int StepsOfStanding { get; set; }

    /// <summary>Gets or sets what finds its way home, or null while it does not need it.</summary>
    internal WayFinder? WayHome { get; set; }

    /// <summary>Says whether a kind of enemy does more than follow.</summary>
    internal static bool NeedsMind(EnemySettings settings)
    {
        return settings.Notices is not null || settings.Attacks is not null || settings.WaitsAtTiles is not null;
    }

    internal FighterSettings FighterSettings { get; }

    /// <summary>Gets what keeps it out of walls, or null on open ground without a map.</summary>
    internal Walker? Walker { get; }

    /// <summary>Gets what moves it in a view from the side, or null in one from above.</summary>
    internal SideMovement? Side { get; }

    /// <summary>Gets or sets the number of the fighter, which tells whether the fighter is still the same.</summary>
    internal int FighterNumber { get; set; }

    internal float TilesPerSecond { get; set; }

    /// <summary>Gets or sets how fast it goes by itself, without making room.</summary>
    internal Vector2 Drive { get; set; }

    /// <summary>Gets or sets where to go next, or null when no way leads to the goal.</summary>
    internal Vector2? NextFeet { get; set; }

    /// <summary>Gets or sets whether nothing is between it and the goal.</summary>
    internal bool SeesGoal { get; set; }
}
