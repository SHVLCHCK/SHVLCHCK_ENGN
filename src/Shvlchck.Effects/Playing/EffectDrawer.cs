// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Effects;

/// <summary>Draws what an <see cref="EffectPlayer"/> plays.</summary>
/// <remarks>
/// In a flat world, what is drawn later covers what was drawn before: first what lies on the ground, then puffs, pieces, bands and shapes, and
/// small particles last. In a world with depth, the distance decides instead.
/// </remarks>
internal sealed class EffectDrawer(EffectState state, GraphicsDevice graphics)
{
    /// <summary>How much of what is behind a fire or a flash it covers. Real light covers nothing, but then nobody sees it by day.</summary>
    private const float LightCover = 0.45f;

    /// <summary>The same for painted patterns and beams. Their lines are thin, so they need more of it to be seen in front of something bright.</summary>
    private const float PatternCover = 0.75f;

    /// <summary>The same for the fire in puffs, which is dense.</summary>
    private const float FireCover = 0.85f;

    /// <summary>What lies on the ground is drawn a little above it, or the ground would cover half of it.</summary>
    private const float HeightAboveGround = 0.02f;

    private static readonly Lamp UsualLamp = new(1f);

    private readonly Dictionary<ArtStyle, StyleLooks> looks = [];
    private readonly RibbonDrawer ribbonDrawer = new();
    private readonly BeamWays beamWays = new();
    private readonly WordDrawer wordDrawer = new(state);
    private readonly Func<Vector3, Vector3> toPicture = state.ToPicture;

    /// <summary>Makes the pictures for a style, unless they are there already.</summary>
    /// <param name="effect">The effect that needs them.</param>
    public void Prepare(Effect effect)
    {
        StyleLooks found = GetLooks(effect.Style);

        foreach (ReadyPart part in effect.Parts)
        {
            if (part.Flying is { Piece: not null, Breaks: null })
            {
                found.Pieces ??= new PieceLooks(graphics, effect.Style);
            }
        }
    }

    public void Draw(Frame frame, Font? wordFont, float blend, int layer)
    {
        DrawMarks(frame, layer);
        DrawMoments(frame, blend, layer, MomentKind.LampOrBend);
        DrawMoments(frame, blend, layer, MomentKind.OnGround);
        float mostShine = FindMostShine(frame);
        DrawPuffs(frame, blend, mostShine, layer);
        DrawPieces(frame, blend, mostShine, layer);
        DrawRibbons(frame, blend, mostShine, layer);
        DrawMoments(frame, blend, layer, MomentKind.Shape);

        foreach (ref readonly EffectThing thing in state.Things.Things)
        {
            if (thing.Part.Picture is not null)
            {
                frame.Draw(CreateSprite(thing, blend, mostShine) with { Layer = layer });
            }
        }

        if (wordFont is not null)
        {
            wordDrawer.Draw(frame, wordFont, blend, layer);
        }
    }

    private void DrawMarks(Frame frame, int layer)
    {
        const float FadesFrom = 0.8f;
        const float SecondsToCool = 2f;
        const float UsualDepth = 1f / 3f;
        const float HeightOnFlatGround = 0.4f;
        bool isInSpace = state.View == ParticleView.Space;

        foreach (ref readonly EffectMark mark in state.Marks.Marks)
        {
            ReadyMark part = mark.Part;
            float rest = Math.Clamp((1f - (mark.Age / part.Seconds)) / (1f - FadesFrom), 0f, 1f) * (1f - (mark.SecondsOfGoing / MarkStore.SecondsToGo));
            float solid = StyleSteps.Up(mark.Opacity * rest, mark.Style.ColorSteps);
            float heat = MathF.Max(1f - (mark.Age / SecondsToCool), 0f);

            if (solid <= 0f || mark.Size <= 0f)
            {
                continue;
            }

            float height = isInSpace || part.IsOnWall ? 1f : HeightOnFlatGround;
            frame.Draw(new Painting(part.Pattern, new Vector2(mark.Size, mark.Size * height))
            {
                Position = state.ToPicture(mark.Place),

                // A circle on the ground of a flat world is an oval, which cannot turn.
                Rotation = height == 1f ? mark.Turned : 0f,
                SurfaceDirection = mark.Direction,
                SurfaceReach = isInSpace ? part.Depth ?? (mark.Size * UsualDepth) : 0f,
                Color = part.Color with { Alpha = part.Color.Alpha * solid },
                HotColor = part.HotColor,
                GlowColor = part.GlowColor,
                Heat = part.Heat * heat * heat,
                Detail = part.Detail,
                Chance = mark.Chance,
                IsLit = isInSpace,
                Look = GetPaintingLook(mark.Style) with { Outline = 0f },
                Layer = layer,
            });
        }
    }

    /// <summary>Adds up the areas of everything that is drawn, in square units of the world.</summary>
    public float MeasurePaintedArea()
    {
        float area = 0f;

        foreach (ref readonly EffectThing thing in state.Things.Things)
        {
            if (thing.OwnPiece >= 0)
            {
                continue;
            }

            float size = thing.Part.Picture is null ? FindSize(thing) : CreateSprite(thing, blend: 1f, mostShine: 1f).Size!.Value.X;
            area += size * size * (thing.Part.Puff?.HeightForWidth ?? 1f);
        }

        for (int slot = 0; slot < state.Slots.Length; slot++)
        {
            for (int part = 0; part < (state.Slots[slot].Effect?.Parts.Length ?? 0); part++)
            {
                if (state.IsShown(slot, part))
                {
                    area += MeasureArea(state.GetOwnMoment(slot, part));
                }
            }
        }

        foreach (ref readonly EffectMoment moment in state.Moments.Moments)
        {
            area += moment.HasBegun ? MeasureArea(moment) : 0f;
        }

        return area;
    }

    private float MeasureArea(in EffectMoment moment)
    {
        PlayingSlot slot = state.Slots[moment.Slot];
        ReadyPart part = slot.Effect!.Parts[moment.Part];

        (ReadyAmount Size, float? Seconds, float HeightForWidth)? found = part switch
        {
            { Bend: ReadyBend bend } => (bend.Size, bend.Seconds, bend.HeightForWidth),
            { Shape: ReadyShape shape } => (shape.Size, shape.Seconds, FindHeightForWidth(shape)),
            _ => null,
        };

        if (part.Beam is ReadyBeam beam)
        {
            float length = Vector3.Distance(state.GetPlace(moment, blend: 1f), slot.GetBeamEnd(blend: 1f));
            return moment.OtherNumber * beam.Width.GetFactor(FindShare(moment, beam.Seconds, slot.Seconds)) * slot.TotalSize * length;
        }

        if (found is not (ReadyAmount size, _, _) values)
        {
            return 0f;
        }

        float width = moment.OtherNumber * size.GetFactor(FindShare(moment, values.Seconds, slot.Seconds)) * slot.TotalSize;
        return width * width * values.HeightForWidth;
    }

    /// <summary>Draws everything of one kind that began once, first of the effects themselves and then where something burst.</summary>
    private void DrawMoments(Frame frame, float blend, int layer, MomentKind kind)
    {
        for (int slot = 0; slot < state.Slots.Length; slot++)
        {
            for (int part = 0; part < (state.Slots[slot].Effect?.Parts.Length ?? 0); part++)
            {
                if (FindKind(state.Slots[slot].Effect!.Parts[part]) == kind && state.IsShown(slot, part))
                {
                    DrawMoment(frame, state.GetOwnMoment(slot, part), blend, layer);
                }
            }
        }

        foreach (ref readonly EffectMoment moment in state.Moments.Moments)
        {
            if (moment.HasBegun && FindKind(state.Slots[moment.Slot].Effect!.Parts[moment.Part]) == kind)
            {
                DrawMoment(frame, moment, blend, layer);
            }
        }
    }

    private static MomentKind FindKind(ReadyPart part)
    {
        return part switch
        {
            { Lamp: not null } or { Bend: not null } => MomentKind.LampOrBend,
            { Shape.LiesOnGround: true } => MomentKind.OnGround,
            { Shape: not null } or { Beam: not null } => MomentKind.Shape,
            _ => MomentKind.Nothing,
        };
    }

    private void DrawMoment(Frame frame, in EffectMoment moment, float blend, int layer)
    {
        ReadyPart part = state.Slots[moment.Slot].Effect!.Parts[moment.Part];

        if (part.Lamp is ReadyLamp lamp)
        {
            DrawLamp(frame, moment, lamp, blend, layer);
        }
        else if (part.Bend is ReadyBend bend)
        {
            DrawBend(frame, moment, bend, blend, layer);
        }
        else if (part.Shape is { Painted: ReadyPainted painted } patterned)
        {
            DrawPainted(frame, moment, patterned, painted, blend, layer);
        }
        else if (part.Shape is ReadyShape shape)
        {
            DrawShape(frame, moment, shape, blend, layer);
        }
        else if (part.Beam is ReadyBeam beam)
        {
            DrawBeam(frame, moment, beam, blend, layer);
        }
    }

    /// <summary>Gives how much of the time of a part is over at a moment. It stays 0 for a part without an end.</summary>
    private static float FindShare(in EffectMoment moment, float? partSeconds, float now)
    {
        return partSeconds is float length ? Math.Clamp((now - moment.Begin) / length, 0f, 1f) : 0f;
    }

    /// <summary>Gives how much is left of a part without an end while it goes out, from 1 to 0.</summary>
    private static float FindRest(PlayingSlot slot, float? partSeconds)
    {
        return partSeconds is null && slot.EndedAt is float ended
            ? Math.Clamp(1f - ((slot.Seconds - ended) / EffectState.SecondsToGoOut), 0f, 1f)
            : 1f;
    }

    private void DrawBend(Frame frame, in EffectMoment moment, ReadyBend bend, float blend, int layer)
    {
        PlayingSlot slot = state.Slots[moment.Slot];
        ArtStyle style = slot.Effect!.Style;
        float now = FindShownMoment(slot, style);
        float share = FindShare(moment, bend.Seconds, now);
        float strength = moment.Number * bend.Strength.GetFactor(share) * slot.TotalStrength * slot.TotalSize;
        float width = moment.OtherNumber * bend.Size.GetFactor(share) * slot.TotalSize;

        frame.Draw(new Bend(bend.Shape, new Vector2(width, width * bend.HeightForWidth))
        {
            Position = state.ToPicture(state.GetPlace(moment, blend)),
            Strength = strength * FindRest(slot, bend.Seconds),
            RingWidth = bend.RingWidth,
            WaveLength = bend.WaveLength * slot.TotalSize,
            Seconds = now - moment.Begin,
            PixelSize = style.Edges == StyleEdges.Pixels ? 1f / GetPixelsPerUnit(style) : 0f,
            Layer = layer,
        });
    }

    /// <summary>Gives the moment that is seen, which stands still for a while in a style with few pictures in a second.</summary>
    internal static float FindShownMoment(PlayingSlot slot, ArtStyle style)
    {
        if (style.PicturesPerSecond is not float pictures)
        {
            return slot.Seconds;
        }

        // The seconds of the effect go by faster in a faster one, but its pictures do not.
        float secondsPerPicture = slot.TotalSpeed / pictures;
        return MathF.Floor(slot.Seconds / secondsPerPicture) * secondsPerPicture;
    }

    private void DrawShape(Frame frame, in EffectMoment moment, ReadyShape shape, float blend, int layer)
    {
        PlayingSlot slot = state.Slots[moment.Slot];
        ArtStyle style = slot.Effect!.Style;
        float now = FindShownMoment(slot, style);
        float share = FindShare(moment, shape.Seconds, now);
        float solid = Math.Clamp(moment.Number * shape.Opacity.GetFactor(share) * slot.TotalStrength, 0f, 1f)
            * FindRest(slot, shape.Seconds) * state.GetFlashShare(moment);
        float width = moment.OtherNumber * shape.Size.GetFactor(share) * slot.TotalSize;

        if (solid <= 0f || width <= 0f)
        {
            return;
        }

        bool isInSpace = state.View == ParticleView.Space;
        float turnedToDirection = shape.HasDirection ? FindTurn(slot.Direction, shape.LiesOnGround) : 0f;
        Vector3 place = state.GetPlace(moment, blend);

        // A strip begins at the place, and the middle of what is painted is half of its length away.
        place += shape.Pattern == PaintingPattern.Strip ? slot.Direction * (width / 2f) : Vector3.Zero;
        place = state.ToPicture(place);
        place.Y += shape.LiesOnGround && isInSpace ? HeightAboveGround : 0f;

        frame.Draw(new Painting(shape.Pattern, new Vector2(width, width * FindHeightForWidth(shape)))
        {
            Position = place,
            Rotation = turnedToDirection + moment.Turned + (moment.TurnSpeed * (now - moment.Begin)),
            Facing = isInSpace ? SpriteFacing.Camera : SpriteFacing.Front,
            LiesOnGround = shape.LiesOnGround && isInSpace,
            Color = shape.Color with { Alpha = shape.Color.Alpha * StyleSteps.Up(solid, style.ColorSteps) },
            HotColor = shape.HotColor,
            Heat = MathF.Min(shape.Shine, 1f),
            Brightness = Math.Clamp(shape.Shine, 1f, FindMostShine(frame)),
            Halo = shape.Halo * solid,
            LightCover = shape.IsSolid ? 1f : LightCover,
            Wear = Math.Clamp(shape.Wear.From * shape.Wear.GetFactor(share), 0f, 1f),
            Detail = shape.IsArea ? Math.Clamp(shape.Full.To * shape.Full.GetFactor(share), 0f, 1f) : shape.Detail,
            Opening = shape.Opening,
            Chance = EffectPlayer.FindChance(slot, moment.Part),
            Softness = isInSpace && !shape.LiesOnGround ? FindSoftness(style, width / 4f) : 0f,
            Look = GetPaintingLook(style),
            Layer = layer,
        });
    }

    private void DrawPainted(Frame frame, in EffectMoment moment, ReadyShape shape, ReadyPainted painted, float blend, int layer)
    {
        PlayingSlot slot = state.Slots[moment.Slot];
        ArtStyle style = slot.Effect!.Style;
        float now = FindShownMoment(slot, style);
        float share = FindShare(moment, shape.Seconds, now);
        float rest = FindRest(slot, shape.Seconds);
        float solid = Math.Clamp(moment.Number * shape.Opacity.GetFactor(share) * slot.TotalStrength, 0f, 1f) * (painted.GrowSeconds is null ? rest : 1f);
        float width = moment.OtherNumber * shape.Size.GetFactor(share) * slot.TotalSize;
        MixedPattern pattern = painted.Create(moment.TurnSpeed, share, now - moment.Begin, rest);

        if (solid <= 0f || width <= 0f || pattern.Grown <= 0f)
        {
            return;
        }

        bool isInSpace = state.View == ParticleView.Space;
        float height = FindHeightForWidth(shape);
        Vector3 place = state.ToPicture(state.GetPlace(moment, blend));
        place.Y += shape.LiesOnGround && isInSpace ? HeightAboveGround : 0f;
        PatternPainting painting = new(pattern, new Vector2(width, width * height))
        {
            Position = place,

            // A circle on the ground of a flat world is an oval, which cannot turn. Its pattern can.
            Rotation = shape.LiesOnGround && !isInSpace ? 0f : moment.Turned,
            Facing = isInSpace ? SpriteFacing.Camera : SpriteFacing.Front,
            LiesOnGround = shape.LiesOnGround && isInSpace,
            WallDirection = painted.IsOnWall ? slot.Direction : null,
            IsBall = painted.IsOnBall,
            Color = shape.Color with { Alpha = shape.Color.Alpha * StyleSteps.Up(solid, style.ColorSteps) },
            HotColor = shape.HotColor,
            Heat = MathF.Min(shape.Shine, 1f),
            Brightness = Math.Clamp(shape.Shine, 1f, FindMostShine(frame)),
            Halo = shape.Halo * solid,
            LightCover = float.Lerp(PatternCover, 1f, pattern.Fill),
            Seconds = now - moment.Begin,
            Chance = EffectPlayer.FindChance(slot, moment.Part),
            GroundGlow = painted.GroundGlow * slot.TotalSize,
            GroundHeight = !isInSpace && painted.GroundBelow is float below ? place.Y - (below * slot.TotalSize) : null,
            Look = GetPaintingLook(style) with { Outline = 0f },
            Layer = layer,
        };
        frame.Draw(painting with { Hits = FindHits(slot, painting, now) });
    }

    private PatternHits FindHits(PlayingSlot slot, in PatternPainting painting, float now)
    {
        const float SecondsOfRipple = 0.7f;
        PatternHits found = default;

        foreach ((Vector3 way, float hitAt) in slot.Hits)
        {
            float age = (now - hitAt) / SecondsOfRipple;

            // The way is from the place of the effect, so that the ripple stays on a shield that moves.
            if (age is >= 0f and < 1f)
            {
                Vector3 place = state.ToPicture(slot.Place + way);
                found.Add(painting.FindHitPlace(place, state.View != ParticleView.Space), age, painting.IsBall);
            }
        }

        return found;
    }

    private void DrawBeam(Frame frame, in EffectMoment moment, ReadyBeam beam, float blend, int layer)
    {
        PlayingSlot slot = state.Slots[moment.Slot];
        ArtStyle style = slot.Effect!.Style;
        float now = FindShownMoment(slot, style);
        float share = FindShare(moment, beam.Seconds, now);
        float flicker = state.IsCalm ? 1f : beam.Flicker.GetBrightness(now, slot.Chance + moment.Part);
        float strength = Math.Clamp(moment.Number * beam.Opacity.GetFactor(share) * slot.TotalStrength, 0f, 1f)
            * FindRest(slot, beam.Seconds) * flicker * FindShareOfFlash(moment);
        float width = moment.OtherNumber * beam.Width.GetFactor(share) * slot.TotalSize;

        if (strength <= 0f || width <= 0f)
        {
            return;
        }

        const int NumbersOfEffect = 100003;
        const int NumbersOfPart = 40009;
        float solid = StyleSteps.Up(strength, style.ColorSteps);
        BeamMoment shown = new(
            now - moment.Begin,
            width,
            beam.Color with { Alpha = beam.Color.Alpha * solid },
            unchecked((slot.Chance * NumbersOfEffect) + (moment.Part * NumbersOfPart)),
            IsFlat: state.View != ParticleView.Space,
            state.IsCalm);
        Vector3 start = state.ToPicture(state.GetPlace(moment, blend));
        FindBeamWays(slot, beam, shown, start, blend);

        PatternPainting painting = new(beam.CreatePattern(width), Vector2.One)
        {
            HotColor = beam.HotColor with { Alpha = beam.HotColor.Alpha * solid },
            Heat = MathF.Min(beam.Shine, 1f),
            Brightness = Math.Clamp(beam.Shine, 1f, FindMostShine(frame)),
            Halo = beam.Halo * solid,
            LightCover = PatternCover,
            Seconds = shown.Age,
            Chance = EffectPlayer.FindChance(slot, moment.Part),
            Look = GetPaintingLook(style) with { Outline = 0f },
            Layer = layer,
        };

        for (int band = 0; band < beamWays.Count; band++)
        {
            frame.Draw(painting, beamWays.GetBand(band));
        }

        DrawEndOfBeam(frame, beam, start, beam.StartGlow * slot.TotalSize, solid, style, layer);

        foreach ((Vector3 end, float endShare) in beamWays.Ends)
        {
            DrawEndOfBeam(frame, beam, end, beam.EndGlow * slot.TotalSize, solid * endShare, style, layer);
        }
    }

    private void FindBeamWays(PlayingSlot slot, ReadyBeam beam, in BeamMoment shown, Vector3 start, float blend)
    {
        beamWays.Begin();
        Vector3 from = start;

        for (int jump = 0; jump < slot.ReachedCount; jump++)
        {
            Vector3 to = state.ToPicture(slot.GetReached(jump, blend));
            beamWays.Add(beam, shown, from, to, jump);
            from = to;
        }

        if (slot.ReachedCount == 0)
        {
            beamWays.Add(beam, shown, start, state.ToPicture(slot.GetBeamEnd(blend)), jump: 0);
        }
    }

    /// <summary>A line of light is important in a game. So one that would be one flash too many is only weaker, and is not gone.</summary>
    private float FindShareOfFlash(in EffectMoment moment)
    {
        const float LeastShare = 0.5f;
        return MathF.Max(state.GetFlashShare(moment), LeastShare);
    }

    private void DrawEndOfBeam(Frame frame, ReadyBeam beam, Vector3 place, float size, float solid, ArtStyle style, int layer)
    {
        if (size <= 0f || solid <= 0f)
        {
            return;
        }

        bool isInSpace = state.View == ParticleView.Space;
        frame.Draw(new Painting(PaintingPattern.Glow, new Vector2(size))
        {
            Position = place,
            Facing = isInSpace ? SpriteFacing.Camera : SpriteFacing.Front,
            Color = beam.Color with { Alpha = beam.Color.Alpha * solid },
            HotColor = beam.HotColor,
            Heat = MathF.Min(beam.Shine, 1f),
            Brightness = Math.Clamp(beam.Shine, 1f, FindMostShine(frame)),
            Halo = beam.Halo * solid,
            LightCover = PatternCover,
            Softness = isInSpace ? FindSoftness(style, size / 4f) : 0f,
            Look = GetPaintingLook(style) with { Outline = 0f },
            Layer = layer,
        });
    }

    /// <summary>Gives how far something on the ground, or toward the viewer, is turned to point in a direction.</summary>
    private float FindTurn(Vector3 direction, bool liesOnGround)
    {
        Vector3 seen = state.ToPicture(direction);
        return state.View == ParticleView.Space && liesOnGround ? MathF.Atan2(-direction.Z, direction.X) : MathF.Atan2(seen.Y, seen.X);
    }

    /// <summary>A circle on the ground of a flat world is seen from the side.</summary>
    private float FindHeightForWidth(ReadyShape shape)
    {
        const float HeightOnFlatGround = 0.4f;
        return shape.HeightForWidth ?? (shape.LiesOnGround && state.View != ParticleView.Space ? HeightOnFlatGround : 1f);
    }

    private static float FindSoftness(ArtStyle style, float softness)
    {
        return style.Edges == StyleEdges.Soft ? softness : 0f;
    }

    internal static PaintingLook GetPaintingLook(ArtStyle style)
    {
        return new PaintingLook(
            style.ColorSteps ?? 0,
            HasHardEdges: style.Edges != StyleEdges.Soft,
            style.Edges == StyleEdges.Hard ? style.Outline ?? 0f : 0f,
            style.Edges == StyleEdges.Pixels ? 1f / GetPixelsPerUnit(style) : 0f);
    }

    /// <summary>Gives how bright something can be by itself. Without bright light, nothing is brighter than white.</summary>
    private static float FindMostShine(Frame frame)
    {
        return frame.HasBrightLight ? float.PositiveInfinity : 1f;
    }

    /// <summary>A lamp for a world with depth needs a camera that shows one, and the other way round.</summary>
    private bool CanLampsShine(Frame frame)
    {
        return frame.CanShowLamps && frame.IsInSpace == (state.View == ParticleView.Space);
    }

    /// <summary>
    /// Light in a flat world has no distance and no shadows, so a blast that lights a street in 3D would turn everything white. What is more
    /// than usual counts only a little there.
    /// </summary>
    /// <param name="number">How strong a lamp is, or how far it reaches.</param>
    /// <param name="usual">Up to here, everything counts.</param>
    /// <param name="share">How much of the rest counts.</param>
    /// <returns>The factor for the number.</returns>
    private float SoftenForFlatWorld(float number, float usual, float share)
    {
        return state.View == ParticleView.Space || number <= usual ? 1f : (usual + ((number - usual) * share)) / number;
    }

    private void DrawLamp(Frame frame, in EffectMoment moment, ReadyLamp lamp, float blend, int layer)
    {
        PlayingSlot slot = state.Slots[moment.Slot];
        (float brightness, float reach) = MeasureLamp(moment, lamp);
        Vector3 place = state.ToPicture(state.GetPlace(moment, blend));

        if (CanLampsShine(frame) && reach > 0f && brightness > 0f)
        {
            frame.Draw(CreateLamp(moment, lamp, place, brightness, reach));
        }

        if (lamp.Spot > 0f && brightness > 0f)
        {
            float solid = MathF.Min(brightness, 1f);
            float shine = Math.Clamp(brightness, 1f, FindMostShine(frame));
            frame.Draw(CreatePicture(slot.Effect!.Style, ParticlePicture.Glow, place, lamp.Spot * slot.TotalSize) with
            {
                Tint = lamp.Color with { Alpha = solid },

                // A halo grows with the brightness, and bright light has glare for that. So the halo stays as it is without bright light.
                Glow = new Glow(shine, lamp.Halo * solid / shine),
                Layer = layer,
            });
        }
    }

    /// <summary>Gives how bright a lamp is at the moment, and how far it reaches.</summary>
    private (float Brightness, float Reach) MeasureLamp(in EffectMoment moment, ReadyLamp lamp)
    {
        PlayingSlot slot = state.Slots[moment.Slot];
        float share = FindShare(moment, lamp.Seconds, slot.Seconds);
        float flicker = state.IsCalm ? 1f : lamp.Flicker.GetBrightness(slot.Seconds, slot.Chance + moment.Part);
        float brightness = moment.Number * lamp.Strength.GetFactor(share) * slot.TotalStrength * FindRest(slot, lamp.Seconds) * flicker
            * state.GetFlashShare(moment);
        return (brightness, moment.OtherNumber * lamp.Reach.GetFactor(share) * slot.TotalSize);
    }

    private Lamp CreateLamp(in EffectMoment moment, ReadyLamp lamp, Vector3 place, float brightness, float reach)
    {
        PlayingSlot slot = state.Slots[moment.Slot];
        return new Lamp(reach * SoftenForFlatWorld(reach, usual: 8f, share: 0.3f))
        {
            Position = place,
            Color = lamp.Color,
            Strength = brightness * SoftenForFlatWorld(moment.Number * slot.TotalStrength, usual: 1.2f, share: 0.06f),
            HeightForWidth = lamp.HeightForWidth,
            Direction = state.View == ParticleView.Space && lamp.ConeDegrees is not null ? lamp.FindDirection(slot.Direction) : Vector3.Zero,
            ConeDegrees = lamp.ConeDegrees ?? UsualLamp.ConeDegrees,
            ConeSoftness = lamp.ConeSoftness,
        };
    }

    /// <summary>Gives the first lamp of an effect that shines at the moment, or null.</summary>
    public Lamp? FindLamp(int slotIndex, float blend)
    {
        ReadyPart[] parts = state.Slots[slotIndex].Effect!.Parts;

        for (int part = 0; part < parts.Length; part++)
        {
            if (parts[part].Lamp is not ReadyLamp lamp || !state.IsShown(slotIndex, part))
            {
                continue;
            }

            EffectMoment moment = state.GetOwnMoment(slotIndex, part);
            (float brightness, float reach) = MeasureLamp(moment, lamp);

            if (brightness > 0f && reach > 0f)
            {
                return CreateLamp(moment, lamp, state.ToPicture(state.GetPlace(moment, blend)), brightness, reach);
            }
        }

        return null;
    }

    /// <summary>Tells the figure that broke where one of its pieces is, and how it looks.</summary>
    public PiecePose DescribePiece(in EffectThing thing)
    {
        ref readonly Particle shown = ref GetShown(thing);
        Vector3 start = state.ToPicture(thing.Start);
        Vector3 before = HasFewPictures(thing) ? shown.Position : shown.PreviousPosition;
        return new PiecePose(
            state.ToPicture(shown.Position) - start,
            state.ToPicture(before) - start,
            FindTurn(thing),
            FindSize(thing),
            FindOpacity(thing, shown.Share, state.Slots[thing.Slot].Effect!.Style),
            thing.Chance);
    }

    private void DrawPuffs(Frame frame, float blend, float mostShine, int layer)
    {
        foreach (ref readonly EffectThing thing in state.Things.Things)
        {
            if (thing.Part.Puff is ReadyPuff puff)
            {
                frame.Draw(CreatePainting(thing, puff, blend, mostShine) with { Layer = layer });
            }
        }
    }

    private Painting CreatePainting(in EffectThing thing, ReadyPuff puff, float blend, float mostShine)
    {
        ArtStyle style = state.Slots[thing.Slot].Effect!.Style;
        ReadyFlying part = thing.Part;
        float share = GetShown(thing).Share;
        float size = FindSize(thing);
        float heat = Math.Clamp(puff.Heat.To * puff.Heat.GetFactor(share), 0f, 1f);
        Color color = FindColor(thing, share, style);

        return new Painting(PaintingPattern.Cloud, new Vector2(size, size * puff.HeightForWidth))
        {
            Position = FindPlace(thing, blend),
            Rotation = FindTurn(thing),
            Facing = state.View == ParticleView.Space ? SpriteFacing.Camera : SpriteFacing.Front,
            Color = color with { Alpha = color.Alpha * FindOpacity(thing, share, style) },
            GlowColor = puff.GlowColor,
            HotColor = puff.HotColor,
            Heat = heat,
            Brightness = Math.Clamp(part.Shine, 1f, mostShine),
            Halo = part.Halo * heat,
            LightCover = FireCover,
            Wear = Math.Clamp(puff.Wear.To * puff.Wear.GetFactor(share), 0f, 1f),
            Detail = puff.Ragged,
            Seconds = GetShown(thing).Age,
            Chance = thing.Chance,
            Softness = FindSoftness(style, puff.Softness ?? (size / 2f)),
            IsLit = part.IsLit && state.View == ParticleView.Space,
            Look = GetPaintingLook(style),
        };
    }

    private void DrawPieces(Frame frame, float blend, float mostShine, int layer)
    {
        foreach (ref readonly EffectThing thing in state.Things.Things)
        {
            // The figure draws its own pieces.
            if (thing.Part.Piece is not PieceForm form || form == PieceForm.Own)
            {
                continue;
            }

            ArtStyle style = state.Slots[thing.Slot].Effect!.Style;

            if (form == PieceForm.Crystal)
            {
                DrawCrystal(frame, thing, blend, mostShine, layer);
            }
            else if (state.View == ParticleView.Space && style.Edges != StyleEdges.Pixels)
            {
                DrawSolidPiece(frame, thing, form, blend, mostShine, layer);
            }
            else
            {
                frame.Draw(CreatePieceSprite(thing, form, blend, mostShine) with { Layer = layer });
            }
        }
    }

    private void DrawSolidPiece(Frame frame, in EffectThing thing, PieceForm form, float blend, float mostShine, int layer)
    {
        ArtStyle style = state.Slots[thing.Slot].Effect!.Style;
        float share = GetShown(thing).Share;
        Color color = FindColor(thing, share, style);
        float opacity = FindOpacity(thing, share, style);

        // Each one turns around an axis of its own.
        (float sine, float cosine) = MathF.SinCos(thing.Chance * MathF.Tau);
        Vector3 axis = Vector3.Normalize(new Vector3(cosine, 0.35f, sine));

        frame.Draw(GetLooks(style).Pieces!.GetMesh(form) with
        {
            Position = FindPlace(thing, blend),
            Rotation = Quaternion.CreateFromAxisAngle(axis, FindTurn(thing)),
            Scale = new Vector3(FindSize(thing)),
            Tint = color with { Alpha = color.Alpha * opacity },
            OwnLight = MathF.Min(thing.Part.Shine, mostShine),
            IsLit = thing.Part.IsLit,
            Layer = layer,
        });
    }

    /// <summary>Draws a crystal, which can stand on the ground and lean away from the middle of all of them.</summary>
    private void DrawCrystal(Frame frame, in EffectThing thing, float blend, float mostShine, int layer)
    {
        const float WidthForHeight = 0.36f;
        ArtStyle style = state.Slots[thing.Slot].Effect!.Style;
        bool isMesh = state.View == ParticleView.Space && style.Edges != StyleEdges.Pixels;
        float share = GetShown(thing).Share;
        float size = FindSize(thing);
        Color color = FindColor(thing, share, style);
        color = color with { Alpha = color.Alpha * FindOpacity(thing, share, style) };
        Vector3 place = FindPlace(thing, blend);
        Quaternion turned = FindTurnOfCrystal(thing);
        Vector3 up = Vector3.Transform(Vector3.UnitY, turned);
        Vector3 foot = thing.Part.GrowsFromGround ? place : place - (up * (size / 2f));

        if (size <= 0f)
        {
            return;
        }

        if (isMesh)
        {
            frame.Draw(GetLooks(style).Pieces!.GetMesh(PieceForm.Crystal) with
            {
                Position = foot,
                Rotation = turned,
                Scale = new Vector3(size),
                Tint = color,
                OwnLight = MathF.Min(thing.Part.Shine, mostShine),
                IsLit = thing.Part.IsLit,
                Layer = layer,
            });
            return;
        }

        MixedPattern facets = new(PatternForm.Crystals) { Mask = PatternMask.Crystal, Repeat = 1.3f, Fill = 0.75f };
        frame.Draw(new PatternPainting(facets, new Vector2(size * WidthForHeight * (0.8f + (0.5f * thing.Chance)), size))
        {
            Position = foot + (up * (size / 2f)),
            Rotation = MathF.Atan2(-up.X, up.Y),
            Facing = state.View == ParticleView.Space ? SpriteFacing.Upright : SpriteFacing.Front,
            Color = color,
            HotColor = Color.Blend(color, Color.White, 0.75f),
            Heat = MathF.Min(thing.Part.Shine, 1f),
            Brightness = Math.Clamp(thing.Part.Shine, 1f, mostShine),
            Halo = thing.Part.Halo * color.Alpha,
            LightCover = 1f,
            Chance = thing.Chance,
            Look = GetPaintingLook(style) with { Outline = 0f },
            Layer = layer,
        });
    }

    /// <summary>Gives how a crystal is turned: like other pieces while it flies, and nearly upright on the ground.</summary>
    private Quaternion FindTurnOfCrystal(in EffectThing thing)
    {
        const float LeanForDistance = 0.45f;
        const float MostLean = 0.6f;
        const float UnevenLean = 0.35f;
        bool isInSpace = state.View == ParticleView.Space;

        if (!thing.Part.GrowsFromGround)
        {
            (float sine, float cosine) = MathF.SinCos(thing.Chance * MathF.Tau);
            Vector3 axis = isInSpace ? Vector3.Normalize(new Vector3(cosine, 0.35f, sine)) : Vector3.UnitZ;
            return Quaternion.CreateFromAxisAngle(axis, FindTurn(thing));
        }

        ref readonly Particle particle = ref GetShown(thing);
        Vector3 away = particle.Position - particle.Habits.Center;
        Quaternion around = Quaternion.CreateFromAxisAngle(Vector3.UnitY, isInSpace ? thing.Chance * MathF.Tau : 0f);
        float uneven = (thing.Chance - 0.5f) * UnevenLean;
        float aside = Math.Clamp(away.X * LeanForDistance, -MostLean, MostLean) + uneven;
        float forward = isInSpace ? Math.Clamp(away.Z * LeanForDistance, -MostLean, MostLean) - uneven : 0f;

        // Around the axis toward the viewer, a positive turn leans to the left.
        return Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -aside) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, forward) * around;
    }

    private Sprite CreatePieceSprite(in EffectThing thing, PieceForm form, float blend, float mostShine)
    {
        ArtStyle style = state.Slots[thing.Slot].Effect!.Style;
        PieceLooks pieces = GetLooks(style).Pieces!;
        float share = GetShown(thing).Share;
        Vector3 place = FindPlace(thing, blend);
        float size = FindSize(thing);
        float turn = FindTurn(thing);
        int pixels = KeepToPixels(style, ref place, ref size);
        Color color = FindColor(thing, share, style);
        float opacity = FindOpacity(thing, share, style);

        return new Sprite(pieces.Sheet)
        {
            Region = pieces.GetRegion(form, turn, pixels),
            Position = place,
            Size = new Vector2(size),
            Rotation = pixels > 0 ? 0f : turn,
            Facing = state.View == ParticleView.Space ? SpriteFacing.Camera : SpriteFacing.Front,
            Tint = color with { Alpha = color.Alpha * opacity },
            Glow = new Glow(MathF.Min(thing.Part.Shine, mostShine), thing.Part.Halo * opacity),
            IsLit = thing.Part.IsLit && state.View == ParticleView.Space,
        };
    }

    private void DrawRibbons(Frame frame, float blend, float mostShine, int layer)
    {
        foreach (RibbonTrail trail in state.Trails.Trails)
        {
            if (trail.IsFree)
            {
                continue;
            }

            PlayingSlot slot = state.Slots[trail.Slot];
            ArtStyle style = slot.Effect!.Style;
            float shownBlend = style.PicturesPerSecond is null ? blend : 1f;

            if (trail.Ribbon.IsSwing)
            {
                frame.Draw(
                    CreateRibbon(trail.Ribbon, style, mostShine, layer),
                    ribbonDrawer.FindEdges(trail, style, shownBlend, MathF.Min(slot.TotalStrength, 1f), toPicture));
                continue;
            }

            ReadOnlySpan<RibbonPoint> points = ribbonDrawer.FindPoints(trail, style, shownBlend, MathF.Min(slot.TotalStrength, 1f));

            if (style.Edges == StyleEdges.Pixels)
            {
                DrawPixelRibbon(frame, trail.Ribbon, points, style, mostShine, layer);
                continue;
            }

            frame.Draw(CreateRibbon(trail.Ribbon, style, mostShine, layer), ToPicture(points));
        }
    }

    private static Ribbon CreateRibbon(ReadyRibbon ribbon, ArtStyle style, float mostShine, int layer)
    {
        return new Ribbon
        {
            HotColor = ribbon.HotColor,
            Heat = MathF.Min(ribbon.Shine, 1f),
            Brightness = Math.Clamp(ribbon.Shine, 1f, mostShine),
            Halo = ribbon.Halo,
            LightCover = LightCover,
            Look = GetPaintingLook(style),
            Layer = layer,
        };
    }

    /// <summary>The points belong to the drawer of bands, which works them out again each time.</summary>
    private ReadOnlySpan<RibbonPoint> ToPicture(ReadOnlySpan<RibbonPoint> points)
    {
        return state.View == ParticleView.FromAbove ? ribbonDrawer.ChangePlaces(points.Length, state.ToPicture) : points;
    }

    /// <summary>In pixel art, a band is a row of squares of whole pixels.</summary>
    private void DrawPixelRibbon(
        Frame frame, ReadyRibbon ribbon, ReadOnlySpan<RibbonPoint> points, ArtStyle style, float mostShine, int layer)
    {
        const float Solid = 0.6f;
        float pixel = 1f / GetPixelsPerUnit(style);
        Vector3 last = new(float.PositiveInfinity);
        int number = 0;

        for (int index = 0; index + 1 < points.Length; index++)
        {
            RibbonPoint from = points[index];
            RibbonPoint to = points[index + 1];
            int squares = Math.Max((int)MathF.Ceiling(Vector3.Distance(from.Position, to.Position) / pixel), 1);

            for (int square = 0; square < squares; square++)
            {
                Vector3 place = state.ToPicture(Vector3.Lerp(from.Position, to.Position, (float)square / squares));
                Sprite sprite = CreatePicture(style, ParticlePicture.Square, place, MathF.Max(from.Width, pixel));

                if (sprite.Position == last)
                {
                    continue;
                }

                last = sprite.Position;
                number++;

                // Where the band fades, every second square is left out. Squares that cover each other cannot be see-through.
                if (from.Color.Alpha <= 0f || (from.Color.Alpha < Solid && number % 2 == 0))
                {
                    continue;
                }

                frame.Draw(sprite with
                {
                    Tint = from.Color with { Alpha = 1f },
                    Glow = new Glow(MathF.Min(ribbon.Shine, mostShine), ribbon.Halo * from.Color.Alpha),
                    Layer = layer,
                });
            }
        }
    }

    private Sprite CreateSprite(in EffectThing thing, float blend, float mostShine)
    {
        ArtStyle style = state.Slots[thing.Slot].Effect!.Style;
        ReadyFlying part = thing.Part;
        float share = GetShown(thing).Share;
        float opacity = FindOpacity(thing, share, style);
        Color color = FindColor(thing, share, style);

        return CreatePicture(style, part.Picture!.Value, FindPlace(thing, blend), FindSize(thing)) with
        {
            Rotation = FindTurn(thing),
            Tint = color with { Alpha = color.Alpha * opacity },
            Glow = new Glow(MathF.Min(part.Shine, mostShine), part.Halo * opacity),
            IsLit = part.IsLit && state.View == ParticleView.Space,
        };
    }

    /// <summary>Gives a thing as it is seen. In a style with few pictures in a second, that is a moment ago.</summary>
    private ref readonly Particle GetShown(in EffectThing thing)
    {
        return ref HasFewPictures(thing) ? ref thing.Shown : ref thing.Particle;
    }

    private bool HasFewPictures(in EffectThing thing)
    {
        return state.Slots[thing.Slot].Effect!.Style.PicturesPerSecond is not null;
    }

    private Vector3 FindPlace(in EffectThing thing, float blend)
    {
        ref readonly Particle particle = ref GetShown(thing);
        Vector3 place = Vector3.Lerp(particle.PreviousPosition, particle.Position, HasFewPictures(thing) ? 1f : blend);

        if (thing.MovesAlong)
        {
            PlayingSlot slot = state.Slots[thing.Slot];
            place += slot.GetOrigin(thing.Part.IsAtEnd, blend);
        }

        return state.ToPicture(place);
    }

    private float FindSize(in EffectThing thing)
    {
        return MathF.Max(thing.Size * thing.Part.Size.GetFactor(GetShown(thing).Share), 0f);
    }

    private float FindTurn(in EffectThing thing)
    {
        ref readonly Particle particle = ref GetShown(thing);
        return particle.Turn + (particle.TurnSpeed * particle.Age);
    }

    private static float FindOpacity(in EffectThing thing, float share, ArtStyle style)
    {
        return StyleSteps.Up(Math.Clamp(thing.Opacity * thing.Part.Opacity.GetFactor(share), 0f, 1f), style.ColorSteps);
    }

    private static Color FindColor(in EffectThing thing, float share, ArtStyle style)
    {
        return thing.Part.EndColor is Color endColor
            ? Color.Blend(thing.Color, endColor, StyleSteps.Along(share, style.ColorSteps))
            : thing.Color;
    }

    /// <summary>Makes a sprite of one of the painted pictures. Pixel art gets whole pixels at whole places.</summary>
    private Sprite CreatePicture(ArtStyle style, ParticlePicture picture, Vector3 place, float size)
    {
        EffectPictures pictures = GetLooks(style).Pictures;
        int pixels = KeepToPixels(style, ref place, ref size);

        return new Sprite(pictures.Sheet)
        {
            Region = pictures.GetRegion(picture, pixels),
            Position = place,
            Size = new Vector2(size),
            Facing = state.View == ParticleView.Space ? SpriteFacing.Camera : SpriteFacing.Front,
        };
    }

    /// <summary>Moves something to whole pixels of the art, and makes it a whole number of them wide. Other styles stay as they are.</summary>
    /// <returns>How many pixels it is wide, or 0 in other styles.</returns>
    private int KeepToPixels(ArtStyle style, ref Vector3 place, ref float size)
    {
        if (style.Edges != StyleEdges.Pixels)
        {
            return 0;
        }

        float pixelsPerUnit = GetPixelsPerUnit(style);
        int pixels = Math.Max((int)MathF.Round(size * pixelsPerUnit), size > 0f ? 1 : 0);
        size = pixels / pixelsPerUnit;

        if (state.View != ParticleView.Space)
        {
            // An odd number of pixels has its middle in the middle of one.
            float half = (pixels % 2) / 2f;
            place.X = (MathF.Round((place.X * pixelsPerUnit) - half) + half) / pixelsPerUnit;
            place.Y = (MathF.Round((place.Y * pixelsPerUnit) - half) + half) / pixelsPerUnit;
        }

        return pixels;
    }

    private static float GetPixelsPerUnit(ArtStyle style)
    {
        const float UsualPixelsPerUnit = 16f;
        return style.PixelsPerUnit ?? UsualPixelsPerUnit;
    }

    private StyleLooks GetLooks(ArtStyle style)
    {
        if (!looks.TryGetValue(style, out StyleLooks? found))
        {
            found = new StyleLooks(new EffectPictures(graphics, style));
            looks.Add(style, found);
        }

        return found;
    }

    /// <summary>What is drawn in which round.</summary>
    private enum MomentKind
    {
        Nothing,
        LampOrBend,
        OnGround,
        Shape,
    }

    /// <summary>The pictures of one style.</summary>
    private sealed class StyleLooks(EffectPictures pictures)
    {
        public EffectPictures Pictures { get; } = pictures;

        /// <summary>The pieces, or null as long as no effect has any.</summary>
        public PieceLooks? Pieces { get; set; }
    }
}
