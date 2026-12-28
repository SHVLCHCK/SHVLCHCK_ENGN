// 261228_code
// 261228_documentation
using Shvlchck.Editors.SFXEDTR.Art;

// The picture belongs in the editor's data folder, which is beside the folder of this program.
if (args is not [string folder])
{
    Console.Error.WriteLine("Name the folder for the picture, such as editors/SFXEDTR/src/data/art.");
    return 1;
}

IconArt.Draw().SavePng(Path.Combine(folder, "icon.png"));
Console.WriteLine($"Saved icon.png in {folder}");
return 0;
