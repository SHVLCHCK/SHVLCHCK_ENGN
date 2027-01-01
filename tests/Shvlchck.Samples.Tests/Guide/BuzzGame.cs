// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Every press of a button is felt as a heavy blow.</summary>
internal sealed class BuzzGame : Game
{
    private GameDevices? loaded;

    protected override void Load(GameDevices devices)
    {
        loaded = devices;
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (input.WasPressed("menu-select"))
        {
            loaded!.Vibration.Vibrate(slow: 1f, quick: 0.6f, seconds: 0.12f);
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(Color.Black);
    }
}
