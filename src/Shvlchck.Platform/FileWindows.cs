// 261228_code
// 261228_documentation
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform;

/// <summary>What the player chose in one of the system's windows.</summary>
/// <param name="Question">The name of the question.</param>
/// <param name="Path">The whole path, or null when nothing was chosen.</param>
/// <param name="Problem">Why the system could not ask, or null when it could.</param>
internal readonly record struct FileWindowAnswer(string Question, string? Path, string? Problem);

/// <summary>Opens the system's windows for files, and collects the answers.</summary>
/// <remarks>
/// SDL answers later, and on Windows from a thread of its own. The answers wait in a queue, so that the program takes them on its own
/// thread.
/// </remarks>
internal sealed unsafe class FileWindows
{
    private readonly ConcurrentQueue<FileWindowAnswer> answers = [];

    /// <summary>1 while a window is open. The thread that answers changes it too.</summary>
    private int openCount;

    /// <summary>Gets whether the player still has to answer.</summary>
    public bool IsOpen => Volatile.Read(ref openCount) > 0;

    /// <summary>Opens a window, unless one is open already.</summary>
    public void Ask(FileQuestion question, SdlWindow* window)
    {
        if (Interlocked.CompareExchange(ref openCount, 1, 0) != 0)
        {
            return;
        }

        WaitingQuestion waiting = new(this, question);
        nint handle = GCHandle.ToIntPtr(GCHandle.Alloc(waiting));

        switch (question.Kind)
        {
            case FileQuestionKind.OpenFile:
                SdlPlatform.ShowOpenFileDialog(
                    &TakeAnswer, handle, window, waiting.Filters, waiting.FilterCount, question.StartPath, allowsMany: false);
                break;
            case FileQuestionKind.SaveFile:
                SdlPlatform.ShowSaveFileDialog(
                    &TakeAnswer, handle, window, waiting.Filters, waiting.FilterCount, question.StartPath);
                break;
            default:
                SdlPlatform.ShowOpenFolderDialog(&TakeAnswer, handle, window, question.StartPath, allowsMany: false);
                break;
        }
    }

    /// <summary>Gives the next answer that arrived, if there is one.</summary>
    public bool TryTakeAnswer(out FileWindowAnswer answer)
    {
        return answers.TryDequeue(out answer);
    }

    /// <summary>Works out what the player chose.</summary>
    /// <param name="question">The question.</param>
    /// <param name="path">The path from the system, or null when the player closed the window.</param>
    internal static FileWindowAnswer CreateAnswer(FileQuestion question, string? path)
    {
        bool lacksEnding = path is not null
            && question.Kind == FileQuestionKind.SaveFile
            && question.Endings.Count > 0
            && !Path.HasExtension(path);

        if (!lacksEnding)
        {
            return new FileWindowAnswer(question.Name, path, null);
        }

        // The system asked about the name without the ending, so nobody has agreed to replace this file.
        string wholePath = path + question.Endings[0];
        return Path.Exists(wholePath)
            ? new FileWindowAnswer(
                question.Name,
                null,
                $"There is already a file named {Path.GetFileName(wholePath)}. To replace it, choose it in the list or type its whole name.")
            : new FileWindowAnswer(question.Name, wholePath, null);
    }

    /// <summary>SDL calls this, maybe on a thread of its own. An exception could not leave it, so nothing here may throw.</summary>
    /// <param name="userData">The handle from <see cref="Ask"/>.</param>
    /// <param name="paths">The chosen paths with a null at the end, or null when something went wrong.</param>
    /// <param name="filter">Which kind of file was chosen, which the engine does not use.</param>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    internal static void TakeAnswer(nint userData, byte** paths, int filter)
    {
        GCHandle handle = GCHandle.FromIntPtr(userData);
        WaitingQuestion waiting = (WaitingQuestion)handle.Target!;
        handle.Free();

        FileWindowAnswer answer = paths == null
            ? new FileWindowAnswer(waiting.Question.Name, null, DescribeError())
            : CreateAnswer(waiting.Question, Marshal.PtrToStringUTF8((nint)paths[0]));

        waiting.FreeFilters();
        waiting.Owner.answers.Enqueue(answer);
        Volatile.Write(ref waiting.Owner.openCount, 0);
    }

    private static string DescribeError()
    {
        string? details = Marshal.PtrToStringUTF8((nint)SdlPlatform.GetError());
        return string.IsNullOrEmpty(details)
            ? "The system could not open its window for files."
            : $"The system could not open its window for files. It says: {details}";
    }

    /// <summary>What has to stay in memory until the player answers.</summary>
    internal sealed class WaitingQuestion
    {
        public WaitingQuestion(FileWindows owner, FileQuestion question)
        {
            Owner = owner;
            Question = question;

            if (question.FilesName is not null && question.Endings.Count > 0)
            {
                Filters = (SdlFileFilter*)NativeMemory.Alloc((nuint)sizeof(SdlFileFilter));
                Filters->Name = Marshal.StringToCoTaskMemUTF8(question.FilesName);
                Filters->Pattern = Marshal.StringToCoTaskMemUTF8(string.Join(';', question.Endings.Select(ending => ending[1..])));
            }
        }

        public FileWindows Owner { get; }

        public FileQuestion Question { get; }

        public SdlFileFilter* Filters { get; private set; }

        public int FilterCount => Filters == null ? 0 : 1;

        public void FreeFilters()
        {
            if (Filters != null)
            {
                Marshal.FreeCoTaskMem(Filters->Name);
                Marshal.FreeCoTaskMem(Filters->Pattern);
                NativeMemory.Free(Filters);
                Filters = null;
            }
        }
    }
}
