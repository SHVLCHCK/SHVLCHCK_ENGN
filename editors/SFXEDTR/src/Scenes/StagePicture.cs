// 270101_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The picture of a stage, as large as the area in which the controls show it.</summary>
internal sealed class StagePicture(GraphicsDevice graphics)
{
    /// <summary>While somebody drags the edge of the window, the picture stays as it is for so many steps.</summary>
    private const int StepsUntilNewPicture = 10;

    private DrawnPicture? view;
    private SpriteSheet? sheet;
    private (int Width, int Height) wantedSize;
    private int stepsWithSameSize;

    /// <summary>Shows the last picture in an area, and makes a new one when the size of the area changed.</summary>
    public void Show(ToolScreen screen, ScreenArea area)
    {
        (int Width, int Height) size = (Math.Clamp((int)area.Width, 1, Image.LargestSize), Math.Clamp((int)area.Height, 1, Image.LargestSize));
        stepsWithSameSize = size == wantedSize ? stepsWithSameSize + 1 : 0;
        wantedSize = size;
        bool isRight = view is not null && (view.Texture.Width, view.Texture.Height) == size;

        if (!isRight && (view is null || stepsWithSameSize >= StepsUntilNewPicture))
        {
            view?.Dispose();
            view = new DrawnPicture(graphics, size.Width, size.Height);
            sheet = new SpriteSheet(view.Texture, pixelsPerUnit: 1f);
        }

        if (sheet is not null && !area.IsEmpty)
        {
            screen.PaintSprite(new Sprite(sheet) { Position = new Vector3(area.Center, 0f), Size = new Vector2(area.Width, area.Height) });
        }
    }

    /// <summary>Draws the stage into the picture. Call it before the controls are drawn.</summary>
    public void Draw(EffectStage stage, float blend)
    {
        if (view is not null)
        {
            stage.DrawInto(view, blend);
        }
    }
}
