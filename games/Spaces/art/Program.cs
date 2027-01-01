// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Art;
using Shvlchck.Graphics;

// The squares are in art/pictures.json, and the pictures belong in the data folder of the game.
if (args is not [string gameFolder])
{
    Console.Error.WriteLine("Name the folder of the game, such as games/Spaces.");
    return 1;
}

try
{
    foreach ((string name, Image picture) in PlainPictures.Draw(gameFolder))
    {
        picture.SavePng(Path.Combine(gameFolder, "src", "data", name));
        Console.WriteLine($"Saved {name}.");
    }

    return 0;
}
catch (ShvlchckException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
