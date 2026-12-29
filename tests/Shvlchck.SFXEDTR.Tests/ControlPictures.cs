// 261229_code
// 261229_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>
/// Takes pictures of the view with different values of one control. The camera stands still and everything begins at the same moment, so only the
/// control makes a difference.
/// </summary>
internal sealed class ControlPictures(HeadlessGame<EffectsEditor> editor)
{
    private EffectStage Stage => editor.Game.EffectPage.Stage;

    /// <summary>Opens an effect as somebody does who clicks its card.</summary>
    public void Open(ShelfEffect effect)
    {
        editor.Game.Open(effect);
        editor.Play("wait 2 steps");
        Stage.IsCameraHeld = true;
    }

    /// <summary>Gives a picture of the opened effect.</summary>
    /// <param name="control">The number of the control, or null to leave the effect as it is.</param>
    /// <param name="value">The value of the control.</param>
    /// <param name="steps">How long the effect plays before.</param>
    public Image TakeWith(int? control, float value, int steps)
    {
        string text = editor.Game.EffectPage.Document!.History.Current;
        text = control is int index ? EffectEdits.SetControl(text, index, value) : text;
        Stage.Show(EffectText.Adjust(Encoding.UTF8.GetBytes(text), ArtStyleName.Realistic), ArtStyle.Realistic, Stage.Backdrop, chance: 1);

        // A slider leaves the gusts as they are, but here every picture begins at the same moment.
        if (Stage.HasMeadow || Stage.HasWeather || Stage.HasMarks || Stage.HasPond)
        {
            Stage.Restart();
            Stage.Weather?.Settle();
            Stage.Pond?.Settle();
            Stage.Marks?.Settle();
        }

        for (int step = 0; step < steps; step++)
        {
            Stage.Step(speed: 1f);
        }

        return editor.TakeScreenshot();
    }

    /// <summary>Counts the pixels of the view that are clearly different.</summary>
    /// <param name="first">One picture.</param>
    /// <param name="second">The other one.</param>
    /// <param name="partFromTop">How much of the view counts, from its top. Less than 1 leaves out water, which never goes back.</param>
    public int CountChanges(Image first, Image second, float partFromTop = 1f)
    {
        const float Clearly = 0.05f;
        ScreenArea view = editor.Game.EffectPage.ViewArea;
        int count = 0;

        for (int y = (int)view.Top + 2; y < (int)(view.Top + (view.Height * partFromTop)) - 2; y++)
        {
            for (int x = (int)view.Left + 2; x < (int)view.Right - 2; x++)
            {
                Color one = first.GetPixel(x, y);
                Color other = second.GetPixel(x, y);
                count += MathF.Abs(one.Red - other.Red) + MathF.Abs(one.Green - other.Green) + MathF.Abs(one.Blue - other.Blue) > Clearly ? 1 : 0;
            }
        }

        return count;
    }
}
