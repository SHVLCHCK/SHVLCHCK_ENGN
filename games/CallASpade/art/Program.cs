// 261227_code
// 261227_documentation
using Shvlchck.Games.CallASpade.Art;

// The pictures belong in the game's data folder, which is beside the folder of this program.
if (args is not [string folder])
{
    Console.Error.WriteLine("Name the folder for the pictures, such as games/CallASpade/src/data/art.");
    return 1;
}

CardArt.Draw().SavePng(Path.Combine(folder, "cards.png"));
SignArt.Draw().SavePng(Path.Combine(folder, "signs.png"));
Console.WriteLine($"Saved cards.png and signs.png in {folder}");
return 0;
