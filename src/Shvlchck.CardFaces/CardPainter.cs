// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardFaces;

/// <summary>Draws the cards of a game as a data file says: frames of metal and stone, gems, crests, texts that always fit, numbers and marks.</summary>
/// <remarks>
/// It knows no rules and no names of a game. It works for flat cards and for cards in 3D, and everything stays sharp at every size.
/// <code>
/// painter = CardPainter.Load(start.Data, "card-faces.json", start.Graphics);      // In Load.
/// small = painter.Create("small", new CardFaceContent("Cave Bear") { Group = "forest", Cost = 3, Attack = 4, Health = 4 });
/// painter.Draw(frame, small, new CardFaceNow(shownCard.GetPose(frame.Blend), width: 1.6f) { Picture = picture });   // In Draw.
/// </code>
/// </remarks>
public sealed class CardPainter : IDisposable
{
    private readonly string fileName;
    private readonly CardFacesFile file;
    private readonly Font font;
    private readonly SignSheet signs;
    private readonly CardPartPainter partPainter;

    private CardPainter(string fileName, CardFacesFile file, Font font, SignSheet signs)
    {
        this.fileName = fileName;
        this.file = file;
        this.font = font;
        this.signs = signs;
        partPainter = new CardPartPainter(file, font, signs);
    }

    /// <summary>Gets what the file says, such as to list the names of its marks.</summary>
    public CardFacesFile File => file;

    /// <summary>Gets how high a card is for a width of 1.</summary>
    public float HeightOfWidth => file.Height / file.Width;

    /// <summary>
    /// Gets or sets whether the table stands upright in the world while poses, lights and viewers still say where things are on a lying
    /// one. It is for effects, in which up is up in the picture. Turn the camera with <see cref="Pose.StandUp()"/> too, and the picture stays
    /// the same.
    /// </summary>
    public bool IsTableUpright { get; set; }

    /// <summary>Gets the font of the cards, such as for texts beside them.</summary>
    public Font Font => font;

    /// <summary>Gets the signs of the cards, such as for an explanation of the keywords.</summary>
    public SignSheet Signs => signs;

    /// <summary>Reads and checks a file, its font and its signs.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as "card-faces.json".</param>
    /// <param name="graphics">The graphics card, or null only to measure the texts, such as in a test.</param>
    /// <returns>The faces. Free them with <see cref="Dispose"/> when no card is drawn anymore.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake.</exception>
    public static CardPainter Load(GameData data, string fileName, GraphicsDevice? graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        CardFacesFile file = data.ReadChecked(() => data.Read(fileName, CardFacesFile.Format));
        SignSheet signs = SignSheet.Load(data, file.Signs, graphics);

        try
        {
            CardFacesChecker.Check(fileName, file, signs);
            return new CardPainter(fileName, file, Font.LoadSharp(data, file.Font, graphics), signs);
        }
        catch
        {
            signs.Dispose();
            throw;
        }
    }

    /// <summary>Gives a pose for a card that stands upright and faces a flat camera, such as on a page with one large card.</summary>
    /// <param name="position">The middle of the card.</param>
    /// <param name="scale">How large it is, compared with its usual size.</param>
    public static Pose StandUp(Vector3 position, float scale = 1f)
    {
        return new Pose(position, Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2f), scale);
    }

    /// <summary>Says whether one sees the front of a card from a place.</summary>
    /// <param name="pose">Where the card is. Its front is up when it is not turned.</param>
    /// <param name="viewer">The place of the camera.</param>
    public static bool IsFrontSeen(in Pose pose, Vector3 viewer)
    {
        return Vector3.Dot(Vector3.Transform(Vector3.UnitY, pose.Rotation), viewer - pose.Position) >= 0f;
    }

    /// <summary>Makes one side of a card. Its texts are measured here, so make it once and keep it.</summary>
    /// <param name="face">The name of the face in the file, such as small.</param>
    /// <param name="content">What is printed on the card.</param>
    /// <returns>The side. <see cref="CardFace.TooLongTexts"/> says whether all of it can be read.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file has no such face, group or grade. The message lists those it has.</exception>
    public CardFace Create(string face, CardFaceContent content)
    {
        ArgumentNullException.ThrowIfNull(face);
        ArgumentNullException.ThrowIfNull(content);

        if (!file.Faces.TryGetValue(face, out IReadOnlyList<CardPart>? parts))
        {
            throw CardStyleFinder.CreateMistake(fileName, "face", face, file.Faces.Keys);
        }

        CardStyleFinder style = new(fileName, file, signs, content.Group, content.Grade);
        Dictionary<string, (ReadyPart[], ReadyPart[])> marks = [];

        foreach ((string name, CardMark mark) in file.Marks ?? new Dictionary<string, CardMark>())
        {
            marks.Add(name, (CreateParts(mark.Below ?? [], content, style), CreateParts(mark.Above ?? [], content, style)));
        }

        return new CardFace(fileName, face, content, CreateParts(parts, content, style), marks);
    }

    /// <summary>Draws one side of a card.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="face">The side.</param>
    /// <param name="now">Where the card is, and what changed since it was printed.</param>
    /// <exception cref="ShvlchckException">Thrown when the file has no mark or sign with a name in <paramref name="now"/>.</exception>
    public void Draw(Frame frame, CardFace face, in CardFaceNow now)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(face);
        NumberCheck.ThrowIfNotAboveZero(now.Width, nameof(now.Width));
        NumberCheck.ThrowIfNotPart(now.Strength, nameof(now.Strength));

        CardFaceNow shown = IsTableUpright
            ? now with { Pose = now.Pose.StandUp(), LightPlace = now.LightPlace is Vector3 light ? Pose.StandUp(light) : null }
            : now;
        frame.BeginTogether(shown.Pose.Position);

        try
        {
            partPainter.Draw(frame, face, shown);
        }
        finally
        {
            frame.EndTogether();
        }
    }

    /// <summary>Draws the side of a card that one sees, such as while the card is turned over.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="front">The side that is up when the card is not turned.</param>
    /// <param name="back">The other side.</param>
    /// <param name="now">Where the card is, and what changed since it was printed. Marks are drawn on both sides.</param>
    /// <param name="viewer">The place of the camera.</param>
    public void Draw(Frame frame, CardFace front, CardFace back, in CardFaceNow now, Vector3 viewer)
    {
        bool isFrontSeen = IsFrontSeen(now.Pose, viewer);
        Draw(frame, isFrontSeen ? front : back, isFrontSeen ? now : now with { Pose = now.Pose.TurnOver() });
    }

    /// <summary>Draws the shadow of a card on the table below it. Draw it in a lower layer than the cards, or before all of them.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="face">The card. Its group and grade decide the color.</param>
    /// <param name="now">Where the card is. Only its pose, width, strength and layer count.</param>
    /// <param name="tableHeight">How high the top of the table is.</param>
    public void DrawShadow(Frame frame, CardFace face, in CardFaceNow now, float tableHeight = 0f)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(face);

        if (file.Shadow is CardShadow shadow)
        {
            CardStyleFinder style = new(fileName, file, signs, face.Content.Group, face.Content.Grade);
            partPainter.DrawShadow(frame, shadow, style, now, tableHeight, IsTableUpright);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        font.Dispose();
        signs.Dispose();
    }

    private ReadyPart[] CreateParts(IReadOnlyList<CardPart> parts, CardFaceContent content, CardStyleFinder style)
    {
        return [.. parts.Select(part => ReadyPart.Create(part, content, style, font)).OfType<ReadyPart>()];
    }
}
