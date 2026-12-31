// 261231_code
// 261231_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>What all figures of one picture are drawn with.</summary>
/// <param name="Frame">The frame.</param>
/// <param name="Away">The direction on the ground that goes away from the viewer.</param>
/// <param name="Camera">The camera at the drawn moment.</param>
/// <param name="Blend">How far the drawn moment is between the last two steps.</param>
internal readonly record struct FigureDrawing(Frame Frame, Vector3 Away, Camera Camera, float Blend);

/// <summary>Draws figures one after another, each with its dark spot, and with what effects do to it.</summary>
/// <param name="graphics">The graphics card.</param>
internal sealed class FigurePainter(GraphicsDevice graphics)
{
    /// <summary>Whoever is deeper in the ground than this has no dark spot.</summary>
    private const float DeepestWithSpot = 0.02f;

    private readonly SoftSpot spot = new(graphics);
    private readonly List<Sprite> sprites = [];

    /// <summary>The dark shapes of the figure that was drawn last. They make the line around it.</summary>
    public ReadOnlySpan<Sprite> DarkShapes => CollectionsMarshal.AsSpan(sprites)[..(sprites.Count / 2)];

    /// <summary>Draws a figure.</summary>
    /// <param name="drawing">The picture.</param>
    /// <param name="figure">The figure.</param>
    /// <param name="look">What effects do to it.</param>
    /// <param name="entry">How it looks.</param>
    /// <param name="feet">Where it stands in the world. When this is below the ground, the ground hides its lower part.</param>
    /// <param name="line">A line around it that glows, or null.</param>
    public void Draw(in FigureDrawing drawing, FigureActor figure, FigureLook look, FigureEntry entry, Vector3 feet, Silhouette? line = null)
    {
        if (feet.Y > -DeepestWithSpot)
        {
            Vector3 onGround = feet with { Y = 0f };
            spot.Draw(drawing.Frame, onGround, new Vector2(entry.SpotSize[0], entry.SpotSize[1]), entry.SpotDarkness, drawing.Away);
        }

        figure.CreateSprites(drawing.Blend, feet, drawing.Camera, drawing.Frame.ScreenSize, sprites);

        if (line is Silhouette glowing)
        {
            foreach (ref readonly Sprite shape in DarkShapes)
            {
                drawing.Frame.Draw(glowing, shape);
            }
        }

        if (look.IsChanged)
        {
            look.Draw(drawing.Frame, CollectionsMarshal.AsSpan(sprites));
            return;
        }

        foreach (ref readonly Sprite sprite in CollectionsMarshal.AsSpan(sprites))
        {
            drawing.Frame.Draw(sprite);
        }
    }
}
