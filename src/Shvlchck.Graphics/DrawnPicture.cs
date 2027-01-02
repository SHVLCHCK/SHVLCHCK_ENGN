// 270102_code
// 270102_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics;

/// <summary>A picture that a game draws itself and then uses like any other, such as a small map, a mirror or a card with a preview.</summary>
/// <remarks>
/// It has a world with a camera of its own, and everything that a <see cref="Frame"/> can do. It is solid: what nothing covers has the
/// color of <see cref="Frame.Clear"/>. One that is made to be see-through is empty there instead, such as for a card that burns away.<br/>
/// It keeps what was drawn last until it is drawn again. Drawing it takes about as long as the same thing takes in the window.
/// </remarks>
public sealed unsafe class DrawnPicture : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly ScreenSize size;
    private readonly Frame frame;
    private readonly bool isSeeThrough;

    /// <summary>Makes a black picture, or an empty one. It stays on the graphics card until the game ends or <see cref="Dispose"/> frees it.</summary>
    /// <param name="device">The connection to the graphics card.</param>
    /// <param name="width">The width in pixels, from 1 to <see cref="Image.LargestSize"/>.</param>
    /// <param name="height">The height in pixels, from 1 to <see cref="Image.LargestSize"/>.</param>
    /// <param name="filter">How the picture looks when it is drawn larger, smaller or turned.</param>
    /// <param name="isSeeThrough">Whether one sees through it where nothing is drawn. The color of <see cref="Frame.Clear"/> then makes no difference.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the width or height is outside its limits.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when the graphics card cannot take the picture, for example because its memory is full.
    /// </exception>
    public DrawnPicture(GraphicsDevice device, int width, int height, TextureFilter filter = TextureFilter.Smooth, bool isSeeThrough = false)
    {
        ArgumentNullException.ThrowIfNull(device);
        this.device = device;
        this.isSeeThrough = isSeeThrough;
        Texture = device.CreateDrawnTexture(width, height, filter, isSeeThrough);
        size = new ScreenSize(width, height);
        frame = new Frame(device);
        Draw(_ => { });
    }

    /// <summary>Gets the picture. Give it to a <see cref="SpriteSheet"/> or a <see cref="MeshInstance"/>.</summary>
    public Texture Texture { get; }

    /// <summary>Draws the picture again. Call it while the game draws, and before or after the window's picture was filled.</summary>
    /// <remarks>What is drawn on the window in this step shows the new picture. It cannot be used while it is being drawn itself.</remarks>
    /// <param name="draw">Fills the picture, just like <c>Game.Draw</c> fills the one of the window. Keep it in a field, so that it makes no garbage.</param>
    /// <param name="blend">What <see cref="Frame.Blend"/> says: how far the drawn moment is between the last two steps.</param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the picture is drawn on itself.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when the graphics card fails.
    /// </exception>
    public void Draw(Action<Frame> draw, float blend = 1f)
    {
        ArgumentNullException.ThrowIfNull(draw);
        ObjectDisposedException.ThrowIf(Texture.IsFreed, this);
        frame.Begin(blend, size);
        draw(frame);
        frame.Clear(isSeeThrough ? new Color(0f, 0f, 0f, 0f) : frame.BackgroundColor with { Alpha = 1f });
        frame.ThrowIfWrong();
        frame.ThrowIfDrawnOnItself(Texture);

        if (Texture.Handle == null)
        {
            return;
        }

        SdlGpuCommandBuffer* commandBuffer = device.StartCommands();

        try
        {
            device.GetPictureRenderer().Draw(commandBuffer, Texture.Handle, size, frame);
        }
        catch
        {
            SdlGpu.CancelCommandBuffer(commandBuffer);
            throw;
        }

        // The graphics card works in the order of the commands, so this is finished before the window's picture needs it.
        if (!SdlGpu.SubmitCommandBuffer(commandBuffer))
        {
            throw SdlGpuError.Create("Could not draw a picture.");
        }
    }

    /// <summary>Frees the memory that the picture takes on the graphics card. It cannot be drawn or used after this.</summary>
    public void Dispose()
    {
        Texture.Dispose();
    }
}
