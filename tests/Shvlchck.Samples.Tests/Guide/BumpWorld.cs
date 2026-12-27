// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Physics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Two sleds on flat ground that push each other.</summary>
internal sealed class BumpWorld
{
    private const float Side = 0.6f;
    private const float End = 1.2f;

    // Balls for the ground, and a bar along each side for other sleds.
    private static readonly BodyShape SledShape = new()
    {
        Mass = 100f,
        Size = new Vector3(1.8f, 0.6f, 3f),
        Balls =
        [
            new BodyBall(new Vector3(-Side, 0f, -End), 0.3f), new BodyBall(new Vector3(Side, 0f, -End), 0.3f),
            new BodyBall(new Vector3(-Side, 0f, End), 0.3f), new BodyBall(new Vector3(Side, 0f, End), 0.3f),
        ],
        Bars =
        [
            new BodyBar(new Vector3(-Side, 0f, -End), new Vector3(-Side, 0f, End), 0.3f),
            new BodyBar(new Vector3(Side, 0f, -End), new Vector3(Side, 0f, End), 0.3f),
            new BodyBar(new Vector3(-Side, 0f, -End), new Vector3(Side, 0f, -End), 0.3f),
            new BodyBar(new Vector3(-Side, 0f, End), new Vector3(Side, 0f, End), 0.3f),
        ],
        Roughness = 0.1f,
    };

    private readonly PhysicsWorld world = new()
    {
        Gravity = new Vector3(0f, -20f, 0f),
        BodyBounciness = 0.3f,
        BodyFriction = 0.2f,
    };

    public BumpWorld(Surface ground)
    {
        world.Add(ground);
        world.Add(First);
        world.Add(Second);
        First.PlaceAt(new Vector3(0f, 0.3f, 6f), Quaternion.Identity);
        Second.PlaceAt(new Vector3(0f, 0.3f, 0f), Quaternion.Identity);
    }

    public Body First { get; } = new(SledShape, highestSpeed: 40f);

    public Body Second { get; } = new(SledShape, highestSpeed: 40f);

    public void Step(float seconds)
    {
        world.Step(seconds);
    }

    // For the sound of a hit. The ground is in the list too, but it has no other body.
    public static float GetHardestHit(Body sled)
    {
        float hardest = 0f;

        foreach (Contact contact in sled.Contacts)
        {
            if (contact.OtherBody is not null)
            {
                hardest = MathF.Max(hardest, contact.Strength);
            }
        }

        return hardest;
    }
}
