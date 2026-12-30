// 261229_code
// 261229_documentation
using System.Diagnostics;
using System.Globalization;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>Makes all pictures and animations of the manual, or those with a word in their name.</summary>
internal static class PictureTaker
{
    private const string OtherFolder = "--to";
    private const string Share = "--share";

    /// <summary>A graphics card is used by one thread of a program, so several copies of this program share the work.</summary>
    private static int CopyCount => Math.Clamp(Environment.ProcessorCount / 3, 1, 4);

    /// <returns>0, or 1 when something could not be made.</returns>
    public static int Run(string[] arguments)
    {
        List<string> words = [.. arguments];
        string? share = Take(words, Share);
        string? folder = Take(words, OtherFolder);
        List<(string Name, Action Make)> jobs = [.. ListJobs(folder).Where(job => IsWanted(job.Name, words))];

        if (share is not null)
        {
            int own = int.Parse(share, CultureInfo.InvariantCulture);
            return MakeAll([.. jobs.Where((_, index) => index % CopyCount == own)]);
        }

        return jobs.Count <= 1 ? MakeAll(jobs) : StartCopies(arguments);
    }

    private static string? Take(List<string> words, string name)
    {
        int index = words.IndexOf(name);

        if (index < 0)
        {
            return null;
        }

        string value = words[index + 1];
        words.RemoveRange(index, 2);
        return value;
    }

    private static bool IsWanted(string name, List<string> words)
    {
        return words.Count == 0 || words.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<(string Name, Action Make)> ListJobs(string? otherFolder)
    {
        string folder = otherFolder ?? ManualFiles.Folder;
        Directory.CreateDirectory(folder);

        foreach (ManualPicture picture in ManualPicture.All)
        {
            yield return (picture.File, () =>
            {
                using Studio studio = new();
                File.WriteAllBytes(Path.Combine(folder, picture.File), picture.Take(studio));
            });
        }

        foreach (MadePage page in MadePage.All)
        {
            yield return (page.File, () => File.WriteAllText(Path.Combine(folder, page.File), page.Write()));
        }

        foreach (Walkthrough walkthrough in Walkthrough.All)
        {
            yield return (walkthrough.Page, () => Follow(walkthrough, folder, keepsResult: otherFolder is null));
        }
    }

    private static void Follow(Walkthrough walkthrough, string folder, bool keepsResult)
    {
        using Studio studio = new();
        walkthrough.Follow(new Walk(studio, (step, picture) => File.WriteAllBytes(Path.Combine(folder, walkthrough.FindPicture(step)), PngFile.Write(picture))));

        if (keepsResult)
        {
            File.WriteAllText(walkthrough.ResultFile, studio.Hand.Document.History.Current);
        }
    }

    private static int StartCopies(string[] arguments)
    {
        Process[] copies =
        [
            .. Enumerable.Range(0, CopyCount).Select(own =>
                Process.Start(Environment.ProcessPath!, [.. arguments, Share, own.ToString(CultureInfo.InvariantCulture)])),
        ];

        foreach (Process copy in copies)
        {
            copy.WaitForExit();
        }

        return copies.All(copy => copy.ExitCode == 0) ? 0 : 1;
    }

    private static int MakeAll(IReadOnlyList<(string Name, Action Make)> jobs)
    {
        int mistakes = 0;

        foreach ((string name, Action make) in jobs)
        {
            Stopwatch watch = Stopwatch.StartNew();

            try
            {
                make();
                Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{name}: {watch.Elapsed.TotalSeconds:0.0} s"));
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or NullReferenceException or Core.ShvlchckException)
            {
                // The other pictures can still be made.
                mistakes++;
                Console.Error.WriteLine($"{name}: {exception}");
            }
        }

        return mistakes == 0 ? 0 : 1;
    }
}
