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
    private readonly Dictionary<PictureView, ShownPicture> people = [];
    private BackgroundWork<IReadOnlyDictionary<PictureView, PictureFinish>>? reading;

    public PeopleForScale(GameData data, LibraryPictures library, GraphicsDevice graphics, PictureMaker maker, ScalePerson person)
    {
        this.graphics = graphics;
        name = person.Picture;
        LibraryPicture picture = library.FindByName(name) ?? throw new ShvlchckException(
            LibraryPictures.ErrorCode, $"'person' in {EditorFile.FileName} is '{name}', but the library has no such picture. Name another one.");
        reading = new BackgroundWork<IReadOnlyDictionary<PictureView, PictureFinish>>(() =>
        {
            PictureContents contents = PictureContents.Read(data, picture);
            return new Dictionary<PictureView, PictureFinish>
            {
                [PictureView.FromAbove] = maker.PreparePerson(contents, person.FromAbove),
                [PictureView.FromTheSide] = maker.PreparePerson(contents, person.FromTheSide),
            };
        });
    }

    public bool IsReading => reading is not null;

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

        foreach ((PictureView view, PictureFinish finish) in reading.Take(out _) ?? new Dictionary<PictureView, PictureFinish>())
        {
            people.Add(view, finish(graphics));
        }

        reading = null;
    }

    public void Wait()
    {
        reading?.Wait();
    }
}
