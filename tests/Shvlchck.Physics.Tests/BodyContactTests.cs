// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Physics.Tests;

/// <summary>What happens when a body touches something: it stays outside, feels no seams and gets no energy from it.</summary>
public sealed class BodyContactTests
{
    private const float Radius = CrateLab.BallRadius;

    /// <summary>A ball of a body may come this much closer to a surface than its radius, because it turns on a curve.</summary>
    private const float DeepestInside = 0.02f;

    private static readonly SurfaceMaterial Stone = Ground.CreateMaterial(friction: 0.6f, bounciness: 0.3f);

    [Fact]
    public void ABodyThatIsDroppedComesToRestOnItsBalls()
    {
        CrateLab lab = new(
            Ground.CreateFlat(30f, 12, Stone), new Vector3(0f, 3f, 0f), Quaternion.CreateFromYawPitchRoll(0.5f, 0.4f, 0.3f));

        lab.Run(600);
        Vector3 position = lab.Body.Position;
        lab.Run(600);

        Assert.Equal(CrateLab.HalfHeight, lab.Body.Position.Y, 0.001f);
        Assert.True(Vector3.Distance(position, lab.Body.Position) < 0.0001f);
        Assert.True(lab.Body.Velocity.Length() < 0.0001f);
        Assert.NotEmpty(lab.Body.Contacts);
    }

    [Fact]
    public void FrictionHoldsABodyOnASlopeUpToItsLimit()
    {
        // The slopes rise 5 and 7 units over a distance of 10. The friction is 0.6.
        Assert.True(SlideDown(rise: 5f) < 0.01f);
        Assert.True(SlideDown(rise: 7f) > 1f);

        static float SlideDown(float rise)
        {
            Surface slope = Ground.CreateFromOutline([new Vector2(-30f, -3f * rise), new Vector2(30f, 3f * rise)], 10f, 4, Stone);
            float angle = MathF.Atan2(rise, 10f);
            Quaternion rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angle);
            Vector3 up = Vector3.Transform(Vector3.UnitY, rotation);
            CrateLab lab = new(slope, up * CrateLab.HalfHeight, rotation);
            lab.Run(300);
            return Vector3.Distance(lab.Body.Position, up * CrateLab.HalfHeight);
        }
    }

    /// <summary>Flies at a thin plate from many directions, each time turned in another way.</summary>
    [Theory]
    [InlineData(60f)]
    [InlineData(200f)]
    public void AFastBodyPassesThroughNothing(float speed)
    {
        Surface plate = Ground.CreateBox(new Vector3(60f, 0.05f, 60f), 12, Stone);

        for (int turn = 0; turn < 24; turn++)
        {
            for (int tilt = 1; tilt <= 5; tilt++)
            {
                (float sideSine, float sideCosine) = MathF.SinCos(turn * MathF.Tau / 24f);
                (float downSine, float downCosine) = MathF.SinCos(tilt * MathF.PI / 10f);
                Vector3 direction = new(sideCosine * downCosine, -downSine, sideSine * downCosine);
                CrateLab lab = new(
                    plate, -direction * 6f / downSine, Quaternion.CreateFromYawPitchRoll(turn * 0.7f, tilt * 1.1f, turn * 0.3f));
                lab.Body.Velocity = direction * speed;
                lab.Body.Spin = new Vector3(turn - 12f, tilt, 5f);

                lab.Run(40, () =>
                {
                    foreach (Vector3 center in lab.GetBallCenters())
                    {
                        bool isOverPlate = MathF.Abs(center.X) < 30f && MathF.Abs(center.Z) < 30f;
                        Assert.True(
                            !isOverPlate || center.Y > 0.025f + Radius - DeepestInside,
                            $"A ball is at {center} after it came from {direction} with {speed}.");
                    }
                });
            }
        }
    }

    [Theory]
    [InlineData(1, 0f)]
    [InlineData(40, 0f)]
    [InlineData(40, 1f)]
    public void SlidingOverSeamsIsLikeSlidingOverOneLargeTile(int tiles, float sideways)
    {
        SurfaceMaterial ice = Ground.Frictionless;
        CrateLab lab = new(Ground.CreateFlat(100f, tiles, ice), new Vector3(-60f, CrateLab.HalfHeight, -30f * sideways));
        Vector3 velocity = new(30f, 0f, 15f * sideways);
        lab.Body.Velocity = velocity;

        lab.Run(180);

        Assert.True(Vector3.Distance(velocity, lab.Body.Velocity) < 0.0001f, $"The velocity became {lab.Body.Velocity}.");
        Assert.True(lab.Body.Spin.Length() < 0.0001f);
        Assert.Equal(CrateLab.HalfHeight, lab.Body.Position.Y, 0.0001f);
    }

    /// <summary>The wall has many pieces, and stands on the ground as a surface of its own.</summary>
    [Fact]
    public void SlidingAlongAWallCatchesOnNoSeam()
    {
        SurfaceBuilder walls = new();
        Ground.AddBox(walls, new Vector3(0f, 1f, 5f), new Vector3(180f, 4f, 2f), 60, Ground.Frictionless);
        Surface floor = Ground.CreateFlat(100f, 40, Ground.Frictionless);
        Vector3 start = new(-60f, CrateLab.HalfHeight, 4f - 0.5f - Radius);
        CrateLab lab = new([floor, walls.Build()], start, roughness: 0f);

        // Its right side is toward the wall, and it goes along the wall and a little into it.
        lab.Body.PlaceAt(start - new Vector3(0f, 0f, 1f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -MathF.PI / 2f));
        lab.Body.Velocity = new Vector3(30f, 0f, 2f);

        lab.Run(200);

        Assert.True(lab.Body.Velocity.X > 29.9f, $"The velocity became {lab.Body.Velocity}.");
        Assert.True(lab.Body.Position.X > 30f);
        Assert.True(MathF.Abs(lab.Body.Velocity.Z) < 2.01f);
    }

    [Fact]
    public void ABodyBouncesAsMuchAsTheSurfaceAndTheBodySay()
    {
        Assert.Equal(3f, BounceOff(springiness: 1f), 0.05f);
        Assert.Equal(1.5f, BounceOff(springiness: 0.5f), 0.05f);
        Assert.Equal(0f, BounceOff(springiness: 0f), 0.05f);

        static float BounceOff(float springiness)
        {
            CrateLab lab = new(Ground.CreateFlat(30f, 6, Stone), new Vector3(0f, 1f, 0f), springiness: springiness);
            lab.World.Gravity = Vector3.Zero;
            lab.Body.Velocity = new Vector3(0f, -10f, 0f);
            lab.Run(10);
            return lab.Body.Velocity.Y;
        }
    }

    [Fact]
    public void AContactSaysWhereAndHowStrongTheHitWas()
    {
        CrateLab lab = new(Ground.CreateFlat(30f, 6, Stone), new Vector3(2f, CrateLab.HalfHeight + 0.1f, 3f), springiness: 0f);
        lab.Body.Velocity = new Vector3(0f, -8f, 0f);

        lab.Run(1);

        Assert.All(lab.Body.Contacts, contact => Assert.Equal(Vector3.UnitY, contact.Normal));
        Assert.All(lab.Body.Contacts, contact => Assert.Equal(0f, contact.Position.Y, 0.0001f));
        Assert.Equal(8f, lab.Body.Contacts.Sum(contact => contact.Strength), 0.3f);
    }

    /// <summary>Throws bodies into a room with hills. They must stay inside, and never get energy from nothing.</summary>
    [Fact]
    public void ManyRandomRunsNeverGoWrong()
    {
        Surface room = CreateRoom(new Random(11));

        // Every run has a world and random numbers of its own, so the order in which they run changes nothing.
        Parallel.For(0, 1500, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, run => ThrowIntoRoom(room, run));
    }

    private static void ThrowIntoRoom(Surface room, int run)
    {
        Random random = new(run);
        CrateLab lab = new(
            room,
            new Vector3(Pick(6f), 6f, Pick(6f)),
            Quaternion.CreateFromYawPitchRoll(Pick(3f), Pick(3f), Pick(3f)),
            roughness: random.NextSingle(),
            springiness: random.NextSingle());
        lab.Body.Velocity = new Vector3(Pick(80f), Pick(80f), Pick(80f));
        lab.Body.Spin = new Vector3(Pick(20f), Pick(20f), Pick(20f));
        double energy = lab.Energy;

        lab.Run(60, () =>
        {
            Assert.True(lab.Energy <= energy + 0.01 + (Math.Abs(energy) * 1e-6), $"Run {run}: {energy} became {lab.Energy}.");
            energy = lab.Energy;

            foreach (Vector3 center in lab.GetBallCenters())
            {
                float farthest = 10f - Radius + DeepestInside;
                Assert.True(
                    MathF.Abs(center.X) < farthest && MathF.Abs(center.Z) < farthest && center.Y > Radius - 0.1f,
                    $"Run {run}: a ball is at {center}.");
            }
        });

        float Pick(float most)
        {
            return ((random.NextSingle() * 2f) - 1f) * most;
        }
    }

    [Fact]
    public void TheSameStepsGiveTheSameResultInEveryDigit()
    {
        Assert.Equal(Play(), Play());

        static (PreciseVector, PreciseRotation, PreciseVector, PreciseVector) Play()
        {
            CrateLab lab = new(
                CreateRoom(new Random(3)), new Vector3(1f, 5f, 2f), Quaternion.CreateFromYawPitchRoll(1f, 2f, 0.5f));
            lab.Body.Velocity = new Vector3(30f, 5f, -40f);
            lab.Body.Spin = new Vector3(5f, 1f, 3f);
            lab.Run(400);
            return (lab.Body.ExactPosition, lab.Body.ExactRotation, lab.Body.ExactVelocity, lab.Body.ExactSpin);
        }
    }

    /// <summary>A room of 20 by 20 units without a roof whose floor has low hills. Its walls are 200 units high.</summary>
    private static Surface CreateRoom(Random random)
    {
        float[] lines = Ground.CreateLines(-10f, 10f, 10);
        float[] heights = [.. Enumerable.Range(0, lines.Length * lines.Length).Select(_ => random.NextSingle())];
        SurfaceBuilder builder = new();
        Ground.AddGrid(builder, lines, lines, (column, row) => IsAtEdge(column) || IsAtEdge(row) ? 0f : heights[(column * lines.Length) + row], Stone);

        for (int line = 0; line < lines.Length - 1; line++)
        {
            AddWall(new Vector3(lines[line], 0f, -10f), new Vector3(lines[line + 1], 0f, -10f));
            AddWall(new Vector3(lines[line + 1], 0f, 10f), new Vector3(lines[line], 0f, 10f));
            AddWall(new Vector3(-10f, 0f, lines[line + 1]), new Vector3(-10f, 0f, lines[line]));
            AddWall(new Vector3(10f, 0f, lines[line]), new Vector3(10f, 0f, lines[line + 1]));
        }

        return builder.Build();

        bool IsAtEdge(int line)
        {
            return line == 0 || line == lines.Length - 1;
        }

        void AddWall(Vector3 left, Vector3 right)
        {
            Vector3 up = new(0f, 200f, 0f);
            builder.AddTriangle(left, right, right + up, Stone);
            builder.AddTriangle(left, right + up, left + up, Stone);
        }
    }
}
