// 261231_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Upgrades;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws the page with the cards, and the list of what she has.</summary>
/// <param name="look">What both look like.</param>
/// <param name="files">The upgrades, and what they start from.</param>
/// <param name="style">The style of the menus, which says how large the design is.</param>
/// <param name="font">The font.</param>
/// <param name="shapes">Draws boxes.</param>
/// <param name="shelf">The pictures.</param>
internal sealed class CardPainter(UpgradeLookFile look, FightFiles files, MenuStyle style, Font font, PlainShapes shapes, PictureShelf shelf)
{
    private const float Inside = 18f;
    private const float EdgeWidth = 5f;
    private const float SelectedWidth = 9f;
    private const float PictureShare = 0.86f;
    private const float NumbersHeight = 44f;

    /// <summary>How dark the shadow of a card is, and how far it falls.</summary>
    private const float ShadowAlpha = 0.45f;
    private const float ShadowWay = 9f;

    /// <summary>A card has only so much room, so its texts grow only so far.</summary>
    private const float MostTextScale = 1.2f;

    /// <summary>In parts of a place in the list: how high the picture is.</summary>
    private const float ListPictureShare = 0.88f;

    private readonly UpgradeWords words = new(files.Upgrades, files.Fight.Heroine.Health);
    private readonly Dictionary<string, SpriteSheet> pictures = files.Upgrades.Upgrades.ToDictionary(
        upgrade => upgrade.Key, upgrade => new SpriteSheet(shelf.Get(upgrade.Value.Picture), 1f));

    /// <summary>Texts of the page that shows now. Making them anew in each frame would be a waste.</summary>
    private (UpgradeChoice? Choice, string[] Numbers, string[] Owned, bool CanSwap) shown = (null, [], [], false);
    private (string Text, bool IsGamepadInUse) swapFor = ("", false);
    private string swap = "";

    /// <summary>Draws the cards.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="page">The page.</param>
    /// <param name="run">The night, which knows what an upgrade would change.</param>
    /// <param name="textScale">How large the player wants texts.</param>
    /// <param name="nameKeys">Puts the names of keys and buttons into a text.</param>
    /// <param name="isGamepadInUse">Whether the player uses a gamepad, which has other names for its buttons.</param>
    public void Draw(Frame frame, CardPage page, NightRun run, float textScale, Func<string, string> nameKeys, bool isGamepadInUse)
    {
        Prepare(page.Choice, run);
        CardsLook cards = look.Cards;
        DesignFit fit = DesignFit.Create(style.DesignWidth, style.DesignHeight, frame.ScreenSize);
        shapes.Cover(frame, cards.Shade);
        float middle = style.DesignWidth / 2f;
        Write(frame, fit, page.Choice.IsFromChest ? cards.HeadingOfChest : cards.Heading, cards.Text, new Vector2(middle, cards.HeadingTop));
        Write(frame, fit, cards.Help, cards.Text with { LineHeight = cards.Text.LineHeight * 0.75f }, new Vector2(middle, cards.HelpTop));

        for (int card = 0; card < page.Choice.Names.Count; card++)
        {
            DrawCard(frame, fit, page, card, Math.Min(textScale, MostTextScale));
        }

        if (!shown.CanSwap)
        {
            return;
        }

        if (swapFor != (cards.Swap, isGamepadInUse))
        {
            swapFor = (cards.Swap, isGamepadInUse);
            swap = nameKeys(cards.Swap);
        }

        MenuBox button = page.GetSwapButton();
        DrawBox(frame, fit, button.Center, new Vector2(button.Width, button.Height), cards.BehindPicture);
        TextStyle words = cards.Text with { LineHeight = cards.Text.LineHeight * 0.75f };
        Write(frame, fit, swap, words, new Vector2(button.Center.X, button.Center.Y - (words.LineHeight / 2f)));
    }

    /// <summary>Draws the list of what she has.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="run">The night.</param>
    public void DrawBelongings(Frame frame, NightRun run)
    {
        BelongingsLook list = look.Belongings;
        DesignFit fit = DesignFit.Create(style.DesignWidth, style.DesignHeight, frame.ScreenSize);
        float middle = style.DesignWidth / 2f;
        shapes.Cover(frame, style.Shade with { Alpha = 0.92f });
        Write(frame, fit, list.Heading, look.Cards.Text with { LineHeight = 50f }, new Vector2(middle, list.HeadingTop));
        Write(frame, fit, FillNote(list.Note, run), list.Name, new Vector2(middle, list.NoteTop));
        Write(frame, fit, list.Help, list.Numbers, new Vector2(middle, list.HelpTop));

        if (run.Upgrades.Count == 0)
        {
            Write(frame, fit, list.Nothing, list.Name, new Vector2(middle, list.ListTop + list.PlaceSize[1]));
            return;
        }

        var numbers = UpgradeMath.CountNumbers(files.Upgrades, run.Upgrades);
        int place = 0;

        foreach ((string name, int count) in run.Upgrades.OrderBy(upgrade => upgrade.Key, StringComparer.Ordinal))
        {
            Vector2 corner = new(
                middle + (((place % list.Columns) - (list.Columns / 2f)) * list.PlaceSize[0]), list.ListTop + (place / list.Columns * list.PlaceSize[1]));
            float size = list.PlaceSize[1] * ListPictureShare;
            shapes.DrawBox(frame, fit.ToScreen(corner + new Vector2(size / 2f)), new Vector2(size * fit.Scale), look.Cards.BehindPicture);
            DrawPicture(frame, fit, name, corner + new Vector2(size / 2f), size * PictureShare);
            string title = string.Create(CultureInfo.InvariantCulture, $"{files.Upgrades.Upgrades[name].Name} {count} / {files.Upgrades.Upgrades[name].Most}");
            Vector2 text = corner + new Vector2(size + 10f, 4f);
            Write(frame, fit, title, list.Name, text, TextAlignment.Left);
            Write(frame, fit, words.WriteNumbers(name, numbers), list.Numbers, text + new Vector2(0f, list.Name.LineHeight + 3f), TextAlignment.Left);
            place++;
        }
    }

    private static string FillNote(string note, NightRun run)
    {
        return note
            .Replace("{tool}", run.Visit.Tool.Name, StringComparison.Ordinal)
            .Replace("{jars}", run.Visit.JarsLeft.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{jar}", run.Belongings.HasJar ? run.Visit.Jar.Name : "none", StringComparison.Ordinal)
            .Replace("{bricks}", run.Bricks.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{kept}", run.KeptBricks.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    private void Prepare(UpgradeChoice choice, NightRun run)
    {
        if (ReferenceEquals(shown.Choice, choice))
        {
            return;
        }

        shown = (
            choice,
            [.. choice.Names.Select(name => words.WriteSteps(run.FindChanges(name)))],
            [.. choice.Names.Select(name => WriteOwned(name, run.Upgrades.GetValueOrDefault(name)))],
            run.CanSwap);
    }

    private string WriteOwned(string name, int count)
    {
        return count == 0
            ? look.Cards.New
            : look.Cards.Owned
                .Replace("{count}", count.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
                .Replace("{most}", files.Upgrades.Upgrades[name].Most.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    private void DrawCard(Frame frame, DesignFit fit, CardPage page, int card, float textScale)
    {
        CardsLook cards = look.Cards;
        MenuBox box = page.GetCard(card);
        string name = page.Choice.Names[card];
        UpgradeEntry upgrade = files.Upgrades.Upgrades[name];
        Vector2 size = new(box.Width, box.Height);
        bool isSelected = card == page.Selected;
        DrawBox(frame, fit, box.Center + new Vector2(ShadowWay), size + new Vector2(EdgeWidth * 2f), Color.Black with { Alpha = ShadowAlpha });

        if (isSelected)
        {
            DrawBox(frame, fit, box.Center, size + new Vector2((EdgeWidth + SelectedWidth) * 2f), cards.Selected with { Alpha = page.CanChoose ? 1f : 0.4f });
        }

        DrawBox(frame, fit, box.Center, size + new Vector2(EdgeWidth * 2f), cards.Edge);
        DrawBox(frame, fit, box.Center, size, cards.Card);

        float middle = box.Center.X;
        float top = box.Top + Inside;
        DrawBox(frame, fit, new Vector2(middle, top + (cards.PictureHeight / 2f)), new Vector2(box.Width - (Inside * 2f), cards.PictureHeight), cards.BehindPicture);
        DrawPicture(frame, fit, name, new Vector2(middle, top + (cards.PictureHeight / 2f)), cards.PictureHeight * PictureShare);

        top += cards.PictureHeight + 10f;
        Write(frame, fit, upgrade.Name, Grow(cards.Name, textScale), new Vector2(middle, top));
        top += (cards.Name.LineHeight * textScale) + 4f;
        Write(frame, fit, upgrade.Sentence, Grow(cards.Sentence, textScale), new Vector2(middle, top), TextAlignment.Center, box.Width - (Inside * 2f));

        float numbersMiddle = box.Bottom - Inside - (cards.Sentence.LineHeight * 0.85f) - (NumbersHeight / 2f) - 6f;
        DrawBox(frame, fit, new Vector2(middle, numbersMiddle), new Vector2(box.Width - (Inside * 2f), NumbersHeight), cards.BehindNumbers);
        Write(frame, fit, shown.Numbers[card], cards.Numbers, new Vector2(middle, numbersMiddle - (cards.Numbers.LineHeight / 2f)));
        TextStyle small = cards.Sentence with { LineHeight = cards.Sentence.LineHeight * 0.8f };
        Write(frame, fit, shown.Owned[card], small, new Vector2(middle, box.Bottom - Inside - small.LineHeight + 4f));
    }

    private static TextStyle Grow(TextStyle text, float scale)
    {
        return text with { LineHeight = text.LineHeight * scale };
    }

    private void DrawBox(Frame frame, DesignFit fit, Vector2 middle, Vector2 size, Color color)
    {
        shapes.DrawBox(frame, fit.ToScreen(middle), size * fit.Scale, color);
    }

    private void DrawPicture(Frame frame, DesignFit fit, string upgrade, Vector2 middle, float mostSize)
    {
        SpriteSheet sheet = pictures[upgrade];
        Vector2 size = new(sheet.Texture.Width, sheet.Texture.Height);
        frame.DrawOnScreen(new Sprite(sheet)
        {
            Position = new Vector3(fit.ToScreen(middle), 0f),
            Size = size * (mostSize / MathF.Max(size.X, size.Y) * fit.Scale),
        });
    }

    private void Write(
        Frame frame, DesignFit fit, string content, TextStyle text, Vector2 place, TextAlignment alignment = TextAlignment.Center, float? width = null)
    {
        frame.DrawOnScreen(new Text(font, content)
        {
            LineHeight = text.LineHeight * fit.Scale,
            Position = new Vector3(fit.ToScreen(place), 0f),
            Alignment = alignment,
            Color = text.Color,
            WrapWidth = width * fit.Scale,
        });
    }
}
