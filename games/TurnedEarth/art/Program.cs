// 261227_code
// 261227_documentation
using Shvlchck.Core;

// The text files are in the folder art of the game, and the pictures belong in its data folder.
if (args is not [string gameFolder])
{
    Console.Error.WriteLine("Name the folder of the game, such as games/TurnedEarth.");
    return 1;
}

try
{
    Console.WriteLine($"Saved the pictures in {GameArt.Save(gameFolder)}");
    return 0;
}
catch (ShvlchckException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
