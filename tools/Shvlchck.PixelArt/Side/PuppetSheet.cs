// 270101_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.PixelArt.Side.Drawing;
using Shvlchck.PixelArt.Side.Files;
using Shvlchck.PixelArt.Side.Puppets;
using Shvlchck.Graphics;

namespace Shvlchck.PixelArt.Side;

/// <summary>All pictures of a puppet, and the movements that they were made from.</summary>
/// <param name="Sheet">The pictures.</param>
/// <param name="Puppet">The sizes of the puppet.</param>
/// <param name="Motions">The movements, by name.</param>
internal sealed record PuppetSheet(MotionSheet Sheet, PuppetFile Puppet, IReadOnlyDictionary<string, Motion> Motions)
{
    /// <summary>Draws everything that the text files describe.</summary>
    /// <param name="data">The folder with the text files.</param>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public static PuppetSheet Draw(GameData data)
    {
        PuppetFile puppet = data.Read(PuppetFile.FileName, PuppetFile.Format);
        ColorsFile colors = data.Read(ColorsFile.FileName, ColorsFile.Format);
        IReadOnlyDictionary<string, Motion> motions = new MotionLibrary().Read(data);
        PuppetPlayer player = new(puppet, motions);
        PuppetPainter painter = new(puppet, colors);
        CellCollector cells = new(puppet.Frame);
        List<SheetMotion> drawn = [];

        foreach (string name in motions.Keys.Order(StringComparer.Ordinal))
        {
            IEnumerable<Image> pictures = player.Play(name).AsParallel().AsOrdered().Select(posed => DrawFrame(posed, painter, puppet, colors));
            drawn.Add(new SheetMotion(name, motions[name].File, cells.Add(pictures)));
        }

        return new PuppetSheet(new MotionSheet(cells.Join(), puppet.Frame, drawn), puppet, motions);
    }

    private static Image DrawFrame(PosedPicture posed, PuppetPainter painter, PuppetFile puppet, ColorsFile colors)
    {
        Image image = new(puppet.Frame.Width, puppet.Frame.Height);
        painter.Draw(posed).Paint(image, 0, 0, colors, posed.IsMirrored);
        return image;
    }
}
