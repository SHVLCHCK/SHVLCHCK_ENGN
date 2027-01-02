// 261230_code
// 261230_documentation
// Makes the files that the tests of Shvlchck.Composing compare the engine with. Run it again only when the editor composes or saves
// differently on purpose. The editor's repository stays as it is: use a copy of it.
//
//   $env:EditorFolder = "<full path of the copy>"
//   dotnet run -c Release --project tools/Shvlchck.ComposingReferences -- tests/Shvlchck.Composing.Tests/References
using Shvlchck.ComposingReferences;

if (args is not [string folder])
{
    Console.Error.WriteLine("Name the folder for the files, which is tests/Shvlchck.Composing.Tests/References.");
    return 1;
}

Directory.CreateDirectory(folder);
SongReferences.Write(folder);
ChangeReferences.Write(folder);
FileReferences.Write(folder);
return 0;
