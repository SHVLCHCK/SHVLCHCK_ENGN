// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The picture that is large on the right, with the movement or the piece that is chosen in it. It is read beside the program.</summary>
/// <param name="data">The data with the library.</param>
/// <param name="graphics">The graphics card.</param>
/// <param name="maker">Makes the pictures.</param>
/// <param name="people">Who can stand beside it.</param>
internal sealed class ChosenPicture(GameData data, GraphicsDevice graphics, PictureMaker maker, PeopleForScale people)
{
    private BackgroundWork<PictureContents>? reading;
    private BackgroundWork<PictureFinish>? making;

    public LibraryPicture? Picture { get; private set; }

    /// <summary>The names of its movements or pieces. It is empty while it is read, and for a picture of one piece.</summary>
    public IReadOnlyList<string> Parts { get; private set; } = [];

    /// <summary>The movement or piece that shows, or null for all pieces together.</summary>
    public string? Part { get; private set; }

    public PictureContents? Contents { get; private set; }

    public ShownPicture? Shown { get; private set; }

    /// <summary>What is wrong with its files, or null.</summary>
    public string? Problem { get; private set; }

    public bool IsReading => reading is not null || making is not null || people.IsReading;

    /// <summary>
    /// Who stands beside it. It is nobody when only a game decides how large the picture is, and beside the same person.
    /// </summary>
    public ShownPicture? Person => Shown?.PixelsPerTile is null || Picture is null || people.IsSame(Picture) ? null : people.Find(Picture.Card.View);

    /// <summary>Shows another picture, or none. The same one again changes nothing.</summary>
    public void Show(LibraryPicture? picture)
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
        Forget();
        reading = picture is null ? null : new BackgroundWork<PictureContents>(() => PictureContents.Read(data, picture));
    }

    /// <summary>Chooses a movement or a piece.</summary>
    /// <param name="part">Its name, or null for all pieces together.</param>
    public void ShowPart(string? part)
    {
        Part = part;
        PictureContents contents = Contents!;
        making = new BackgroundWork<PictureFinish>(() => maker.PrepareChosen(contents, part));
    }

    /// <summary>Goes on by one step, and takes over what was read.</summary>
    public void Step()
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
                ShowPart(PictureMaker.FindMovement(Contents));
            }
        }

        // The movement before goes on until the new one is there, so that nothing flickers.
        if (making is { IsFinished: true })
        {
            PictureFinish? made = making.Take(out string? problem);
            Problem = problem;
            making = null;
            Forget();
            Shown = made?.Invoke(graphics);
        }

        Shown?.Step();
    }

    public void Draw(float blend)
    {
        Shown?.Draw(blend);
    }

    /// <summary>Waits for what is read now. The next step takes it over.</summary>
    public void Wait()
    {
        reading?.Wait();
        making?.Wait();
        people.Wait();
    }

    private void Forget()
    {
        Shown?.Dispose();
        Shown = null;
    }

}
