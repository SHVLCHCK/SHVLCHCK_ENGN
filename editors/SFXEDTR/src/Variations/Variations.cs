// 261229_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Nine variations of an effect that play beside each other. A click on one makes it the current version.</summary>
internal sealed class Variations(EffectLibrary library, Backdrops backdrops, GraphicsDevice graphics)
{
    public const int Count = 9;
    private const int Columns = 3;

    /// <summary>Nine effects run at once, so each of them gets a smaller share.</summary>
    private const int MostThings = 3000;

    private readonly Cell[] cells = new Cell[Count];
    private readonly List<VariationSet> sets = [];
    private EffectDocument? document;
    private int shownSet = -1;
    private int chance;
    private float strength = 0.5f;
    private bool changesNumbers = true;
    private bool changesTimes = true;
    private bool changesColors = true;
    private bool mustMakeAgain;
    private string shownText = "";

    /// <summary>What can be kept: a part or a color, with its name for people and the key in <see cref="EffectDocument.Kept"/>.</summary>
    private (string Name, string Key)[] keepable = [];
    private string problem = "";
    private EffectStage? main;
    private (ArtStyle? Look, BackdropKind Backdrop, int Chance, EffectPathKind Path) shownLook;

    /// <summary>What the nine are, or nothing before the first time.</summary>
    public IReadOnlyList<string> Texts => shownSet >= 0 ? sets[shownSet].Texts : [];

    /// <summary>The one under the mouse, whose sounds are heard, or null.</summary>
    public EffectStage? Hovered { get; private set; }

    private VariationWishes Wishes => new(strength, changesNumbers, changesTimes, changesColors);

    /// <summary>Forgets all variations, such as for another effect.</summary>
    public void Clear()
    {
        document = null;
        sets.Clear();
        shownSet = -1;
        Hovered = null;
    }

    /// <summary>Describes what may change and what stays.</summary>
    public void ShowChoices(ToolScreen screen, EffectDocument shown, ArtStyleName style)
    {
        Use(shown, style);
        screen.Note("The program changes some numbers by chance. Click one of the nine to go on with it. Undo brings back what you had.");

        if (problem.Length > 0)
        {
            screen.Note(problem);
        }

        if (screen.Button("Nine others"))
        {
            MakeNew(style);
        }

        screen.Hint("Nine new variations of the version that is current now.");
        screen.SameLine();
        screen.BeginDisabled(shownSet <= 0);

        if (screen.Button("The nine before"))
        {
            GoTo(shownSet - 1);
        }

        screen.EndDisabled();
        mustMakeAgain |= screen.Slider("How much", ref strength, 0.05f, 1f, step: 0.05f);
        screen.Hint("On the left they are nearly the same, and on the right very different.");
        mustMakeAgain |= screen.CheckBox("Numbers", ref changesNumbers);
        screen.Hint("Sizes, speeds, how many there are and so on.");
        screen.SameLine();
        mustMakeAgain |= screen.CheckBox("Times", ref changesTimes);
        screen.Hint("When parts begin and how long they last.");
        screen.SameLine();
        mustMakeAgain |= screen.CheckBox("Colors", ref changesColors);
        ShowKept(screen, shown);

        // The same nine again with the new wishes. While a slider moves, that would only flicker.
        if (mustMakeAgain && !screen.IsChanging && shownSet >= 0)
        {
            mustMakeAgain = false;
            VariationSet set = sets[shownSet];
            sets[shownSet] = Make(set.Base, set.Chance, style);
            ShowOnCells();
        }
    }

    /// <summary>Describes the nine pictures, in the area of the view.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="stage">The large view, whose backdrop, place and number for chance the nine share.</param>
    /// <param name="look">How they are drawn.</param>
    /// <param name="current">The current version, which gets a frame when it is one of the nine.</param>
    /// <returns>The text of the one that was clicked, or null.</returns>
    public string? ShowGrid(ToolScreen screen, EffectStage stage, ArtStyle look, string current)
    {
        main = stage;
        Hovered = null;

        if (shownSet < 0)
        {
            return null;
        }

        if (shownLook != (look, stage.Backdrop, stage.Chance, stage.Path))
        {
            shownLook = (look, stage.Backdrop, stage.Chance, stage.Path);
            ShowOnCells();
        }

        float spacing = screen.Style.Sizes.Spacing;
        float width = MathF.Max(1f, MathF.Floor((screen.GetFreeWidth() - (spacing * (Columns - 1))) / Columns));
        float height = MathF.Max(1f, MathF.Floor((screen.GetFreeHeight() - (spacing * (Columns - 1))) / Columns));
        string? chosen = null;

        for (int index = 0; index < Count; index++)
        {
            if (index % Columns != 0)
            {
                screen.SameLine();
            }

            Cell cell = cells[index];
            OwnControl control = screen.AddOwnControl(cell.Name, width, height);
            screen.Hint("Click it to go on with this one.");
            Paint(screen, cell, control, isCurrent: cell.Text == current);
            Hovered = control.IsHovered || control.HasFocus ? cell.Stage : Hovered;
            chosen = control.WasClicked ? cell.Text : chosen;
        }

        return chosen;
    }

    public void Restart()
    {
        foreach (Cell? cell in cells)
        {
            cell?.Stage.Restart();
        }
    }

    public void Step(float speed, bool isCalm, bool isRepeated)
    {
        foreach (Cell? cell in cells)
        {
            if (cell is not null)
            {
                cell.Stage.IsCalm = isCalm;
                cell.Stage.IsRepeated = isRepeated;
                cell.Stage.Step(speed);
            }
        }
    }

    /// <summary>Draws the nine pictures. Call it before the controls are drawn.</summary>
    public void Draw(float blend)
    {
        foreach (Cell? cell in cells)
        {
            if (cell?.Picture is DrawnPicture picture)
            {
                cell.Stage.DrawInto(picture, blend);
            }
        }
    }

    private void Paint(ToolScreen screen, Cell cell, OwnControl control, bool isCurrent)
    {
        const float Border = 3f;
        PanelColors colorsOfScreen = screen.Style.Colors;
        screen.PaintBox(control.Area, isCurrent ? colorsOfScreen.On : control.IsHovered ? colorsOfScreen.Text : colorsOfScreen.Background);
        ScreenArea inner = control.Area.Shrink(Border * screen.Scale);

        if (inner.IsEmpty)
        {
            return;
        }

        SpriteSheet sheet = cell.Fit(graphics, (int)inner.Width, (int)inner.Height);
        screen.PaintSprite(new Sprite(sheet) { Position = new Vector3(inner.Center, 0f), Size = new Vector2(inner.Width, inner.Height) });
    }

    private void Use(EffectDocument shown, ArtStyleName style)
    {
        string text = shown.History.Current;

        if (document != shown)
        {
            Clear();
            document = shown;
        }

        if (!ReferenceEquals(text, shownText))
        {
            shownText = text;
            EffectFile file = EffectDocument.Read(text);
            keepable =
            [
                .. (file.Parts ?? []).Select(part => (ValueNames.MakeReadable(part.Id), part.Id)),
                .. file.Colors.Keys.Select(color => ($"Color {ValueNames.MakeReadable(color)}", $"#{color}")),
            ];
        }

        // Somebody changed the effect elsewhere, so the nine are no longer variations of it.
        if (shownSet < 0 || sets[shownSet].Style != style || !IsKnown(text))
        {
            MakeNew(style);
        }
    }

    private void MakeNew(ArtStyleName style)
    {
        chance += Count;
        sets.Add(Make(document!.History.Current, chance, style));
        GoTo(sets.Count - 1);
    }

    private VariationSet Make(string text, int firstChance, ArtStyleName style)
    {
        string? mistake = library.FindMistake(document!.Name, text);
        problem = mistake is null ? "" : $"There can be variations as soon as this is right: {mistake}";

        if (mistake is not null)
        {
            return new VariationSet(text, firstChance, style, [.. Enumerable.Repeat(text, Count)]);
        }

        VariationMaker maker = new(text, style, document.Kept);
        VariationWishes wishes = Wishes;
        return new VariationSet(text, firstChance, style, [.. Enumerable.Range(firstChance, Count).AsParallel().AsOrdered().Select(number => maker.Make(number, wishes))]);
    }

    private void GoTo(int set)
    {
        shownSet = set;
        ShowOnCells();
    }

    private void ShowOnCells()
    {
        for (int index = 0; index < Count; index++)
        {
            cells[index] ??= new Cell(index, new EffectStage(backdrops, graphics, MostThings));
            cells[index].Text = Texts[index];

            // The look is known as soon as the view was described once.
            if (shownLook.Look is ArtStyle look)
            {
                EffectStage stage = cells[index].Stage;
                stage.Show(EffectDocument.Adjust(Texts[index], look.Name), look, shownLook.Backdrop, shownLook.Chance);
                stage.TakePlace(main!);
            }
        }
    }

    private void ShowKept(ToolScreen screen, EffectDocument shown)
    {
        screen.Heading("Leave as it is");

        for (int index = 0; index < keepable.Length; index++)
        {
            (string name, string key) = keepable[index];
            bool isKept = shown.Kept.Contains(key);
            screen.BeginNames(index);

            if (screen.CheckBox(name, ref isKept))
            {
                shown.Keep(key, isKept);
                mustMakeAgain = true;
            }

            screen.EndNames();
        }

        screen.Note("A single number is kept on the page \"Parts\": click its name.");
    }

    /// <summary>Whether a text is one of the variations, or what some of them were made from.</summary>
    private bool IsKnown(string text)
    {
        foreach (VariationSet set in sets)
        {
            if (set.Base == text || Array.IndexOf(set.Texts, text) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    private sealed record VariationSet(string Base, int Chance, ArtStyleName Style, string[] Texts);

    /// <summary>One of the nine with its own stage and picture.</summary>
    private sealed class Cell(int index, EffectStage stage)
    {
        private SpriteSheet? sheet;

        public string Name { get; } = $"Variation {index + 1}";

        public EffectStage Stage { get; } = stage;

        public DrawnPicture? Picture { get; private set; }

        public string Text { get; set; } = "";

        /// <summary>Gives the picture in the size in which it is shown. The old one is stretched while a window is being resized.</summary>
        public SpriteSheet Fit(GraphicsDevice graphics, int width, int height)
        {
            const float MostStretch = 0.1f;
            (int wantedWidth, int wantedHeight) = (Math.Clamp(width, 1, Image.MaximumSize), Math.Clamp(height, 1, Image.MaximumSize));

            if (sheet is null || Picture is null || IsFar(Picture.Texture.Width, wantedWidth) || IsFar(Picture.Texture.Height, wantedHeight))
            {
                Picture?.Dispose();
                Picture = new DrawnPicture(graphics, wantedWidth, wantedHeight);
                sheet = new SpriteSheet(Picture.Texture, pixelsPerUnit: 1f);
            }

            return sheet;

            static bool IsFar(int size, int wanted)
            {
                return MathF.Abs(size - wanted) > MathF.Max(1f, wanted * MostStretch);
            }
        }
    }
}
