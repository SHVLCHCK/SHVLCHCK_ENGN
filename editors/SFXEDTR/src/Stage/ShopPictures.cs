// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The pictures of the small shop: cards of the card game Call a Spade, and the chest of Deep Sett.</summary>
internal sealed class ShopPictures
{
    private readonly Func<Font> words;

    /// <param name="entry">What is known about the shop.</param>
    /// <param name="data">The data of the editor.</param>
    /// <param name="graphics">The connection to the graphics card.</param>
    /// <param name="words">Gives the letters of the words that fly.</param>
    public ShopPictures(ShopEntry entry, GameData data, GraphicsDevice graphics, Func<Font> words)
    {
        Entry = entry;
        this.words = words;
        Cards = Load(entry.CardPicture, 1f);
        Things = Load(entry.ThingsPicture, entry.ChestPixelsPerUnit);

        SpriteSheet Load(string name, float pixelsPerUnit)
        {
            return new SpriteSheet(graphics.CreateTexture(Image.Load(data, name), TextureFilter.Pixelated), pixelsPerUnit);
        }
    }

    public ShopEntry Entry { get; }

    public SpriteSheet Cards { get; }

    public SpriteSheet Things { get; }

    public float PixelsPerUnit => Entry.ChestPixelsPerUnit;

    public Font Words => words();

    /// <summary>Gives where a card is on its picture. There are three.</summary>
    public PixelRegion GetCard(int number)
    {
        return ToRegion(Entry.CardAreas[number % Entry.CardAreas.Count]);
    }

    /// <summary>Gives where the chest is on its picture.</summary>
    public PixelRegion GetChest(bool isOpen)
    {
        return ToRegion(isOpen ? Entry.OpenChest : Entry.ClosedChest);
    }

    private static PixelRegion ToRegion(IReadOnlyList<int> area)
    {
        return new PixelRegion(area[0], area[1], area[2], area[3]);
    }
}
