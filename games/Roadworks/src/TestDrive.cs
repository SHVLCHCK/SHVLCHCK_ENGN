// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Area;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Physics;

namespace Shvlchck.Games.Roadworks;

/// <summary>One car in the test area. It needs no window, and knows nothing about keys or pictures.</summary>
internal sealed class TestDrive
{
    private readonly WorldFile rules;

    public TestDrive(CarSettings car, WorldFile rules, TestArea area)
    {
        this.rules = rules;
        Area = area;
        World = new PhysicsWorld { Gravity = new Vector3(0f, -rules.Gravity, 0f), SlowestBounce = rules.SlowestBounce };

        foreach (Surface surface in area.Surfaces)
        {
            World.Add(surface);
        }

        Car = new Car(car, World);
        PutBack();
    }

    public TestArea Area { get; }

    public PhysicsWorld World { get; }

    public Car Car { get; }

    /// <summary>How often the car was put back, whether by the player or because it fell out of the area.</summary>
    public int PutBackCount { get; private set; }

    /// <summary>Plays one step of the game.</summary>
    public void Step(in CarControls controls, float seconds)
    {
        float smallStep = seconds / rules.SmallSteps;
        Car.BeginStep();

        for (int step = 0; step < rules.SmallSteps; step++)
        {
            Car.Push(controls, smallStep);
            World.Step(smallStep);
        }

        if (Car.Body.Position.Y < Area.LowestHeight - rules.FallDepth)
        {
            PutBack();
            PutBackCount++;
        }
    }

    /// <summary>Puts the car back to the start because the player asked for it.</summary>
    public void PutBackForPlayer()
    {
        PutBack();
        PutBackCount++;
    }

    /// <summary>Goes on where another drive in the same area is now, with the values of this one.</summary>
    public void TakeOver(TestDrive other)
    {
        Body body = other.Car.Body;
        Car.PlaceAt(body.Position, body.Rotation);
        Car.Body.Velocity = body.Velocity;
        Car.Body.Spin = body.Spin;
        PutBackCount = other.PutBackCount;
    }

    private void PutBack()
    {
        Car.PlaceAt(Area.StartPlace + (Vector3.UnitY * Car.GetStandingHeight()), Area.StartRotation);
    }
}
