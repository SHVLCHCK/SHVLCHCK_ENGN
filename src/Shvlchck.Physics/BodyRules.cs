// 261227_code
// 261227_documentation
namespace Shvlchck.Physics;

/// <summary>What is the same for all bodies in one small move.</summary>
/// <param name="Gravity">How strongly everything falls, and in which direction.</param>
/// <param name="Seconds">How long the move is.</param>
/// <param name="SlowestBounce">The slowest hit that makes a body bounce.</param>
/// <param name="BodyFriction">How well two bodies grip each other.</param>
/// <param name="BodyBounciness">How much of their speed two bodies keep when they bounce off each other.</param>
internal readonly record struct BodyRules(
    PreciseVector Gravity, double Seconds, double SlowestBounce, double BodyFriction, double BodyBounciness);
