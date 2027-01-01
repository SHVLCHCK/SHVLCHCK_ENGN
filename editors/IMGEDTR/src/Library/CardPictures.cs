// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>
/// The pictures on all cards. What is in sight is read first, beside the program, and then the rest, so that nothing is missing when somebody scrolls.
/// Each picture stands still until it is told to move.
/// </summary>
/// <param name="shelf">The library.</param>
/// <param name="graphics">The graphics card.</param>
/// <param name="maker">Makes the pictures.</param>
/// <param name="file">How many are read at once.</param>
internal sealed class CardPictures(PictureShelf shelf, GraphicsDevice graphics, PictureMaker maker, EditorFile file)
{
    private readonly Dictionary<string, CardPicture> pictures = new(StringComparer.Ordinal);
    private readonly List<CardPicture> reading = [];
    private readonly Queue<CardPicture> wanted = new();
    private readonly Queue<CardPicture> others = new();

    /// <summary>Whether a picture that was in sight is not finished yet, or any other one.</summary>
    public bool IsReading => reading.Count > 0 || wanted.Count > 0 || others.Count > 0;

    /// <summary>Gives the picture of a card that is in sight. It is null for a moment when it is new.</summary>
    public ShownPicture? Get(LibraryPicture picture)
    {
        CardPicture card = Find(picture);

        if (!card.IsAsked)
        {
            card.IsAsked = true;
            wanted.Enqueue(card);
        }

        return card.Shown;
    }

    /// <summary>Forgets the picture of a card that is gone, so that another one with the same name is read again.</summary>
    public void Forget(string name)
    {
        if (!pictures.Remove(name, out CardPicture? card))
        {
            return;
        }

        // It may wait to be read, which nobody needs any more.
        card.IsBegun = true;
        reading.Remove(card);
        card.Shown?.Dispose();
    }

    /// <summary>Reads these too as soon as nothing in sight is missing.</summary>
    public void ReadLater(IEnumerable<LibraryPicture> more)
    {
        foreach (LibraryPicture picture in more)
        {
            others.Enqueue(Find(picture));
        }
    }

    /// <summary>Lets a picture move in this step. Each one that is not named goes back to standing still.</summary>
    public void Move(LibraryPicture picture)
    {
        Find(picture).WantsToMove = true;
    }

    /// <summary>Goes on by one step, and takes over what was read.</summary>
    public void Step()
    {
        FinishSome();

        while (reading.Count < file.PicturesReadAtOnce && TakeNext() is CardPicture next)
        {
            GameData data = shelf.Data;
            LibraryPicture picture = next.Picture;
            next.Work = new BackgroundWork<PictureFinish>(() => maker.PrepareCard(PictureContents.Read(data, picture)));
            reading.Add(next);
        }

        foreach (CardPicture card in pictures.Values)
        {
            card.Step();
        }
    }

    /// <summary>Draws the pictures that are put together from parts. Call it before the picture of the window is drawn.</summary>
    public void Draw(float blend)
    {
        foreach (CardPicture card in pictures.Values)
        {
            card.Shown?.Draw(blend);
        }
    }

    /// <summary>Waits for the pictures that are read now. The next step takes them over.</summary>
    public void Wait()
    {
        foreach (CardPicture card in reading)
        {
            card.Work!.Wait();
        }
    }

    private void FinishSome()
    {
        int count = 0;

        for (int index = reading.Count - 1; index >= 0 && count < file.PicturesFinishedAtOnce; index--)
        {
            CardPicture card = reading[index];

            if (card.Work!.IsFinished)
            {
                // A picture with a mistake in its files stays empty. When it is chosen, the right side says what is wrong.
                card.Shown = card.Work.Take(out _)?.Invoke(graphics);
                card.Work = null;
                reading.RemoveAt(index);
                count++;
            }
        }
    }

    private CardPicture? TakeNext()
    {
        while (wanted.TryDequeue(out CardPicture? next) || others.TryDequeue(out next))
        {
            if (!next.IsBegun)
            {
                next.IsBegun = true;
                return next;
            }
        }

        return null;
    }

    private CardPicture Find(LibraryPicture picture)
    {
        if (!pictures.TryGetValue(picture.Name, out CardPicture? card))
        {
            card = new CardPicture(picture);
            pictures.Add(picture.Name, card);
        }

        return card;
    }

    private sealed class CardPicture(LibraryPicture picture)
    {
        private bool isMoving;

        public LibraryPicture Picture { get; } = picture;

        public bool IsAsked { get; set; }

        public bool IsBegun { get; set; }

        public bool WantsToMove { get; set; }

        public BackgroundWork<PictureFinish>? Work { get; set; }

        public ShownPicture? Shown { get; set; }

        public void Step()
        {
            if (WantsToMove)
            {
                Shown?.Step();
            }
            else if (isMoving)
            {
                Shown?.GoToStill();
            }

            isMoving = WantsToMove;
            WantsToMove = false;
        }
    }
}
