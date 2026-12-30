// 261229_code
// 261228_documentation
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The pictures on the cards. Each is drawn once and then stands still, and only the one under the mouse moves.</summary>
internal sealed class CardPictures(GraphicsDevice graphics, Backdrops backdrops, EditorFile file)
{
    private readonly Dictionary<string, CardPicture> pictures = new(StringComparer.Ordinal);
    private readonly Queue<CardPicture> waiting = new();
    private readonly EffectStage stillStage = new(backdrops, graphics) { ViewHeight = backdrops.File.CardViewHeight, ShowsTexts = false };
    private readonly EffectStage movingStage = new(backdrops, graphics) { ViewHeight = backdrops.File.CardViewHeight, ShowsTexts = false };
    private CardPicture? moving;

    public bool IsCalm { get; set; }

    /// <summary>Gives the picture of an effect. It is empty for a moment when it is new.</summary>
    public SpriteSheet GetPicture(ShelfEffect effect)
    {
        if (!pictures.TryGetValue(effect.Name, out CardPicture? picture))
        {
            picture = new CardPicture(new DrawnPicture(graphics, file.CardPictureWidth, file.CardPictureHeight));
            pictures.Add(effect.Name, picture);
        }

        // The file was changed or read again.
        if (picture.Effect != effect)
        {
            picture.Effect = effect;
            waiting.Enqueue(picture);
        }

        return picture.Sheet;
    }

    /// <summary>Lets one card play, or none.</summary>
    public void Step(ShelfEffect? hovered)
    {
        CardPicture? wanted = hovered is null ? null : pictures.GetValueOrDefault(hovered.Name);

        if (wanted != moving)
        {
            if (moving is not null)
            {
                waiting.Enqueue(moving);
            }

            moving = wanted;

            if (wanted is not null)
            {
                Show(movingStage, wanted.Effect!);
            }
        }

        if (moving is not null)
        {
            movingStage.IsCalm = IsCalm;
            movingStage.Step(speed: 1f);
        }
    }

    /// <summary>Draws the pictures that are new, and the one that moves. Call it before the window's picture needs them.</summary>
    public void Draw(float blend)
    {
        for (int count = 0; count < file.CardPicturesAtOnce && waiting.TryDequeue(out CardPicture? picture); count++)
        {
            if (picture != moving)
            {
                Show(stillStage, picture.Effect!);
                stillStage.GoToStill();
                stillStage.DrawInto(picture.Drawn);
            }
        }

        if (moving is not null)
        {
            movingStage.DrawInto(moving.Drawn, blend);
        }
    }

    private static void Show(EffectStage stage, ShelfEffect effect)
    {
        ArtStyleName style = effect.File.Style;
        stage.Show(EffectText.Adjust(effect.Contents, style), ArtStyle.Get(style), EffectStage.FindBackdrops(effect.File)[0], chance: 1);
    }

    private sealed class CardPicture(DrawnPicture drawn)
    {
        public DrawnPicture Drawn { get; } = drawn;

        public SpriteSheet Sheet { get; } = new(drawn.Texture, pixelsPerUnit: 1f);

        public ShelfEffect? Effect { get; set; }
    }
}
