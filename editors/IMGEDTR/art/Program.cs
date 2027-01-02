// 270101_code
// 270101_documentation
using System.Diagnostics;
using Shvlchck.Core;
using Shvlchck.Editors.IMGEDTR.Art;
using Shvlchck.PictureLibrary;

// The first word is the folder of the engine, and the names of pictures can follow. Without them, all pictures are drawn.
if (args is not [string engineFolder, .. string[] names])
{
    Console.Error.WriteLine("Name the folder of the engine, such as a dot, and then the pictures to draw, or none for all of them.");
    return 1;
}

// The cartridge and the icon belong to the editor, and not to its library.
if (names is ["--cartridge"])
{
    string editor = Path.Combine(engineFolder, "editors/IMGEDTR");
    Directory.CreateDirectory(Path.Combine(editor, "img"));
    Directory.CreateDirectory(Path.Combine(editor, "src/data/art"));
    CartridgeArt.Draw(engineFolder).SavePng(Path.Combine(editor, "img/IMGEDTR-Cartridge.png"));
    IconArt.Draw().SavePng(Path.Combine(editor, "src/data/art/icon.png"));
    Console.WriteLine($"Drew the cartridge and the icon in {editor}.");
    return 0;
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
