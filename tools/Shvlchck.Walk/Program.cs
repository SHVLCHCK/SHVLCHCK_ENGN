// 270101_code
// 270101_documentation
using System.Diagnostics;
using Shvlchck.Core;
using Shvlchck.Walk;
using Shvlchck.Walk.Playing;
using Shvlchck.Walk.Results;
using Shvlchck.Walk.Walks;

const int Good = 0;
const int NotAsBefore = 1;
const int CouldNotWalk = 2;

try
{
    return Run(WalkArguments.Read(args));
}
catch (Exception exception) when (exception is ArgumentException or WindowClosedException or ShvlchckException or IOException)
{
    Console.Error.WriteLine(exception.Message);
    return CouldNotWalk;
}

static int Run(WalkArguments arguments)
{
    WalkFolders folders = WalkFolders.Find();
    GoodResults goodResults = new(folders.Good);
    GameWalk[] walks = [new SpacesWalk(folders.SpacesSource), new StarterWalk()];

    if (!walks.Any(walk => walk.Stops.Any(stop => arguments.Includes(stop.Name))))
    {
        throw new ArgumentException($"There is no stop with this name. The stops are:\n{string.Join('\n', walks.SelectMany(walk => walk.Stops).Select(stop => stop.Name))}");
    }

    folders.Empty();
    Console.WriteLine("The games play by themselves in a window behind the others. You can go on with your work, but do not close the window.");
    Stopwatch clock = Stopwatch.StartNew();
    List<(string Name, IReadOnlyList<CheckedVisit> Visits)> games = [];

    foreach (GameWalk walk in walks)
    {
        Stop[] stops = [.. walk.Stops.Where(stop => arguments.Includes(stop.Name))];
        IReadOnlyList<Visit> visits = PlayedWindow.Walk(walk, stops, folders.Player, stop => Console.WriteLine($"{clock.Elapsed.TotalSeconds,4:0} s  {stop.Name}"));

        foreach (Visit visit in visits)
        {
            folders.SavePicture(visit);

            if (arguments.AcceptsResults && visit.Problems.Count == 0)
            {
                goodResults.Accept(visit);
            }
        }

        games.Add((walk.Name, [.. visits.Select(visit => VisitCheck.Check(visit, goodResults.Find(visit.Stop)))]));
    }

    TimeSpan duration = clock.Elapsed;
    File.WriteAllText(folders.Page, WalkPage.Write(games, duration));
    CheckedVisit[] all = [.. games.SelectMany(game => game.Visits)];
    Console.WriteLine(WalkReport.Write(all, folders.GetPicturePath, goodResults.GetPicturePath));
    Console.WriteLine($"\nIt took {duration.TotalSeconds:0} seconds. The page with all pictures: {folders.Page}");
    return all.All(visit => visit.IsGood) ? Good : NotAsBefore;
}
