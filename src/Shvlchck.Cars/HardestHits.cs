// 261227_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Physics;

namespace Shvlchck.Cars;

/// <summary>
/// Keeps the hardest hit of each kind in a step of the game, such as for a sound or sparks. A game that moves a car makes several
/// small steps of the physics world in each step of its own, and the world forgets what a car touched in the one before.
/// </summary>
/// <remarks>
/// Call <see cref="Clear"/> at the start of each step of the game, and <see cref="Add"/> after each step of the physics world.
/// </remarks>
public sealed class HardestHits
{
    /// <summary>Something whose push goes at least this much upward is the ground, which is up to 60 degrees from flat.</summary>
    private const float LeastUpwardPushOfGround = 0.5f;

    private readonly Hit[] hits = new Hit[Enum.GetValues<HitKind>().Length];

    /// <summary>What all touches of each kind did together in the small step that is looked at.</summary>
    private readonly Vector3[] pushes = new Vector3[Enum.GetValues<HitKind>().Length];

    /// <summary>Gives the hardest hit of a kind in this step of the game. Its strength is 0 when there was none.</summary>
    /// <param name="kind">What was hit.</param>
    public Hit Get(HitKind kind)
    {
        return hits[(int)kind];
    }

    /// <summary>Forgets everything. Call it at the start of each step of the game.</summary>
    public void Clear()
    {
        Array.Clear(hits);
    }

    /// <summary>Looks at what a car touched in a small step.</summary>
    /// <remarks>
    /// Something flat touches the car in several places at once, and each of them has only its part of the hit. So the pushes of a
    /// small step are added up.
    /// </remarks>
    /// <param name="contacts">What touched the car, from <see cref="Body.Contacts"/> of <see cref="Car.Body"/>.</param>
    public void Add(IReadOnlyList<Contact> contacts)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        Array.Clear(pushes);

        for (int index = 0; index < contacts.Count; index++)
        {
            Contact contact = contacts[index];
            pushes[(int)GetKind(contact)] += contact.Normal * contact.Strength;
        }

        for (int kind = 0; kind < pushes.Length; kind++)
        {
            float strength = pushes[kind].Length();

            if (strength > hits[kind].Strength)
            {
                hits[kind] = new Hit(strength, pushes[kind] / strength);
            }
        }
    }

    private static HitKind GetKind(in Contact contact)
    {
        if (contact.OtherBody is not null)
        {
            return HitKind.OtherBody;
        }

        return contact.Normal.Y >= LeastUpwardPushOfGround ? HitKind.Ground : HitKind.Wall;
    }
}
