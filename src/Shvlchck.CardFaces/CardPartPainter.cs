// 270102_code
// 270102_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardFaces;

/// <summary>Draws the parts of a card where they are on the card, wherever that is.</summary>
internal sealed class CardPartPainter(CardFacesFile file, Font font, SignSheet signs)
{
    /// <summary>How large the sign beside a changed number is, compared with the height of the number.</summary>
    private const float NumberSignScale = 0.5f;

    private const float UsualOutline = 0.06f;
    private const float UsualSlant = 0.5f;

    /// <summary>Numbers up to this one make no garbage.</summary>
    private const int MostKeptNumber = 99;

    /// <summary>A card lies on the table when it is not turned, but texts and pictures stand upright then.</summary>
    private static readonly Quaternion LayDown = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2f);

    private static readonly string[] KeptNumbers =
        [.. Enumerable.Range(0, MostKeptNumber + 1).Select(number => number.ToString(CultureInfo.InvariantCulture))];

    /// <summary>The card that is drawn now.</summary>
    private CardFace face = null!;
    private CardFaceNow now;
    private Quaternion rotation;
    private float unit;
    private LightBand? band;

    public void Draw(Frame frame, CardFace nextFace, in CardFaceNow nextNow)
    {
        face = nextFace;
        now = nextNow;
        rotation = Quaternion.Normalize(now.Pose.Rotation * LayDown);
        unit = now.Width * now.Pose.Scale / file.Width;
        LivingPicture? picture = PlacePicture();
        band = picture?.FindShine(file.Height * unit);

        DrawMarks(frame, isBelow: true);

        foreach (ReadyPart part in face.Parts)
        {
            DrawPart(frame, part, picture);
        }

        DrawMarks(frame, isBelow: false);
    }

    public void DrawShadow(Frame frame, CardShadow shadow, CardStyleFinder style, in CardFaceNow next, float tableHeight, bool isTableUpright)
    {
        float scale = next.Width * next.Pose.Scale / file.Width;
        float slant = shadow.Slant ?? UsualSlant;
        float above = MathF.Max(next.Pose.Position.Y - tableHeight, 0f);
        Vector3 place = new(next.Pose.Position.X + (above * slant), tableHeight, next.Pose.Position.Z + (above * slant));

        // Only the turn on the table counts. A card that is tilted has nearly the same shadow.
        Vector3 right = Vector3.Transform(Vector3.UnitX, next.Pose.Rotation);
        float turn = MathF.Atan2(-right.Z, MathF.Abs(right.X) < 0.0001f ? 0.0001f : MathF.Abs(right.X));
        Pose pose = new(place, Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn) * LayDown, scale);
        pose = isTableUpright ? pose.StandUp() : pose;
        frame.Draw(new Relief(style.FindLook(shadow.Look), new Vector2(file.Width, file.Height) * scale)
        {
            Position = pose.Position,
            Rotation = pose.Rotation,
            Scale = pose.Scale,
            Color = style.FindColor(shadow.Color),
            Strength = next.Strength,
            Layer = next.Layer,
        });
    }

    private void DrawMarks(Frame frame, bool isBelow)
    {
        if (now.Marks is null)
        {
            return;
        }

        for (int index = 0; index < now.Marks.Count; index++)
        {
            (ReadyPart[] below, ReadyPart[] above) = face.FindMark(now.Marks[index]);

            foreach (ReadyPart part in isBelow ? below : above)
            {
                DrawRelief(frame, part);
            }
        }
    }

    private void DrawPart(Frame frame, ReadyPart part, in LivingPicture? picture)
    {
        bool isHidden = part.Needs switch
        {
            CardPartNeed.Signs => (now.Signs ?? face.Content.Signs).Count == 0,
            CardPartNeed.Picture => picture is null,
            CardPartNeed.NoPicture => picture is not null,
            _ => false,
        };

        if (isHidden)
        {
            return;
        }

        if (part.Part.Relief is not null)
        {
            DrawRelief(frame, part);
        }
        else if (part.Part.Picture is not null)
        {
            if (picture is LivingPicture living)
            {
                frame.Draw(living);
            }
        }
        else if (part.Part.Signs is not null)
        {
            DrawSigns(frame, part, part.Part.Signs);
        }
        else if (part.Number is CardTextSource number)
        {
            DrawNumber(frame, part, number);
        }
        else
        {
            DrawText(frame, part, part.Text!);
        }
    }

    /// <summary>Gives the picture at its place on the card.</summary>
    private LivingPicture? PlacePicture()
    {
        if (now.Picture is not LivingPicture picture || face.PicturePart is not ReadyPart part)
        {
            return null;
        }

        return picture with
        {
            Size = part.Size * unit,
            Position = FindMiddle(part),
            Rotation = rotation,
            Halo = part.Part.Picture!.Halo ?? 0f,
            Tint = Fade(picture.Tint),
            Layer = now.Layer,
        };
    }

    private void DrawRelief(Frame frame, ReadyPart part)
    {
        CardReliefPart relief = part.Part.Relief!;
        frame.Draw(new Relief(part.Look!, part.Size * unit)
        {
            Position = FindMiddle(part),
            Rotation = rotation,
            Scale = unit,
            Color = part.Color,
            SecondColor = part.SecondColor,
            GlowColor = part.GlowColor,
            Signs = part.Sign is null ? null : signs,
            Sign = part.Sign,
            LightPlace = now.LightPlace,
            Band = relief.CatchesShine == true ? band : null,
            Seconds = now.Seconds,
            Seed = now.Seed,
            Strength = (relief.Strength ?? 1f) * now.Strength,
            Halo = relief.Halo ?? 0f,
            Layer = now.Layer,
        });
    }

    private void DrawText(Frame frame, ReadyPart part, FittedText text)
    {
        CardTextPart looks = part.Part.Text!;
        float top = part.Part.Y + ((part.Part.Height - text.Height) / 2f);
        float x = FindStart(part.Part, looks.Alignment);

        for (int index = 0; index < text.Blocks.Count; index++)
        {
            FittedBlock block = text.Blocks[index];
            frame.Draw(new Text(font, block.Content)
            {
                Position = FindPlace(x, top + block.Top),
                Turn = rotation,
                LineHeight = block.LineHeight * unit,
                Alignment = looks.Alignment ?? TextAlignment.Center,
                Color = Fade(block.Color),
                Outline = part.Outline is Color outline ? Fade(outline) : null,
                OutlineWidth = looks.OutlineWidth ?? UsualOutline,
                Layer = now.Layer,
            });
        }
    }

    private void DrawNumber(Frame frame, ReadyPart part, CardTextSource source)
    {
        CardNumber number = FindNumber(source);
        CardNumberLook look = number.State switch
        {
            CardNumberState.Better => file.Numbers.Better,
            CardNumberState.Worse => file.Numbers.Worse,
            CardNumberState.Damaged => file.Numbers.Damaged,
            _ => file.Numbers.Usual,
        };

        string digits = number.Value is >= 0 and <= MostKeptNumber ? KeptNumbers[number.Value] : number.Value.ToString(CultureInfo.InvariantCulture);
        CardTextPart text = part.Part.Text!;
        float size = text.Size;
        float width = font.MeasureWidth(digits, size);
        size *= width > part.Part.Width ? part.Part.Width / width : 1f;
        bool isUsual = number.State == CardNumberState.Usual;
        Color color = isUsual ? part.NumberColor : file.Colors[look.Color];
        Color? outline = !isUsual && look.Outline is not null ? file.Colors[look.Outline] : part.Outline;

        frame.Draw(new Text(font, digits)
        {
            Position = FindPlace(FindStart(part.Part, text.Alignment), part.Part.Y + ((part.Part.Height - size) / 2f)),
            Turn = rotation,
            LineHeight = size * unit,
            Alignment = text.Alignment ?? TextAlignment.Center,
            Color = Fade(color),
            Outline = outline is Color line ? Fade(line) : null,
            OutlineWidth = text.OutlineWidth ?? UsualOutline,
            Layer = now.Layer,
        });

        if (look.Sign is not null)
        {
            float signSize = size * NumberSignScale;
            DrawSign(frame, look.Sign, part.Part.X + part.Part.Width, part.Part.Y + (signSize * 0.3f), signSize, color, outline);
        }
    }

    private CardNumber FindNumber(CardTextSource source)
    {
        return source switch
        {
            CardTextSource.Cost => now.Cost ?? new CardNumber(face.Content.Cost ?? 0),
            CardTextSource.Attack => now.Attack ?? new CardNumber(face.Content.Attack ?? 0),
            _ => now.Health ?? new CardNumber(face.Content.Health ?? 0),
        };
    }

    /// <summary>Draws the signs beside each other. They move together when there are too many for the part.</summary>
    private void DrawSigns(Frame frame, ReadyPart part, CardSignsPart looks)
    {
        IReadOnlyList<string> names = now.Signs ?? face.Content.Signs;
        float size = part.Part.Height;
        float step = names.Count < 2 ? 0f : MathF.Min(size + (looks.Gap ?? 1f), (part.Part.Width - size) / (names.Count - 1));
        float left = part.Part.X + ((part.Part.Width - size - (step * (names.Count - 1))) * FindShare(looks.Alignment));

        for (int index = 0; index < names.Count; index++)
        {
            float x = left + (size / 2f) + (step * index);
            float y = part.Part.Y + (size / 2f);

            if (part.Look is not null)
            {
                frame.Draw(new Relief(part.Look, new Vector2(size) * unit)
                {
                    Position = FindPlace(x, y),
                    Rotation = rotation,
                    Scale = unit,
                    Color = part.Color,
                    LightPlace = now.LightPlace,
                    Strength = now.Strength,
                    Layer = now.Layer,
                });
            }

            DrawSign(frame, names[index], x, y, size * (looks.SignScale ?? 0.7f), part.SignColor, part.Outline);
        }
    }

    private void DrawSign(Frame frame, string name, float x, float y, float size, Color color, Color? outline)
    {
        frame.Draw(signs.CreateSprite(name, size * unit) with
        {
            Position = FindPlace(x, y),
            Turn = rotation,
            Tint = Fade(color),
            Outline = outline is Color line ? Fade(line) : null,
            OutlineWidth = outline is null ? 0f : 0.05f,
            Layer = now.Layer,
        });
    }

    private Color Fade(Color color)
    {
        return now.Strength < 1f ? color with { Alpha = color.Alpha * now.Strength } : color;
    }

    private Vector3 FindMiddle(ReadyPart part)
    {
        return FindPlace(part.Part.X + (part.Part.Width / 2f), part.Part.Y + (part.Part.Height / 2f));
    }

    /// <summary>Finds a place of the card in the world. The units of the card go to the right and down.</summary>
    private Vector3 FindPlace(float x, float y)
    {
        Vector3 offset = new((x - (file.Width / 2f)) * unit, ((file.Height / 2f) - y) * unit, 0f);
        return now.Pose.Position + Vector3.Transform(offset, rotation);
    }

    private static float FindStart(CardPart part, TextAlignment? alignment)
    {
        return part.X + (part.Width * FindShare(alignment));
    }

    private static float FindShare(TextAlignment? alignment)
    {
        return alignment switch
        {
            TextAlignment.Left => 0f,
            TextAlignment.Right => 1f,
            _ => 0.5f,
        };
    }
}
