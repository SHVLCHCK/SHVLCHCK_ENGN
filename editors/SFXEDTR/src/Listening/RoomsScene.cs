// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.SoundMaking;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>
/// A house with two rooms, a yard and a street, seen from above. Somebody drags what makes a noise and the listener, and hears the change.
/// </summary>
/// <remarks>It knows where everything is and draws it. <see cref="HeardSounds"/> plays it.</remarks>
internal sealed class RoomsScene
{
    /// <summary>A sound that plays once comes again after its echo had time to be heard.</summary>
    private const float SecondsForEcho = 1.4f;

    private const int FloorLayer = 1;
    private const int WallLayer = 2;
    private const int EchoLayer = 3;
    private const int WayLayer = 4;
    private const int ThingLayer = 5;
    private const float NoiseWidth = 0.9f;
    private const float HeadWidth = 0.9f;

    private readonly RoomsEntry entry;
    private readonly RoomPictures pictures;
    private readonly List<Vector2> way = [];
    private Vector2? movedNoise;
    private Vector2? movedListener;
    private EffectFile? shown;
    private EffectFile? chosenNoise;
    private SoundMovement? movement;
    private float length;
    private float seconds;

    public RoomsScene(RoomsEntry entry, RoomPictures pictures)
    {
        this.entry = entry;
        this.pictures = pictures;
        First = new SoundRoom(RoomReader.Create(entry.First.Echo));
        Second = new SoundRoom(RoomReader.Create(entry.Second.Echo));
    }

    /// <summary>The first room, which sounds like the effect when that is a room.</summary>
    public SoundRoom First { get; }

    public SoundRoom Second { get; }

    public Vector2 InnerDoor => FindSpot(entry.InnerDoor);

    public Vector2 YardDoor => FindSpot(entry.YardDoor);

    /// <summary>What makes the noise, or null before somebody chose it.</summary>
    public EffectFile? Noise => chosenNoise ?? (shown?.Sound is null ? null : shown);

    /// <summary>What changes the tones of the noise, or null.</summary>
    public SoundFilter? Filter { get; private set; }

    /// <summary>Whether the thing moves by itself, so that nobody can drag it.</summary>
    public bool MovesByItself => movement is not null;

    /// <summary>How far away the noise is heard.</summary>
    public float Reach => movement?.Reach ?? entry.Reach;

    /// <summary>Whether a noise that plays once is over, with its echo.</summary>
    public bool IsOver => Noise?.Sound is SoundValues sound && !SoundRules.GoesOn(sound.Kind)
        && seconds >= length + SecondsForEcho + (movement is null ? 0f : Vector2.Distance(NoisePlace, ListenerPlace) / SoundSpace.MetersPerSecond);

    public Vector2 ListenerPlace => movedListener ?? FindSpot(movement is null ? entry.Listener : entry.ListenerOutside);

    public Vector2 NoisePlace
    {
        get
        {
            if (movement is null)
            {
                return movedNoise ?? FindSpot(entry.Noise);
            }

            // What is ahead of the listener at first is on the side of the street.
            Vector2 aside = movement.Find(seconds);
            return FindSpot(entry.ListenerOutside) + new Vector2(aside.X, -aside.Y);
        }
    }

    /// <summary>The middle of the picture.</summary>
    public Vector2 Middle => FindSpot(entry.View);

    private bool HasEcho => shown?.Room is not null;

    /// <summary>Finds the room at a place, or null for outside.</summary>
    public SoundRoom? FindRoom(Vector2 place)
    {
        return IsIn(entry.First, place) ? First : IsIn(entry.Second, place) ? Second : null;
    }

    /// <summary>Takes the effect that is seen.</summary>
    public void SetUp(EffectFile effect)
    {
        shown = effect;
        First.Settings = RoomReader.Create(effect.Room ?? entry.First.Echo);
        TakeNoise();
    }

    /// <summary>Lets something else make the noise, or the effect itself for null.</summary>
    public void ChooseNoise(EffectFile? noise)
    {
        chosenNoise = noise;
        TakeNoise();
    }

    /// <summary>Takes over the noise of another scene, and where everything is.</summary>
    public void TakeOver(RoomsScene other)
    {
        movedNoise = other.movedNoise;
        movedListener = other.movedListener;
        ChooseNoise(other.chosenNoise);
    }

    public void Restart()
    {
        seconds = 0f;
    }

    public void Step(float stepSeconds)
    {
        seconds += stepSeconds;
    }

    /// <summary>Moves what makes the noise, or the listener. Both stay in the picture.</summary>
    public void Move(bool isListener, Vector2 place)
    {
        const float Margin = 0.5f;
        Vector2 half = (new Vector2(entry.LeastWidth, entry.View.Height ?? entry.LeastWidth) / 2f) - new Vector2(Margin);
        Vector2 kept = Vector2.Clamp(place, Middle - half, Middle + half);

        if (isListener)
        {
            movedListener = kept;
        }
        else
        {
            movedNoise = kept;
        }
    }

    /// <summary>Puts one of the two back to where it was at first.</summary>
    public void PutBack(bool isListener)
    {
        if (isListener)
        {
            movedListener = null;
        }
        else
        {
            movedNoise = null;
        }
    }

    /// <summary>Says how high the picture must be so that all of it is seen.</summary>
    public float FindViewHeight(ScreenSize size)
    {
        return MathF.Max(entry.View.Height ?? entry.LeastWidth, entry.LeastWidth * size.Height / size.Width);
    }

    public void Draw(Frame frame, Backdrops backdrops, bool hasWords)
    {
        frame.Clear(entry.Grass);
        Box(FindSpot(entry.Street), new Vector2(LengthOfStreet, entry.Street.Height ?? 1f), entry.Pavement, FloorLayer);
        DrawRoom(entry.First, First);
        DrawRoom(entry.Second, Second);
        DrawDoors();
        DrawEcho(frame);
        DrawWay();
        DrawNoise(frame);
        DrawListener(frame);

        if (hasWords)
        {
            DrawName(frame, backdrops, entry.First, First);
            DrawName(frame, backdrops, entry.Second, Second);
        }

        void DrawRoom(RoomEntry room, SoundRoom sound)
        {
            Vector2 size = new(room.Width, room.Height);
            Vector2 middle = new Vector2(room.Left, room.Bottom) + (size / 2f);
            Box(middle, size + new Vector2(entry.WallWidth), entry.Wall, FloorLayer);
            Box(middle, size - new Vector2(entry.WallWidth), FindFloor(sound), WallLayer);
        }

        void DrawDoors()
        {
            Color floor = FindFloor(First);
            Box(InnerDoor, new Vector2(entry.WallWidth * 1.1f, entry.DoorWidth), floor, WallLayer);
            Box(YardDoor, new Vector2(entry.DoorWidth, entry.WallWidth * 1.1f), floor, WallLayer);
        }

        void DrawWay()
        {
            const float Dot = 0.13f;
            const float Gap = 0.42f;
            FindWay();

            for (int index = 1; index < way.Count; index++)
            {
                float distance = Vector2.Distance(way[index - 1], way[index]);

                for (float gone = 0f; gone < distance && gone < LengthOfStreet; gone += Gap)
                {
                    pictures.DrawDisk(frame, Vector2.Lerp(way[index - 1], way[index], gone / distance), Dot, entry.Way, WayLayer);
                }
            }
        }

        void Box(Vector2 middle, Vector2 size, Color color, int layer)
        {
            backdrops.DrawBox(frame, middle, size, color, layer);
        }
    }

    /// <summary>The corners of the way of the sound to the listener. A sound goes through the doors.</summary>
    internal IReadOnlyList<Vector2> FindWay()
    {
        SoundRoom? from = FindRoom(NoisePlace);
        SoundRoom? to = FindRoom(ListenerPlace);
        way.Clear();
        way.Add(NoisePlace);

        if (from != to)
        {
            // Both doors lead to the first room.
            AddDoorOf(from);
            AddDoorOf(to);
        }

        way.Add(ListenerPlace);
        return way;

        void AddDoorOf(SoundRoom? room)
        {
            if (room != First)
            {
                way.Add(room == Second ? InnerDoor : YardDoor);
            }
        }
    }

    private const float LengthOfStreet = 400f;

    private static Vector2 FindSpot(SpotEntry spot)
    {
        return new Vector2(spot.X, spot.Y);
    }

    private static bool IsIn(RoomEntry room, Vector2 place)
    {
        return place.X >= room.Left && place.X < room.Left + room.Width && place.Y >= room.Bottom && place.Y < room.Bottom + room.Height;
    }

    private Color FindFloor(SoundRoom room)
    {
        return Color.Blend(entry.SoftFloor, entry.HardFloor, room.Settings.Hardness);
    }

    private void TakeNoise()
    {
        movement = Noise?.Movement is MovementValues moves ? new SoundMovement(moves) : null;
        Filter = (shown?.Filter ?? Noise?.Filter) is FilterValues filter ? FilterMaker.Create(filter) : null;

        if (Noise is EffectFile { Sound: SoundValues sound } noise && !SoundRules.GoesOn(sound.Kind))
        {
            SoundGenerator generator = Generators.Create(sound.Kind);
            generator.Begin(noise.Name, SoundSettings.Create(noise), seed: 1, distance: movement?.Find(0f).Length());
            length = generator.Length;
        }
    }

    /// <summary>Draws more rings the longer the first room echoes, when the effect is a room.</summary>
    private void DrawEcho(Frame frame)
    {
        const float SecondsPerRing = 0.6f;
        const float RingGap = 0.52f;
        const int MostRings = 8;

        if (!HasEcho)
        {
            return;
        }

        float rings = MathF.Min(RoomAcoustics.Create(First.Settings).Seconds / SecondsPerRing, MostRings);

        for (int ring = 0; ring < rings; ring++)
        {
            float fading = 1f - (ring / (rings + 1f));
            float strength = MathF.Min(1f, 0.25f + First.Settings.Strength) * MathF.Min(1f, rings - ring);
            pictures.DrawRing(frame, NoisePlace, NoiseWidth + ((ring + 1f) * RingGap), entry.Echo with { Alpha = strength * fading * 0.8f }, EchoLayer);
        }
    }

    /// <summary>What makes the noise swells while it is heard. A filter hides a part of it.</summary>
    private void DrawNoise(Frame frame)
    {
        const float RoundsPerSecond = 1.6f;
        bool isHeard = Noise?.Sound is SoundValues sound && (SoundRules.GoesOn(sound.Kind) || seconds < length);
        float swelling = isHeard ? seconds * RoundsPerSecond % 1f : 0f;
        Vector2 place = NoisePlace;

        if (isHeard)
        {
            pictures.DrawRing(frame, place, NoiseWidth * (1f + swelling), entry.NoiseColor with { Alpha = 1f - swelling }, ThingLayer);
        }

        pictures.DrawDisk(frame, place, NoiseWidth, entry.NoiseColor, ThingLayer);
        DrawFilter(frame, place);
    }

    /// <summary>Draws which tones a filter leaves: from the outside, which stands for the lowest ones, to the middle for the highest.</summary>
    private void DrawFilter(Frame frame, Vector2 place)
    {
        const float WidthOfAll = 5.5f;
        const int Bands = 9;

        if (shown?.Filter is null || Filter is not SoundFilter filter)
        {
            return;
        }

        for (int band = 0; band < Bands; band++)
        {
            float share = (band + 0.5f) / Bands;
            float tone = ToneMeter.LowestTone * MathF.Pow(ToneMeter.HighestTone / ToneMeter.LowestTone, share);
            bool isLeft = tone >= filter.Low && tone <= filter.High;
            float width = NoiseWidth + ((WidthOfAll - NoiseWidth) * (1f - share));
            pictures.DrawRing(frame, place, width, entry.NoiseColor with { Alpha = isLeft ? 0.9f : 0.12f }, EchoLayer);
        }
    }

    /// <summary>Draws a head from above, which looks up the picture, with an ear on each side.</summary>
    private void DrawListener(Frame frame)
    {
        const float EarWidth = 0.32f;
        const float NoseWidth = 0.24f;
        Vector2 place = ListenerPlace;
        Color skin = entry.ListenerColor;
        pictures.DrawDisk(frame, place - new Vector2(HeadWidth / 2f, 0f), EarWidth, skin, ThingLayer);
        pictures.DrawDisk(frame, place + new Vector2(HeadWidth / 2f, 0f), EarWidth, skin, ThingLayer);
        pictures.DrawDisk(frame, place + new Vector2(0f, HeadWidth / 2f), NoseWidth, skin, ThingLayer);
        pictures.DrawDisk(frame, place, HeadWidth, Color.Blend(skin, Color.Black, 0.35f), ThingLayer);
    }

    private void DrawName(Frame frame, Backdrops backdrops, RoomEntry room, SoundRoom sound)
    {
        const float LineHeight = 0.028f;
        const float Margin = 0.4f;
        float unit = frame.ScreenSize.Height / FindViewHeight(frame.ScreenSize);
        Vector2 corner = new(room.Left + Margin, room.Bottom + room.Height - Margin);
        Vector2 onScreen = new(((corner.X - Middle.X) * unit) + (frame.ScreenSize.Width / 2f), ((Middle.Y - corner.Y) * unit) + (frame.ScreenSize.Height / 2f));
        string name = sound == First && HasEcho ? shown!.Name : room.Name;
        SampleTexts.Write(frame, backdrops.Training.Words, name, onScreen, frame.ScreenSize.Height * LineHeight, entry.Words, TextAlignment.Left);
    }
}
