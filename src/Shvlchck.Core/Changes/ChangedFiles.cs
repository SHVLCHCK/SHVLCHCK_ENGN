// 261230_code
// 261230_documentation
using System.Security.Cryptography;
using Shvlchck.Core.Data;

namespace Shvlchck.Core.Changes;

/// <summary>
/// The data of a game together with the files that a player changed. A changed file counts instead of the game's own until it turns out
/// to have a mistake. It is then put aside for as long as the game runs.
/// </summary>
/// <param name="original">The game's own files. The caller disposes them.</param>
internal sealed class ChangedFiles(IDataSource original) : IDataSource
{
    private readonly Lock changing = new();
    private readonly HashSet<string> gameNames = new(original.FileNames, StringComparer.Ordinal);

    /// <summary>The folders, with the one that counts first in front.</summary>
    private readonly List<ChangedFolder> folders = [];

    private readonly List<ChangeProblem> problems = [];

    /// <summary>The files that were read and are different from the game's own. Only these can be the cause of a problem.</summary>
    private readonly HashSet<string> usedNames = new(StringComparer.Ordinal);

    /// <summary>What each <see cref="ReadChecked"/> that runs on a thread has read, with the innermost one on top.</summary>
    private readonly ThreadLocal<Stack<HashSet<string>>> readsOfThread = new(() => new Stack<HashSet<string>>());

    /// <summary>The names of all files, also of those that only the player has.</summary>
    public DataFileIndex Index { get; private set; } = new(original.FileNames);

    public IReadOnlyCollection<string> FileNames => Index.Names;

    /// <summary>Everything that was put aside so far, and why.</summary>
    public IReadOnlyList<ChangeProblem> Problems
    {
        get
        {
            lock (changing)
            {
                return [.. problems];
            }
        }
    }

    /// <summary>The number of <see cref="Problems"/>. It only ever grows.</summary>
    public int ProblemCount => problems.Count;

    /// <summary>Lets the files of a folder count before all others.</summary>
    /// <param name="path">The path of the folder, which exists.</param>
    /// <param name="displayName">What players call it.</param>
    /// <param name="leftOut">Files in it that do not count, or null when all do.</param>
    public void Add(string path, string displayName, IEnumerable<string>? leftOut = null)
    {
        lock (changing)
        {
            ChangedFolder folder = ChangedFolder.Open(path, displayName, gameNames, problems);

            foreach (string name in leftOut ?? [])
            {
                folder.Forget(name);
            }

            folders.Insert(0, folder);
            MakeIndex();
        }
    }

    /// <summary>Lets the files of a folder count no more, because the folder is about to go.</summary>
    public void Remove(string displayName)
    {
        lock (changing)
        {
            folders.RemoveAll(folder => folder.DisplayName == displayName);
            MakeIndex();
        }
    }

    public void AddProblem(ChangeProblem problem)
    {
        lock (changing)
        {
            problems.Add(problem);
        }
    }

    public byte[] Read(string name)
    {
        lock (changing)
        {
            while (FindFolder(name) is ChangedFolder folder)
            {
                if (TryRead(folder, name) is byte[] contents)
                {
                    RememberUse(name, contents);
                    return contents;
                }
            }

            // Only the player had it, and it cannot be read.
            Index.ThrowIfMissing(name);
        }

        return original.Read(name);
    }

    public string Describe(string name)
    {
        lock (changing)
        {
            return FindFolder(name) is ChangedFolder folder ? $"{folder.DisplayName}/{name}" : original.Describe(name);
        }
    }

    /// <summary>
    /// Runs code that reads files and finds mistakes in them. When a changed file has one, it is put aside, and the code runs again.
    /// </summary>
    public T ReadChecked<T>(Func<T> read)
    {
        Stack<HashSet<string>> reads = readsOfThread.Value!;

        while (true)
        {
            HashSet<string> names = new(StringComparer.Ordinal);
            reads.Push(names);

            try
            {
                return read();
            }
            catch (Exception exception)
            {
                // Whatever a changed file causes, the game's own one has to work.
                if (!TryPutAside(exception, names))
                {
                    throw;
                }
            }
            finally
            {
                reads.Pop();

                if (reads.TryPeek(out HashSet<string>? outer))
                {
                    outer.UnionWith(names);
                }
            }
        }
    }

    /// <summary>Puts aside what may have caused a problem: the changed files that it names, or else all that were read.</summary>
    /// <param name="exception">The problem.</param>
    /// <param name="names">The files that may have caused it, or null for all that were read so far.</param>
    /// <returns>False when no changed file can be the cause, so that trying again would not help.</returns>
    public bool TryPutAside(Exception exception, IReadOnlySet<string>? names = null)
    {
        lock (changing)
        {
            string[] used = [.. usedNames.Where(name => names?.Contains(name) != false && FindFolder(name) is not null)];

            if (used.Length == 0)
            {
                return false;
            }

            string[] named = [.. used.Where(name => IsNamedIn(exception.Message, name))];
            PutAside(named.Length > 0 ? named : used, ChangeProblem.Describe(exception));
            return true;
        }
    }

    public void Dispose()
    {
        readsOfThread.Dispose();
    }

    private void PutAside(string[] names, string reason)
    {
        problems.Add(new ChangeProblem(string.Join(", ", names.Order(StringComparer.Ordinal).Select(Describe)), reason));

        foreach (string name in names)
        {
            FindFolder(name)!.Forget(name);
            usedNames.Remove(name);
        }

        MakeIndex();
    }

    private ChangedFolder? FindFolder(string name)
    {
        return folders.Find(folder => folder.Has(name));
    }

    private byte[]? TryRead(ChangedFolder folder, string name)
    {
        try
        {
            return folder.Read(name);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            PutAside([name], $"The file cannot be read. {exception.Message}");
            return null;
        }
    }

    private void RememberUse(string name, byte[] contents)
    {
        if (gameNames.Contains(name) && SHA256.HashData(contents).AsSpan().SequenceEqual(original.GetChecksum(name)))
        {
            return;
        }

        usedNames.Add(name);

        if (readsOfThread.Value!.TryPeek(out HashSet<string>? reads))
        {
            reads.Add(name);
        }
    }

    private void MakeIndex()
    {
        Index = new DataFileIndex([.. gameNames, .. folders.SelectMany(folder => folder.Names)]);
    }

    /// <summary>Finds out whether a text names a file, and not only one in another folder whose name ends in the same way.</summary>
    private bool IsNamedIn(string text, string name)
    {
        for (int start = text.IndexOf(name, StringComparison.Ordinal); start >= 0; start = text.IndexOf(name, start + 1, StringComparison.Ordinal))
        {
            string before = text[..start];
            bool isWhole = before.Length == 0 || !IsPartOfName(before[^1]) || folders.Exists(folder => before.EndsWith(folder.DisplayName + "/", StringComparison.Ordinal));
            int end = start + name.Length;

            if (isWhole && (end == text.Length || !char.IsAsciiLetterOrDigit(text[end])))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsPartOfName(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character is '/' or '-' or '.' or '\\';
    }
}
