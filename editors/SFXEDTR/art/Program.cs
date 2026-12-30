// 261228_code
// 261228_documentation
using Shvlchck.Editors.SFXEDTR.Art;

// The texts of the figure are beside this program, and the pictures belong in the data folder of the editor.
if (args is not [string folder])
{
    Console.Error.WriteLine("Name the folder of the editor, such as editors/SFXEDTR.");
    return 1;
}

string dataFolder = Path.Combine(folder, "src", "data");
IconArt.Draw().SavePng(Path.Combine(dataFolder, "art", "icon.png"));
Fighter.Save(Path.Combine(folder, "art", "fighter"), dataFolder);
Console.WriteLine($"Saved the icon and the figure in {dataFolder}");
return 0;
