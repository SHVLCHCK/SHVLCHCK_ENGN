// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.PaintedPlaces;

/// <summary>
/// Shows a painted place as it is now: its light, its things, its air, and where the view is. It goes softly from one place to the next.
/// </summary>
/// <remarks>
/// Call <see cref="GoTo"/> when the game goes somewhere, and <see cref="Step"/> once in each step. <see cref="PlacePainter"/> draws it. It
/// needs no window and uses no random numbers of the game, and a step makes no garbage.
/// </remarks>
public sealed class PlaceShow
{
    /// <summary>When a place comes into sight, it has rained or snowed there for this long already.</summary>
    private const float SecondsBeforehand = 6f;
    private const float BeforehandStep = 0.1f;
    private const float FlickersPerSecond = 4f;
    private const int MostPieces = 400;

    private readonly PaintedPlaceSet places;
    private readonly PlaceMotion motion;
    private readonly int stepsPerSecond;
    private readonly Camera camera;
    private readonly List<ShownThing> things = [];
    private readonly ShownAir[] air;
    private readonly RandomNumbers random = new(77);
    private readonly ViewShake shake = new();
    private readonly BlendedValue lightShare;
    private readonly BlendedValue dimming;
    private readonly BlendedValue up;
    private readonly BlendedValue sway;
    private readonly ParticleMaker pieces = new(new ParticleCloud(MostPieces, ParticleView.Flat), seed: 7);
    private ShownLight lightBefore;
    private ShownLight light;
    private PaintedPlace? place;
    private string? next;
    private float darkness;
    private float darknessBefore;
    private long steps;

    /// <summary>Gets ready to show places. Nothing shows until the first <see cref="GoTo"/>.</summary>
    /// <param name="places">The places.</param>
    /// <param name="stepsPerSecond">How many steps make one second, as in the <c>game.json</c> of the game.</param>
    public PlaceShow(PaintedPlaceSet places, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(places);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);
        this.places = places;
        this.stepsPerSecond = stepsPerSecond;
        motion = places.File.View;
        camera = new Camera { ViewHeight = motion.Height, MinimumViewWidth = motion.Width };
        lightShare = new BlendedValue(motion.SecondsOfLight, stepsPerSecond);
        dimming = new BlendedValue(motion.SecondsOfDimming, stepsPerSecond);
        up = new BlendedValue(motion.SecondsOfTravel, stepsPerSecond);
        sway = new BlendedValue(motion.SecondsOfSway, stepsPerSecond);
        air = [.. (places.File.Air ?? new Dictionary<string, AirStream>()).Select((stream, index) => new ShownAir(stream.Key, stream.Value, seed: index + 1))];
    }

    /// <summary>Gets the name of the place that can be seen, or null before the first one. While it gets dark, it is still the old one.</summary>
    public string? Name { get; private set; }

    /// <summary>Gets the name of the place to which the last <see cref="GoTo"/> leads, or null before the first one.</summary>
    public string? Goal => next ?? Name;

    /// <summary>Gets whether it gets dark or bright now, because another picture comes.</summary>
    public bool IsChangingPicture => next is not null || darkness > 0f;

    /// <summary>Gets or sets whether the player wants calm movements. Then lamps burn steadily, the view stands still, and less flies through the air.</summary>
    public bool IsCalm { get; set; }

    /// <summary>Gets or sets whether the place is darker than usual, such as while somebody tells a secret. Lamps and what shines stay bright.</summary>
    public bool IsDimmed { get; set; }

    /// <summary>Gets the names of the things that are in the place now. Those that fade away are not among them.</summary>
    public IEnumerable<string> Things => things.Where(thing => !thing.IsLeaving).Select(thing => thing.Name);

    internal PaintedPlaceSet Places => places;

    internal PaintedPicture? Picture => place is null ? null : places.File.Pictures[place.Picture];

    internal IReadOnlyList<ShownThing> ShownThings => things;

    internal IReadOnlyList<ShownAir> Air => air;

    internal ParticleCloud Pieces => pieces.Cloud;

    /// <summary>How long this has been shown, for everything that moves all the time.</summary>
    internal double Seconds => steps / (double)stepsPerSecond;

    /// <summary>
    /// Goes to a place. When it has the same picture, only the light, the things and the height of the view change, and they do so softly.
    /// Otherwise it gets dark first, and <see cref="Name"/> changes in the darkest moment.
    /// </summary>
    /// <param name="name">The name of the place.</param>
    /// <param name="isAtOnce">True to be there at once, such as after loading a saved game. The first place is always there at once.</param>
    /// <exception cref="ArgumentException">Thrown when there is no such place. The message lists those that there are.</exception>
    public void GoTo(string name, bool isAtOnce = false)
    {
        PaintedPlace goal = places.GetPlace(name);

        if (isAtOnce || place is null)
        {
            Arrive(name, goal, isNewPicture: true, isAtOnce: true);
            (darkness, darknessBefore) = (0f, 0f);
        }
        else if (name == Name)
        {
            next = null;
        }
        else if (goal.Picture == place.Picture)
        {
            Arrive(name, goal, isNewPicture: false, isAtOnce: false);
        }
        else
        {
            next = name;
        }
    }

    /// <summary>Goes on by one step.</summary>
    /// <param name="aside">Where the view should look, such as at whoever speaks: from -1 for the left edge to 1 for the right one.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="aside"/> is not from -1 to 1.</exception>
    public void Step(float aside = 0f)
    {
        NumberCheck.ThrowIfOutside(aside, -1f, 1f, nameof(aside));
        steps++;
        float seconds = 1f / stepsPerSecond;
        StepDarkness(seconds);
        lightShare.StepTo(1f);
        dimming.StepTo(IsDimmed ? 1f : 0f);
        sway.StepTo(IsCalm ? 0f : aside * motion.Sway);
        up.MoveTo(place?.Up ?? 0f, IsCalm);
        shake.Step(seconds);
        pieces.Step(seconds);

        for (int index = things.Count - 1; index >= 0; index--)
        {
            things[index].Step();

            if (things[index].IsAway)
            {
                things.RemoveAt(index);
            }
        }

        StepAir(seconds);
    }

    /// <summary>Lets the view shake, such as when something heavy falls. It does nothing for players who want calm movements.</summary>
    /// <param name="strength">How far the view moves at most, in pixels of the pictures.</param>
    /// <param name="seconds">After how long it is calm again.</param>
    public void Shake(float strength, float seconds)
    {
        if (!IsCalm)
        {
            shake.Begin(strength, seconds);
        }
    }

    /// <summary>Lets pieces fly in front of the people, such as those of a jar that breaks.</summary>
    /// <param name="burst">The pieces.</param>
    /// <param name="corner">The lower left corner of the area where they begin, from the middle of the lower edge of the view.</param>
    /// <param name="size">The width and height of the area.</param>
    public void AddBurst(ParticleBurst burst, Vector2 corner, Vector2 size)
    {
        ArgumentNullException.ThrowIfNull(burst);
        AddBurst(burst, new AirArea { Left = corner.X, Bottom = corner.Y, Width = size.X, Height = size.Y });
    }

    /// <summary>
    /// Finds where somebody stands in the picture who always stands on the lower edge of the window. Draw them there with the layer
    /// <see cref="PlacePainter.PeopleLayer"/>, after the place. Then the same light falls on them, and they move a little with the view.
    /// </summary>
    /// <param name="x">Where they are, in pixels from the middle of the view.</param>
    /// <param name="blend">How far the picture is between the last two steps, such as <see cref="Frame.Blend"/>.</param>
    /// <returns>The place of their feet in the world. One unit is one pixel of the pictures.</returns>
    public Vector2 FindFeet(float x, float blend)
    {
        Vector2 view = GetView(blend);
        return new Vector2(x + (view.X * (1f - motion.SpeedOfPeople)), view.Y);
    }

    /// <summary>Finds the thing below the mouse. When several are there, it is the one in front.</summary>
    /// <param name="mouse">Where the mouse is, such as <see cref="InputState.MousePosition"/>.</param>
    /// <param name="screen">The size of the window, such as <see cref="InputState.ScreenSize"/>.</param>
    /// <returns>The name of the thing, or null when there is none, or while another picture comes.</returns>
    public string? FindThing(Vector2? mouse, ScreenSize screen)
    {
        if (mouse is not Vector2 pointer
            || Picture is not PaintedPicture picture
            || next is not null
            || Aim(screen, blend: 1f).ScreenToWorld(pointer, screen) is not Vector3 found)
        {
            return null;
        }

        string? name = null;
        int highest = -1;

        foreach (ShownThing thing in things)
        {
            Vector2 away = new Vector2(found.X, found.Y) - FindMiddle(thing, picture, blend: 1f);
            bool isInside = MathF.Abs(away.X) <= thing.Ready.Width / 2f && MathF.Abs(away.Y) <= thing.Ready.Height / 2f;
            int layer = PlaceLayers.FindThing(picture, thing.Ready.Thing.Layer);

            if (isInside && !thing.IsLeaving && layer >= highest)
            {
                (name, highest) = (thing.Name, layer);
            }
        }

        return name;
    }

    /// <summary>
    /// Finds the thing that is nearest to somebody, for a game in which people walk to things or that is played without a mouse. Only the
    /// distance to the side counts.
    /// </summary>
    /// <param name="x">Where they are, the same as for <see cref="FindFeet"/>.</param>
    /// <param name="reach">How far the edge of a thing may be from there, in pixels.</param>
    /// <param name="isWanted">Says for a name whether the thing counts, such as false for the moon. Left out, all of them do.</param>
    /// <returns>The name of the thing, or null when there is none, or while another picture comes.</returns>
    public string? FindThingNear(float x, float reach, Predicate<string>? isWanted = null)
    {
        if (Picture is not PaintedPicture picture || next is not null)
        {
            return null;
        }

        float feet = FindFeet(x, blend: 1f).X;
        string? name = null;
        float nearest = float.PositiveInfinity;

        foreach (ShownThing thing in things)
        {
            float away = MathF.Abs(FindMiddle(thing, picture, blend: 1f).X - feet);

            if (!thing.IsLeaving && away < nearest && away <= reach + (thing.Ready.Width / 2f) && isWanted?.Invoke(thing.Name) != false)
            {
                (name, nearest) = (thing.Name, away);
            }
        }

        return name;
    }

    /// <summary>Turns the camera to the view of a moment.</summary>
    internal Camera Aim(ScreenSize screen, float blend)
    {
        Vector2 view = GetView(blend);
        camera.Target = new Vector3(view.X, view.Y + (camera.GetViewSize(screen).Y / 2f), 0f);
        return camera;
    }

    /// <summary>Gets the middle of the lower edge of the view.</summary>
    internal Vector2 GetView(float blend)
    {
        return new Vector2(sway.Get(blend), up.Get(blend));
    }

    internal Vector2 FindMiddle(ShownThing thing, PaintedPicture picture, float blend)
    {
        return PlaceLayers.FindOrigin(picture.Layers[thing.Ready.Thing.Layer], GetView(blend)) + thing.GetMiddle(blend);
    }

    internal Vector2 GetShake(float blend)
    {
        return shake.GetOffset(blend);
    }

    internal ShownLight GetLight(float blend)
    {
        float dim = dimming.Get(blend);
        return GetPlainLight(blend)
            .Dim(float.Lerp(1f, motion.DimmedLight, dim), motion.DimmedCorners * dim)
            .Veil(1f - float.Lerp(darknessBefore, darkness, blend));
    }

    /// <summary>Gets the brightness of a lamp that flickers.</summary>
    /// <param name="flicker">Which part of the brightness comes and goes.</param>
    /// <param name="number">Another number gives another flicker.</param>
    internal float GetFlicker(float flicker, int number)
    {
        return IsCalm || flicker == 0f ? 1f : new LampFlicker(flicker, FlickersPerSecond).GetBrightness(Seconds, number);
    }

    /// <summary>The light without what is only for a moment, so that the next place does not begin with it.</summary>
    private ShownLight GetPlainLight(float blend)
    {
        return ShownLight.Blend(lightBefore, light, Math.Clamp(lightShare.Get(blend), 0f, 1f));
    }

    private void StepDarkness(float seconds)
    {
        float change = motion.SecondsOfDark > 0f ? seconds / motion.SecondsOfDark : 1f;
        darknessBefore = darkness;
        darkness = Math.Clamp(darkness + (next is null ? -change : change), 0f, 1f);

        if (next is string name && darkness >= 1f)
        {
            Arrive(name, places.GetPlace(name), isNewPicture: true, isAtOnce: false);
        }
    }

    private void Arrive(string name, PaintedPlace goal, bool isNewPicture, bool isAtOnce)
    {
        lightBefore = GetPlainLight(blend: 1f);
        light = ShownLight.From(places.File.Lights[goal.Light]);
        lightShare.JumpTo(isNewPicture ? 1f : 0f);
        (Name, place, next) = (name, goal, null);

        if (isNewPicture)
        {
            things.Clear();
            Pieces.Clear();
            shake.Stop();
            up.JumpTo((isAtOnce || IsCalm ? goal.Up : goal.UpAtFirst ?? goal.Up) ?? 0f);
            FillAir();
        }

        ChangeThings(goal.Things ?? [], isThere: isNewPicture);

        if (!isAtOnce && goal.Arrival is PlaceArrival arrival)
        {
            Shake(arrival.Shake, arrival.SecondsOfShake);

            if (arrival is { Burst: ParticleBurst burst, From: AirArea from })
            {
                AddBurst(burst, from);
            }
        }
    }

    private void ChangeThings(IReadOnlyList<ThingInPlace> wanted, bool isThere)
    {
        foreach (ShownThing thing in things)
        {
            ThingInPlace? use = wanted.FirstOrDefault(use => use.Thing == thing.Name);
            thing.Use = use ?? thing.Use;
            thing.IsLeaving = use is null;
        }

        foreach (ThingInPlace use in wanted.Where(use => things.All(thing => thing.Name != use.Thing)).ToArray())
        {
            things.Add(new ShownThing(use, places.Things[use.Thing], motion.SecondsOfThings, stepsPerSecond, isThere));
        }
    }

    private void AddBurst(ParticleBurst burst, AirArea from)
    {
        for (int piece = 0; piece < burst.Count && !Pieces.IsFull; piece++)
        {
            pieces.Add(burst, ShownAir.ChoosePlace(from, random));
        }
    }

    private void FillAir()
    {
        foreach (ShownAir stream in air)
        {
            stream.Cloud.Clear();
        }

        for (float seconds = 0f; seconds < SecondsBeforehand; seconds += BeforehandStep)
        {
            StepAir(BeforehandStep);
        }
    }

    private void StepAir(float seconds)
    {
        foreach (ShownAir stream in air)
        {
            stream.Step(seconds, !IsWanted(stream.Name) ? 0f : IsCalm ? motion.CalmAir : 1f);
        }
    }

    /// <summary>A loop, because a query would make garbage in every step.</summary>
    private bool IsWanted(string name)
    {
        IReadOnlyList<string>? names = place?.Air;

        for (int index = 0; index < (names?.Count ?? 0); index++)
        {
            if (names![index] == name)
            {
                return true;
            }
        }

        return false;
    }
}
