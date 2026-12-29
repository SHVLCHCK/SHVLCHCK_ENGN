// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What a change of picture tells its pixels, for PictureChangeNumbers.hlsli. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct ChangeUniforms
{
    /// <summary>The width of the picture for a height of 1, how far the change has come, a number for chance, and the height in pixels.</summary>
    public Vector4 Moment;

    /// <summary>The form, the count, the width of the border, and 1 for a color between the pictures.</summary>
    public Vector4 Form;

    /// <summary>The point and the side.</summary>
    public Vector4 Place;
    public Vector4 EdgeColor;
    public Vector4 HotColor;
    public Vector4 Between;

    /// <param name="change">The change.</param>
    /// <param name="size">How large the picture is.</param>
    public static ChangeUniforms From(in ChangePose change, ScreenSize size)
    {
        ChangeLook look = change.Look;
        Vector2 side = Vector2.Normalize(look.Side);
        Color between = look.Between ?? Color.Black;

        return new ChangeUniforms
        {
            Moment = new Vector4(size.AspectRatio, change.Share, look.Chance, size.Height),
            Form = new Vector4((float)look.Form, look.Count > 0 ? look.Count : FindGoodCount(look.Form), look.EdgeWidth, look.Between is null ? 0f : 1f),

            // On a picture, Y points down.
            Place = new Vector4(look.Point, side.X, -side.Y),
            EdgeColor = ToVector(look.Color),
            HotColor = ToVector(look.HotColor),
            Between = ToVector(between),
        };
    }

    private static float FindGoodCount(ChangeForm form)
    {
        return form switch
        {
            ChangeForm.Blinds => 12f,
            ChangeForm.Melting => 40f,
            ChangeForm.BigPixels => 8f,
            _ => 4f,
        };
    }

    private static Vector4 ToVector(Color color)
    {
        return new Vector4(color.Red, color.Green, color.Blue, color.Alpha);
    }
}
