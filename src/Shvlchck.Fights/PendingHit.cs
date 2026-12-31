// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>A hit that was found in this step. All hits of a step count at the same moment, after all of them were found.</summary>
/// <param name="Attacker">Whose attack it is.</param>
/// <param name="Target">Who is hit.</param>
/// <param name="Blow">What the attack does.</param>
/// <param name="Move">The move, or null.</param>
/// <param name="Thing">The name of the shot or the cloud that hits, or null when the attacker does.</param>
/// <param name="From">Where the attack comes from. The place of the body that is nearest to it is the place of the hit.</param>
/// <param name="Direction">Where a push goes, one tile long.</param>
/// <param name="Marks">What the attack has done so far, or null for a shot, a cloud or a touch.</param>
internal readonly record struct PendingHit(
    Fighter Attacker, Fighter Target, Blow Blow, string? Move, string? Thing, Vector2 From, Vector2 Direction, AttackMarks? Marks = null)
{
    public Vector2 Place => Target.Rectangle.FindNearest(From);
}
