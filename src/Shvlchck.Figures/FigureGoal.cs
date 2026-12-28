// 261228_code
// 261228_documentation
namespace Shvlchck.Figures;

/// <summary>What one person does in a step, for <see cref="FigureMovement.Step"/>. The default value is somebody who only stands there.</summary>
/// <param name="Feeling">Their feeling, by its name in the <see cref="FacesFile"/>, or null.</param>
/// <param name="LookX">Where the one is whom they look at, from -1 for left to 1 for right.</param>
/// <param name="LookY">The same from -1 for down to 1 for up.</param>
/// <param name="ToMiddle">Where the middle of the stage is, from -1 for left to 1 for right. The body turns there a little.</param>
/// <param name="WalkSpeed">How fast they walk to the right, in pixels of the picture each second. Below 0 they walk to the left.</param>
/// <param name="MouthOpenness">How open the mouth is, from 0 to 1, or null when they do not speak.</param>
/// <param name="IsCalm">True for a player who wants calm movements: nobody sways, bobs or swings.</param>
public readonly record struct FigureGoal(
    string? Feeling = null,
    float LookX = 0f,
    float LookY = 0f,
    float ToMiddle = 0f,
    float WalkSpeed = 0f,
    float? MouthOpenness = null,
    bool IsCalm = false);
