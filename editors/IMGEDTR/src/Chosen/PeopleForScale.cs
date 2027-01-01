// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The person who stands beside a large picture, so that somebody sees how large it is. There is one for each view.</summary>
internal sealed class PeopleForScale
{
    private readonly GraphicsDevice graphics;
    private readonly string name;
    private readonly float cartoonTilesHigh;
    private readonly Dictionary<PictureView, ShownPicture> people = [];
    private BackgroundWork<ReadPeople>? reading;

    public PeopleForScale(GameData data, LibraryPictures library, GraphicsDevice graphics, PictureMaker maker, ScalePerson person)
    {
        this.graphics = graphics;
        name = person.Picture;
        cartoonTilesHigh = person.CartoonTilesHigh;
        LibraryPicture picture = Find(library, name);
        LibraryPicture cartoon = Find(library, person.Cartoon);
        reading = new BackgroundWork<ReadPeople>(() =>
        {
            PictureContents contents = PictureContents.Read(data, picture);
            return new ReadPeople(
                maker.PreparePerson(contents, person.FromAbove),
                maker.PreparePerson(contents, person.FromTheSide),
                PictureContents.Read(data, cartoon).Figure ?? throw new ShvlchckException(
                    LibraryPictures.ErrorCode, $"'person.cartoon' in {EditorFile.FileName} is '{person.Cartoon}', which has no joints. Name another one."));
        });
    }

    public bool IsReading => reading is not null;

    /// <summary>The person on a map of cartoons, or null while it is read.</summary>
    public CartoonPerson? Cartoon { get; private set; }

    /// <summary>Says whether a picture is this person.</summary>
    public bool IsSame(LibraryPicture picture)
    {
        return picture.Name == name;
    }

    /// <summary>Gives the person for a view, or null when there is none or it is not read yet.</summary>
    public ShownPicture? Find(PictureView view)
    {
        return people.GetValueOrDefault(view);
    }

    public void Step()
    {
        if (reading is not { IsFinished: true })
        {
            return;
        }

        if (reading.Take(out _) is ReadPeople read)
        {
            people.Add(PictureView.FromAbove, read.FromAbove(graphics));
            people.Add(PictureView.FromTheSide, read.FromTheSide(graphics));
            Cartoon = new CartoonPerson(graphics, read.Cartoon, cartoonTilesHigh);
        }

        reading = null;
    }

    public void Wait()
    {
        reading?.Wait();
    }

    private static LibraryPicture Find(LibraryPictures library, string person)
    {
        return library.FindByName(person) ?? throw new ShvlchckException(
            LibraryPictures.ErrorCode, $"'person' in {EditorFile.FileName} has '{person}', but the library has no such picture. Name another one.");
    }

    /// <summary>What was read beside the program.</summary>
    private sealed record ReadPeople(PictureFinish FromAbove, PictureFinish FromTheSide, FigureContents Cartoon);
}
