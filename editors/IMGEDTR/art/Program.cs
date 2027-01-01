// 270101_code
// 270101_documentation
using System.Diagnostics;
using Shvlchck.Core;
using Shvlchck.PictureLibrary;

// The first word is the folder of the engine, and the names of pictures can follow. Without them, all pictures are drawn.
if (args is not [string engineFolder, .. string[] names])
{
    Console.Error.WriteLine("Name the folder of the engine, such as a dot, and then the pictures to draw, or none for all of them.");
    return 1;
}

try
{
    int count = LibraryWriter.Save(engineFolder, names);
    Console.WriteLine($"Drew {count} {(count == 1 ? "picture" : "pictures")} in {LibraryPictures.DataFolder}/{LibraryPictures.Folder}, and made the page that shows them.");
}
catch (ShvlchckException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}

return MakeWebPages(engineFolder);

// The command of the engine makes the web pages of every manual. It says itself what it did, or what is wrong.
static int MakeWebPages(string engineFolder)
{
    ProcessStartInfo command = new("dotnet", ["run", "--project", "tools/Shvlchck.Cli", "--", "manual", "."])
    {
        WorkingDirectory = Path.GetFullPath(engineFolder),
    };
    using Process process = Process.Start(command)!;
    process.WaitForExit();
    return process.ExitCode;
}
