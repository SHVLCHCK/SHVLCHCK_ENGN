// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>A picture of the library that is on the graphics card and can be drawn: one that stands still, one with frames, or a figure with joints.</summary>
internal abstract class ShownPicture : IDisposable
{
    /// <summary>How large it is, in its own pixels.</summary>
    public abstract Vector2 Size { get; }

    /// <summary>How far the ground is below its upper edge, in its own pixels.</summary>
    public virtual float Ground => Size.Y;

    /// <summary>How many of its pixels are as wide as a tile of a map, or null when a game decides that.</summary>
    public virtual float? PixelsPerTile => null;

    /// <summary>Whether it is enlarged only by whole numbers.</summary>
    public virtual bool IsPixelArt => false;

    /// <summary>Whether it has a background of its own and takes all the room there is.</summary>
    public virtual bool FillsPlace => false;

    /// <summary>Whether <see cref="Step"/> changes anything.</summary>
    public virtual bool Moves => false;

    /// <summary>Gives what is drawn now, without its place and size.</summary>
    /// <param name="scale">How many pixels of the screen one of its pixels gets.</param>
    public abstract Sprite GetSprite(float scale);

    /// <summary>Shows the same picture in other colors. What moves goes on where it is.</summary>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="image">The picture, of the same size and with everything at the same place.</param>
    public abstract void ChangeImage(GraphicsDevice graphics, Image image);

    /// <summary>Goes on with the movement where another drawing of the same picture is.</summary>
    /// <param name="before">The other drawing, with the same movement.</param>
    public virtual void GoOnFrom(ShownPicture before)
    {
    }

    /// <summary>Goes on by one step.</summary>
    public virtual void Step()
    {
    }

    /// <summary>Goes back to the picture that stands for it.</summary>
    public virtual void GoToStill()
    {
    }

    /// <summary>Draws it again when it is not a finished picture. Call it before the picture of the window is drawn.</summary>
    /// <param name="blend">How far the drawn moment is between the last two steps.</param>
    public virtual void Draw(float blend)
    {
    }

    public abstract void Dispose();
}
