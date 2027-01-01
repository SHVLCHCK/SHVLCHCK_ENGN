// 270101_code
// 270101_documentation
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
    Console.WriteLine($"Drew {count} pictures in {LibraryPictures.DataFolder}/{LibraryPictures.Folder}, and the page that shows them");
    return 0;
}
catch (ShvlchckException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
