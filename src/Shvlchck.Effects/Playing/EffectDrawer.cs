// 261228_code
// 261228_documentation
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

    /// <summary>The same for the fire in puffs, which is dense.</summary>
    private const float FireCover = 0.85f;

    /// <summary>What lies on the ground is drawn a little above it, or the ground would cover half of it.</summary>
    private const float HeightAboveGround = 0.02f;

    private static readonly Lamp UsualLamp = new(1f);

    private readonly Dictionary<ArtStyle, StyleLooks> looks = [];
    private readonly RibbonDrawer ribbonDrawer = new();
    private readonly WordDrawer wordDrawer = new(state);
    private readonly Func<Vector3, Vector3> toPicture = state.ToPicture;

    /// <summary>Makes the pictures for a style, unless they are there already.</summary>
    /// <param name="effect">The effect that needs them.</param>
    public void Prepare(Effect effect)
    {
        StyleLooks found = GetLooks(effect.Style);

        foreach (ReadyPart part in effect.Parts)
        {
            if (part.Flying?.Piece is not null)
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
            { Shape: not null } => MomentKind.Shape,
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
        else if (part.Shape is ReadyShape shape)
        {
            DrawShape(frame, moment, shape, blend, layer);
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
            Chance = FindFraction((slot.Chance * 0.618034f) + (moment.Part * 0.37f)),
            Softness = isInSpace && !shape.LiesOnGround ? FindSoftness(style, width / 4f) : 0f,
            Look = GetPaintingLook(style),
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

    private static float FindFraction(float number)
    {
        return number - MathF.Floor(number);
    }

    private static float FindSoftness(ArtStyle style, float softness)
    {
        return style.Edges == StyleEdges.Soft ? softness : 0f;
    }

    private static PaintingLook GetPaintingLook(ArtStyle style)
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
        float share = FindShare(moment, lamp.Seconds, slot.Seconds);
        float flicker = state.IsCalm ? 1f : lamp.Flicker.GetBrightness(slot.Seconds, slot.Chance + moment.Part);
        float brightness = moment.Number * lamp.Strength.GetFactor(share) * slot.TotalStrength * FindRest(slot, lamp.Seconds) * flicker
            * state.GetFlashShare(moment);
        float reach = moment.OtherNumber * lamp.Reach.GetFactor(share) * slot.TotalSize;
        Vector3 place = state.ToPicture(state.GetPlace(moment, blend));

        if (CanLampsShine(frame) && reach > 0f && brightness > 0f)
        {
            frame.Draw(new Lamp(reach * SoftenForFlatWorld(reach, usual: 8f, share: 0.3f))
            {
                Position = place,
                Color = lamp.Color,
                Strength = brightness * SoftenForFlatWorld(moment.Number * slot.TotalStrength, usual: 1.2f, share: 0.06f),
                HeightForWidth = lamp.HeightForWidth,
                Direction = state.View == ParticleView.Space && lamp.ConeDegrees is not null ? lamp.FindDirection(slot.Direction) : Vector3.Zero,
                ConeDegrees = lamp.ConeDegrees ?? UsualLamp.ConeDegrees,
                ConeSoftness = lamp.ConeSoftness,
            });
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
            if (thing.Part.Piece is not PieceForm form)
            {
                continue;
            }

            ArtStyle style = state.Slots[thing.Slot].Effect!.Style;

            if (state.View == ParticleView.Space && style.Edges != StyleEdges.Pixels)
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
            place += Vector3.Lerp(slot.PreviousPlace, slot.Place, blend);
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
