// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>Slime from the file of an effect: a puddle whose drops flow into each other and apart again, with drops that fall from a ceiling.</summary>
/// <remarks>
/// It lies at <see cref="Place"/>. Call <see cref="Step"/> once in every step and <see cref="Draw"/> in every picture. When something steps in or
/// lands in it, call <see cref="Push"/>. The same steps always give the same slime. It is only seen: a game decides itself what the slime does.
/// </remarks>
public sealed class EffectSlime
{
    private const int DripPlaces = 3;
    private const int DropsOfDrip = 3;
    private const float Least = 0.001f;
    private const float Gravity = 14f;

    /// <summary>How strongly a drop is pulled back to its place, and how fast it gets slower.</summary>
    private const float Pull = 26f;
    private const float Slowing = 5.5f;

    private readonly SlimeValues values;
    private readonly Slime look;
    private readonly PuddleDrop[] puddle;
    private readonly Drip[] drips = new Drip[DripPlaces];
    private readonly SlimeDrop[] now;
    private readonly SlimeDrop[] before;
    private readonly float speed;
    private readonly float width;
    private readonly float radius;
    private readonly float rise;
    private readonly float picturesPerSecond;
    private double seconds;
    private double shownSeconds;
    private long picture = -1;

    internal EffectSlime(EffectFile file, ArtStyle style)
    {
        values = file.Slime!;
        Slime usual = new(default);
        float size = file.Size ?? 1f;
        Color color = file.Colors[values.Color];
        Name = file.Name;
        speed = file.Speed ?? 1f;
        width = values.Width * size;
        radius = MathF.Max(values.DropSize * size, Least);
        rise = (values.Rise ?? 0.6f) * size;
        picturesPerSecond = style.PicturesPerSecond ?? 0f;
        look = new Slime(color with { Alpha = color.Alpha * (1f - Math.Clamp(values.Clearness ?? 0.2f, 0f, 1f)) })
        {
            EdgeColor = values.EdgeColor is null ? usual.EdgeColor : file.Colors[values.EdgeColor],
            ShineColor = values.ShineColor is null ? usual.ShineColor : file.Colors[values.ShineColor],
            EdgeWidth = MathF.Max((values.EdgeWidth ?? 0.06f) * size, 0f),
            Shine = Math.Clamp(values.Shine ?? 0.8f, 0f, 1f),
            Heat = Math.Clamp(values.Heat ?? 0f, 0f, 1f),
            Brightness = MathF.Max(values.Brightness ?? 1f, 0f),
            Halo = Math.Clamp(values.Halo ?? 0f, 0f, 1f),
            Look = EffectDrawer.GetPaintingLook(style),
        };
        puddle = new PuddleDrop[Math.Clamp(values.Drops, 1, SlimeValues.MostInPuddle)];
        now = new SlimeDrop[puddle.Length + (DripPlaces * DropsOfDrip)];
        before = new SlimeDrop[now.Length];
        PlaceDrops();
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets or sets where the middle of the puddle lies on the ground. All of the slime moves along at once.</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not an ordinary number.</exception>
    public Vector2 Place
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value.X, nameof(Place));
            NumberCheck.ThrowIfNotFinite(value.Y, nameof(Place));
            field = value;
        }
    }

    /// <summary>Gets or sets how high above the ground the ceiling is from which drops fall, or null for none.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float? Ceiling
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value ?? 1f, nameof(Ceiling));
            field = value;
        }
    }

    /// <summary>Gets how wide the puddle is, in units.</summary>
    public float Width => width;

    /// <summary>Gets how many drops have fallen into the puddle so far.</summary>
    public int FallenCount { get; private set; }

    /// <summary>Reads slime from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/green-slime-2d.json</c>.</param>
    /// <param name="style">How the game is drawn, or null for the style that the file was made for.</param>
    /// <returns>The slime, at the middle of the world.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file is missing, has mistakes or is no slime.</exception>
    public static EffectSlime Load(GameData data, string fileName, ArtStyle? style = null)
    {
        EffectFile file = EffectReader.Read(data, fileName, style?.Name);
        return file.Slime is null ? throw EffectFamilies.CreateError(data, fileName, file) : new EffectSlime(file, style ?? ArtStyle.Get(file.Style));
    }

    /// <summary>Begins where another slime is, so that a change of its look does not let it jump.</summary>
    /// <param name="other">The other slime. With another number of drops, they begin where they want to be.</param>
    public void ContinueFrom(EffectSlime other)
    {
        ArgumentNullException.ThrowIfNull(other);
        seconds = other.seconds;
        FallenCount = other.FallenCount;
        Place = other.Place;
        Ceiling = other.Ceiling;
        other.drips.CopyTo(drips, 0);

        for (int index = 0; index < puddle.Length; index++)
        {
            bool goesOn = puddle.Length == other.puddle.Length;
            puddle[index].Offset = goesOn ? other.puddle[index].Offset : FindGoal(index);
            puddle[index].Speed = goesOn ? other.puddle[index].Speed : default;
        }

        picture = -1;
        Show();
        now.CopyTo(before, 0);
    }

    /// <summary>Pushes the slime away from a place, such as when somebody lands in it. Then it flows back.</summary>
    /// <param name="place">The place in the world.</param>
    /// <param name="reach">How far away drops still notice it, in units.</param>
    /// <param name="pushSpeed">How fast the nearest drops fly away, in units each second.</param>
    /// <exception cref="ArgumentException">Thrown when a number is not an ordinary one, or the reach is not above 0.</exception>
    public void Push(Vector2 place, float reach, float pushSpeed)
    {
        NumberCheck.ThrowIfNotFinite(place.X, nameof(place));
        NumberCheck.ThrowIfNotFinite(place.Y, nameof(place));
        NumberCheck.ThrowIfNotAboveZero(reach, nameof(reach));
        NumberCheck.ThrowIfNotFinite(pushSpeed, nameof(pushSpeed));
        Vector2 inSlime = place - Place;

        foreach (ref PuddleDrop drop in puddle.AsSpan())
        {
            Vector2 away = drop.Offset - inSlime;
            float distance = away.Length();

            if (distance < reach)
            {
                // Slime cannot go down, so what is pushed goes to the sides and up.
                Vector2 way = distance > Least ? away / distance : Vector2.UnitY;
                way.Y = MathF.Abs(way.Y) + 0.4f;
                drop.Speed += Vector2.Normalize(way) * (pushSpeed * (1f - (distance / reach)));
            }
        }
    }

    /// <summary>Lets the slime move. Call it once in every step.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    public void Step(float stepSeconds)
    {
        // Longer steps than this would let the springs of the drops fly apart, so they are cut into short ones.
        const float LongestPart = 1f / 30f;
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        int parts = Math.Clamp((int)MathF.Ceiling(stepSeconds / LongestPart), 1, 30);
        float partSeconds = MathF.Min(stepSeconds / parts, LongestPart);

        for (int part = 0; part < parts; part++)
        {
            seconds += partSeconds;
            MovePuddle(partSeconds);
            MoveDrips(partSeconds);
        }

        Show();
    }

    /// <summary>Draws the slime. The picture needs a flat camera.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="layer">The draw layer.</param>
    /// <param name="depth">Where it is between other things of its layer.</param>
    public void Draw(Frame frame, int layer = 0, float depth = 0f)
    {
        ArgumentNullException.ThrowIfNull(frame);
        Span<SlimeDrop> drops = stackalloc SlimeDrop[now.Length];
        int count = 0;

        for (int index = 0; index < now.Length; index++)
        {
            float shownRadius = float.Lerp(before[index].Radius, now[index].Radius, frame.Blend);

            if (shownRadius > Least)
            {
                drops[count] = new SlimeDrop(Place + Vector2.Lerp(before[index].Place, now[index].Place, frame.Blend), shownRadius);
                count++;
            }
        }

        frame.Draw(
            look with
            {
                GroundHeight = Place.Y,
                CeilingHeight = Place.Y + Ceiling,
                Seconds = (float)shownSeconds,
                Layer = layer,
                Depth = depth,
            },
            drops[..count]);
    }

    /// <summary>Gives all drops around the place of the slime, for tests. Those that are not there have no radius.</summary>
    internal ReadOnlySpan<SlimeDrop> FindShownDrops()
    {
        return now;
    }

    /// <summary>Gives a number from 0 to 1 that is always the same for a drop.</summary>
    private static float FindChance(int index, int number)
    {
        uint bits = ((uint)index * 2654435761u) ^ ((uint)number * 2246822519u);
        bits = (bits ^ (bits >> 15)) * 3266489917u;
        return ((bits ^ (bits >> 16)) & 0xFFFF) / 65536f;
    }

    private void PlaceDrops()
    {
        for (int index = 0; index < puddle.Length; index++)
        {
            float along = puddle.Length == 1 ? 0f : (((index + 0.5f) / puddle.Length) - 0.5f) * 2f;

            // It is flat at its ends, so the drops there are smaller.
            float share = float.Lerp(0.75f, 1.1f, FindChance(index, 1)) * (1f - (0.35f * along * along));
            ref PuddleDrop drop = ref puddle[index];
            drop.Home = new Vector2(along * MathF.Max((width / 2f) - radius, 0f), radius * 0.15f);
            drop.Radius = radius * share;
            drop.Offset = FindGoal(index);
        }

        for (int index = 0; index < drips.Length; index++)
        {
            // The first drops do not all fall at once.
            drips[index].Seconds = (values.DripSeconds ?? 0f) * DripPlaces * index / DripPlaces;
        }

        Show();
        now.CopyTo(before, 0);
    }

    /// <summary>Gives where a drop wants to be now. Each one goes its own way, and some of them rise out of the puddle for a while.</summary>
    private Vector2 FindGoal(int index)
    {
        double time = seconds * speed;
        float turn = FindChance(index, 2) * MathF.Tau;
        float side = (float)Math.Sin((time * (0.35 + (0.3 * FindChance(index, 3)))) + turn);
        float up = (float)Math.Sin((time * (0.5 + (0.45 * FindChance(index, 4)))) + (turn * 2f));
        float middle = 1f - MathF.Min(MathF.Abs(puddle[index].Home.X) / MathF.Max(width / 2f, Least), 1f);

        // Every third drop climbs, and those in the middle climb higher.
        float climb = index % 3 == 1 ? MathF.Max(up, 0f) * rise * (0.45f + middle) : 0.08f * radius * up;
        return puddle[index].Home + new Vector2(side * radius * 0.7f, climb);
    }

    private void MovePuddle(float stepSeconds)
    {
        float slower = MathF.Exp(-Slowing * stepSeconds);

        for (int index = 0; index < puddle.Length; index++)
        {
            ref PuddleDrop drop = ref puddle[index];
            drop.Speed = (drop.Speed + ((FindGoal(index) - drop.Offset) * (Pull * stepSeconds))) * slower;
            drop.Offset += drop.Speed * stepSeconds;

            if (drop.Offset.Y < 0f)
            {
                drop.Offset.Y = 0f;
                drop.Speed.Y = MathF.Max(drop.Speed.Y, 0f);
            }
        }
    }

    private void MoveDrips(float stepSeconds)
    {
        if (Ceiling is not float ceiling || values.DripSeconds is not float dripSeconds)
        {
            return;
        }

        float whole = MathF.Max(dripSeconds * DripPlaces / MathF.Max(speed, Least), Least);

        for (int index = 0; index < drips.Length; index++)
        {
            ref Drip drip = ref drips[index];

            if (drip.IsFalling)
            {
                Fall(ref drip, index, stepSeconds);
                continue;
            }

            drip.Seconds += stepSeconds;
            drip.Height = ceiling - FindHang(drip.Seconds / whole);

            if (drip.Seconds >= whole)
            {
                drip.Seconds = 0f;
                drip.IsFalling = true;
                drip.Speed = 0f;
            }
        }
    }

    /// <summary>Gives how far a drop hangs down: slowly at first, and then faster.</summary>
    private float FindHang(float share)
    {
        float late = Math.Clamp((share - 0.45f) / 0.55f, 0f, 1f);
        return radius * ((0.1f * MathF.Min(share, 1f)) + (1.5f * late * late * late));
    }

    private void Fall(ref Drip drip, int index, float stepSeconds)
    {
        drip.Speed += Gravity * stepSeconds;
        drip.Height -= drip.Speed * stepSeconds;

        if (drip.Height > radius * 0.5f)
        {
            return;
        }

        drip.IsFalling = false;
        FallenCount++;
        Push(Place + new Vector2(FindDripPlace(index), 0f), radius * 3f, MathF.Min(drip.Speed * 0.35f, 6f * radius / 0.35f));
    }

    private float FindDripPlace(int index)
    {
        return (((index + 0.5f) / DripPlaces) - 0.5f + ((FindChance(index, 9) - 0.5f) * 0.12f)) * width * 0.7f;
    }

    private void Show()
    {
        if (picturesPerSecond > 0f)
        {
            long next = (long)Math.Floor((seconds * picturesPerSecond) + 0.0001);

            if (next == picture)
            {
                return;
            }

            picture = next;
        }

        shownSeconds = seconds;
        now.CopyTo(before, 0);
        int index = 0;

        foreach (ref readonly PuddleDrop drop in puddle.AsSpan())
        {
            now[index] = new SlimeDrop(drop.Offset, drop.Radius);
            index++;
        }

        for (int drip = 0; drip < drips.Length; drip++)
        {
            ShowDrip(drip, index + (drip * DropsOfDrip));
        }

        if (picturesPerSecond > 0f)
        {
            now.CopyTo(before, 0);
        }
    }

    /// <summary>A drip is two lumps that stay at the ceiling, and one that comes off them.</summary>
    private void ShowDrip(int index, int first)
    {
        if (Ceiling is not float ceiling || values.DripSeconds is not float dripSeconds)
        {
            now.AsSpan(first, DropsOfDrip).Clear();
            return;
        }

        ref readonly Drip drip = ref drips[index];
        float place = FindDripPlace(index);
        float share = drip.IsFalling ? 0f : Math.Clamp(drip.Seconds * speed / MathF.Max(dripSeconds * DripPlaces, Least), 0f, 1f);
        float sway = (float)Math.Sin((seconds * speed * 0.8) + index) * radius * 0.12f;
        now[first] = new SlimeDrop(new Vector2(place - (radius * 0.45f) + sway, ceiling), radius * 0.72f);
        now[first + 1] = new SlimeDrop(new Vector2(place + (radius * 0.5f), ceiling), radius * 0.6f);
        float dropRadius = radius * (drip.IsFalling ? 0.55f : float.Lerp(0.2f, 0.55f, MathF.Min(share * 1.6f, 1f)));
        now[first + 2] = new SlimeDrop(new Vector2(place, drip.Height), dropRadius);

        // A drop that begins anew at the ceiling does not fly there.
        if (!drip.IsFalling && before[first + 2].Place.Y < drip.Height - radius)
        {
            before[first + 2] = now[first + 2];
        }
    }

    private struct PuddleDrop
    {
        public Vector2 Home;
        public Vector2 Offset;
        public Vector2 Speed;
        public float Radius;
    }

    private struct Drip
    {
        public float Seconds;
        public float Height;
        public float Speed;
        public bool IsFalling;
    }
}
