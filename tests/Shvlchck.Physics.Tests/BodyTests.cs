// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Physics.Tests;

public sealed class BodyTests
{
    private static readonly Vector3 HighUp = new(0f, 100f, 0f);

    [Fact]
    public void ABodyFallsLikeEverythingElse()
    {
        CrateLab lab = new(CreateFloor(), HighUp);

        lab.Run(60);

        Assert.Equal(-CrateLab.Gravity, lab.Body.Velocity.Y, 0.001f);
        Assert.Equal(100f - (CrateLab.Gravity / 2f), lab.Body.Position.Y, 0.1f);
        Assert.Equal(Vector3.Zero, lab.Body.Spin);
        Assert.Empty(lab.Body.Contacts);
    }

    [Fact]
    public void AShoveThroughTheMiddleOnlyMovesTheBody()
    {
        CrateLab lab = new(CreateFloor(), HighUp);

        lab.Body.Shove(new Vector3(3f * CrateLab.Mass, 0f, 0f), HighUp + new Vector3(-5f, 0f, 0f));

        AssertNear(new Vector3(3f, 0f, 0f), lab.Body.Velocity);
        AssertNear(Vector3.Zero, lab.Body.Spin);
    }

    [Fact]
    public void AShoveAtTheFrontAlsoTurnsTheBody()
    {
        CrateLab lab = new(CreateFloor(), HighUp);
        Vector3 front = lab.Body.GetPlace(new Vector3(0f, 0f, -1.6f));

        lab.Body.Shove(new Vector3(CrateLab.Mass, 0f, 0f), front);

        // To the right at the front is clockwise from above. A solid box turns by lever * 12 / (width * width + length * length).
        AssertNear(new Vector3(1f, 0f, 0f), lab.Body.Velocity);
        AssertNear(new Vector3(0f, -1.6f * 12f / ((1.8f * 1.8f) + (3.2f * 3.2f)), 0f), lab.Body.Spin);
    }

    [Fact]
    public void TheMassAtAPlaceSaysHowMuchAShoveChangesItsSpeed()
    {
        Quaternion rotation = Quaternion.CreateFromYawPitchRoll(0.4f, -0.3f, 0.7f);
        CrateLab lab = new(CreateFloor(), HighUp, rotation);
        Vector3 place = lab.Body.GetPlace(new Vector3(0.7f, -0.4f, 1.1f));
        Vector3 direction = Vector3.Normalize(new Vector3(0.3f, 0.8f, -0.5f));
        lab.Body.Velocity = new Vector3(4f, 1f, -2f);
        lab.Body.Spin = new Vector3(0.5f, -1f, 0.25f);
        float before = Vector3.Dot(lab.Body.GetVelocityAt(place), direction);

        lab.Body.Shove(direction * 2f * lab.Body.GetMassAt(place, direction * 7f), place);

        Assert.Equal(before + 2f, Vector3.Dot(lab.Body.GetVelocityAt(place), direction), 0.0001f);
        Assert.InRange(lab.Body.GetMassAt(place, direction), 1f, CrateLab.Mass);
        Assert.Equal(CrateLab.Mass, lab.Body.GetMassAt(lab.Body.Position, direction), 0.01f);
    }

    [Fact]
    public void PlacesAndDirectionsTurnWithTheBody()
    {
        CrateLab lab = new(CreateFloor(), HighUp, Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2f));

        // A quarter turn to the left, seen from above.
        AssertNear(new Vector3(-1f, 0f, 0f), lab.Body.GetDirection(-Vector3.UnitZ));
        AssertNear(HighUp + new Vector3(-2f, 0f, -1f), lab.Body.GetPlace(new Vector3(1f, 0f, -2f)));
        AssertNear(new Vector3(0f, 0f, -1f), lab.Body.GetDirection(Vector3.UnitX));
    }

    /// <summary>Nothing pushes it in the air, so neither its energy nor its swing may grow, however long it tumbles.</summary>
    [Fact]
    public void ATumblingBodyKeepsItsEnergy()
    {
        PhysicsWorld world = new() { Gravity = Vector3.Zero };
        Body body = new(CrateLab.CreateShape(), 200f);
        body.Spin = new Vector3(3f, 0.1f, 2f);
        world.Add(body);
        double energy = body.Energy;

        for (int step = 0; step < 3600; step++)
        {
            world.Step(CrateLab.StepSeconds);
            Assert.True(body.Energy <= energy * 1.000001, $"Step {step} has the energy {body.Energy} instead of {energy}.");
        }

        Assert.True(body.Energy > energy * 0.9);
        Assert.Equal(Vector3.Zero, body.Position);
    }

    [Fact]
    public void NoBodyGetsFasterThanItsLimit()
    {
        CrateLab lab = new(CreateFloor(), HighUp, highestSpeed: 20f);
        lab.Body.Velocity = new Vector3(500f, 0f, 0f);
        lab.Body.Spin = new Vector3(0f, 1e6f, 0f);

        lab.Run(1);

        Assert.InRange(lab.Body.Velocity.Length(), 19.9f, 20.001f);
        Assert.InRange(lab.Body.Spin.Length() * 1.2f, 1f, 20f);
    }

    [Fact]
    public void ABodyRemembersWhereItWasBeforeTheStep()
    {
        CrateLab lab = new(CreateFloor(), HighUp);
        lab.Body.Velocity = new Vector3(6f, 0f, 0f);
        lab.Body.Spin = new Vector3(0f, 1f, 0f);
        lab.Run(1);
        (Vector3 position, Quaternion rotation) = (lab.Body.Position, lab.Body.Rotation);

        lab.Run(1);

        Assert.Equal(position, lab.Body.PreviousPosition);
        Assert.Equal(rotation, lab.Body.PreviousRotation);
        Assert.NotEqual(position, lab.Body.Position);

        lab.Body.PlaceAt(HighUp, Quaternion.Identity);

        Assert.Equal(HighUp, lab.Body.PreviousPosition);
        Assert.Equal(Vector3.Zero, lab.Body.Velocity);
        Assert.Equal(Vector3.Zero, lab.Body.Spin);
    }

    [Fact]
    public void ABodyDoesNotNoticeABall()
    {
        CrateLab lab = new(CreateFloor(), new Vector3(0f, CrateLab.HalfHeight, 0f));
        Ball ball = new(0.5f, 40f);
        ball.PlaceAt(new Vector3(0f, 0.5f, 5f));
        ball.Velocity = new Vector3(0f, 0f, -10f);
        lab.World.Add(ball);

        lab.Run(60);

        Assert.True(ball.Position.Z < -2f);
        Assert.Equal(0f, lab.Body.Position.Z, 0.001f);
        Assert.Single(lab.World.Bodies);
    }

    [Fact]
    public void WhatMakesNoSenseIsRefusedWhereItComesIn()
    {
        BodyShape shape = CrateLab.CreateShape();
        Assert.Throws<ArgumentOutOfRangeException>(() => new Body(shape with { Mass = 0f }, 10f));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Body(shape with { Size = new Vector3(1f, 0f, 1f) }, 10f));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Body(shape with { Springiness = 2f }, 10f));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Body(shape, 0f));
        Assert.Contains(
            "at least one ball",
            Assert.Throws<ArgumentException>(() => new Body(shape with { Balls = [] }, 10f)).Message,
            StringComparison.Ordinal);

        CrateLab lab = new(CreateFloor(), HighUp);
        Assert.Throws<ArgumentException>(() => lab.Body.Velocity = new Vector3(float.NaN, 0f, 0f));
        Assert.Throws<ArgumentException>(() => lab.Body.Shove(new Vector3(float.PositiveInfinity, 0f, 0f), Vector3.Zero));
        Assert.Throws<ArgumentException>(() => lab.Body.GetMassAt(Vector3.Zero, Vector3.Zero));
        Assert.Throws<ArgumentException>(() => lab.Body.PlaceAt(HighUp, default));
        Assert.Throws<ArgumentException>(() => lab.World.Add(lab.Body));
    }

    [Fact]
    public void AStepMakesNoGarbage()
    {
        CrateLab lab = new(CreateFloor(), new Vector3(0f, 2f, 0f), Quaternion.CreateFromYawPitchRoll(0.3f, 0.2f, 0.1f));
        lab.Body.Velocity = new Vector3(5f, 0f, 3f);
        lab.Run(300);
        lab.Body.Velocity = new Vector3(5f, 3f, 3f);

        // The lists of what is near grow at the first look, and keep their length.
        _ = lab.World.LookAlong(lab.Body.Position, -Vector3.UnitY, 5f);

        long before = GC.GetAllocatedBytesForCurrentThread();

        for (int step = 0; step < 100; step++)
        {
            lab.World.Step(CrateLab.StepSeconds);
            lab.Body.Shove(Vector3.UnitX, lab.Body.Position);
            _ = lab.World.LookAlong(lab.Body.Position, -Vector3.UnitY, 5f);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static Surface CreateFloor()
    {
        return Ground.CreateFlat(30f, 6, Ground.CreateMaterial());
    }

    private static void AssertNear(Vector3 expected, Vector3 actual)
    {
        Assert.True(Vector3.Distance(expected, actual) < 0.0001f, $"Expected {expected}, but it is {actual}.");
    }
}
