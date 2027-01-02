// 270102_code
// 270102_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardFaces;

/// <summary>Finds the mistakes of a file with card faces that its schema cannot find, before the first card is drawn.</summary>
internal static class CardFacesChecker
{
    public static void Check(string fileName, CardFacesFile file, SignSheet signs)
    {
        foreach ((string name, IReadOnlyList<CardPart> parts) in file.Faces)
        {
            CheckParts(fileName, file, $"face '{name}'", parts, isMark: false);
        }

        foreach ((string name, CardMark mark) in file.Marks ?? new Dictionary<string, CardMark>())
        {
            CheckParts(fileName, file, $"mark '{name}'", [.. mark.Below ?? [], .. mark.Above ?? []], isMark: true);
        }

        foreach (CardNumberLook look in new[] { file.Numbers.Usual, file.Numbers.Better, file.Numbers.Worse, file.Numbers.Damaged })
        {
            CheckNumberLook(fileName, file, signs, look);
        }

        foreach (string group in file.Groups.Keys)
        {
            CheckNames(new CardStyleFinder(fileName, file, signs, group, grade: null), file, needsGrade: false);

            foreach (string grade in file.Grades?.Keys ?? [])
            {
                CheckNames(new CardStyleFinder(fileName, file, signs, group, grade), file, needsGrade: true);
            }
        }
    }

    private static void CheckParts(string fileName, CardFacesFile file, string place, IReadOnlyList<CardPart> parts, bool isMark)
    {
        for (int index = 0; index < parts.Count; index++)
        {
            CardPart part = parts[index];
            int kinds = (part.Relief is null ? 0 : 1) + (part.Picture is null ? 0 : 1) + (part.Text is null ? 0 : 1) + (part.Signs is null ? 0 : 1);
            string here = $"{fileName}: Part {index + 1} of the {place}";

            if (kinds != 1)
            {
                throw new ShvlchckException(CardFaceErrorCodes.WrongFaces, $"{here} must have exactly one of relief, picture, text and signs, but it has {kinds}.");
            }

            if (isMark && part.Relief is null)
            {
                throw new ShvlchckException(CardFaceErrorCodes.WrongFaces, $"{here} must have a relief. Marks cannot have a picture, a text or signs.");
            }

            if (part.Relief is CardReliefPart relief && relief.Sign is null && file.Looks.TryGetValue(relief.Look, out ReliefLook? look) && look.Shape == ReliefShape.Sign)
            {
                throw new ShvlchckException(CardFaceErrorCodes.WrongFaces, $"{here} has the look '{relief.Look}' with the shape of a sign, so it needs a sign.");
            }

            if (part.Text is CardTextPart text)
            {
                CheckText(here, text);
            }

            foreach (string grade in part.Grades ?? [])
            {
                if (file.Grades?.ContainsKey(grade) != true)
                {
                    throw CardStyleFinder.CreateMistake(fileName, "grade", grade, file.Grades?.Keys ?? []);
                }
            }
        }
    }

    /// <summary>Changed numbers look the same on all cards, so their colors are those that all cards share.</summary>
    private static void CheckNumberLook(string fileName, CardFacesFile file, SignSheet signs, CardNumberLook look)
    {
        foreach (string color in new[] { look.Color, look.Outline }.OfType<string>())
        {
            if (!file.Colors.ContainsKey(color))
            {
                throw CardStyleFinder.CreateMistake(fileName, "color", color, file.Colors.Keys);
            }
        }

        if (look.Sign is not null && !signs.Has(look.Sign))
        {
            throw CardStyleFinder.CreateMistake(fileName, "sign", look.Sign, signs.Names);
        }
    }

    private static void CheckText(string here, CardTextPart text)
    {
        if (text.Blocks.Count == 0)
        {
            throw new ShvlchckException(CardFaceErrorCodes.WrongFaces, $"{here} has a text without blocks. Say what it shows, such as the title.");
        }

        if (text.Blocks.Count > 1 && text.Blocks.Any(block => ReadyPart.IsNumber(block.Source)))
        {
            throw new ShvlchckException(CardFaceErrorCodes.WrongFaces, $"{here} shows a number together with another text. Give the number a part of its own.");
        }

        if (text.LeastSize > text.Size)
        {
            throw new ShvlchckException(CardFaceErrorCodes.WrongFaces, $"{here} has a leastSize of {text.LeastSize}, which is above its size of {text.Size}.");
        }
    }

    /// <summary>Looks for every name that a part uses. A part for some grades is looked at only with those.</summary>
    private static void CheckNames(CardStyleFinder style, CardFacesFile file, bool needsGrade)
    {
        foreach (CardPart part in file.Faces.Values.SelectMany(parts => parts).Concat((file.Marks?.Values ?? []).SelectMany(mark => (mark.Below ?? []).Concat(mark.Above ?? []))))
        {
            bool isLookedAt = part.Grades is null ? needsGrade || file.Grades is null : needsGrade && part.Grades.Contains(style.Grade);

            if (isLookedAt)
            {
                CheckPart(style, part);
            }
        }

        if (file.Shadow is CardShadow shadow)
        {
            FindAll(style, [shadow.Color], [shadow.Look], []);
        }
    }

    private static void CheckPart(CardStyleFinder style, CardPart part)
    {
        FindAll(
            style,
            [
                part.Relief?.Color, part.Relief?.SecondColor, part.Relief?.GlowColor, part.Text?.Outline, part.Signs?.Color, part.Signs?.Outline, part.Signs?.BackColor,
                .. part.Text?.Blocks.Select(block => block.Color) ?? [],
            ],
            [part.Relief?.Look, part.Signs?.Back],
            [part.Relief?.Sign]);
    }

    private static void FindAll(CardStyleFinder style, IEnumerable<string?> colors, IEnumerable<string?> looks, IEnumerable<string?> signs)
    {
        foreach (string color in colors.OfType<string>())
        {
            style.FindColor(color);
        }

        foreach (string look in looks.OfType<string>())
        {
            style.FindLook(look);
        }

        foreach (string sign in signs.OfType<string>())
        {
            style.FindSign(sign);
        }
    }
}
