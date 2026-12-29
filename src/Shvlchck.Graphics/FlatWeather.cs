// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>Lets a <see cref="Weather"/> be seen in a flat view: rain, hail, snow, ash and fog in several depths, which land on what a game names.</summary>
/// <remarks>
/// Call <see cref="Step"/> once in every step, right after <see cref="Weather.Step"/>, and <see cref="Draw"/> in every picture. What is far away
/// moves less with the camera, and what is near moves more. Runs with the same steps are always the same.
/// </remarks>
/// <param name="weather">What falls, how much, in which wind, and how white the world is.</param>
public sealed class FlatWeather(Weather weather)
{
    /// <summary>The most drops or flakes at once, in all depths together.</summary>
    public const int MostDrops = 3200;

    /// <summary>The most ledges that one weather can know. Give only those near the camera when a level has more.</summary>
    public const int MostLedges = 512;

    /// <summary>The index of the depth in which the game itself is. Only there, something lands.</summary>
    private const int OwnDepth = 2;
    private const int DropsInDepth = MostDrops / 4;

    /// <summary>So far beside the view, everything goes on, so that nothing is missing when the camera moves.</summary>
    private const float Beside = 1.5f;
    private const float SecondsOfSplash = 0.24f;
    private const float SecondsOnGround = 1.4f;

    /// <summary>How much each depth moves with the world, and how large and fast things look there.</summary>
    private static readonly DepthLook[] Depths = [new(0.4f, 0.55f, 0.45f), new(0.7f, 0.75f, 0.7f), new(1f, 1f, 1f), new(1.5f, 1.7f, 0.6f)];

    private readonly Drop[] drops = new Drop[MostDrops];
    private readonly ShownDrop[] shownBefore = new ShownDrop[MostDrops];
    private readonly ShownDrop[] shownNow = new ShownDrop[MostDrops];
    private readonly List<Ledge> ledges = [];
    private readonly List<Ledge> openLedges = [];
    private readonly List<WaterLine> waters = [];
    private readonly Vector2[] carriedFog = new Vector2[2];
    private PictureClock clock;
    private Vector2 center;
    private Vector2 half;
    private Vector2 velocity;
    private long births;
    private double seconds;
    private float shownSeconds;
    private bool hasStarted;

    /// <summary>Gets the weather.</summary>
    public Weather Weather { get; } = weather ?? throw new ArgumentNullException(nameof(weather));

    /// <summary>Gets or sets how everything is drawn: smoothly, with hard edges, or in the pixels of the art.</summary>
    /// <remarks>With hard edges, there are fewer and larger drops and flakes, as somebody would draw them.</remarks>
    /// <exception cref="ArgumentException">Thrown when one of its numbers is not possible.</exception>
    public PaintingLook Look
    {
        get;
        set
        {
            value.ThrowIfImpossible();
            field = value;
        }
    }

    /// <summary>Gets or sets how many pictures it shows in one second, or 0 to move all the time.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float PicturesPerSecond
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(PicturesPerSecond));
            field = value;
        }
    }

    /// <summary>Gets or sets the draw layer of what is far away.</summary>
    public int FarLayer { get; set; } = -1;

    /// <summary>Gets or sets the draw layer of what falls where the game is, and of the snow on ledges.</summary>
    public int Layer { get; set; } = 1;

    /// <summary>Gets or sets the draw layer of what falls near the viewer.</summary>
    public int NearLayer { get; set; } = 2;

    /// <summary>Gets or sets how much fog there is, from 0 for none to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Fog
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Fog));
            field = value;
        }
    }

    /// <summary>Gets or sets the color of the fog.</summary>
    public Color FogColor { get; set; } = new(0.8f, 0.85f, 0.9f);

    /// <summary>Gets or sets where the fog lies, along Y, or null for fog in all of the view.</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not an ordinary number.</exception>
    public float? FogGround
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value ?? 0f, nameof(FogGround));
            field = value;
        }
    }

    /// <summary>Gets or sets how high the fog reaches above <see cref="FogGround"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float FogHeight
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(FogHeight));
            field = value;
        }
    } = 2.5f;

    /// <summary>Gets or sets how large the lumps of the fog are.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float FogLumpSize
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(FogLumpSize));
            field = value;
        }
    } = 3f;

    /// <summary>Gets or sets how high snow lies on ledges when the world is as white as it can be, in units of the world. 0 lets none lie.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float SnowDepth
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(SnowDepth));
            field = value;
        }
    } = 0.25f;

    /// <summary>Gets the parts of the ledges on which snow can lie, because no other ledge is above them.</summary>
    public ReadOnlySpan<Ledge> OpenLedges => CollectionsMarshal.AsSpan(openLedges);

    /// <summary>Gets how many drops or flakes have landed on ledges and water so far.</summary>
    public long LandedCount { get; private set; }

    /// <summary>Gets where the last drop or flake landed, or null before the first one.</summary>
    public Vector2? LastLanding { get; private set; }

    /// <summary>Says what is ground. It replaces the ledges from before.</summary>
    /// <param name="newLedges">The ledges. They also keep what is below them dry.</param>
    /// <exception cref="ArgumentException">Thrown when there are more than <see cref="MostLedges"/>, or when one is not possible.</exception>
    public void SetLedges(ReadOnlySpan<Ledge> newLedges)
    {
        if (newLedges.Length > MostLedges)
        {
            throw new ArgumentException(
                $"There are {newLedges.Length} ledges, but a weather can know {MostLedges}. Give only those near the camera.", nameof(newLedges));
        }

        foreach (ref readonly Ledge ledge in newLedges)
        {
            ledge.ThrowIfImpossible();
        }

        ledges.Clear();
        ledges.AddRange(newLedges);
        FindOpenLedges();
    }

    /// <summary>Lets drops land on water, where they make small waves.</summary>
    /// <param name="line">The surface of the water.</param>
    public void AddWater(WaterLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (!waters.Contains(line))
        {
            waters.Add(line);
        }
    }

    /// <summary>Forgets all water, such as when a new level begins.</summary>
    public void ClearWaters()
    {
        waters.Clear();
    }

    /// <summary>Begins where another weather is: what falls and the fog stay where they are. The ledges and waters of this one stay its own.</summary>
    /// <param name="other">The other weather.</param>
    public void ContinueFrom(FlatWeather other)
    {
        ArgumentNullException.ThrowIfNull(other);
        other.drops.CopyTo(drops, 0);
        other.shownBefore.CopyTo(shownBefore, 0);
        other.shownNow.CopyTo(shownNow, 0);
        other.carriedFog.CopyTo(carriedFog, 0);
        clock = other.clock;
        center = other.center;
        half = other.half;
        velocity = other.velocity;
        births = other.births;
        seconds = other.seconds;
        shownSeconds = other.shownSeconds;
        hasStarted = other.hasStarted;
    }

    /// <summary>Lets time go by. Call it once in every step, after <see cref="Weather.Step"/>.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    /// <param name="viewCenter">Where the camera looks.</param>
    /// <param name="viewSize">How wide and high the view is, in units of the world.</param>
    /// <exception cref="ArgumentException">Thrown when a number is not possible.</exception>
    public void Step(float stepSeconds, Vector2 viewCenter, Vector2 viewSize)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        NumberCheck.ThrowIfNotFinite(viewCenter, nameof(viewCenter));
        NumberCheck.ThrowIfNotAboveZero(viewSize.X, nameof(viewSize));
        NumberCheck.ThrowIfNotAboveZero(viewSize.Y, nameof(viewSize));

        Vector2 newHalf = (viewSize / 2f) + new Vector2(Beside);
        bool isElsewhere = !hasStarted || Vector2.Abs(viewCenter - center).X > viewSize.X || Vector2.Abs(viewCenter - center).Y > viewSize.Y
            || newHalf.X > half.X * 1.3f || newHalf.Y > half.Y * 1.3f;
        Vector2 cameraWay = isElsewhere ? Vector2.Zero : viewCenter - center;
        center = viewCenter;
        half = newHalf;
        seconds += stepSeconds;
        hasStarted = true;
        velocity = FindVelocity();
        MoveFog(stepSeconds);

        for (int depth = 0; depth < Depths.Length; depth++)
        {
            MoveDepth(depth, stepSeconds, cameraWay * (1f - Depths[depth].Parallax), isElsewhere);
        }

        if (clock.Step(stepSeconds, PicturesPerSecond) || isElsewhere)
        {
            Show();
        }
    }

    /// <summary>Draws all of it. The picture needs a flat camera, so call <see cref="Frame.UseCamera"/> before.</summary>
    /// <param name="frame">The picture.</param>
    /// <exception cref="InvalidOperationException">Thrown when the camera of the picture is not flat.</exception>
    public void Draw(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        if (frame.IsInSpace)
        {
            throw new InvalidOperationException(
                "This weather is for a flat view, but the camera of this picture is not flat. Call UseCamera with a flat camera before, or use "
                    + "frame.UseWeather for a world with depth.");
        }

        frame.DrawWeather(this);
    }

    /// <summary>Adds everything that is seen on a picture.</summary>
    /// <param name="list">What gets it.</param>
    /// <param name="blend">How far the picture is between two steps.</param>
    /// <param name="view">What the picture shows: left, bottom, right and top.</param>
    internal void AddTo(FlatList list, float blend, Vector4 view)
    {
        AddFog(list, view, isNear: false);

        for (int depth = 0; depth < Depths.Length; depth++)
        {
            if (depth == OwnDepth)
            {
                AddSnow(list, view);
            }

            AddDrops(list, depth, blend);
        }

        AddFog(list, view, isNear: true);
    }

    private static bool IsFlake(FallingKind kind)
    {
        return kind is FallingKind.Snow or FallingKind.Ash;
    }

    private bool IsDrawn => Look.HasHardEdges && Look.PixelSize == 0f;

    /// <summary>Gives how fast and where something falls that is neither far nor near.</summary>
    private Vector2 FindVelocity()
    {
        FallingLook usual = FallingLook.Of(Weather.Kind);
        float wind = Weather.Wind?.FindVelocity(new Vector3(center, 0f)).X ?? 0f;
        float fall = Weather.Kind switch
        {
            FallingKind.Rain => 13f,
            FallingKind.Hail => 14f,
            FallingKind.Snow => 1.5f,
            _ => 0.9f,
        };
        return new Vector2(wind * usual.CarriedByWind, -fall * Weather.FallSpeed);
    }

    private int CountWished(int depth)
    {
        float inOneUnit = Weather.Kind switch
        {
            FallingKind.Rain => 1.3f,
            FallingKind.Hail => 0.6f,
            FallingKind.Snow => 1.5f,
            _ => 0.9f,
        };
        float share = (IsDrawn ? 0.4f : 1f) * Depths[depth].Share;
        float count = inOneUnit * share * Weather.Amount * 4f * half.X * half.Y;
        return (int)MathF.Min(count, DropsInDepth);
    }

    private void MoveFog(float stepSeconds)
    {
        Vector3 wind = Weather.Wind?.FindVelocity(new Vector3(center, 0f)) ?? Vector3.Zero;
        carriedFog[0] += new Vector2(((wind.X * 0.25f) + 0.12f) * stepSeconds, 0f);
        carriedFog[1] += new Vector2(((wind.X * 0.6f) + 0.2f) * stepSeconds, 0f);
    }

    private void MoveDepth(int depth, float stepSeconds, Vector2 cameraWay, bool isElsewhere)
    {
        int first = depth * DropsInDepth;
        int wished = CountWished(depth);

        for (int index = 0; index < DropsInDepth; index++)
        {
            ref Drop drop = ref drops[first + index];
            bool isWished = index < wished;

            if (isElsewhere)
            {
                drop = isWished ? Create(depth, isAnywhere: true) : default;
                continue;
            }

            if (drop.State == DropState.None)
            {
                drop = isWished ? Create(depth, isAnywhere: false) : default;
                continue;
            }

            drop.Place += cameraWay;

            if (drop.State == DropState.Lying)
            {
                Lie(ref drop, stepSeconds);
            }
            else
            {
                Fall(ref drop, depth, stepSeconds);
            }

            if (drop.State == DropState.None && isWished)
            {
                drop = Create(depth, isAnywhere: false);
            }
        }
    }

    /// <summary>Makes a new drop above the view, or anywhere in it when the weather is seen for the first time.</summary>
    private Drop Create(int depth, bool isAnywhere)
    {
        long number = births++;
        float across = SteadyNoise.FindNumber(11, number);
        float up = SteadyNoise.FindNumber(12, number);

        // Above the view, they begin at different heights, so that they do not come in rows.
        float height = isAnywhere ? center.Y - half.Y + (2f * half.Y * up) : center.Y + half.Y + (up * MathF.Min(-velocity.Y * 0.15f, 2f));
        Drop drop = new()
        {
            State = DropState.Falling,
            Place = new Vector2(center.X - half.X + (2f * half.X * across), height),
            Chance = SteadyNoise.FindNumber(13, number),
            Number = number + 1,
        };
        drop.IsSheltered = IsSheltered(drop.Place, depth);
        return drop;
    }

    private void Fall(ref Drop drop, int depth, float stepSeconds)
    {
        DepthLook look = Depths[depth];
        float own = 0.85f + (0.3f * drop.Chance);
        Vector2 speed = velocity * (own * float.Lerp(1f, look.Scale, 0.6f));
        FallingKind kind = Weather.Kind;

        if (drop.Bounces > 0)
        {
            drop.Rise -= 25f * stepSeconds;
            speed = new Vector2(((drop.Chance - 0.5f) * 3f) + (velocity.X * 0.3f), drop.Rise);
        }
        else if (IsFlake(kind))
        {
            float moment = (float)((seconds * (0.7 + (0.6 * drop.Chance))) % 1000.0);
            speed.X += MathF.Cos((moment + drop.Chance) * MathF.Tau * 0.5f) * 0.7f * Weather.Sway * look.Scale;
        }

        Vector2 before = drop.Place;
        drop.Place += speed * stepSeconds;
        drop.Way = speed;

        if (depth == OwnDepth && Land(ref drop, before))
        {
            return;
        }

        KeepInView(ref drop, depth);

        if (depth > OwnDepth)
        {
            drop.IsSheltered = IsSheltered(drop.Place, depth);
        }
    }

    /// <summary>What leaves the view at a side comes back at the other one, and what leaves it at the bottom is gone.</summary>
    private void KeepInView(ref Drop drop, int depth)
    {
        Vector2 way = drop.Place - center;

        if (way.Y < -half.Y)
        {
            drop.State = DropState.None;
            return;
        }

        Vector2 moved = new(
            way.X < -half.X ? 2f * half.X : way.X > half.X ? -2f * half.X : 0f,
            way.Y > half.Y + 2.5f ? -2f * half.Y : 0f);

        if (moved != Vector2.Zero)
        {
            drop.Place += moved;
            drop.Number = births++ + 1;
            drop.IsSheltered = IsSheltered(drop.Place, depth);
        }
    }

    /// <summary>Whether a ledge is between a place and the sky, on the way that a drop came.</summary>
    private bool IsSheltered(Vector2 place, int depth)
    {
        // What is far away is behind everything of the game, so nothing there keeps it dry.
        if (depth < OwnDepth)
        {
            return false;
        }

        float acrossForHeight = depth == OwnDepth && velocity.Y < 0f ? velocity.X / velocity.Y : 0f;

        foreach (ref readonly Ledge ledge in CollectionsMarshal.AsSpan(ledges))
        {
            if (ledge.Height <= place.Y)
            {
                continue;
            }

            float where = place.X + (acrossForHeight * (ledge.Height - place.Y));

            if (where >= ledge.Left && where <= ledge.Right)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Lets a drop land when it went through the top of a ledge or into water in this step. Gives true when it does not fall any more.</summary>
    private bool Land(ref Drop drop, Vector2 before)
    {
        float highest = float.NegativeInfinity;
        float where = 0f;
        bool isInGround = false;
        WaterLine? water = null;

        foreach (ref readonly Ledge ledge in CollectionsMarshal.AsSpan(ledges))
        {
            if (before.Y >= ledge.Height && drop.Place.Y < ledge.Height && ledge.Height > highest)
            {
                float share = (before.Y - ledge.Height) / (before.Y - drop.Place.Y);
                float place = float.Lerp(before.X, drop.Place.X, share);

                if (place >= ledge.Left && place <= ledge.Right)
                {
                    highest = ledge.Height;
                    where = place;
                }
            }

            isInGround |= drop.Place.X > ledge.Left && drop.Place.X < ledge.Right
                && drop.Place.Y < ledge.Height && drop.Place.Y > ledge.Height - ledge.Thickness;
        }

        foreach (WaterLine line in waters)
        {
            if (drop.Place.X < line.Left || drop.Place.X > line.Right)
            {
                continue;
            }

            float surface = line.FindHeight(drop.Place.X);

            if (before.Y >= surface - 0.1f && drop.Place.Y < surface && surface > highest)
            {
                highest = surface;
                where = drop.Place.X;
                water = line;
            }
        }

        if (float.IsNegativeInfinity(highest))
        {
            // It flew into the side of the ground.
            drop.State = isInGround ? DropState.None : drop.State;
            return isInGround;
        }

        if (drop.IsSheltered)
        {
            drop.State = DropState.None;
            return true;
        }

        LandedCount++;
        LastLanding = new Vector2(where, highest);
        drop.Place = new Vector2(where, highest);

        if (water is not null && !IsFlake(Weather.Kind))
        {
            water.Push(where, 0.3f, -0.35f * Weather.Size);
        }

        if (Weather.Kind == FallingKind.Hail && drop.Bounces == 0 && water is null)
        {
            drop.Bounces = 1;
            drop.Rise = 2f + (2.5f * drop.Chance);
            return true;
        }

        bool isGone = water is not null && Weather.Kind != FallingKind.Rain;
        drop.State = isGone ? DropState.None : DropState.Lying;
        drop.Age = 0f;
        return true;
    }

    private void Lie(ref Drop drop, float stepSeconds)
    {
        float most = Weather.Kind == FallingKind.Rain ? SecondsOfSplash : SecondsOnGround;
        drop.Age += stepSeconds / most;

        if (drop.Age >= 1f)
        {
            drop.State = DropState.None;
        }
    }

    private void Show()
    {
        shownNow.CopyTo(shownBefore, 0);
        shownSeconds = (float)seconds;

        for (int index = 0; index < drops.Length; index++)
        {
            ref readonly Drop drop = ref drops[index];
            shownNow[index] = drop.State == DropState.None || drop.IsSheltered
                ? default
                : new ShownDrop(drop.Place, drop.Way, drop.Chance, drop.State == DropState.Lying ? MathF.Max(drop.Age, 0.001f) : 0f, drop.Number);
        }

        if (PicturesPerSecond > 0f)
        {
            shownNow.CopyTo(shownBefore, 0);
        }
    }

    private void AddDrops(FlatList list, int depth, float blend)
    {
        FallingKind kind = Weather.Kind;
        DepthLook look = Depths[depth];
        Color color = Weather.Color ?? FindUsualColor(kind);
        int layer = depth < OwnDepth ? FarLayer : depth == OwnDepth ? Layer : NearLayer;

        // The nearest ones are blurred, so they are only seen a little.
        float seen = depth switch { 0 => 0.45f, 1 => 0.7f, OwnDepth => 1f, _ => Look.PixelSize > 0f || Look.HasHardEdges ? 0.8f : 0.45f };
        list.BeginDrops(layer, Look, shownSeconds);

        for (int index = depth * DropsInDepth; index < (depth + 1) * DropsInDepth; index++)
        {
            ShownDrop now = shownNow[index];

            if (now.Number == 0)
            {
                continue;
            }

            ShownDrop before = shownBefore[index];
            bool goesOn = before.Number == now.Number && now.Age == 0f;
            Vector2 place = goesOn ? Vector2.Lerp(before.Place, now.Place, blend) : now.Place;
            list.AddDrop(FlatDrop.OfWeather(kind, now with { Place = place }, look.Scale * Weather.Size, IsDrawn, depth == Depths.Length - 1, color, seen, Weather.Glow));
        }

        list.EndDrops();
    }

    private static Color FindUsualColor(FallingKind kind)
    {
        // In a flat view there are fewer drops than in one with depth, so each of them is seen better.
        return kind == FallingKind.Rain ? new Color(0.76f, 0.86f, 0.96f, 0.62f) : FallingLook.Of(kind).Color;
    }

    private void AddFog(FlatList list, Vector4 view, bool isNear)
    {
        if (Fog <= 0f)
        {
            return;
        }

        int number = isNear ? 1 : 0;
        float parallax = isNear ? 1.35f : 0.6f;
        Vector2 middle = new((view.X + view.Z) / 2f, (view.Y + view.W) / 2f);
        bool isOnGround = FogGround is not null;

        // Behind the game, the fog reaches higher, because there it lies on ground that is farther away.
        float bottom = FogGround - 1f ?? view.Y;
        float top = FogGround is float ground ? ground + (FogHeight * (isNear ? 0.8f : 1.25f)) : view.W;
        FogBank bank = new(new Vector4(view.X, isOnGround ? bottom : view.Y, view.Z, top), FogColor)
        {
            Amount = Fog * (isNear ? 0.6f : 0.75f),
            LumpSize = FogLumpSize * (isNear ? 1.3f : 0.9f),
            Lumps = isOnGround ? 0.9f : 0.65f,
            SoftTop = isOnGround ? 0.9f : 0f,
            Carried = carriedFog[number] + (middle * (1f - parallax)),
            Seconds = shownSeconds,
            Chance = isNear ? 0.7f : 0.2f,
            Look = Look,
            Layer = isNear ? NearLayer : FarLayer,
        };

        if (bank.Area.W > view.Y && bank.Area.Y < view.W)
        {
            list.Add(bank);
        }
    }

    private void AddSnow(FlatList list, Vector4 view)
    {
        float depth = SnowDepth * Weather.SnowCover;

        if (depth <= 0.001f)
        {
            return;
        }

        foreach (ref readonly Ledge ledge in CollectionsMarshal.AsSpan(openLedges))
        {
            bool isSeen = ledge.Right > view.X && ledge.Left < view.Z && ledge.Height + depth > view.Y && ledge.Height - depth < view.W;

            if (isSeen)
            {
                list.AddSnow(ledge, depth, Weather.SnowColor, Look, Layer);
            }
        }
    }

    /// <summary>Takes away what other ledges cover. What is left of each can be several pieces.</summary>
    private void FindOpenLedges()
    {
        openLedges.Clear();

        foreach (Ledge ledge in ledges)
        {
            int first = openLedges.Count;
            openLedges.Add(ledge);

            foreach (Ledge above in ledges)
            {
                if (above.Height > ledge.Height)
                {
                    CutOut(first, above);
                }
            }
        }
    }

    private void CutOut(int first, in Ledge above)
    {
        for (int index = openLedges.Count - 1; index >= first; index--)
        {
            Ledge piece = openLedges[index];

            if (above.Right <= piece.Left || above.Left >= piece.Right)
            {
                continue;
            }

            openLedges.RemoveAt(index);

            if (above.Left > piece.Left)
            {
                openLedges.Add(piece with { Right = above.Left });
            }

            if (above.Right < piece.Right)
            {
                openLedges.Add(piece with { Left = above.Right });
            }
        }
    }

    /// <summary>A drop as it is shown on one picture.</summary>
    /// <param name="Place">Where it is.</param>
    /// <param name="Way">How fast and where it goes.</param>
    /// <param name="Chance">What makes it different from others.</param>
    /// <param name="Age">0 while it falls, and then how much of its time on the ground is over.</param>
    /// <param name="Number">Tells it apart from the one that was in its place before, or 0 for none.</param>
    internal readonly record struct ShownDrop(Vector2 Place, Vector2 Way, float Chance, float Age, long Number);

    private readonly record struct DepthLook(float Parallax, float Scale, float Share);

    private enum DropState : byte
    {
        None,
        Falling,
        Lying,
    }

    private struct Drop
    {
        public Vector2 Place;
        public Vector2 Way;
        public float Chance;
        public float Age;
        public float Rise;
        public long Number;
        public byte Bounces;
        public bool IsSheltered;
        public DropState State;
    }
}
