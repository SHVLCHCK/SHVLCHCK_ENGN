// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Manuals;

/// <summary>The pictures of a manual on the graphics card. Only those of the page that shows are there.</summary>
/// <remarks>
/// The library for manuals knows no graphics card, so both libraries that draw a manual compile this file into themselves.
/// </remarks>
/// <param name="manual">The manual.</param>
/// <param name="graphics">The graphics card.</param>
internal sealed class ManualPictures(GameManual manual, GraphicsDevice graphics) : IDisposable
{
    /// <summary>Most pictures are shown smaller than they are, and would flicker while they move without smaller copies.</summary>
    private const int SmallerCopies = 4;

    private readonly Dictionary<(string File, string Source), (float Width, float Height)> sizes = [];
    private readonly Dictionary<(string File, string Source), SpriteSheet> sheets = [];
    private PageLayout? shown;

    public void Dispose()
    {
        Clear();
    }

    /// <summary>Gives the size in which a picture is on the web page: its own, or the width that the manual says.</summary>
    public (float Width, float Height) Measure(ManualPage page, PictureText picture)
    {
        if (!sizes.TryGetValue((page.FileName, picture.Source), out (float Width, float Height) size))
        {
            PictureFile file = PictureFile.ReadSize(manual.Source.ReadPicture(page, picture))!;
            size = (file.Width, file.Height);
            sizes.Add((page.FileName, picture.Source), size);
        }

        return picture.Width is int width ? (width, size.Height * width / size.Width) : size;
    }

    /// <summary>Loads the pictures of a page, and frees those of the page before. A page that shows already costs nothing.</summary>
    public void Prepare(PageLayout layout)
    {
        if (!ReferenceEquals(layout, shown))
        {
            Change(layout);
            shown = layout;
        }
    }

    /// <summary>Gives a picture of the page that <see cref="Prepare"/> got last.</summary>
    public SpriteSheet Get(in PagePicture picture)
    {
        return sheets[(picture.File.FileName, picture.Picture.Source)];
    }

    /// <summary>Frees all pictures, such as when the player leaves the manual.</summary>
    public void Clear()
    {
        foreach (SpriteSheet sheet in sheets.Values)
        {
            sheet.Texture.Dispose();
        }

        sheets.Clear();
        shown = null;
    }

    /// <summary>It is not a part of <see cref="Prepare"/>, because the search in it makes garbage even when nothing is searched.</summary>
    private void Change(PageLayout layout)
    {
        HashSet<(string File, string Source)> needed = [.. layout.Pictures.Select(picture => (picture.File.FileName, picture.Picture.Source))];

        foreach ((string File, string Source) name in sheets.Keys.Where(name => !needed.Contains(name)).ToList())
        {
            sheets[name].Texture.Dispose();
            sheets.Remove(name);
        }

        foreach (PagePicture picture in layout.Pictures)
        {
            (string FileName, string Source) name = (picture.File.FileName, picture.Picture.Source);

            if (!sheets.ContainsKey(name))
            {
                Image image = Read(manual.Source.ReadPicture(picture.File, picture.Picture), name.Source);
                sheets.Add(name, new SpriteSheet(graphics.CreateTexture(image, TextureFilter.Smooth, SmallerCopies), pixelsPerUnit: 1f));
            }
        }
    }

    private static Image Read(byte[] content, string name)
    {
        if (!GifPicture.IsGif(content))
        {
            return Image.FromPng(content, name);
        }

        PicturePixels pixels = GifPicture.Read(content);
        Image image = new(pixels.Width, pixels.Height);

        for (int index = 0; index < pixels.Width * pixels.Height; index++)
        {
            ReadOnlySpan<byte> pixel = pixels.Values.AsSpan(index * 4, 4);
            image.SetPixel(index % pixels.Width, index / pixels.Width, ToColor(pixel));
        }

        return image;
    }

    private static Color ToColor(ReadOnlySpan<byte> pixel)
    {
        const float Largest = byte.MaxValue;
        return new Color(pixel[0] / Largest, pixel[1] / Largest, pixel[2] / Largest, pixel[3] / Largest);
    }
}
