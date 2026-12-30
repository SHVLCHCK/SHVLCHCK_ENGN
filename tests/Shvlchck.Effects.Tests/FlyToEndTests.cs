// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Particles;

namespace Shvlchck.Effects.Tests;

/// <summary>Particles that leave their own way and fly to where the effect ends, as a coin does.</summary>
public sealed class FlyToEndTests
{
    private const float StepSeconds = 1f / 60f;

    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();
    private readonly Frame frame;
    private readonly Camera camera = new() { ViewHeight = 9f };

    public FlyToEndTests()
    {
        frame = new Frame(graphics);
    }

    private static string Coin(string fliesToEnd)
    {
        return $$"""{ "id": "coin", "kind": "particles", "picture": "disk", "color": "hot", "count": 1, "life": 1, "size": 0.2, "upwardSpeed": 3{{fliesToEnd}} }""";
    }

    [Fact]
    public void ItArrivesWhereTheEffectEndsJustBeforeItIsGone()
    {
        Vector3 counter = new(4f, 2f, 0f);

        Vector3 place = FindPlaceAfter(Coin(""", "fliesToEnd": 0.3"""), counter, steps: 58);

        Assert.Equal(0f, Vector3.Distance(counter, place), 0.05f);
    }

    [Fact]
    public void BeforeItSetsOutItGoesItsOwnWay()
    {
        Vector3 counter = new(4f, 2f, 0f);

        Vector3 flying = FindPlaceAfter(Coin(""", "fliesToEnd": 0.6"""), counter, steps: 20);

        Assert.Equal(FindPlaceAfter(Coin(""), counter, steps: 20), flying);
    }

    [Fact]
    public void WithoutItTheEndOfTheEffectDoesNotPullTheParticle()
    {
        Vector3 place = FindPlaceAfter(Coin(""), new Vector3(4f, 2f, 0f), steps: 58);

        Assert.Equal(0f, place.X, 0.001f);
    }

    [Theory]
    [InlineData("-0.1")]
    [InlineData("1")]
    public void ItSetsOutBeforeItsTimeIsOver(string share)
    {
        string file = EffectSamples.Write(Coin($", \"fliesToEnd\": {share}"));

        Assert.Single(EffectChecker.Check(System.Text.Encoding.UTF8.GetBytes(file), "test.json", otherFiles: null));
    }

    [Fact]
    public void AHeartIsAPictureOfAParticle()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        player.Start(EffectSamples.Read(Coin("").Replace("disk", "heart", StringComparison.Ordinal)), Vector3.Zero);
        player.Step(StepSeconds);

        Assert.Equal(1, Draw(player).Length);
    }

    private Vector3 FindPlaceAfter(string part, Vector3 end, int steps)
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        player.Start(EffectSamples.Read(part), Vector3.Zero).ReachTo(end);

        for (int step = 0; step < steps; step++)
        {
            player.Step(StepSeconds);
        }

        return Assert.Single(Draw(player).ToArray()).Center;
    }

    private ReadOnlySpan<SpriteInstance> Draw(EffectPlayer player)
    {
        frame.Begin(blend: 1f, new ScreenSize(200, 100));
        frame.UseCamera(camera);
        player.Draw(frame, blend: 1f);
        return frame.DrawList.Sprites;
    }
}
