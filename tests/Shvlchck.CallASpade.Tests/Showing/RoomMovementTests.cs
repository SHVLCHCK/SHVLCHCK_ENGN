// 261227_code
// 261227_documentation
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Showing;

namespace Shvlchck.CallASpade.Tests.Showing;

public sealed class RoomMovementTests
{
    private const int StepsPerSecond = 120;
    private static readonly RoomFile Room = TestFiles.Game.Room;

    /// <summary>The light changes slowly and only a little. Quick or strong changes can harm people who are sensitive to them.</summary>
    [Fact]
    public void TheFireFlickersSoftly()
    {
        RoomMovement movement = Create();
        List<float> brightness = Watch(movement, isCalm: false);

        Assert.True(brightness.Max() - brightness.Min() > 0.1f, "The fire does not flicker.");
        Assert.All(brightness, value => Assert.InRange(value, 1f - Room.Light.Amount, 1f));
        Assert.All(brightness.Zip(brightness.Skip(1)), pair => Assert.True(MathF.Abs(pair.First - pair.Second) < 0.03f));
        Assert.True(Room.Light.Amount * Room.Light.TableShare < 0.15f, "The light on the cards changes too much.");
    }

    [Fact]
    public void ForCalmPlayersTheFireStandsStillAndTheSnowGoesOn()
    {
        RoomMovement movement = Create();
        (int fire, int candle, int snow) = (movement.Fire.Cell, movement.Candle.Cell, movement.Snow.Cell);

        List<float> brightness = Watch(movement, isCalm: true);

        Assert.Single(brightness.Distinct());
        Assert.Equal((fire, candle), (movement.Fire.Cell, movement.Candle.Cell));
        Assert.NotEqual(snow, movement.Snow.Cell);
    }

    private static RoomMovement Create()
    {
        return new RoomMovement(Room, TestFiles.Game.Pictures, StepsPerSecond);
    }

    private static List<float> Watch(RoomMovement movement, bool isCalm)
    {
        List<float> brightness = [];

        for (int step = 0; step < (10 * StepsPerSecond) + 40; step++)
        {
            movement.Step(1f / StepsPerSecond, isCalm);
            brightness.Add(movement.FireBrightness);
        }

        return brightness;
    }
}
