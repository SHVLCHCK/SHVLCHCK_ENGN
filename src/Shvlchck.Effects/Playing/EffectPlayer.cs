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
/// what is least important goes first, such as smoke, so that hits can still be seen. A file can say how important each part is.<br/>
/// It never changes the game. After each step, <see cref="Wishes"/> has what the effects would like: that the view shakes, that a color
/// flashes, or that a sound plays. The game does it, or not.<br/>
/// An effect takes no random numbers from the game. The same effect with the same number for chance always looks the same.
/// </remarks>
public sealed class EffectPlayer
{
    private const int MostWishes = 64;

    private readonly EffectState state;
    private readonly EffectDrawer drawer;
    private readonly EffectWish[] wishes = new EffectWish[MostWishes];
    private readonly FlashGuard flashes = new();

    /// <summary>Kept, because making it anew in each step would make garbage.</summary>
    private readonly ThingTest<float> moveThing;
    private Vector3 wind;
    private int wishCount;
    private int nextChance;

    /// <summary>Gets ready to play effects.</summary>
    /// <param name="graphics">The connection to the graphics card, which the game gets when it loads.</param>
    /// <param name="view">From where the game shows its world.</param>
    /// <param name="mostThings">The most particles, puffs and pieces of all effects at once.</param>
    /// <param name="mostEffects">The most effects at once.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is below 1.
    /// </exception>
    public EffectPlayer(GraphicsDevice graphics, ParticleView view, int mostThings = 1000, int mostEffects = 32)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentOutOfRangeException.ThrowIfLessThan(mostThings, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(mostEffects, 1);
        state = new EffectState(view, mostThings, mostEffects);
        drawer = new EffectDrawer(state, graphics);
        moveThing = MoveThing;
    }

    /// <summary>Gets from where the game shows its world.</summary>
    public ParticleView View => state.View;

    /// <summary>Gets or sets whether effects are calm: lamps do not flicker, and flashes and shaking keep only <see cref="CalmShare"/> of their strength.</summary>
    /// <remarks>Connect it to a setting that players can find. For everybody, the view never flashes more than three times in one second.</remarks>
    public bool IsCalm
    {
        get => state.IsCalm;
        set => state.IsCalm = value;
    }

    /// <summary>Gets or sets how much is left of flashes and shaking while effects are calm, from 0 to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not a number from 0 to 1.
    /// </exception>
    public float CalmShare
    {
        get => state.CalmShare;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(CalmShare));
            state.CalmShare = value;
        }
    }

    /// <summary>Gets how many particles, puffs and pieces there are now.</summary>
    public int ThingCount => state.Things.Count;

    /// <summary>Gets how many effects are playing now.</summary>
    public int EffectCount { get; private set; }

    /// <summary>Gets what the effects wished for in the last step. Read it after each <see cref="Step"/>.</summary>
    public ReadOnlySpan<EffectWish> Wishes => wishes.AsSpan(0, wishCount);

    /// <summary>Lets a wind blow from now on. It takes only what follows the wind in its file, such as smoke.</summary>
    /// <param name="direction">Where it blows to. Its length makes no difference.</param>
    /// <param name="strength">How fast it blows, in units each second. 0 ends it.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the direction points nowhere, or the strength is below 0.
    /// </exception>
    public void UseWind(Vector3 direction, float strength)
    {
        NumberCheck.ThrowIfNotDirection(direction, nameof(direction));
        NumberCheck.ThrowIfBelowZero(strength, nameof(strength));
        wind = Vector3.Normalize(direction) * strength;
    }

    /// <summary>Prepares the pictures for an effect. Without it, the first start of an effect in a new style takes a moment longer.</summary>
    /// <param name="effect">The effect.</param>
    public void Prepare(Effect effect)
    {
        ArgumentNullException.ThrowIfNull(effect);
        drawer.Prepare(effect);
    }

    /// <summary>Starts an effect.</summary>
    /// <param name="effect">The effect.</param>
    /// <param name="place">Where it is. In <see cref="ParticleView.FromAbove"/>, <see cref="ParticleCloud.GetPlace"/> makes it.</param>
    /// <param name="chance">The number for chance, or null for another one each time.</param>
    /// <returns>
    /// The playing effect, to move or end it. When all places are taken, it gets that of a less important one, however far that is, or else of
    /// an equally important one that is at least half over. An effect without an end keeps its place. The returned one is not playing when
    /// there is no such place.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the place is not made of ordinary numbers.
    /// </exception>
    public PlayingEffect Start(Effect effect, Vector3 place, int? chance = null)
    {
        ArgumentNullException.ThrowIfNull(effect);
        NumberCheck.ThrowIfNotFinite(place, nameof(place));
        drawer.Prepare(effect);
        int index = FindFreeSlot(effect.Importance);

        if (index < 0)
        {
            return default;
        }

        PlayingSlot slot = state.Slots[index];
        slot.Begin(effect, place, chance ?? nextChance++);
        EffectCount++;
        return new PlayingEffect(this, index, slot.Number);
    }

    /// <summary>Moves everything on. Call it once in every step in which the game goes on.</summary>
    /// <param name="seconds">The length of the step.</param>
    public void Step(float seconds)
    {
        NumberCheck.ThrowIfBelowZero(seconds, nameof(seconds));
        wishCount = 0;
        flashes.Step(seconds);

        for (int index = 0; index < state.Slots.Length; index++)
        {
            state.Slots[index].GoOn(seconds);
            StepOwnRibbons(index);
        }

        state.Things.KeepOnly(moveThing, seconds);
        StepMoments();
        EffectCount = 0;

        for (int index = 0; index < state.Slots.Length; index++)
        {
            StepEffect(index, seconds);
        }
    }

    /// <summary>Ends all effects at once, for example because the player is suddenly somewhere else.</summary>
    public void Clear()
    {
        foreach (PlayingSlot slot in state.Slots)
        {
            slot.Effect = null;
        }

        state.Things.Clear();
        state.Moments.Clear();
        state.Trails.Clear();
        flashes.ForgetComing();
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
        drawer.Draw(frame, blend, layer);
    }

    /// <summary>
    /// Adds up the areas of everything that is drawn, in square units of the world. Where things cover each other, each of them counts,
    /// because the graphics card paints all of them.
    /// </summary>
    /// <returns>The area.</returns>
    public float MeasurePaintedArea()
    {
        return drawer.MeasurePaintedArea();
    }

    internal PlayingSlot? FindSlot(int index, long number)
    {
        PlayingSlot slot = state.Slots[index];
        return slot.Effect is not null && slot.Number == number ? slot : null;
    }

    internal void Stop(int index)
    {
        state.Things.KeepOnly(static (ref EffectThing thing, int slot) => thing.Slot != slot, index);
        state.Moments.RemoveSlot(index);
        state.Trails.RemoveSlot(index);
        state.Slots[index].Effect = null;
        EffectCount--;
    }

    /// <summary>Gives a free place for an effect, or that of the least important one that is mostly over.</summary>
    private int FindFreeSlot(PartImportance importance)
    {
        const float LeastShare = 0.5f;
        int found = -1;
        (PartImportance Importance, float Left) lowest = (importance, 1f - LeastShare);

        for (int index = 0; index < state.Slots.Length; index++)
        {
            PlayingSlot slot = state.Slots[index];

            if (slot.Effect is not Effect effect)
            {
                return index;
            }

            float left = effect.Seconds is float length ? 1f - (slot.Seconds / (length * effect.Speed)) : float.PositiveInfinity;

            if (float.IsFinite(left) && (effect.Importance, left).CompareTo(lowest) <= 0)
            {
                lowest = (effect.Importance, left);
                found = index;
            }
        }

        if (found >= 0)
        {
            Stop(found);
        }

        return found;
    }

    /// <summary>Moves one thing on. Returns whether it is still there.</summary>
    private bool MoveThing(ref EffectThing thing, float seconds)
    {
        PlayingSlot slot = state.Slots[thing.Slot];
        float ownSeconds = seconds * slot.TotalSpeed;

        if (thing.Part.BurstInto is not null && thing.Particle.BurstsWithin(ownSeconds))
        {
            Burst(thing, slot);
        }

        if (thing.Particle.Age + ownSeconds >= thing.Particle.Seconds)
        {
            return false;
        }

        thing.Particle = thing.Particle.Move(ownSeconds, wind);
        thing.Shown = slot.ShowsNewPicture ? thing.Particle : thing.Shown;

        if (slot.HasSmoothPictures || slot.ShowsNewPicture)
        {
            state.Trails.Follow(thing.Trail, thing.Particle.Position + (thing.MovesAlong ? slot.Place : Vector3.Zero), slot.Seconds);
        }

        return true;
    }

    /// <summary>Lets the parts begin into which something bursts, each after its own wait.</summary>
    private void Burst(in EffectThing thing, PlayingSlot slot)
    {
        Vector3 place = thing.Particle.Position + (thing.MovesAlong ? slot.Place : Vector3.Zero);

        foreach (int target in thing.Part.BurstInto!)
        {
            ReadyPart part = slot.Effect!.Parts[target];

            if (part.IsOff)
            {
                continue;
            }

            RandomNumbers random = slot.Progress[target].MoreRandom;
            EffectMoment moment = new() { Slot = thing.Slot, Part = target, Place = place, Begin = slot.Seconds + part.Start.Choose(random) };
            PlayingSlot.ChooseNumbers(part, random, out moment.Number, out moment.OtherNumber, out moment.Turned, out moment.TurnSpeed);
            state.Moments.Add(moment, part.Importance);
        }
    }

    /// <summary>Begins what waited for its moment after a burst, and removes what is over.</summary>
    private void StepMoments()
    {
        for (int index = state.Moments.Moments.Length - 1; index >= 0; index--)
        {
            ref EffectMoment moment = ref state.Moments.Moments[index];
            PlayingSlot slot = state.Slots[moment.Slot];
            ReadyPart part = slot.Effect!.Parts[moment.Part];

            if (!moment.HasBegun && slot.Seconds >= moment.Begin)
            {
                moment.HasBegun = true;
                moment.IsHeldBack = IsOneFlashTooMany(slot, part);
                BeginAtOnce(moment, slot, part);
            }

            if (moment.HasBegun && (part.Flying is not null || slot.Seconds >= moment.Begin + part.Length))
            {
                state.Moments.RemoveAt(index);
            }
        }
    }

    private void BeginAtOnce(in EffectMoment moment, PlayingSlot slot, ReadyPart part)
    {
        if (part.Flying is ReadyFlying flying)
        {
            int count = (int)MathF.Round(moment.Number * slot.TotalStrength);

            for (int number = 0; number < count; number++)
            {
                AddThing(moment.Slot, slot, moment.Part, flying, moment.Place);
            }
        }
        else
        {
            Wish(slot, moment.Part, moment.Place);
        }
    }

    /// <summary>A flash of the whole picture asks for itself when it is wished for.</summary>
    private bool IsOneFlashTooMany(PlayingSlot slot, ReadyPart part)
    {
        return part.Part is not FeelPart && part.FlashMoments.Length > 0 && !flashes.TryBegin(part.FlashMoments, slot.TotalSpeed);
    }

    /// <summary>Lets the bands go on that are behind an effect itself, or whose things are gone.</summary>
    private void StepOwnRibbons(int index)
    {
        PlayingSlot slot = state.Slots[index];

        if (slot.Effect is not Effect effect)
        {
            return;
        }

        for (int part = 0; part < effect.Parts.Length; part++)
        {
            int trail = slot.Progress[part].Trail;

            if (trail < 0)
            {
                continue;
            }

            if (slot.IsEnding)
            {
                state.Trails.Release(trail);
                slot.Progress[part].Trail = -1;
            }
            else if (slot.HasSmoothPictures || slot.ShowsNewPicture)
            {
                state.Trails.Follow(trail, slot.GetPlace(effect.Parts[part], blend: 1f), slot.Seconds);
            }
        }

        state.Trails.GoOn(index, slot.Seconds);
    }

    private void StepEffect(int index, float seconds)
    {
        PlayingSlot slot = state.Slots[index];

        if (slot.Effect is not Effect effect)
        {
            return;
        }

        bool isSomethingLeft = false;

        for (int part = 0; part < effect.Parts.Length; part++)
        {
            isSomethingLeft |= StepPart(index, slot, part, seconds * slot.TotalSpeed);
        }

        if (isSomethingLeft || state.Things.HasSomethingOf(index) || state.Moments.HasSomethingOf(index) || state.Trails.HasSomethingOf(index))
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

        if (!part.BeginsByItself || slot.WillNeverBegin(partIndex))
        {
            return false;
        }

        if (slot.Seconds < progress.Begin)
        {
            return true;
        }

        bool isNew = !progress.HasBegun;
        progress.HasBegun = true;

        if (part.IsOff)
        {
            return false;
        }

        if (part.Flying is ReadyFlying flying)
        {
            return StepFlying(slotIndex, slot, partIndex, flying, isNew ? slot.Seconds - progress.Begin : ownSeconds);
        }

        if (isNew)
        {
            progress.IsHeldBack = IsOneFlashTooMany(slot, part);
        }

        if (part.Lamp is not null || part.Bend is not null || part.Shape is not null)
        {
            return slot.Seconds < slot.GetEnd(partIndex, EffectState.SecondsToGoOut);
        }

        if (part.Ribbon is ReadyRibbon ribbon)
        {
            return StepRibbon(slotIndex, slot, partIndex, ribbon, isNew);
        }

        return StepWish(slot, partIndex, isNew);
    }

    /// <summary>Begins the band behind an effect. Returns whether it goes on.</summary>
    private bool StepRibbon(int slotIndex, PlayingSlot slot, int partIndex, ReadyRibbon ribbon, bool isNew)
    {
        ref PartProgress progress = ref slot.Progress[partIndex];

        if (isNew)
        {
            Vector3 place = slot.GetPlace(slot.Effect!.Parts[partIndex], blend: 1f);
            progress.Trail = BeginRibbon(slotIndex, slot, ribbon, progress.MoreRandom, place);
        }

        return !slot.IsEnding;
    }

    private int BeginRibbon(int slotIndex, PlayingSlot slot, ReadyRibbon ribbon, RandomNumbers random, Vector3 place)
    {
        float width = ribbon.Width.Choose(random) * slot.TotalSize;
        float opacity = ribbon.Opacity.Choose(random);
        return state.Trails.Begin(slotIndex, ribbon, width, opacity, place, slot.Seconds);
    }

    /// <summary>Asks the game for something, once or again and again. Returns whether more will come.</summary>
    private bool StepWish(PlayingSlot slot, int partIndex, bool isNew)
    {
        ref PartProgress progress = ref slot.Progress[partIndex];
        ReadyAmount? repeatAfter = slot.Effect!.Parts[partIndex].RepeatAfter;

        if (slot.IsEnding && !isNew)
        {
            return false;
        }

        if (isNew || (repeatAfter is not null && slot.Seconds >= progress.NextTime))
        {
            Wish(slot, partIndex, place: null);
            progress.NextTime = slot.Seconds + (repeatAfter?.Choose(progress.MoreRandom) ?? 0f);
        }

        return repeatAfter is not null;
    }

    /// <param name="slot">The effect.</param>
    /// <param name="partIndex">The place of the part.</param>
    /// <param name="place">Where something burst, or null for the place of the effect.</param>
    private void Wish(PlayingSlot slot, int partIndex, Vector3? place)
    {
        ReadyPart part = slot.Effect!.Parts[partIndex];
        RandomNumbers random = slot.Progress[partIndex].Random;
        float calm = IsCalm ? CalmShare : 1f;
        float shake = part.Shake.Choose(random) * slot.TotalStrength * slot.TotalSize * calm;
        float flash = MathF.Min(part.Flash.Choose(random) * slot.TotalStrength * calm, 1f);
        EffectWish wish = new(EffectWishKind.Shake) { Place = place ?? slot.GetPlace(part, blend: 1f) };

        if (part.Part is FeelPart feel)
        {
            float seconds = feel.Seconds / slot.TotalSpeed;

            if (shake > 0f)
            {
                AddWish(wish with { Strength = shake, Seconds = seconds });
            }

            if (flash > 0f && flashes.TryBegin(part.FlashMoments))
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

    /// <summary>Lets new things begin. Returns whether more will come.</summary>
    private bool StepFlying(int slotIndex, PlayingSlot slot, int partIndex, ReadyFlying part, float ownSeconds)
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
            AddThing(slotIndex, slot, partIndex, part, burstPlace: null);
        }

        return age < length;
    }

    /// <param name="slotIndex">The place of the effect.</param>
    /// <param name="slot">The effect.</param>
    /// <param name="partIndex">The place of the part.</param>
    /// <param name="part">The part.</param>
    /// <param name="burstPlace">Where something burst, or null for the place of the effect.</param>
    private void AddThing(int slotIndex, PlayingSlot slot, int partIndex, ReadyFlying part, Vector3? burstPlace)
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

        bool movesAlong = part.MovesAlong && burstPlace is null;
        Vector3 origin = burstPlace is Vector3 burst
            ? burst + slot.GetOffset(ready)
            : movesAlong ? slot.GetOffset(ready) : slot.GetPlace(ready, blend: 1f);
        float effectHeight = movesAlong ? 0f : slot.Place.Y;
        RandomNumbers moreRandom = slot.Progress[partIndex].MoreRandom;
        velocity += FindDirectionInSpace(moreRandom) * (part.OutwardSpeed.Choose(moreRandom) * size);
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
            Habits = ChooseHabits(part, moreRandom, origin, size),
        };
        EffectThing thing = new()
        {
            Particle = particle,
            Shown = particle,
            Slot = slotIndex,
            Part = part,
            Size = width,
            Opacity = opacity,
            Color = isOther ? part.OtherColor ?? part.Color : part.Color,
            Chance = moreRandom.NextFloat(),
            IsLoose = burstPlace is not null,
            Trail = -1,
        };

        if (part.Ribbon is ReadyRibbon ribbon)
        {
            thing.Trail = BeginRibbon(slotIndex, slot, ribbon, moreRandom, origin + aside + (movesAlong ? slot.Place : Vector3.Zero));
        }

        if (!state.Things.TryAdd(thing) && thing.Trail >= 0)
        {
            state.Trails.Trails[thing.Trail].Free();
        }
    }

    /// <summary>Gives any direction in space, all equally likely. In a flat world, it is seen from the front.</summary>
    private Vector3 FindDirectionInSpace(RandomNumbers random)
    {
        float up = (random.NextFloat() * 2f) - 1f;
        (float sine, float cosine) = MathF.SinCos(random.NextFloat() * MathF.Tau);
        float aside = MathF.Sqrt(1f - (up * up));
        return new Vector3(aside * cosine, up, View == ParticleView.Flat ? 0f : aside * sine);
    }

    private ParticleHabits ChooseHabits(ReadyFlying part, RandomNumbers random, Vector3 center, float size)
    {
        // In a flat world, a circle is seen from the front.
        Vector3 axis = View == ParticleView.Flat ? Vector3.UnitZ : Vector3.UnitY;

        return new ParticleHabits
        {
            Bounce = part.Bounce.Choose(random),
            Center = center,
            Circling = axis * float.DegreesToRadians(part.CircleDegrees.Choose(random)),
            Pull = part.Pull.Choose(random) * size,
            WindShare = part.FollowsWind.Choose(random),
            BurstAfter = part.BurstAfter?.Choose(random),
        };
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
}
