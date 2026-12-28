// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Effects;

/// <summary>Plays effects in any game: starts them, moves them on and draws them.</summary>
/// <remarks>
/// It has a fixed number of places for effects and for the things that fly, and makes no garbage while it plays. When all places are taken,
/// nothing new appears.<br/>
/// It never changes the game. After each step, <see cref="Wishes"/> has what the effects would like: that the view shakes, that a color
/// flashes, or that a sound plays. The game does it, or not.<br/>
/// An effect takes no random numbers from the game. The same effect with the same number for chance always looks the same.
/// </remarks>
public sealed class EffectPlayer
{
    private const int MostWishes = 64;

    /// <summary>How long a lamp or a bend without an end takes to go out when the game ends its effect, in seconds.</summary>
    private const float SecondsToGoOut = 0.3f;

    private static readonly Lamp UsualLamp = new(1f);

    private readonly GraphicsDevice graphics;
    private readonly PlayingSlot[] slots;
    private readonly EffectThing[] things;
    private readonly EffectWish[] wishes = new EffectWish[MostWishes];
    private readonly FlashGuard flashes = new();
    private readonly Dictionary<ArtStyle, EffectPictures> pictures = [];
    private readonly int[] thingCounts;
    private int wishCount;
    private int nextChance;

    /// <summary>Gets ready to play effects.</summary>
    /// <param name="graphics">The connection to the graphics card, which the game gets when it loads.</param>
    /// <param name="view">From where the game shows its world.</param>
    /// <param name="mostThings">The most particles of all effects at once.</param>
    /// <param name="mostEffects">The most effects at once.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is below 1.
    /// </exception>
    public EffectPlayer(GraphicsDevice graphics, ParticleView view, int mostThings = 1000, int mostEffects = 32)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentOutOfRangeException.ThrowIfLessThan(mostThings, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(mostEffects, 1);
        this.graphics = graphics;
        View = view;
        things = new EffectThing[mostThings];
        slots = [.. Enumerable.Range(0, mostEffects).Select(_ => new PlayingSlot())];
        thingCounts = new int[mostEffects];
    }

    /// <summary>Gets from where the game shows its world.</summary>
    public ParticleView View { get; }

    /// <summary>Gets or sets whether effects are calm: lamps do not flicker, and flashes and shaking keep only <see cref="CalmShare"/> of their strength.</summary>
    /// <remarks>Connect it to a setting that players can find. For everybody, the view never flashes more than three times in one second.</remarks>
    public bool IsCalm { get; set; }

    /// <summary>Gets or sets how much is left of flashes and shaking while effects are calm, from 0 to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not a number from 0 to 1.
    /// </exception>
    public float CalmShare
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(CalmShare));
            field = value;
        }
    } = 0.2f;

    /// <summary>Gets how many particles there are now.</summary>
    public int ThingCount { get; private set; }

    /// <summary>Gets how many effects are playing now.</summary>
    public int EffectCount { get; private set; }

    /// <summary>Gets what the effects wished for in the last step. Read it after each <see cref="Step"/>.</summary>
    public ReadOnlySpan<EffectWish> Wishes => wishes.AsSpan(0, wishCount);

    /// <summary>Prepares the pictures for an effect. Without it, the first start of an effect in a new style takes a moment longer.</summary>
    /// <param name="effect">The effect.</param>
    public void Prepare(Effect effect)
    {
        ArgumentNullException.ThrowIfNull(effect);
        GetPictures(effect.Style);
    }

    /// <summary>Starts an effect.</summary>
    /// <param name="effect">The effect.</param>
    /// <param name="place">Where it is. In <see cref="ParticleView.FromAbove"/>, <see cref="ParticleCloud.GetPlace"/> makes it.</param>
    /// <param name="chance">The number for chance, or null for another one each time.</param>
    /// <returns>The playing effect, to move or end it. It is not playing when all places were taken.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the place is not made of ordinary numbers.
    /// </exception>
    public PlayingEffect Start(Effect effect, Vector3 place, int? chance = null)
    {
        ArgumentNullException.ThrowIfNull(effect);
        NumberCheck.ThrowIfNotFinite(place, nameof(place));
        GetPictures(effect.Style);

        for (int index = 0; index < slots.Length; index++)
        {
            if (slots[index].Effect is null)
            {
                slots[index].Begin(effect, place, chance ?? nextChance++);
                EffectCount++;
                return new PlayingEffect(this, index, slots[index].Number);
            }
        }

        return default;
    }

    /// <summary>Moves everything on. Call it once in every step in which the game goes on.</summary>
    /// <param name="seconds">The length of the step.</param>
    public void Step(float seconds)
    {
        NumberCheck.ThrowIfBelowZero(seconds, nameof(seconds));
        wishCount = 0;
        flashes.Step(seconds);

        foreach (PlayingSlot slot in slots)
        {
            slot.GoOn(seconds);
        }

        MoveThings(seconds);
        EffectCount = 0;

        for (int index = 0; index < slots.Length; index++)
        {
            StepEffect(index, seconds);
        }
    }

    /// <summary>Ends all effects at once, for example because the player is suddenly somewhere else.</summary>
    public void Clear()
    {
        foreach (PlayingSlot slot in slots)
        {
            slot.Effect = null;
        }

        ThingCount = 0;
        EffectCount = 0;
        wishCount = 0;
    }

    /// <summary>Draws all effects on one layer.</summary>
    /// <remarks>
    /// Their lamps shine only when the game called <see cref="Frame.UseEffects"/> before in a flat world, or <see cref="Frame.UseLight"/> in one
    /// with depth. Particles that are brighter than white are only white, unless the game called <see cref="Frame.UseBrightLight"/> before.
    /// </remarks>
    /// <param name="frame">The picture. It already uses the camera.</param>
    /// <param name="blend">How far the drawn moment is between the last two steps, or 1 while everything stands still.</param>
    /// <param name="layer">The layer.</param>
    public void Draw(Frame frame, float blend, int layer = 0)
    {
        ArgumentNullException.ThrowIfNull(frame);

        foreach (PlayingSlot slot in slots)
        {
            if (slot.Effect is not null)
            {
                DrawLampsAndBends(frame, slot, blend, layer);
            }
        }

        float mostShine = FindMostShine(frame);

        for (int index = 0; index < ThingCount; index++)
        {
            frame.Draw(CreateSprite(in things[index], blend, mostShine) with { Layer = layer });
        }
    }

    /// <summary>
    /// Adds up the areas of everything that is drawn, in square units of the world. Where things cover each other, each of them counts,
    /// because the graphics card paints all of them.
    /// </summary>
    /// <returns>The area.</returns>
    public float MeasurePaintedArea()
    {
        float area = 0f;

        for (int index = 0; index < ThingCount; index++)
        {
            Vector2 size = CreateSprite(in things[index], blend: 1f, mostShine: 1f).Size!.Value;
            area += size.X * size.Y;
        }

        foreach (PlayingSlot slot in slots)
        {
            area += MeasureBentArea(slot);
        }

        return area;
    }

    internal PlayingSlot? FindSlot(int index, long number)
    {
        PlayingSlot slot = slots[index];
        return slot.Effect is not null && slot.Number == number ? slot : null;
    }

    internal void Stop(int index)
    {
        slots[index].Effect = null;
        EffectCount--;
        int kept = 0;

        for (int thing = 0; thing < ThingCount; thing++)
        {
            if (things[thing].Slot != index)
            {
                things[kept] = things[thing];
                kept++;
            }
        }

        ThingCount = kept;
    }

    private void MoveThings(float seconds)
    {
        Array.Clear(thingCounts);
        int kept = 0;

        for (int index = 0; index < ThingCount; index++)
        {
            EffectThing thing = things[index];
            PlayingSlot slot = slots[thing.Slot];
            float ownSeconds = seconds * slot.TotalSpeed;

            if (thing.Particle.Age + ownSeconds >= thing.Particle.Seconds)
            {
                continue;
            }

            thing.Particle = thing.Particle.Move(ownSeconds);
            thing.Shown = slot.ShowsNewPicture ? thing.Particle : thing.Shown;
            things[kept] = thing;
            kept++;
            thingCounts[thing.Slot]++;
        }

        ThingCount = kept;
    }

    private void StepEffect(int index, float seconds)
    {
        PlayingSlot slot = slots[index];

        if (slot.Effect is not Effect effect)
        {
            return;
        }

        bool isSomethingLeft = false;

        for (int part = 0; part < effect.Parts.Length; part++)
        {
            isSomethingLeft |= StepPart(index, slot, part, seconds * slot.TotalSpeed);
        }

        if (isSomethingLeft || thingCounts[index] > 0)
        {
            EffectCount++;
        }
        else
        {
            slot.Effect = null;
        }
    }

    /// <summary>Returns whether the part goes on, or will still begin.</summary>
    private bool StepPart(int slotIndex, PlayingSlot slot, int partIndex, float ownSeconds)
    {
        ReadyPart part = slot.Effect!.Parts[partIndex];
        ref PartProgress progress = ref slot.Progress[partIndex];

        if (slot.WillNeverBegin(partIndex))
        {
            return false;
        }

        if (slot.Seconds < progress.Begin)
        {
            return true;
        }

        bool isNew = !progress.HasBegun;
        progress.HasBegun = true;

        if (part.Particles is ReadyParticles particles)
        {
            return StepParticles(slotIndex, slot, partIndex, particles, isNew ? slot.Seconds - progress.Begin : ownSeconds);
        }

        if (part.Lamp is not null || part.Bend is not null)
        {
            return slot.Seconds < slot.GetEnd(partIndex, SecondsToGoOut);
        }

        if (isNew)
        {
            Wish(slot, part);
        }

        return false;
    }

    private void Wish(PlayingSlot slot, ReadyPart part)
    {
        RandomNumbers random = slot.Progress[Array.IndexOf(slot.Effect!.Parts, part)].Random;
        float calm = IsCalm ? CalmShare : 1f;
        float shake = part.Shake.Choose(random) * slot.TotalStrength * slot.TotalSize * calm;
        float flash = MathF.Min(part.Flash.Choose(random) * slot.TotalStrength * calm, 1f);
        EffectWish wish = new(EffectWishKind.Shake) { Place = slot.GetPlace(part, blend: 1f) };

        if (part.Part is FeelPart feel)
        {
            float seconds = feel.Seconds / slot.TotalSpeed;

            if (shake > 0f)
            {
                AddWish(wish with { Strength = shake, Seconds = seconds });
            }

            if (flash > 0f && flashes.TryBegin())
            {
                AddWish(wish with { Kind = EffectWishKind.Flash, Strength = flash, Seconds = seconds, Color = part.FlashColor });
            }
        }
        else if (part.Part is SoundPart sound)
        {
            AddWish(wish with
            {
                Kind = EffectWishKind.Sound,
                File = sound.File,
                Volume = MathF.Min(part.Volume.Choose(random) * slot.TotalStrength, 1f),
                Pitch = part.Pitch.Choose(random),
            });
        }
    }

    private void AddWish(in EffectWish wish)
    {
        if (wishCount < wishes.Length)
        {
            wishes[wishCount] = wish;
            wishCount++;
        }
    }

    /// <summary>Lets new particles begin. Returns whether more will come.</summary>
    private bool StepParticles(int slotIndex, PlayingSlot slot, int partIndex, ReadyParticles part, float ownSeconds)
    {
        ref PartProgress progress = ref slot.Progress[partIndex];
        float age = slot.Seconds - progress.Begin;
        float length = part.Seconds ?? (part.IsStream ? float.PositiveInfinity : 0f);
        bool isStopped = slot.IsEnding && progress.EndsWithEffect;
        float wanted;

        if (isStopped)
        {
            return false;
        }

        if (part.IsStream)
        {
            float share = float.IsFinite(length) ? Math.Clamp(age / length, 0f, 1f) : 0f;
            float secondsLeft = MathF.Max(length - age + ownSeconds, 0f);
            wanted = progress.Number * part.Number.GetFactor(share) * slot.TotalStrength * MathF.Min(ownSeconds, secondsLeft);
        }
        else
        {
            float whole = MathF.Round(progress.Number * slot.TotalStrength);
            float shareNow = length > 0f ? Math.Clamp(age / length, 0f, 1f) : 1f;
            wanted = (whole * shareNow) - progress.Made;
        }

        progress.Waiting = part.IsStream ? progress.Waiting + wanted : wanted;

        // The first one of a stream comes at once.
        while (progress.Waiting >= 1f)
        {
            progress.Waiting--;
            progress.Made++;
            AddThing(slotIndex, slot, partIndex, part);
        }

        return age < length;
    }

    private void AddThing(int slotIndex, PlayingSlot slot, int partIndex, ReadyParticles part)
    {
        RandomNumbers random = slot.Progress[partIndex].Random;
        ReadyPart ready = slot.Effect!.Parts[partIndex];
        float size = slot.TotalSize;

        // Every number is chosen each time, so that a change of one value does not change the others.
        Vector3 aside = FindDirection(random) * (part.Spread.Choose(random) * random.NextFloat() * size);
        aside.Y += part.SpreadUp.Choose(random) * size;
        Vector3 velocity = FindDirection(random) * (part.SidewaysSpeed.Choose(random) * size);
        velocity.Y += part.UpwardSpeed.Choose(random) * size;
        velocity += slot.Direction * (part.ForwardSpeed.Choose(random) * size);
        Vector3 drift = new(part.Wind.Choose(random) * size, part.Rising.Choose(random) * size, 0f);
        float gravity = part.Gravity.Choose(random) * size;
        float slowing = part.Slowing.Choose(random);
        float bend = float.DegreesToRadians(part.BendDegrees.Choose(random));
        float turnSpeed = float.DegreesToRadians(part.TurnDegrees.Choose(random));
        float turn = random.NextFloat() * MathF.Tau;
        float width = part.Size.Choose(random) * size;
        float opacity = part.Opacity.Choose(random);
        float life = part.Life.Choose(random);
        bool isOther = random.NextFloat() < 0.5f;

        if (ThingCount == things.Length)
        {
            return;
        }

        Vector3 origin = part.MovesAlong ? slot.GetOffset(ready) : slot.GetPlace(ready, blend: 1f);
        float effectHeight = part.MovesAlong ? 0f : slot.Place.Y;
        Particle particle = new(life)
        {
            Position = origin + aside,
            PreviousPosition = origin + aside,
            Velocity = velocity,
            Drift = drift,
            Gravity = gravity,
            Slowing = slowing,
            Bend = bend,
            Ground = part.GroundBelow is float below ? effectHeight - (below * size) : null,
            Turn = part.Turns ? turn : 0f,
            TurnSpeed = turnSpeed,
        };
        things[ThingCount] = new EffectThing
        {
            Particle = particle,
            Shown = particle,
            Slot = slotIndex,
            Part = part,
            Size = width,
            Opacity = opacity,
            Color = isOther ? part.OtherColor ?? part.Color : part.Color,
        };
        ThingCount++;
        thingCounts[slotIndex]++;
    }

    /// <summary>Gives any direction along the ground, as it looks in the view of the game.</summary>
    private Vector3 FindDirection(RandomNumbers random)
    {
        // A circle on a ground that is seen at a slant looks half as high as it is wide.
        const float DepthFromAbove = 0.5f;
        (float sine, float cosine) = MathF.SinCos(random.NextFloat() * MathF.Tau);

        return View switch
        {
            ParticleView.Flat => new Vector3(cosine, 0f, 0f),
            ParticleView.FromAbove => new Vector3(cosine, 0f, sine * DepthFromAbove),
            _ => new Vector3(cosine, 0f, sine),
        };
    }

    private Sprite CreateSprite(in EffectThing thing, float blend, float mostShine)
    {
        PlayingSlot slot = slots[thing.Slot];
        ArtStyle style = slot.Effect!.Style;
        ReadyParticles part = thing.Part;
        bool hasFewPictures = style.PicturesPerSecond is not null;
        ref readonly Particle particle = ref hasFewPictures ? ref thing.Shown : ref thing.Particle;
        float share = particle.Share;
        Vector3 place = Vector3.Lerp(particle.PreviousPosition, particle.Position, hasFewPictures ? 1f : blend);

        if (part.MovesAlong)
        {
            place += Vector3.Lerp(slot.PreviousPlace, slot.Place, blend);
        }

        float opacity = StepUp(Math.Clamp(thing.Opacity * part.Opacity.GetFactor(share), 0f, 1f), style.ColorSteps);
        Color color = part.EndColor is Color endColor
            ? Color.Blend(thing.Color, endColor, StepAlong(share, style.ColorSteps))
            : thing.Color;
        Sprite sprite = CreatePicture(style, part.Picture, ToPicture(place), thing.Size * part.Size.GetFactor(share));
        return sprite with
        {
            Rotation = particle.Turn + (particle.TurnSpeed * particle.Age),
            Tint = color with { Alpha = color.Alpha * opacity },
            Glow = new Glow(MathF.Min(part.Shine, mostShine), part.Halo * opacity),
            IsLit = part.IsLit && View == ParticleView.Space,
        };
    }

    /// <summary>Makes a sprite of one of the painted pictures. Pixel art gets whole pixels at whole places.</summary>
    private Sprite CreatePicture(ArtStyle style, ParticlePicture picture, Vector3 place, float size)
    {
        EffectPictures sheet = GetPictures(style);
        int pixels = 0;

        if (style.Edges == StyleEdges.Pixels)
        {
            float pixelsPerUnit = GetPixelsPerUnit(style);
            pixels = Math.Max((int)MathF.Round(size * pixelsPerUnit), size > 0f ? 1 : 0);
            size = pixels / pixelsPerUnit;

            if (View != ParticleView.Space)
            {
                // An odd number of pixels has its middle in the middle of one.
                float half = (pixels % 2) / 2f;
                place.X = (MathF.Round((place.X * pixelsPerUnit) - half) + half) / pixelsPerUnit;
                place.Y = (MathF.Round((place.Y * pixelsPerUnit) - half) + half) / pixelsPerUnit;
            }
        }

        return new Sprite(sheet.Sheet)
        {
            Region = sheet.GetRegion(picture, pixels),
            Position = place,
            Size = new Vector2(size),
            Facing = View == ParticleView.Space ? SpriteFacing.Camera : SpriteFacing.Front,
        };
    }

    private void DrawLampsAndBends(Frame frame, PlayingSlot slot, float blend, int layer)
    {
        ReadyPart[] parts = slot.Effect!.Parts;

        for (int index = 0; index < parts.Length; index++)
        {
            if (!IsShown(slot, index))
            {
                continue;
            }

            if (parts[index].Lamp is ReadyLamp lamp)
            {
                DrawLamp(frame, slot, index, lamp, blend, layer);
            }
            else if (parts[index].Bend is ReadyBend bend)
            {
                DrawBend(frame, slot, index, bend, blend, layer);
            }
        }
    }

    /// <summary>Returns whether a lamp or a bend is there now.</summary>
    private static bool IsShown(PlayingSlot slot, int partIndex)
    {
        return slot.Progress[partIndex].HasBegun && slot.Seconds < slot.GetEnd(partIndex, SecondsToGoOut);
    }

    /// <summary>Gives how much of the time of a part is over at a moment. It stays 0 for a part without an end.</summary>
    private static float FindShare(PlayingSlot slot, int partIndex, float? partSeconds, float moment)
    {
        return partSeconds is float length ? Math.Clamp((moment - slot.Progress[partIndex].Begin) / length, 0f, 1f) : 0f;
    }

    /// <summary>Gives how much is left of a part without an end while it goes out, from 1 to 0.</summary>
    private static float FindRest(PlayingSlot slot, float? partSeconds)
    {
        return partSeconds is null && slot.EndedAt is float ended
            ? Math.Clamp(1f - ((slot.Seconds - ended) / SecondsToGoOut), 0f, 1f)
            : 1f;
    }

    private void DrawBend(Frame frame, PlayingSlot slot, int partIndex, ReadyBend bend, float blend, int layer)
    {
        ArtStyle style = slot.Effect!.Style;
        float moment = FindShownMoment(slot, style);
        float share = FindShare(slot, partIndex, bend.Seconds, moment);
        float strength = slot.Progress[partIndex].Number * bend.Strength.GetFactor(share) * slot.TotalStrength * slot.TotalSize;
        float width = slot.Progress[partIndex].OtherNumber * bend.Size.GetFactor(share) * slot.TotalSize;

        frame.Draw(new Bend(bend.Shape, new Vector2(width, width * bend.HeightForWidth))
        {
            Position = ToPicture(slot.GetPlace(slot.Effect.Parts[partIndex], blend)),
            Strength = strength * FindRest(slot, bend.Seconds),
            RingWidth = bend.RingWidth,
            WaveLength = bend.WaveLength * slot.TotalSize,
            Seconds = moment - slot.Progress[partIndex].Begin,
            PixelSize = style.Edges == StyleEdges.Pixels ? 1f / GetPixelsPerUnit(style) : 0f,
            Layer = layer,
        });
    }

    /// <summary>Gives the moment that is seen, which stands still for a while in a style with few pictures in a second.</summary>
    private static float FindShownMoment(PlayingSlot slot, ArtStyle style)
    {
        if (style.PicturesPerSecond is not float pictures)
        {
            return slot.Seconds;
        }

        // The seconds of the effect go by faster in a faster one, but its pictures do not.
        float secondsPerPicture = slot.TotalSpeed / pictures;
        return MathF.Floor(slot.Seconds / secondsPerPicture) * secondsPerPicture;
    }

    private static float MeasureBentArea(PlayingSlot slot)
    {
        float area = 0f;

        for (int index = 0; index < (slot.Effect?.Parts.Length ?? 0); index++)
        {
            if (slot.Effect!.Parts[index].Bend is ReadyBend bend && IsShown(slot, index))
            {
                float share = FindShare(slot, index, bend.Seconds, slot.Seconds);
                float width = slot.Progress[index].OtherNumber * bend.Size.GetFactor(share) * slot.TotalSize;
                area += width * width * bend.HeightForWidth;
            }
        }

        return area;
    }

    /// <summary>Gives how bright something can be by itself. Without bright light, nothing is brighter than white.</summary>
    private static float FindMostShine(Frame frame)
    {
        return frame.HasBrightLight ? float.PositiveInfinity : 1f;
    }

    /// <summary>A lamp for a world with depth needs a camera that shows one, and the other way round.</summary>
    private bool CanLampsShine(Frame frame)
    {
        return frame.CanShowLamps && frame.IsInSpace == (View == ParticleView.Space);
    }

    private void DrawLamp(Frame frame, PlayingSlot slot, int partIndex, ReadyLamp lamp, float blend, int layer)
    {
        ref readonly PartProgress progress = ref slot.Progress[partIndex];
        float share = FindShare(slot, partIndex, lamp.Seconds, slot.Seconds);
        float flicker = IsCalm ? 1f : lamp.Flicker.GetBrightness(slot.Seconds, slot.Chance + partIndex);
        float brightness = progress.Number * lamp.Strength.GetFactor(share) * slot.TotalStrength * FindRest(slot, lamp.Seconds) * flicker;
        float reach = progress.OtherNumber * lamp.Reach.GetFactor(share) * slot.TotalSize;
        Vector3 place = ToPicture(slot.GetPlace(slot.Effect!.Parts[partIndex], blend));

        if (CanLampsShine(frame) && reach > 0f && brightness > 0f)
        {
            frame.Draw(new Lamp(reach)
            {
                Position = place,
                Color = lamp.Color,
                Strength = brightness,
                HeightForWidth = lamp.HeightForWidth,
                Direction = View == ParticleView.Space && lamp.ConeDegrees is not null ? lamp.FindDirection(slot.Direction) : Vector3.Zero,
                ConeDegrees = lamp.ConeDegrees ?? UsualLamp.ConeDegrees,
                ConeSoftness = lamp.ConeSoftness,
            });
        }

        if (lamp.Spot > 0f && brightness > 0f)
        {
            float solid = MathF.Min(brightness, 1f);
            float shine = Math.Clamp(brightness, 1f, FindMostShine(frame));
            frame.Draw(CreatePicture(slot.Effect.Style, ParticlePicture.Glow, place, lamp.Spot * slot.TotalSize) with
            {
                Tint = lamp.Color with { Alpha = solid },

                // A halo grows with the brightness, and bright light has glare for that. So the halo stays as it is without bright light.
                Glow = new Glow(shine, lamp.Halo * solid / shine),
                Layer = layer,
            });
        }
    }

    private static float GetPixelsPerUnit(ArtStyle style)
    {
        const float UsualPixelsPerUnit = 16f;
        return style.PixelsPerUnit ?? UsualPixelsPerUnit;
    }

    /// <summary>Turns a place of the world into where it is in the picture.</summary>
    private Vector3 ToPicture(Vector3 place)
    {
        return View == ParticleView.FromAbove ? new Vector3(place.X, place.Z + place.Y, 0f) : place;
    }

    /// <summary>Rounds up, so that something stays until it is really gone.</summary>
    private static float StepUp(float part, int? steps)
    {
        return steps is int count ? MathF.Ceiling(part * count) / count : part;
    }

    /// <summary>Goes from 0 to 1 in steps. With one step, nothing changes at all.</summary>
    private static float StepAlong(float share, int? steps)
    {
        return steps switch
        {
            null => share,
            1 => 0f,
            int count => MathF.Min(MathF.Floor(share * count), count - 1) / (count - 1),
        };
    }

    private EffectPictures GetPictures(ArtStyle style)
    {
        if (!pictures.TryGetValue(style, out EffectPictures? sheet))
        {
            sheet = new EffectPictures(graphics, style);
            pictures.Add(style, sheet);
        }

        return sheet;
    }

    /// <summary>One particle of an effect.</summary>
    private struct EffectThing
    {
        public Particle Particle;

        /// <summary>How it was when the style last drew a new picture.</summary>
        public Particle Shown;

        public int Slot;
        public ReadyParticles Part;
        public float Size;
        public float Opacity;
        public Color Color;
    }
}
