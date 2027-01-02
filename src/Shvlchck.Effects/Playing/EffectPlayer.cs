// 270102_code
// 270102_documentation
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
    private Wind? windOverLand;
    private int wishCount;
    private int nextChance;
    private long stepCount;

    /// <summary>Gets ready to play effects.</summary>
    /// <param name="graphics">The connection to the graphics card, which the game gets when it loads.</param>
    /// <param name="view">From where the game shows its world.</param>
    /// <param name="mostThings">The most particles, puffs and pieces of all effects at once.</param>
    /// <param name="mostEffects">The most effects at once.</param>
    /// <param name="mostMarks">The most marks at once, such as burned ground. After that, the oldest ones fade.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is below 1.
    /// </exception>
    public EffectPlayer(GraphicsDevice graphics, ParticleView view, int mostThings = 1000, int mostEffects = 32, int mostMarks = 64)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentOutOfRangeException.ThrowIfLessThan(mostThings, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(mostEffects, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(mostMarks, 1);
        MostMarks = mostMarks;
        state = new EffectState(view, mostThings, mostEffects, mostMarks);
        drawer = new EffectDrawer(state, graphics);
        moveThing = MoveThing;
    }

    /// <summary>Gets from where the game shows its world.</summary>
    public ParticleView View => state.View;

    /// <summary>Gets the most marks at once. When there are more, the oldest ones fade first.</summary>
    public int MostMarks { get; }

    /// <summary>Gets how many marks are on the ground and the walls now, also those that fade.</summary>
    public int MarkCount => state.Marks.Marks.Length;

    /// <summary>Gets how many words are flying now.</summary>
    public int WordCount => state.Words.Words.Length;

    /// <summary>Gets or sets the font for the words of effects, such as the damage of a hit. The game loads it and frees it.</summary>
    public Font? WordFont { get; set; }

    /// <summary>
    /// Gets or sets whether effects are calm: lamps do not flicker, flashes and shaking keep only <see cref="CalmShare"/> of their strength, and the
    /// view neither zooms nor gets black and white.
    /// </summary>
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

    /// <summary>Lets nothing flash too often. The lightning of a weather asks it too.</summary>
    internal FlashGuard Flashes => flashes;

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
        windOverLand = null;
    }

    /// <summary>
    /// Lets the wind of the world blow from now on, with its gusts. Each particle gets the wind of its own place. It takes only what follows the wind
    /// in its file, such as smoke.
    /// </summary>
    /// <param name="newWind">The wind. The game calls its <see cref="Wind.Step"/>, once in each step and before the player's.</param>
    public void UseWind(Wind newWind)
    {
        ArgumentNullException.ThrowIfNull(newWind);
        windOverLand = newWind;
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
    /// <param name="seed">The number for chance, or null for another one each time.</param>
    /// <returns>
    /// The playing effect, to move or end it. When all places are taken, it gets that of a less important one, however far that is, or else of
    /// an equally important one that is at least half over. An effect without an end keeps its place. The returned one is not playing when
    /// there is no such place.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the place is not made of ordinary numbers.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the effect has words, and <see cref="WordFont"/> is not set.
    /// </exception>
    public PlayingEffect Start(Effect effect, Vector3 place, int? seed = null)
    {
        ArgumentNullException.ThrowIfNull(effect);
        NumberCheck.ThrowIfNotFinite(place, nameof(place));

        if (effect.HasWords && WordFont is null)
        {
            throw new InvalidOperationException(
                $"The effect \"{effect.Name}\" has words, but the player has no font. Load one with Font.Load, and set {nameof(WordFont)} of the player.");
        }

        drawer.Prepare(effect);
        int index = FindFreeSlot(effect.Importance);

        if (index < 0)
        {
            return default;
        }

        PlayingSlot slot = state.Slots[index];
        slot.Begin(effect, place, seed ?? nextChance++);
        EffectCount++;
        return new PlayingEffect(this, index, slot.Number);
    }

    /// <summary>Moves everything on. Call it once in every step in which the game goes on.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        wishCount = 0;
        stepCount++;
        flashes.Step(stepSeconds);
        state.Marks.Step(stepSeconds);
        state.Words.Step(stepSeconds);

        for (int index = 0; index < state.Slots.Length; index++)
        {
            state.Slots[index].GoOn(stepSeconds);
            state.Slots[index].Figure?.BeginStep(stepCount, stepSeconds);
            StepOwnRibbons(index);
        }

        state.Things.KeepOnly(moveThing, stepSeconds);
        StepMoments();
        EffectCount = 0;

        for (int index = 0; index < state.Slots.Length; index++)
        {
            StepEffect(index, stepSeconds);
        }
    }

    /// <summary>Ends all effects at once, for example because the player is suddenly somewhere else.</summary>
    public void Clear()
    {
        foreach (PlayingSlot slot in state.Slots)
        {
            Free(slot);
        }

        ClearMarks();
        state.Words.Clear();

        state.Things.Clear();
        state.Moments.Clear();
        state.Trails.Clear();
        flashes.ForgetComing();
        EffectCount = 0;
        wishCount = 0;
    }

    /// <summary>Removes all marks from the ground and the walls, such as when a new round begins. Everything else goes on.</summary>
    public void ClearMarks()
    {
        state.Marks.Clear();
    }

    /// <summary>Draws all effects on one layer. Words are on the screen, on the layer with the same number there.</summary>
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
        drawer.Draw(frame, WordFont, blend, layer);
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

    /// <summary>Finds the one of an effect that began last and is still playing, such as for showing in an editor how far it is.</summary>
    internal PlayingSlot? FindLast(Effect effect)
    {
        PlayingSlot? found = null;

        foreach (PlayingSlot slot in state.Slots)
        {
            if (ReferenceEquals(slot.Effect, effect) && slot.Seconds < (found?.Seconds ?? float.PositiveInfinity))
            {
                found = slot;
            }
        }

        return found;
    }

    internal string GetText(int number)
    {
        return state.Words.GetText(number);
    }

    /// <summary>Ends an effect at once because the game asked for it, so that its words go too.</summary>
    internal void Stop(int index)
    {
        state.Words.Remove(index, state.Slots[index].Number);
        Remove(index);
    }

    /// <summary>Takes everything of an effect away except for its words, which fly on when another effect only needs its place.</summary>
    private void Remove(int index)
    {
        state.Things.KeepOnly(static (ref EffectThing thing, int slot) => thing.Slot != slot, index);
        state.Moments.RemoveSlot(index);
        state.Trails.RemoveSlot(index);
        Free(state.Slots[index]);
        EffectCount--;
    }

    private static void Free(PlayingSlot slot)
    {
        slot.Effect = null;
        slot.Figure?.Clear();
        slot.Figure = null;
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
            Remove(found);
        }

        return found;
    }

    /// <summary>Finds the wind for a particle. Most do not follow it, so nobody has to work it out for them.</summary>
    private Vector3 FindWind(in Particle particle)
    {
        return windOverLand is null || particle.Habits.WindShare == 0f ? wind : windOverLand.FindVelocity(particle.Position);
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

        thing.Particle = thing.Particle.Move(ownSeconds, FindWind(thing.Particle));

        if (thing.Part.FliesToEnd is float setsOutAt)
        {
            FlyToEnd(ref thing, slot, setsOutAt);
        }

        thing.Shown = slot.ShowsNewPicture ? thing.Particle : thing.Shown;

        if (thing.OwnPiece >= 0)
        {
            // The figure can be whole again, or broken a second time.
            if (slot.Figure is not FigureLook figure || figure.BreakNumber != thing.BreakNumber)
            {
                return false;
            }

            figure.MovePiece(thing.OwnPiece, drawer.DescribePiece(thing));
        }

        if (slot.HasSmoothPictures || slot.ShowsNewPicture)
        {
            Vector3 place = thing.Particle.Position + (thing.MovesAlong ? slot.GetOrigin(thing.Part.IsAtEnd, blend: 1f) : Vector3.Zero);
            state.Trails.Follow(thing.Trail, place, place, slot.Seconds);
        }

        return true;
    }

    /// <summary>
    /// Takes a thing from its own way to where its effect ends, faster and faster. The end can move meanwhile. It is there a little before its
    /// time is over, so that it is seen to arrive.
    /// </summary>
    private static void FlyToEnd(ref EffectThing thing, PlayingSlot slot, float setsOutAt)
    {
        const float ArrivesAt = 0.95f;
        float share = thing.Particle.Share;

        if (share < setsOutAt)
        {
            return;
        }

        if (!thing.HasSetOut)
        {
            thing.HasSetOut = true;
            thing.SetOutFrom = thing.Particle.Position;

            // Nothing of its own way counts from here on.
            thing.Particle = thing.Particle with
            {
                Velocity = Vector3.Zero,
                Drift = Vector3.Zero,
                Gravity = 0f,
                Ground = null,
                Habits = new ParticleHabits { BurstAfter = thing.Particle.Habits.BurstAfter },
            };
        }

        float way = Math.Min((share - setsOutAt) / (ArrivesAt - setsOutAt), 1f);
        Vector3 end = slot.GetBeamEnd(1f) - (thing.MovesAlong ? slot.GetOrigin(thing.Part.IsAtEnd, blend: 1f) : Vector3.Zero);
        thing.Particle = thing.Particle with { Position = Vector3.Lerp(thing.SetOutFrom, end, way * way) };
    }

    /// <summary>Lets the parts begin into which something bursts, each after its own wait.</summary>
    private void Burst(in EffectThing thing, PlayingSlot slot)
    {
        Vector3 place = thing.Particle.Position + (thing.MovesAlong ? slot.GetOrigin(thing.Part.IsAtEnd, blend: 1f) : Vector3.Zero);

        foreach (int target in thing.Part.BurstInto!)
        {
            BeginAt(thing.Slot, target, place);
        }
    }

    /// <summary>Lets all parts of an effect begin that wait for a hit.</summary>
    internal void BeginWithHit(int slotIndex, Vector3 place)
    {
        ReadyPart[] parts = state.Slots[slotIndex].Effect!.Parts;

        for (int part = 0; part < parts.Length; part++)
        {
            if (parts[part].BeginsWithHit)
            {
                BeginAt(slotIndex, part, place);
            }
        }
    }

    /// <summary>Lets a part begin at a place after its own wait, once more each time.</summary>
    private void BeginAt(int slotIndex, int partIndex, Vector3 place)
    {
        PlayingSlot slot = state.Slots[slotIndex];
        ReadyPart part = slot.Effect!.Parts[partIndex];

        if (part.IsOff)
        {
            return;
        }

        RandomNumbers random = slot.Progress[partIndex].MoreRandom;
        EffectMoment moment = new() { Slot = slotIndex, Part = partIndex, Place = place, Begin = slot.Seconds + part.Start.Choose(random) };
        PlayingSlot.ChooseNumbers(part, random, out moment.Number, out moment.OtherNumber, out moment.Turned, out moment.TurnSpeed);
        state.Moments.Add(moment, part.Importance);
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

            if (flying.Breaks is BreakMaterial material)
            {
                BreakFigure(moment.Slot, slot, moment.Part, flying, material, count, moment.Place);
                return;
            }

            for (int number = 0; number < count; number++)
            {
                AddThing(moment.Slot, slot, moment.Part, flying, moment.Place);
            }
        }
        else if (part.Word is ReadyWord word)
        {
            AddWord(moment.Slot, moment.Part, word, moment.Place);
        }
        else if (part.Mark is ReadyMark mark)
        {
            AddMark(slot, moment.Part, mark, moment.Place);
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
                Vector3 place = slot.GetPlace(effect.Parts[part], blend: 1f);
                state.Trails.Follow(trail, place, slot.Handle ?? place, slot.Seconds);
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
            slot.Figure = null;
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

        if (part.Lamp is not null || part.Bend is not null || part.Shape is not null || part.Beam is not null)
        {
            return slot.Seconds < slot.GetEnd(partIndex, EffectState.SecondsToGoOut);
        }

        if (part.Ribbon is ReadyRibbon ribbon)
        {
            return StepRibbon(slotIndex, slot, partIndex, ribbon, isNew);
        }

        if (part.Word is ReadyWord word)
        {
            if (isNew)
            {
                AddWord(slotIndex, partIndex, word, burstPlace: null);
            }

            return slot.Seconds < progress.Begin + word.Seconds;
        }

        if (part.Mark is ReadyMark mark)
        {
            if (isNew)
            {
                AddMark(slot, partIndex, mark, burstPlace: null);
            }

            return false;
        }

        return part.Look is ReadyLook look ? StepLook(slotIndex, slot, partIndex, look) : StepWish(slot, partIndex, isNew);
    }

    /// <summary>Lets a word fly that the game or the file gave. It goes on by itself.</summary>
    private void AddWord(int slotIndex, int partIndex, ReadyWord word, Vector3? burstPlace)
    {
        PlayingSlot slot = state.Slots[slotIndex];

        if ((slot.Said ?? word.Text) is not { Length: > 0 } text)
        {
            return;
        }

        RandomNumbers random = slot.Progress[partIndex].Random;
        float size = slot.TotalSize;
        float side = random.NextFloat() < 0.5f ? -1f : 1f;
        Vector3 place = FindBegin(slot, partIndex, burstPlace);
        state.Words.Add(new EffectWord
        {
            Part = word,
            Text = text,
            Place = place,
            PreviousPlace = place,
            Velocity = new Vector3(side * word.SidewaysSpeed.Choose(random), word.UpwardSpeed.Choose(random), 0f) * size,
            Gravity = word.Gravity.Choose(random) * size,
            Size = word.Size.Choose(random) * size,
            Opacity = word.Opacity.Choose(random),
            Speed = slot.TotalSpeed,
            Slot = slotIndex,
            EffectNumber = slot.Number,
        });
    }

    /// <summary>Leaves a mark on the ground or a wall. It stays when the effect is over.</summary>
    private void AddMark(PlayingSlot slot, int partIndex, ReadyMark mark, Vector3? burstPlace)
    {
        RandomNumbers random = slot.Progress[partIndex].Random;
        state.Marks.Add(new EffectMark
        {
            Part = mark,
            Style = slot.Effect!.Style,
            Place = FindBegin(slot, partIndex, burstPlace),
            Direction = mark.IsOnWall ? slot.Direction : Vector3.UnitY,
            Size = mark.Size.Choose(random) * slot.TotalSize,
            Opacity = Math.Clamp(mark.Opacity.Choose(random) * slot.TotalStrength, 0f, 1f),
            Turned = random.NextFloat() * MathF.Tau,
            Chance = random.NextFloat(),
        });
    }

    private static Vector3 FindBegin(PlayingSlot slot, int partIndex, Vector3? burstPlace)
    {
        ReadyPart part = slot.Effect!.Parts[partIndex];
        return burstPlace is Vector3 burst ? burst + slot.GetOffset(part) : slot.GetPlace(part, blend: 1f);
    }

    /// <summary>Changes the figure for this step. Returns whether it goes on.</summary>
    private bool StepLook(int slotIndex, PlayingSlot slot, int partIndex, ReadyLook look)
    {
        if (look.Guise is ReadyGuise guise)
        {
            return StepGuise(slotIndex, slot, partIndex, look, guise);
        }

        ref readonly PartProgress progress = ref slot.Progress[partIndex];
        float age = slot.Seconds - progress.Begin;
        float share = look.Seconds is float length ? age / length : 0f;
        float rest = FindRestOfLook(slot, look);

        if (share >= 1f || rest <= 0f)
        {
            return false;
        }

        float opacity = Math.Clamp(progress.Number * look.Opacity.GetFactor(share), 0f, 1f);
        ArtStyle style = slot.Effect!.Style;

        if (look.Tint is ReadyTint tint)
        {
            float shown = EffectDrawer.FindShownMoment(slot, style) - progress.Begin;
            slot.Figure?.Add(tint.Create(shown, rest, opacity * slot.TotalStrength, FindChance(slot, partIndex), style));
        }
        else
        {
            slot.Figure?.Add(look, StyleSteps.Up(opacity * rest, style.ColorSteps));
        }

        return true;
    }

    /// <summary>Shows the figure in another way in this step. Returns whether that goes on.</summary>
    private bool StepGuise(int slotIndex, PlayingSlot slot, int partIndex, ReadyLook look, ReadyGuise guise)
    {
        ref PartProgress progress = ref slot.Progress[partIndex];
        ArtStyle style = slot.Effect!.Style;
        float age = slot.Seconds - progress.Begin;
        float share = look.Seconds is float length ? age / length : 0f;

        // What dissolves goes on when the game ends the effect, because a half figure cannot stay.
        float rest = guise.Form == GuiseForm.Dissolved && look.Seconds is not null ? 1f : FindRestOfLook(slot, look);

        if (share >= 1f || rest <= 0f)
        {
            if (progress.Made == 0 && share >= 1f)
            {
                progress.Made = 1;
                EndGuise(slot.Figure, guise);
            }

            return false;
        }

        if (slot.Figure is not FigureLook figure)
        {
            return true;
        }

        float shownAge = MathF.Max(EffectDrawer.FindShownMoment(slot, style) - progress.Begin, 0f);
        float shownShare = look.Seconds is float whole ? shownAge / whole : 0f;
        float calm = IsCalm && guise.Form == GuiseForm.BrokenSignal ? CalmShare : 1f;
        float opacity = progress.Number * look.Opacity.GetFactor(shownShare) * slot.TotalStrength * calm;
        Guise shown = guise.Create(shownShare, shownAge, rest, opacity, FindChance(slot, partIndex), style);

        if (guise.StartsAtHit)
        {
            shown = shown with { Point = state.ToPicture(slot.FindLastHit() ?? slot.Place) };
        }

        if (guise.Form == GuiseForm.Dissolved && guise.FindLastShare() > 0f)
        {
            figure.Appear();
        }

        Lamp? lamp = guise.Form == GuiseForm.InLight ? drawer.FindLamp(slotIndex, blend: 1f) : null;
        Vector3 lampBefore = lamp is null ? Vector3.Zero : drawer.FindLamp(slotIndex, blend: 0f)!.Value.Position;
        figure.Add(shown, lamp, lampBefore);
        return true;
    }

    /// <summary>What dissolved or was scanned stays away, and what appeared stays there.</summary>
    private static void EndGuise(FigureLook? figure, ReadyGuise guise)
    {
        if (guise.Form == GuiseForm.Scanned || (guise.Form == GuiseForm.Dissolved && guise.FindLastShare() <= 0f))
        {
            figure?.Hide();
        }
        else if (guise.Form == GuiseForm.Dissolved)
        {
            figure?.Appear();
        }
    }

    /// <summary>Gives how much is left of a change to a figure while the effect ends. One with an end of its own stops at once.</summary>
    private static float FindRestOfLook(PlayingSlot slot, ReadyLook look)
    {
        if (slot.EndedAt is not float ended)
        {
            return 1f;
        }

        return look.Seconds is null ? 1f - ((slot.Seconds - ended) / EffectState.SecondsToGoOut) : 0f;
    }

    /// <summary>Gives a number from 0 to 1 that makes one part of one effect look different from others.</summary>
    internal static float FindChance(PlayingSlot slot, int partIndex)
    {
        float number = (slot.Chance * 0.618034f) + (partIndex * 0.37f);
        return number - MathF.Floor(number);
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

        // A swing covers a part of the weapon, which does not depend on how large the effect is.
        width = ribbon.IsSwing ? width / slot.TotalSize : width;
        Vector3 handle = ribbon.IsSwing ? slot.Handle ?? place : place;
        return state.Trails.Begin(slotIndex, ribbon, width, opacity, place, handle, slot.Seconds);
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

            WishForMoment(slot, partIndex, wish with { Seconds = seconds });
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

    /// <summary>Asks for a freeze, a zoom and a moment in black and white.</summary>
    /// <param name="slot">The effect.</param>
    /// <param name="partIndex">The place of the part.</param>
    /// <param name="wish">A wish that has the place and the seconds already.</param>
    private void WishForMoment(PlayingSlot slot, int partIndex, in EffectWish wish)
    {
        ReadyPart part = slot.Effect!.Parts[partIndex];
        RandomNumbers random = slot.Progress[partIndex].MoreRandom;
        float freeze = part.Freeze.Choose(random);
        float zoom = part.Zoom.Choose(random) * slot.TotalStrength;
        float blackAndWhite = MathF.Min(part.BlackAndWhite.Choose(random) * slot.TotalStrength, 1f);

        // Calm effects are softer to feel too.
        float calm = IsCalm ? CalmShare : 1f;
        float slow = MathF.Min(part.VibrateSlow.Choose(random) * slot.TotalStrength * calm, 1f);
        float quick = MathF.Min(part.VibrateQuick.Choose(random) * slot.TotalStrength * calm, 1f);

        if (slow > 0f || quick > 0f)
        {
            AddWish(wish with { Kind = EffectWishKind.Vibrate, Strength = slow, QuickStrength = quick });
        }

        // A freeze changes how the game goes on, so a setting that only changes the picture must not change it.
        if (freeze > 0f)
        {
            AddWish(wish with { Kind = EffectWishKind.Freeze, Seconds = freeze });
        }

        if (IsCalm)
        {
            return;
        }

        if (zoom > 0f)
        {
            AddWish(wish with { Kind = EffectWishKind.Zoom, Strength = zoom, Place = state.ToPicture(wish.Place) });
        }

        if (blackAndWhite > 0f && flashes.TryBegin(part.FlashMoments))
        {
            bool isSwapped = ((FeelPart)part.Part).IsSwapped ?? false;
            AddWish(wish with { Kind = EffectWishKind.BlackAndWhite, Strength = blackAndWhite, IsSwapped = isSwapped });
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

        if (part.Breaks is BreakMaterial material)
        {
            if (progress.Made == 0)
            {
                progress.Made = 1;
                BreakFigure(slotIndex, slot, partIndex, part, material, (int)MathF.Round(progress.Number * slot.TotalStrength), burstPlace: null);
            }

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

    /// <summary>Lets the figure of an effect fall into its own pieces. Each of them then flies like everything else.</summary>
    private void BreakFigure(
        int slotIndex, PlayingSlot slot, int partIndex, ReadyFlying part, BreakMaterial material, int mostPieces, Vector3? burstPlace)
    {
        if (slot.Figure is not FigureLook figure)
        {
            return;
        }

        ReadyPart ready = slot.Effect!.Parts[partIndex];
        Vector3 hit = burstPlace ?? slot.FindLastHit() ?? slot.GetPlace(ready, blend: 1f);
        PaintingLook look = EffectDrawer.GetPaintingLook(slot.Effect.Style);
        Vector3 place = state.ToPicture(slot.Place);
        int count = figure.Break(material, place, state.ToPicture(hit), mostPieces, FindChance(slot, partIndex), part.Color, look);

        for (int piece = 0; piece < count; piece++)
        {
            AddOwnPiece(slotIndex, slot, partIndex, part, figure, piece, state.ToPicture(hit));
        }
    }

    private void AddOwnPiece(
        int slotIndex, PlayingSlot slot, int partIndex, ReadyFlying part, FigureLook figure, int piece, Vector3 hit)
    {
        const float Scatter = 0.35f;
        const float FastestNearHit = 1.35f;
        const float SlowerForHeight = 0.7f;

        RandomNumbers random = slot.Progress[partIndex].MoreRandom;
        (Vector3 start, float reach) = figure.FindPiece(piece);

        // What is near the hit flies faster. Nothing flies all in one plane or in one line.
        Vector3 fromHit = start - hit;
        float distance = fromHit.Length();
        Vector3 away = (distance > 0f ? fromHit / distance : Vector3.Zero) + (FindDirectionInSpace(random) * Scatter);
        away *= FastestNearHit - (SlowerForHeight * MathF.Min(distance / figure.Height, 1f));
        EffectThing thing = CreateThing(slotIndex, slot, partIndex, part, burstPlace: null, away);

        // Seen from above, a figure stands on the ground, but its pieces are known only in the picture.
        Vector3 place = View == ParticleView.FromAbove ? slot.Place + (start - (figure.Center ?? start)) : start;
        thing.Particle = thing.Particle with
        {
            Position = place,
            PreviousPosition = place,
            Turn = 0f,
            Ground = thing.Particle.Ground is float ground ? MathF.Min(ground + reach, place.Y) : null,
        };
        thing.Shown = thing.Particle;
        thing.Size /= slot.TotalSize;
        thing.Start = place;
        thing.OwnPiece = piece;
        thing.BreakNumber = figure.BreakNumber;
        figure.MovePiece(piece, drawer.DescribePiece(thing));
        AddThing(thing);
    }

    private void AddThing(int slotIndex, PlayingSlot slot, int partIndex, ReadyFlying part, Vector3? burstPlace)
    {
        AddThing(CreateThing(slotIndex, slot, partIndex, part, burstPlace, away: null));
    }

    private void AddThing(in EffectThing thing)
    {
        if (!state.Things.TryAdd(thing) && thing.Trail >= 0)
        {
            state.Trails.Trails[thing.Trail].Free();
        }
    }

    /// <param name="slotIndex">The place of the effect.</param>
    /// <param name="slot">The effect.</param>
    /// <param name="partIndex">The place of the part.</param>
    /// <param name="part">The part.</param>
    /// <param name="burstPlace">Where something burst, or null for the place of the effect.</param>
    /// <param name="away">Where it flies when it flies outward, or null for any direction. Its length is a factor for the speed.</param>
    private EffectThing CreateThing(int slotIndex, PlayingSlot slot, int partIndex, ReadyFlying part, Vector3? burstPlace, Vector3? away)
    {
        RandomNumbers random = slot.Progress[partIndex].Random;
        ReadyPart ready = slot.Effect!.Parts[partIndex];
        float size = slot.TotalSize;

        // Every number is chosen each time, so that a change of one value does not change the others.
        Vector3 aside = FindDirection(random) * (part.Spread.Choose(random) * float.Lerp(part.Hollow, 1f, random.NextFloat()) * size);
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
        float effectHeight = movesAlong ? 0f : slot.GetOrigin(ready.IsAtEnd, blend: 1f).Y;
        RandomNumbers moreRandom = slot.Progress[partIndex].MoreRandom;
        velocity += (away ?? FindDirectionInSpace(moreRandom)) * (part.OutwardSpeed.Choose(moreRandom) * size);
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
            OwnPiece = -1,
        };

        if (part.Ribbon is ReadyRibbon ribbon)
        {
            thing.Trail = BeginRibbon(slotIndex, slot, ribbon, moreRandom, origin + aside + (movesAlong ? slot.Place : Vector3.Zero));
        }

        return thing;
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

        // Only a part that has it takes numbers from the chance, so that all others fly as before.
        float widening = (part.CircleWidening?.Choose(random) ?? 0f) * size;

        return new ParticleHabits
        {
            CircleWidening = widening,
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
