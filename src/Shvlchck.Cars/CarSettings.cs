// 261230_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Cars;

/// <summary>Everything that changes how a car drives. It comes from a file in the game's data, such as <c>car.json</c>. One unit is one meter.</summary>
/// <remarks>
/// The format of the file is <c>schemas/car.schema.json</c>. Start from the file of a car that drives well, such as the one of Common
/// Ground in <c>games/Spaces/src/data/racing/driving</c>, and change a few numbers at a time.
/// </remarks>
public sealed record CarSettings
{
    /// <summary>Gets the weight, the size and the touching parts of the car.</summary>
    [DataValue("The weight, the size and the touching parts of the car.")]
    public required ChassisSettings Chassis { get; init; }

    /// <summary>Gets where the wheels are.</summary>
    [DataValue("Where the wheels are.")]
    public required WheelSettings Wheels { get; init; }

    /// <summary>Gets the springs between the wheels and the car.</summary>
    [DataValue("The springs between the wheels and the car.")]
    public required SpringSettings Springs { get; init; }

    /// <summary>Gets how the tires hold on to the ground.</summary>
    [DataValue("How the tires hold on to the ground.")]
    public required TireSettings Tires { get; init; }

    /// <summary>Gets what makes the car faster.</summary>
    [DataValue("What makes the car faster.")]
    public required CarEngineSettings Engine { get; init; }

    /// <summary>Gets what makes the car slower.</summary>
    [DataValue("What makes the car slower.")]
    public required BrakeSettings Brakes { get; init; }

    /// <summary>Gets how far and how fast the front wheels turn.</summary>
    [DataValue("How far and how fast the front wheels turn.")]
    public required SteeringSettings Steering { get; init; }

    /// <summary>Gets what keeps the car on its wheels.</summary>
    [DataValue("What keeps the car on its wheels.")]
    public required BalanceSettings Balance { get; init; }

    internal static DataFormat<CarSettings> Format { get; } = new(
        "car", version: 1, "Everything that changes how a car drives. One unit is one meter.", CarsJson.Default.CarSettings);

    /// <summary>Reads a car from a file, and finds numbers that do not fit together.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>car.json</c>.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to
    /// correct them.
    /// </exception>
    public static CarSettings Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            CarSettings car = data.Read(fileName, Format);
            IReadOnlyList<CarMistake> mistakes = car.FindMistakes();

            if (mistakes.Count == 0)
            {
                return car;
            }

            byte[] file = data.ReadBytes(fileName);
            throw new ShvlchckException(
                CarErrorCodes.WrongCar,
                string.Join(
                    Environment.NewLine,
                    mistakes.Select(mistake => $"{fileName}, {JsonPlaceFinder.FindValue(file, mistake.Path)}: {mistake.Message}")));
        });
    }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        Chassis.ThrowIfWrong();
        Wheels.ThrowIfWrong();
        Springs.ThrowIfWrong();
        Tires.ThrowIfWrong();
        Engine.ThrowIfWrong();
        Brakes.ThrowIfWrong();
        Steering.ThrowIfWrong();
        Balance.ThrowIfWrong();

        if (FindMistakes() is [CarMistake first, ..])
        {
            throw new ArgumentException(first.Message);
        }
    }

    /// <summary>Finds the mistakes that a schema cannot express.</summary>
    private List<CarMistake> FindMistakes()
    {
        List<CarMistake> mistakes = [];
        AddIf(Chassis.Balls.Count == 0, "chassis.balls", "'chassis.balls' is empty. The car needs at least one ball to touch walls with.");
        AddIf(Tires.SlidingSlip <= Tires.BestSlip, "tires.slidingSlip", "'tires.slidingSlip' must be above 'tires.bestSlip'.");
        AddIf(Engine.Gears.Count == 0, "engine.gears", "'engine.gears' is empty. The car needs at least one gear.");
        AddIf(
            Engine.ShiftDownAt >= Engine.ShiftUpAt,
            "engine.shiftDownAt",
            "'engine.shiftDownAt' must be below 'engine.shiftUpAt', or the gears change back and forth all the time.");

        for (int index = 1; index < Engine.Gears.Count; index++)
        {
            string path = $"engine.gears[{index}].topSpeed";
            AddIf(
                Engine.Gears[index].TopSpeed <= Engine.Gears[index - 1].TopSpeed,
                path,
                $"'{path}' must be above the top speed of the gear before it.");
        }

        return mistakes;

        void AddIf(bool isWrong, string path, string message)
        {
            if (isWrong)
            {
                mistakes.Add(new CarMistake(path, message));
            }
        }
    }

    /// <summary>Something that is wrong at a place in the file.</summary>
    /// <param name="Path">The names that lead to it, as <see cref="JsonPlaceFinder.FindValue"/> takes them.</param>
    /// <param name="Message">What is wrong and how to correct it.</param>
    private readonly record struct CarMistake(string Path, string Message);
}
