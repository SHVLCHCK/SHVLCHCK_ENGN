// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Driving;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>The file <c>car.json</c>.</summary>
internal static class CarFile
{
    public const string FileName = "car.json";

    public static DataFormat<CarSettings> Format { get; } = new(
        "car", version: 1, "Everything that changes how the car drives. One unit is one meter.", RoadworksJson.Default.CarSettings);

    /// <summary>Finds the mistakes that the schema cannot express.</summary>
    /// <exception cref="ShvlchckException">Thrown when two values do not fit together.</exception>
    public static CarSettings Read(GameData data)
    {
        CarSettings car = data.Read(FileName, Format);
        ThrowIf(car.Chassis.Balls.Count == 0, "'chassis.balls' is empty. The car needs at least one ball to touch walls with.");
        ThrowIf(car.Tires.SlidingSlip <= car.Tires.BestSlip, "'tires.slidingSlip' must be above 'tires.bestSlip'.");
        ThrowIf(car.Engine.Gears.Count == 0, "'engine.gears' is empty. The car needs at least one gear.");
        ThrowIf(
            car.Engine.ShiftDownAt >= car.Engine.ShiftUpAt,
            "'engine.shiftDownAt' must be below 'engine.shiftUpAt', or the gears change back and forth all the time.");

        for (int index = 1; index < car.Engine.Gears.Count; index++)
        {
            ThrowIf(
                car.Engine.Gears[index].TopSpeed <= car.Engine.Gears[index - 1].TopSpeed,
                $"'engine.gears[{index}].topSpeed' must be above the top speed of the gear before it.");
        }

        return car;
    }

    private static void ThrowIf(bool isWrong, string message)
    {
        if (isWrong)
        {
            throw DataMistake.In(FileName, message);
        }
    }
}
