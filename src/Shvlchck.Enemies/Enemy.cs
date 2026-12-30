// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Fights;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies;

/// <summary>One enemy in a group.</summary>
/// <remarks>
/// <see cref="EnemyGroup.Add"/> makes one. The group uses the object again for somebody else after the <see cref="Fighter"/> is gone, so do
/// not keep it any longer than that.
/// </remarks>
public sealed class Enemy
{
    internal Enemy(string name, EnemySettings settings, Walker? walker)
    {
        Name = name;
        Settings = settings;
        FighterSettings = settings.CreateFighterSettings();
        Walker = walker;
        Fighter = null!;
    }

    /// <summary>Gets the kind of enemy, which is its name in the file.</summary>
    public string Name { get; }

    /// <summary>Gets what the file says about it.</summary>
    public EnemySettings Settings { get; }

    /// <summary>Gets its place in the fight: where it is, how much health it has, and what it does.</summary>
    public Fighter Fighter { get; internal set; }

    /// <summary>Gets how fast it really went in the last step, in tiles per second, such as for choosing a picture.</summary>
    public Vector2 Velocity { get; internal set; }

    internal FighterSettings FighterSettings { get; }

    /// <summary>Gets what keeps it out of walls, or null on open ground without a map.</summary>
    internal Walker? Walker { get; }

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
