// 270101_code
// 261228_documentation
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PixelArt;
using Shvlchck.PixelArt.Drawing;
using Shvlchck.PixelArt.Files;
using Shvlchck.PixelArt.People;
using Shvlchck.PixelArt.Puppets;

namespace Shvlchck.Editors.SFXEDTR.Art;

/// <summary>
/// Draws the figure of the training ground with each weapon, and writes down where the weapon is in each picture. The figure is the heroine of
/// Turned Earth, and a weapon takes the place of the shovel in her hands.
/// </summary>
internal static class Fighter
{
    private const string Name = "fighter";
    private const int SheetColumns = 24;
    private const float PixelsPerUnit = 32f;

    /// <summary>The motion with the shovel itself, whose shape is in the file of the figure.</summary>
    private const string OwnTool = "shovel";

    public static void Save(string textFolder, string dataFolder)
    {
        using GameData texts = GameData.OpenFolder(textFolder);
        PuppetFile puppet = texts.Read(PuppetFile.FileName, PuppetFile.Format);
        ColorsFile colors = texts.Read(ColorsFile.FileName, ColorsFile.Format);
        IReadOnlyDictionary<string, Motion> motions = new MotionLibrary([Name]).Read(texts);
        JsonElement weapons = JsonDocument.Parse(texts.ReadBytes("weapons.json")).RootElement.GetProperty("weapons");
        View right = View.Four.First(view => view.Name == "right");
        FrameSize frame = puppet.Sheets[Name];
        CellCollector cells = new(frame, SheetColumns, isDense: true);
        List<SheetMotion> drawn = [];
        List<string> places = [];

        foreach (Motion motion in motions.Values.OrderBy(motion => motion.Name, StringComparer.Ordinal))
        {
            PuppetFile armed = motion.Name == OwnTool ? puppet : Arm(puppet, weapons.GetProperty(motion.Name));
            (float Picture, float Degrees, float Length)[] lash = motion.Name == OwnTool ? [] : ReadLash(weapons.GetProperty(motion.Name));
            PosedPicture[] poses = [.. new PuppetPlayer(armed, motions, right).Play(motion.Name).Take(motion.CountFrames(right))];
            PersonPainter painter = new(armed, colors, frame);
            Image[] pictures = [.. poses.AsParallel().AsOrdered().Select(painter.Draw)];
            drawn.Add(new SheetMotion(motion.Name, new SeenTiming(motion, right, motions), cells.Add(pictures)));
            places.Add($"    \"{motion.Name}\": [{string.Join(", ", poses.Select((pose, picture) => WritePlaces(pose, armed, lash, picture)))}]");
        }

        MotionSheet sheet = new(cells.Join(), frame, drawn);
        sheet.Picture.SavePng(Path.Combine(dataFolder, "art", $"{Name}.png"));
        string animations = AnimationText.Write(sheet, Name).Replace("../../../../../../schemas", "../../../../../schemas", StringComparison.Ordinal);
        File.WriteAllText(Path.Combine(dataFolder, "animations", $"{Name}.json"), animations);
        File.WriteAllText(
            Path.Combine(dataFolder, "weapon-places.json"),
            $"{{\n  \"$schema\": \"../schemas/weapon-places.schema.json\",\n  \"formatVersion\": 1,\n  \"weapons\": {{\n{string.Join(",\n", places)}\n  }}\n}}\n",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static PuppetFile Arm(PuppetFile puppet, JsonElement weapon)
    {
        SolidPart shape = new()
        {
            Layers = weapon.GetProperty("layers").Deserialize(ArtJson.Default.IReadOnlyListSolidLayer)!,
            Pixels = [],
        };
        return puppet with { Shovel = puppet.Shovel with { Length = weapon.GetProperty("length").GetSingle(), Shape = shape } };
    }

    /// <summary>Reads where the end of a whip is: at which picture, in which direction and how far from the hand.</summary>
    private static (float Picture, float Degrees, float Length)[] ReadLash(JsonElement weapon)
    {
        return weapon.TryGetProperty("lash", out JsonElement lash)
            ? [.. lash.EnumerateArray().Select(key => (key[0].GetSingle(), key[1].GetSingle(), key[2].GetSingle()))]
            : [];
    }

    private static Vector2 FindEndOfLash((float Picture, float Degrees, float Length)[] lash, int picture)
    {
        int next = Math.Max(Array.FindIndex(lash, key => key.Picture >= picture), 1);
        (float Picture, float Degrees, float Length) from = lash[next - 1];
        (float Picture, float Degrees, float Length) to = lash[next];
        float share = (picture - from.Picture) / (to.Picture - from.Picture);
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(float.Lerp(from.Degrees, to.Degrees, share)));
        return new Vector2(cosine, sine) * float.Lerp(from.Length, to.Length, share);
    }

    /// <summary>
    /// Writes where the hand and the tip are, in units from the feet: to the right and up. For a whip, the tip is the end of its lash, and the end of
    /// its handle comes after it.
    /// </summary>
    private static string WritePlaces(
        PosedPicture pose, PuppetFile puppet, (float Picture, float Degrees, float Length)[] lash, int picture)
    {
        Axes weapon = pose.Skeleton.Shovel;
        Vector2 hand = Project(weapon.Place) / PixelsPerUnit;
        Vector2 tip = Project(weapon.GetPlace(new Vector3(puppet.Shovel.Length, 0f, 0f))) / PixelsPerUnit;
        string end = lash.Length == 0 ? "" : string.Create(CultureInfo.InvariantCulture, $", {tip.X:0.###}, {tip.Y:0.###}");
        tip = lash.Length == 0 ? tip : hand + FindEndOfLash(lash, picture);
        return string.Create(CultureInfo.InvariantCulture, $"[{hand.X:0.###}, {hand.Y:0.###}, {tip.X:0.###}, {tip.Y:0.###}{end}]");

        Vector2 Project(Vector3 place)
        {
            return new Vector2(place.X, place.Y - (puppet.Slant * place.Z));
        }
    }
}
