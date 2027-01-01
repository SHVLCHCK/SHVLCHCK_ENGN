// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.MapViews;

/// <summary>
/// Draws one person who stands and walks on a map that is seen from above, with their shadow. Many people of the library of pictures have
/// both movements. Dispose it to free the pictures.
/// </summary>
public sealed class WalkingPicture : IDisposable
{
    /// <summary>The name of the movement of somebody who stands still.</summary>
    public const string Stand = "stand";

    /// <summary>The name of the movement of somebody who walks.</summary>
    public const string Walk = "walk";

    private readonly MapFigurePicture picture;
    private readonly MapFigureMotion motion;

    /// <summary>Loads the pictures. The person looks down at first.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="look">The files with the movements, and the size of the shadow.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    /// <exception cref="ShvlchckException">Thrown when a file is missing, or has no movement <c>stand</c> or <c>walk</c>.</exception>
    public WalkingPicture(GameData data, MapFigureLook look, GraphicsDevice graphics, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(look);

        MapFigureAnimations animations = MapFigureAnimations.Load(data, look.Animations, Stand, Walk);
        picture = new MapFigurePicture(animations, look, graphics);
        motion = new MapFigureMotion(animations, Stand, stepsPerSecond);
    }

    /// <summary>Gets what the person does now: <see cref="Stand"/> or <see cref="Walk"/>.</summary>
    public string Movement => motion.Movement;

    /// <summary>Follows one step of the game.</summary>
    /// <param name="facing">Where the person looks. Zero is where they looked before.</param>
    /// <param name="tiles">How far they went in this step. Who goes nowhere stands.</param>
    public void Step(Vector2 facing, float tiles)
    {
        motion.Step(tiles > 0f ? Walk : Stand, facing, tiles);
    }

    /// <summary>Draws the person.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="feet">The point on the ground between the feet, in tiles.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void Draw(Frame frame, Vector2 feet, float blend)
    {
        picture.Draw(frame, motion, feet, blend);
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        picture.Dispose();
    }
}
