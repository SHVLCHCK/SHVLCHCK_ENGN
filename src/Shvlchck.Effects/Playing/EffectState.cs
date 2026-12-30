// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Particles;

namespace Shvlchck.Effects;

/// <summary>Everything that plays at the moment, for the <see cref="EffectPlayer"/> that moves it and the <see cref="EffectDrawer"/>.</summary>
internal sealed class EffectState
{
    /// <summary>How long a lamp, a bend or a shape without an end takes to go out when the game ends its effect, in seconds.</summary>
    public const float SecondsToGoOut = 0.3f;

    /// <summary>So many lamps, shapes and other parts can begin at once where something bursts.</summary>
    private const int MostMoments = 256;

    public EffectState(ParticleView view, int mostThings, int mostEffects, int mostMarks)
    {
        View = view;
        Slots = [.. Enumerable.Range(0, mostEffects).Select(_ => new PlayingSlot())];
        Marks = new MarkStore(mostMarks);
        Trails = new RibbonTrails(mostThings, mostEffects);
        Things = new ThingStore(mostThings, mostEffects, Trails);
    }

    public ParticleView View { get; }

    public PlayingSlot[] Slots { get; }

    public ThingStore Things { get; }

    public MomentStore Moments { get; } = new(MostMoments);

    public RibbonTrails Trails { get; }

    public WordStore Words { get; } = new();

    public MarkStore Marks { get; }

    public bool IsCalm { get; set; }

    public float CalmShare { get; set; } = 0.2f;

    /// <summary>Whether a lamp, a bend or a shape of an effect itself is there now.</summary>
    public bool IsShown(int slotIndex, int partIndex)
    {
        PlayingSlot slot = Slots[slotIndex];
        return slot.Progress[partIndex].HasBegun && !slot.Effect!.Parts[partIndex].IsOff && slot.Seconds < slot.GetEnd(partIndex, SecondsToGoOut);
    }

    /// <summary>Gives the beginning of a part at the place of its effect.</summary>
    public EffectMoment GetOwnMoment(int slotIndex, int partIndex)
    {
        ref readonly PartProgress progress = ref Slots[slotIndex].Progress[partIndex];
        return new EffectMoment
        {
            Slot = slotIndex,
            Part = partIndex,
            Begin = progress.Begin,
            HasBegun = progress.HasBegun,
            Number = progress.Number,
            OtherNumber = progress.OtherNumber,
            Turned = progress.Turned,
            TurnSpeed = progress.TurnSpeed,
            IsHeldBack = progress.IsHeldBack,
        };
    }

    /// <summary>Gives where something that began once is now.</summary>
    public Vector3 GetPlace(in EffectMoment moment, float blend)
    {
        PlayingSlot slot = Slots[moment.Slot];
        ReadyPart part = slot.Effect!.Parts[moment.Part];
        return moment.Place is Vector3 place ? place + slot.GetOffset(part) : slot.GetPlace(part, blend);
    }

    /// <summary>Gives how much is seen of something that may flash: less while effects are calm, and nothing when it is one too many.</summary>
    public float GetFlashShare(in EffectMoment moment)
    {
        bool flashes = Slots[moment.Slot].Effect!.Parts[moment.Part].FlashMoments.Length > 0;
        return moment.IsHeldBack ? 0f : flashes && IsCalm ? CalmShare : 1f;
    }

    /// <summary>Turns a place of the world into where it is in the picture.</summary>
    public Vector3 ToPicture(Vector3 place)
    {
        return View == ParticleView.FromAbove ? new Vector3(place.X, place.Z + place.Y, 0f) : place;
    }
}
