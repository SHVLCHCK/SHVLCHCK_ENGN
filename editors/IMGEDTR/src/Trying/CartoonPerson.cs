// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.JointedFigures;
using Shvlchck.MapViews;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>A cartoon person who stands on a map that is seen from above. The library has cartoon people only with joints, for games in 3D.</summary>
internal sealed class CartoonPerson
{
    private const int SmallerCopies = 3;

    private readonly List<Sprite> sprites = [];

    /// <param name="graphics">The graphics card.</param>
    /// <param name="contents">The files of the person.</param>
    /// <param name="tilesHigh">How high the person is, in tiles.</param>
    public CartoonPerson(GraphicsDevice graphics, FigureContents contents, float tilesHigh)
    {
        SpriteSheet sheet = new(graphics.CreateTexture(contents.Sheet, TextureFilter.Smooth, SmallerCopies), pixelsPerUnit: 1f);
        JointedFigure figure = new(contents.File, contents.Movements, sheet);
        string movement = figure.Movements.ContainsKey(FigurePicture.Stand) ? FigurePicture.Stand : figure.Movements.Keys.First();
        JointedActor actor = new(figure, movement, Vector3.Zero, FigurePicture.Heading, tilesHigh);
        Camera camera = new()
        {
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -float.DegreesToRadians(contents.File.DegreesFromAbove)),
            ViewHeight = tilesHigh,
        };
        List<Sprite> inSpace = [];
        actor.CreateSprites(1f, Vector3.Zero, camera, new Core.ScreenSize(1, 1), inSpace);
        Vector3 right = Vector3.Transform(Vector3.UnitX, camera.Rotation);
        Vector3 up = Vector3.Transform(Vector3.UnitY, camera.Rotation);

        // The camera of the map looks straight at it, so each part lies where the camera of the figure sees it.
        foreach (Sprite sprite in inSpace)
        {
            sprites.Add(sprite with
            {
                Position = new Vector3(Vector3.Dot(sprite.Position, right), Vector3.Dot(sprite.Position, up), 0f),
                PartOf = null,
                Layer = MapLayers.Standing,
            });
        }
    }

    /// <summary>Draws the person.</summary>
    /// <param name="frame">The picture, with the camera of the map.</param>
    /// <param name="feet">Where the person stands, in tiles.</param>
    public void Draw(Frame frame, Vector2 feet)
    {
        foreach (Sprite sprite in sprites)
        {
            frame.Draw(sprite with { Position = sprite.Position + new Vector3(feet, 0f) });
        }
    }
}
