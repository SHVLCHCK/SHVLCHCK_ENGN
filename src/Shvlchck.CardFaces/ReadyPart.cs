// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardFaces;

/// <summary>One part of one card with everything that the file only names, so that drawing does not search.</summary>
internal sealed class ReadyPart
{
    private ReadyPart(CardPart part)
    {
        Part = part;
    }

    public CardPart Part { get; }

    public CardPartNeed Needs => Part.Needs ?? CardPartNeed.Nothing;

    public Vector2 Size => new(Part.Width, Part.Height);

    /// <summary>The look of the relief, or of what is behind each sign.</summary>
    public ReliefLook? Look { get; private init; }

    /// <summary>The color of the relief, or of what is behind each sign.</summary>
    public Color Color { get; private init; }

    public Color SecondColor { get; private init; } = Color.Black;

    public Color GlowColor { get; private init; } = Color.White;

    public string? Sign { get; private init; }

    public Color SignColor { get; private init; }

    /// <summary>The line around letters or signs.</summary>
    public Color? Outline { get; private init; }

    public FittedText? Text { get; private init; }

    /// <summary>Which number it shows, or null when it shows none.</summary>
    public CardTextSource? Number { get; private init; }

    public Color NumberColor { get; private init; }

    /// <summary>Gives the part, or null when this card does not have it.</summary>
    public static ReadyPart? Create(CardPart part, CardFaceContent content, CardStyleFinder style, Font font)
    {
        bool isForCard = part.Kinds?.Contains(content.Kind) != false && part.Grades?.Contains(content.Grade) != false;
        return isForCard && HasWhatIsPrinted(part.Needs ?? CardPartNeed.Nothing, content) ? Create(part, style, font, content) : null;
    }

    private static ReadyPart Create(CardPart part, CardStyleFinder style, Font font, CardFaceContent content)
    {
        if (part.Relief is CardReliefPart relief)
        {
            ReliefLook look = style.FindLook(relief.Look);
            return new ReadyPart(part)
            {
                Look = look,
                Color = style.FindColor(relief.Color),
                SecondColor = relief.SecondColor is null ? Color.Black : style.FindColor(relief.SecondColor),
                GlowColor = relief.GlowColor is null ? Color.White : style.FindColor(relief.GlowColor),
                Sign = relief.Sign is null ? null : style.FindSign(relief.Sign),
            };
        }

        if (part.Signs is CardSignsPart signs)
        {
            return new ReadyPart(part)
            {
                Look = signs.Back is null ? null : style.FindLook(signs.Back),
                Color = signs.BackColor is null ? Color.Black : style.FindColor(signs.BackColor),
                SignColor = style.FindColor(signs.Color),
                Outline = signs.Outline is null ? null : style.FindColor(signs.Outline),
            };
        }

        return part.Text is CardTextPart text ? CreateText(part, text, style, font, content) : new ReadyPart(part);
    }

    private static ReadyPart CreateText(CardPart part, CardTextPart text, CardStyleFinder style, Font font, CardFaceContent content)
    {
        Color? outline = text.Outline is null ? null : style.FindColor(text.Outline);

        if (IsNumber(text.Blocks[0].Source))
        {
            return new ReadyPart(part) { Number = text.Blocks[0].Source, NumberColor = style.FindColor(text.Blocks[0].Color), Outline = outline };
        }

        List<(string, CardTextBlock, Color)> texts = [];

        foreach (CardTextBlock block in text.Blocks)
        {
            Color color = style.FindColor(block.Color);
            string? words = FindWords(block.Source, content);

            if (!string.IsNullOrWhiteSpace(words))
            {
                texts.Add((words, block, color));
            }
        }

        return new ReadyPart(part) { Text = FittedText.Fit(font, text, new Vector2(part.Width, part.Height), texts), Outline = outline };
    }

    public static bool IsNumber(CardTextSource source)
    {
        return source is CardTextSource.Cost or CardTextSource.Attack or CardTextSource.Health;
    }

    private static string? FindWords(CardTextSource source, CardFaceContent content)
    {
        return source switch
        {
            CardTextSource.Title => content.Title,
            CardTextSource.KindLine => content.KindLine,
            CardTextSource.Rules => content.Rules,
            CardTextSource.Flavor => content.Flavor,
            _ => null,
        };
    }

    /// <summary>Signs and the picture can come and go, so those are looked at while drawing.</summary>
    private static bool HasWhatIsPrinted(CardPartNeed need, CardFaceContent content)
    {
        return need switch
        {
            CardPartNeed.Cost => content.Cost is not null,
            CardPartNeed.Attack => content.Attack is not null,
            CardPartNeed.Health => content.Health is not null,
            CardPartNeed.Rules => !string.IsNullOrWhiteSpace(content.Rules),
            CardPartNeed.Flavor => !string.IsNullOrWhiteSpace(content.Flavor),
            _ => true,
        };
    }
}
