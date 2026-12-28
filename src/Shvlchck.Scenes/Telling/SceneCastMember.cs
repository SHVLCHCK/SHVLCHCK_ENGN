// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Scenes;

/// <summary>Somebody who can speak and be on the stage.</summary>
/// <param name="Name">The name that the player reads above the words.</param>
/// <param name="Stands">Where they stand when a scene does not say it, or null in a game that never says it.</param>
/// <param name="NameColor">The color of the name, or null for that of the box.</param>
public sealed record SceneCastMember(string Name, StageSpot? Stands = null, Color? NameColor = null);
