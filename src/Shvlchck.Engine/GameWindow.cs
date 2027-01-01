// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Platform;

namespace Shvlchck.Engine;

/// <summary>The window that shows a game.</summary>
/// <remarks>A game that runs without a window, such as in a test, can use this too. It only remembers what the game asked for.</remarks>
public sealed class GameWindow
{
    private readonly PlatformWindow? window;
    private readonly LicenseNotices? licenses;

    /// <summary>The window for everything that a person has to do or gets, or null when nobody is there.</summary>
    private readonly PlatformWindow? player;

    /// <summary>The window for the keyboard, or null when nobody types.</summary>
    private readonly PlatformWindow? typist;

    private readonly List<FileQuestion> fileQuestions = [];
    private readonly List<string> unopenedFolders = [];
    private readonly List<string> unopenedWebPages = [];

    /// <param name="window">The window on the desktop, or null when there is none.</param>
    /// <param name="licenses">What <see cref="ShowLicenses"/> shows, or null when nobody is there to read it.</param>
    /// <param name="isPlayingRecording">
    /// Whether a recording plays in the window. The program then opens no windows for files and copies nothing, because the player who
    /// did that is not there.
    /// </param>
    /// <param name="isWatched">
    /// Whether a test plays in the window as a person would. It can type, but the rest is the same as for a recording, because somebody else
    /// uses the computer.
    /// </param>
    internal GameWindow(PlatformWindow? window, LicenseNotices? licenses, bool isPlayingRecording = false, bool isWatched = false)
    {
        this.window = window;
        this.licenses = licenses;
        player = isPlayingRecording || isWatched ? null : window;
        typist = isPlayingRecording ? null : window;
    }

    /// <summary>Gets or sets whether the game covers the whole screen.</summary>
    /// <remarks>The system can refuse a change. Read this again to find out, but the game does not have to care.</remarks>
    public bool IsFullScreen
    {
        get => window?.IsFullScreen ?? field;

        set
        {
            field = value;
            window?.IsFullScreen = value;
        }
    }

    /// <summary>Gets or sets whether nothing is heard while the player uses another program. Sounds and music go on unheard.</summary>
    /// <remarks>While the window is minimized, the sound always stops.</remarks>
    public bool IsSilentInBackground { get; set; }

    /// <summary>Gets or sets the text in the title bar, or null for the title of the game.</summary>
    /// <remarks>A program with several pages can say here which one is open. A game rarely needs it.</remarks>
    public string? TitleBarText
    {
        get;

        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            window?.SetTitle(value);
        }
    }

    /// <summary>Shows a folder in the program that the system has for folders, such as the one with the player's saved games.</summary>
    /// <remarks>
    /// The folder is made when it does not exist yet. Without a window, and while a recording plays, nothing opens and nothing is made. A
    /// test finds the path in <see cref="HeadlessGame{TGame}.OpenedFolders"/>.
    /// </remarks>
    /// <param name="folder">
    /// The whole path of the folder. For an empty one, which <see cref="PlayerFiles.Folder"/> is when the files are only in memory, nothing
    /// happens.
    /// </param>
    /// <returns>Whether it was opened, or would be if there was a window.</returns>
    public bool ShowFolder(string folder)
    {
        ArgumentNullException.ThrowIfNull(folder);

        if (folder.Length == 0)
        {
            return false;
        }

        if (player is null)
        {
            unopenedFolders.Add(folder);
            return true;
        }

        try
        {
            Directory.CreateDirectory(folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        return SystemDesktop.OpenFile(folder);
    }

    /// <summary>Shows a page on the web in the player's browser. Ask the player first, because the game goes behind another window.</summary>
    /// <remarks>
    /// Without a window, and while a recording plays, nothing opens. A test finds the address in
    /// <see cref="HeadlessGame{TGame}.OpenedWebPages"/>.
    /// </remarks>
    /// <param name="address">The whole address, such as "https://example.com/". Never one that comes from another player or the internet.</param>
    /// <returns>Whether it was opened, or would be if there was a window.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when it is not a whole address that begins with http:// or https://. The system would start programs for some other addresses.
    /// </exception>
    public bool ShowWebPage(string address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (!Uri.TryCreate(address, UriKind.Absolute, out Uri? page) || (page.Scheme != Uri.UriSchemeHttps && page.Scheme != Uri.UriSchemeHttp))
        {
            throw new ArgumentException($"'{address}' is no page on the web. Its address must begin with https:// or http://.", nameof(address));
        }

        if (player is null)
        {
            unopenedWebPages.Add(address);
            return true;
        }

        return SystemDesktop.OpenWebPage(page.AbsoluteUri);
    }

    /// <summary>Shows the licenses of the software inside the exported game, in the player's text program.</summary>
    /// <remarks>
    /// Players must be able to read them, so every game needs a key or a line in a menu that calls this. A game that runs without
    /// a window shows nothing. Before a game is exported, the text only says so.
    /// </remarks>
    public void ShowLicenses()
    {
        licenses?.Show();
    }

    /// <summary>
    /// Gets or sets what the keyboard is for. It is <see cref="TypingMode.Off"/> at the start, and most games never change that.
    /// </summary>
    /// <remarks>
    /// Set it in every step to what the program needs now, such as <see cref="TypingMode.Text"/> while the cursor is in a field. It counts
    /// from the next step on, in which <see cref="InputState.Keystrokes"/> has what was typed.
    /// </remarks>
    public TypingMode Typing
    {
        get;

        set
        {
            field = value;
            typist?.Typing = value;
        }
    }

    /// <summary>Gets or sets whether closing the window only sets <see cref="InputState.WasCloseRequested"/>.</summary>
    /// <remarks>
    /// Use it only while something is not saved. The program asks the player and then calls <see cref="Close"/>. A program that does
    /// neither can no longer be closed in the usual way.
    /// </remarks>
    public bool AsksBeforeClosing { get; set; }

    /// <summary>Gets the text that the program copied last, or null when it copied none.</summary>
    /// <remarks>Tests look at it. What other programs copy is not here. It arrives in <see cref="InputState.Keystrokes"/> when it is pasted.</remarks>
    public string? CopiedText { get; private set; }

    /// <summary>Copies text, so that the player can paste it here and in other programs.</summary>
    /// <param name="text">The text.</param>
    public void CopyText(string text)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        CopiedText = text;

        if (player is not null)
        {
            Clipboard.Write(text);
        }
    }

    /// <summary>Opens the system's window for choosing a file, saving a file or choosing a folder.</summary>
    /// <remarks>
    /// The program goes on running. The answer is in <see cref="InputState.FileAnswers"/> of a later step, also when the player chose
    /// nothing. While one of these windows is open, another question is not asked.<br/>
    /// Without a window, and while a recording plays, nothing opens. A script gives the answer instead.
    /// </remarks>
    /// <param name="question">The question.</param>
    public void AskForFile(FileQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);

        if (player is null)
        {
            fileQuestions.Add(question);
        }
        else
        {
            player.AskForFile(question);
        }
    }

    /// <summary>What the program asked while nobody was there to answer.</summary>
    internal IReadOnlyList<FileQuestion> FileQuestions => fileQuestions;

    /// <summary>Finds out whether nothing should be heard now.</summary>
    internal bool IsSilentWhen(bool hasFocus)
    {
        return IsSilentInBackground && !hasFocus;
    }

    /// <summary>The folders that would have been opened if somebody was there.</summary>
    internal IReadOnlyList<string> UnopenedFolders => unopenedFolders;

    /// <summary>The addresses that would have been opened if there was a window.</summary>
    internal IReadOnlyList<string> UnopenedWebPages => unopenedWebPages;

    internal bool IsCloseRequested { get; private set; }

    /// <summary>Ends the game, as if the player had closed the window. The step that calls this is the last one.</summary>
    public void Close()
    {
        IsCloseRequested = true;
    }
}
