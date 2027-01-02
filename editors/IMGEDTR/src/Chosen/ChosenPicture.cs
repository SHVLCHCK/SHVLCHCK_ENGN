// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>Gives an image other colors. It is called beside the program.</summary>
/// <param name="image">The image, which stays as it is.</param>
/// <param name="part">The movement or the piece that is in it, or null for all pieces together.</param>
internal delegate Image ImageRecolor(Image image, string? part);

/// <summary>The picture that is large on the right, with the movement or the piece that is chosen in it. It is read beside the program.</summary>
/// <param name="shelf">The library.</param>
/// <param name="graphics">The graphics card.</param>
/// <param name="maker">Makes the pictures.</param>
/// <param name="people">Who can stand beside it.</param>
internal sealed class ChosenPicture(PictureShelf shelf, GraphicsDevice graphics, PictureMaker maker, PeopleForScale people)
{
    private BackgroundWork<PictureContents>? reading;
    private BackgroundWork<MadePicture>? making;

    /// <summary>Whether the picture that is made goes on with the movement where the one before is.</summary>
    private bool isGoingOn;

    /// <summary>The same picture with other colors, for the one that shows.</summary>
    private BackgroundWork<Image>? changingImage;

    /// <summary>What changes the colors of the files, or null when they are right.</summary>
    private ImageRecolor? recolor;

    /// <summary>The movement or piece to begin with as soon as the picture is read.</summary>
    private string? firstPart;

    public LibraryPicture? Picture { get; private set; }

    /// <summary>The names of its movements or pieces. It is empty while it is read, and for a picture of one piece.</summary>
    public IReadOnlyList<string> Parts { get; private set; } = [];

    /// <summary>The movement or piece that shows, or null for all pieces together.</summary>
    public string? Part { get; private set; }

    public PictureContents? Contents { get; private set; }

    public ShownPicture? Shown { get; private set; }

    /// <summary>What is wrong with its files, or null.</summary>
    public string? Problem { get; private set; }

    public bool IsReading => reading is not null || making is not null || changingImage is not null || people.IsReading;

    /// <summary>The image in which only the colors were changed, or null when what shows is as in the files.</summary>
    public Image? ChangedImage { get; private set; }

    /// <summary>Whether other colors are on their way.</summary>
    public bool IsChangingImage => making is not null || changingImage is not null;

    /// <summary>
    /// Who stands beside it. It is nobody when only a game decides how large the picture is, and beside the same person.
    /// </summary>
    public ShownPicture? Person => Shown?.PixelsPerTile is null || Picture is null || people.IsSame(Picture) || IsCartoonFromTheSide(Picture.Card)
        ? null
        : people.Find(Picture.Card.View);

    /// <summary>Cartoons from the side belong to no map, so each game decides how large they are.</summary>
    private static bool IsCartoonFromTheSide(PictureCard card)
    {
        return card is { Style: PictureStyle.Cartoon, View: PictureView.FromTheSide };
    }

    /// <summary>Shows another picture, or none. The same one again changes nothing.</summary>
    /// <param name="picture">The picture.</param>
    /// <param name="part">The movement or the piece to begin with, or null for the one that says most about it.</param>
    public void Show(LibraryPicture? picture, string? part = null)
    {
        if (picture == Picture)
        {
            return;
        }

        Picture = picture;
        Parts = [];
        Part = null;
        Contents = null;
        Problem = null;
        making = null;
        changingImage = null;
        recolor = null;
        ChangedImage = null;
        Forget();
        firstPart = part;
        GameData data = shelf.Data;
        reading = picture is null ? null : new BackgroundWork<PictureContents>(() => PictureContents.Read(data, picture));
    }

    /// <summary>Chooses a movement or a piece.</summary>
    /// <param name="part">Its name, or null for all pieces together.</param>
    public void ShowPart(string? part)
    {
        Part = part;
        Make(isGoingOn: false);
    }

    /// <summary>Shows the same picture with other colors. The movement or the piece stays, and what moves goes on.</summary>
    /// <param name="contents">Its files.</param>
    /// <param name="recolor">What still changes the colors of these files, or null when they are right.</param>
    public void ShowAgain(PictureContents contents, ImageRecolor? recolor)
    {
        // Another drawing can have its parts at other places, so its image alone does not fit.
        bool isSameDrawing = contents == Contents && making is null && Shown is not null;
        Contents = contents;
        this.recolor = recolor;

        if (!isSameDrawing)
        {
            Make(isGoingOn: making is null || isGoingOn);
            return;
        }

        string? part = Part;
        changingImage = new BackgroundWork<Image>(() =>
        {
            Image image = PictureMaker.CutImage(contents, part);
            return recolor is null ? image : recolor(image, part);
        });
    }

    /// <summary>
    /// Takes over what was read, and frees the picture before. Call it before the page is described, because nothing may show that one afterwards.
    /// </summary>
    public void TakeOver()
    {
        people.Step();

        if (reading is { IsFinished: true })
        {
            Contents = reading.Take(out string? problem);
            Problem = problem;
            reading = null;

            if (Contents is not null)
            {
                Parts = PictureMaker.FindParts(Contents);
                ShowPart(firstPart is not null && Parts.Contains(firstPart) ? firstPart : PictureMaker.FindMovement(Contents));
            }
        }

        // The movement before goes on until the new one is there, so that nothing flickers.
        if (making is { IsFinished: true })
        {
            MadePicture? made = making.Take(out string? problem);
            Problem = problem;
            making = null;
            Replace(made);
        }

        if (changingImage is { IsFinished: true })
        {
            Image? image = changingImage.Take(out string? problem);
            Problem = problem;
            changingImage = null;

            if (image is not null)
            {
                Shown!.ChangeImage(graphics, image);
                ChangedImage = recolor is null ? null : image;
            }
        }
    }

    /// <summary>Lets the picture move on by one step.</summary>
    public void Step()
    {
        Shown?.Step();
    }

    public void Draw(float blend)
    {
        Shown?.Draw(blend);
    }

    /// <summary>Waits for what is read now. <see cref="TakeOver"/> in the next step finds it.</summary>
    public void Wait()
    {
        reading?.Wait();
        making?.Wait();
        changingImage?.Wait();
        people.Wait();
    }

    /// <summary>Begins to make the picture from its files, with the colors that count now.</summary>
    private void Make(bool isGoingOn)
    {
        PictureContents contents = Contents!;
        ImageRecolor? colors = recolor;
        string? part = Part;
        this.isGoingOn = isGoingOn;
        changingImage = null;
        making = new BackgroundWork<MadePicture>(
            () => new MadePicture(maker.PrepareChosen(contents, part), colors?.Invoke(PictureMaker.CutImage(contents, part), part)));
    }

    private void Replace(MadePicture? made)
    {
        ShownPicture? before = Shown;
        Shown = made?.Finish(graphics);
        ChangedImage = made?.ChangedImage;

        if (ChangedImage is not null)
        {
            Shown!.ChangeImage(graphics, ChangedImage);
        }

        if (isGoingOn && before is not null)
        {
            Shown?.GoOnFrom(before);
        }

        before?.Dispose();
    }

    private void Forget()
    {
        Shown?.Dispose();
        Shown = null;
    }

    /// <summary>What was made beside the program.</summary>
    /// <param name="Finish">Puts it on the graphics card.</param>
    /// <param name="ChangedImage">Its image with other colors, or null when it stays as in the files.</param>
    private sealed record MadePicture(PictureFinish Finish, Image? ChangedImage);
}
