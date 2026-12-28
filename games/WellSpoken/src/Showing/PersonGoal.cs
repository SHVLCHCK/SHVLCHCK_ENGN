// 261228_code
// 261228_documentation
namespace Shvlchck.Games.WellSpoken.Showing;

/// <summary>What somebody does in a step.</summary>
/// <param name="Feeling">Their feeling, by the name in <c>faces.json</c>, or null.</param>
/// <param name="LookX">Where the one is whom they look at, from -1 for left to 1 for right.</param>
/// <param name="LookY">The same from -1 for down to 1 for up.</param>
/// <param name="ToMiddle">Where the middle of the stage is, from -1 for left to 1 for right.</param>
/// <param name="WalkSpeed">How fast they walk to the right, in pixels each second.</param>
/// <param name="MouthOpenness">How open the mouth is, or null when they do not speak.</param>
/// <param name="IsCalm">True for a player who wants calm movements: nobody sways, bobs or swings.</param>
internal readonly record struct PersonGoal(
    string? Feeling, float LookX, float LookY, float ToMiddle, float WalkSpeed, float? MouthOpenness, bool IsCalm);
