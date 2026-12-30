// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Audio;

/// <summary>How a sound gets to the listener.</summary>
/// <param name="Length">How long the way is, in units of the game.</param>
/// <param name="ComesFrom">Where the listener hears it: the sound itself, or the last door on the way.</param>
/// <param name="Detour">How much longer the way through the doors is than the straight line, in units of the game.</param>
/// <param name="Openness">How far the doors on the way are open, from 0 to 1.</param>
internal readonly record struct SoundRoute(float Length, Vector3 ComesFrom, float Detour, float Openness);
