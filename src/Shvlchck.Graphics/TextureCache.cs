// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>
/// Loads pictures while the game goes on, keeps those that were needed last, and frees the others. It is for games with more pictures than
/// fit into the memory, or than a player wants to wait for, such as hundreds of cards.
/// </summary>
/// <remarks>
/// Ask with <see cref="Find"/> for each picture in every frame that shows it, and call <see cref="Update"/> once in each step of the game.
/// A picture is there a moment after the game asked for the first time. Until then the game draws something else, such as the back of
/// the card. Never keep a texture for a later frame, because the cache may have freed it.<br/>
/// Without a window, such as in a test or with the command <c>run</c>, each picture is there at once, so that screenshots are always the same.<br/>
/// <code>
/// pictures.Update();                                             // In Update.
///
/// if (pictures.Find("cards/dragon.jpg") is Texture dragon)       // In Draw.
/// {
///     frame.Draw(new Sprite(new SpriteSheet(dragon, pixelsPerUnit: 100f)));
/// }
/// </code>
/// </remarks>
public sealed class TextureCache : IDisposable
{
    /// <summary>More would take the time that the game itself needs on a computer with few cores.</summary>
    private const int MostAtOnce = 3;

    /// <summary>Copying a picture to the graphics card takes about a millisecond, and only the game's own thread can do it.</summary>
    private const int MostCopiedPerUpdate = 2;

    /// <summary>After this many steps without a question, a picture is not on the screen any more, even if the game draws few frames.</summary>
    private const int StepsUntilUnused = 30;

    private const long BytesPerMegabyte = 1_000_000;

    private readonly GraphicsDevice graphics;
    private readonly GameData data;
    private readonly TextureCacheSettings settings;
    private readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);
    private readonly List<Entry> waiting = [];
    private readonly List<Entry> loading = [];
    private long step;
    private long bytes;
    private bool isDisposed;

    /// <summary>Creates a cache without any pictures.</summary>
    /// <param name="graphics">The graphics card, from the game's Load method.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="settings">How much it keeps, or null for the usual numbers.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when one of the settings is not possible.</exception>
    public TextureCache(GraphicsDevice graphics, GameData data, TextureCacheSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(data);
        this.graphics = graphics;
        this.data = data;
        this.settings = settings ?? new TextureCacheSettings();
        this.settings.ThrowIfImpossible();
    }

    /// <summary>Gets how many pictures are on the graphics card now.</summary>
    public int Count { get; private set; }

    /// <summary>Gets how much memory of the graphics card they take, in millions of bytes.</summary>
    public float Megabytes => (float)bytes / BytesPerMegabyte;

    /// <summary>Gets whether a picture that the game asked for is not there yet.</summary>
    public bool IsLoading => waiting.Count > 0 || loading.Count > 0;

    /// <summary>Gives a picture, or begins to load it. Those that the game asked for last are loaded first.</summary>
    /// <param name="fileName">The name of the PNG or JPG file, such as "cards/dragon.jpg".</param>
    /// <returns>The picture, which is good for this frame, or null while it is loading.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when a picture is missing or cannot be read. With a player, <see cref="Update"/> throws this a moment later.
    /// </exception>
    public Texture? Find(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ObjectDisposedException.ThrowIf(isDisposed, this);

        if (!entries.TryGetValue(fileName, out Entry? entry))
        {
            entry = new Entry(fileName);
            entries.Add(fileName, entry);
            waiting.Add(entry);
        }

        entry.LastAsked = step;

        if (entry.Texture is null && graphics.WaitsForPictures)
        {
            FinishLoading();
        }

        return entry.Texture;
    }

    /// <summary>Takes the pictures that are ready to the graphics card, and frees those that were not needed for the longest time. Call it once in each step.</summary>
    /// <exception cref="ShvlchckException">Thrown when a picture is missing or cannot be read.</exception>
    public void Update()
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);
        step++;
        TakeReady(MostCopiedPerUpdate);
        StartLoading();
        FreeUnused();
    }

    /// <summary>Waits until all pictures are there that the game asked for, such as behind a page that says that the game is loading.</summary>
    /// <exception cref="ShvlchckException">Thrown when a picture is missing or cannot be read.</exception>
    public void FinishLoading()
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);

        while (IsLoading)
        {
            StartLoading();
            Task.WaitAny([.. loading.Select(entry => entry.Work!)]);
            TakeReady(int.MaxValue);
        }
    }

    /// <summary>Frees all pictures. A game needs this only when it goes on without them.</summary>
    public void Dispose()
    {
        if (isDisposed)
        {
            return;
        }

        isDisposed = true;

        // The threads may still read the game's data, which could be closed next.
        ((IAsyncResult)Task.WhenAll(loading.Select(entry => entry.Work!))).AsyncWaitHandle.WaitOne();

        foreach (Entry entry in entries.Values)
        {
            entry.Texture?.Dispose();
        }

        entries.Clear();
        waiting.Clear();
        loading.Clear();
        Count = 0;
        bytes = 0;
    }

    private void StartLoading()
    {
        while (waiting.Count > 0 && loading.Count < MostAtOnce)
        {
            Entry next = TakeNext();
            string fileName = next.FileName;
            int smallerCopies = settings.SmallerCopies;
            next.Work = Task.Run(() => PreparedPicture.From(Image.Load(data, fileName), smallerCopies));
            loading.Add(next);
        }
    }

    /// <summary>Takes what the game asked for last. Of several, the first one comes first, so a page fills in its own order.</summary>
    private Entry TakeNext()
    {
        int best = 0;

        for (int index = 1; index < waiting.Count; index++)
        {
            if (waiting[index].LastAsked > waiting[best].LastAsked)
            {
                best = index;
            }
        }

        Entry entry = waiting[best];
        waiting.RemoveAt(best);
        return entry;
    }

    private void TakeReady(int most)
    {
        for (int index = 0; index < loading.Count && most > 0;)
        {
            Entry entry = loading[index];

            if (!entry.Work!.IsCompleted)
            {
                index++;
                continue;
            }

            loading.RemoveAt(index);
            Show(entry);
            most--;
        }
    }

    private void Show(Entry entry)
    {
        Task<PreparedPicture> work = entry.Work!;
        entry.Work = null;

        if (work.IsFaulted)
        {
            // The game can ask again, and then gets the same answer.
            entries.Remove(entry.FileName);
        }

        PreparedPicture picture = work.GetAwaiter().GetResult();
        entry.Texture = graphics.CreatePreparedTexture(picture, settings.Filter);
        entry.Bytes = picture.Levels.Sum(level => (long)level.Length * Image.BytesPerPixel);
        bytes += entry.Bytes;
        Count++;
    }

    private void FreeUnused()
    {
        while (bytes > settings.MostMegabytes * BytesPerMegabyte && FindOldest() is Entry oldest)
        {
            oldest.Texture!.Dispose();
            entries.Remove(oldest.FileName);
            bytes -= oldest.Bytes;
            Count--;
        }
    }

    /// <summary>Finds the picture that was not needed for the longest time, or null when all of them may be on the screen.</summary>
    private Entry? FindOldest()
    {
        Entry? oldest = null;

        foreach (Entry entry in entries.Values)
        {
            if (entry.Texture is not null && entry.LastAsked < step - StepsUntilUnused && entry.LastAsked < (oldest?.LastAsked ?? long.MaxValue))
            {
                oldest = entry;
            }
        }

        return oldest;
    }

    /// <summary>One picture, which first waits, is then loading, and at last has a texture.</summary>
    private sealed class Entry(string fileName)
    {
        public string FileName { get; } = fileName;

        /// <summary>Gets or sets the step in which the game asked for it last.</summary>
        public long LastAsked { get; set; }

        public Task<PreparedPicture>? Work { get; set; }

        public Texture? Texture { get; set; }

        public long Bytes { get; set; }
    }
}
