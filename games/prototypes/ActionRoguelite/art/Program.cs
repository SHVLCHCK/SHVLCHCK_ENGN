// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Art;

// The text files are in the folder art of the game, and the pictures belong in its data folder.
if (args is not [string gameFolder])
{
    Console.Error.WriteLine("Name the folder of the game, such as games/prototypes/ActionRoguelite.");
    return 1;
}

try
{
    GameArt.Save(gameFolder);
    Console.WriteLine($"Saved the pictures in the data folder of {gameFolder}.");
    return 0;
}
catch (ShvlchckException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
