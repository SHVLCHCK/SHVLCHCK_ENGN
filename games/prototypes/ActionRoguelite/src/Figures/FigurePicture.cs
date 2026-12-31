// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Figures;

/// <summary>
/// The drawn sides of a figure, which stands upright in a 3D world and shows the side that fits to where it looks. It knows no game.
/// </summary>
internal sealed class FigurePicture
{
    /// <summary>The picture is often drawn smaller than it is, and the art program leaves room for these copies.</summary>
    private const int SmallerCopies = 3;

    /// <summary>A camera that looks along the ground would need an endless way, so the way ends at about 15 degrees.</summary>
    private const float LeastSlant = 0.25f;

    private readonly FigurePictureFile file;
    private readonly SpriteSheet sheet;

    private FigurePicture(FigurePictureFile file, SpriteSheet sheet)
    {
        this.file = file;
        this.sheet = sheet;
    }

    /// <summary>Loads a figure.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">Its file, such as <c>figures/heroine.json</c>.</param>
    /// <param name="graphics">The graphics card, which keeps the picture.</param>
    public static FigurePicture Load(GameData data, string fileName, GraphicsDevice graphics)
    {
        FigurePictureFile file = data.Read(fileName, FigurePictureFile.Format);
        Texture texture = graphics.CreateTexture(Image.Load(data, file.Picture), smallerCopies: SmallerCopies);
        return new FigurePicture(file, new SpriteSheet(texture, pixelsPerUnit: 1f));
    }

    /// <summary>Makes the sprite for a figure that stands somewhere. It is as high on the picture as a drawn person should be, and not squashed.</summary>
    /// <param name="feet">Where it stands.</param>
    /// <param name="height">How high it is, in units of the world.</param>
    /// <param name="heading">Where it looks on the ground, as X and Z. The length makes no difference.</param>
    /// <param name="camera">The camera of the frame.</param>
    /// <param name="screen">The size of the picture.</param>
    public Sprite CreateSprite(Vector3 feet, float height, Vector2 heading, Camera camera, ScreenSize screen)
    {
        (int index, bool isMirrored) = FigureSides.Find(file.Sides, FigureSides.GetDegrees(heading, camera));
        float unitsPerPixel = height / file.FigureHeight;
        float pixelsUpright = unitsPerPixel * camera.GetUprightStretch(feet, screen);

        // The sprite is placed by its middle, but the figure stands on its feet. Mirroring turns the picture around its middle.
        float feetRight = (file.FeetX - (file.CellWidth / 2f)) * (isMirrored ? -1f : 1f);
        float feetDown = file.FeetY - (file.CellHeight / 2f);
        Vector3 toRight = Vector3.Transform(Vector3.UnitX, camera.Rotation);

        return new Sprite(sheet)
        {
            Region = new PixelRegion(index * file.CellWidth, 0, file.CellWidth, file.CellHeight),
            Position = feet + FindWayOutOfGround((file.CellHeight - file.FeetY) * pixelsUpright, camera) - (toRight * (feetRight * unitsPerPixel)) + (Vector3.UnitY * (feetDown * pixelsUpright)),
            Size = new Vector2(file.CellWidth * unitsPerPixel * (isMirrored ? -1f : 1f), file.CellHeight * pixelsUpright),
            Facing = SpriteFacing.Upright,
            IsLit = true,
        };
    }

    /// <summary>
    /// The toes are drawn a little below the place where the figure stands, so the ground would cut them off. Going toward the camera takes them
    /// out of the ground, and on the picture the figure stays where it is.
    /// </summary>
    private static Vector3 FindWayOutOfGround(float belowGround, Camera camera)
    {
        Vector3 toCamera = Vector3.Transform(Vector3.UnitZ, camera.Rotation);
        return toCamera * (belowGround / MathF.Max(toCamera.Y, LeastSlant));
    }
}
