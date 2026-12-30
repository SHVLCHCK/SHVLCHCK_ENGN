// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>What the background blur was like when the game gave it to the frame.</summary>
internal readonly record struct BackgroundBlurPose(float SharpUntil, float Strength)
{
    public BackgroundBlurPose(BackgroundBlur blur)
        : this(blur.SharpUntil, blur.Strength)
    {
    }
}
