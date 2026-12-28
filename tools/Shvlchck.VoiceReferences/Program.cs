// 261227_code
// 261227_documentation
// Makes the voices and numbers that the tests of Shvlchck.Voices compare the engine with. Run it again only when the editor's sound
// or its file format changes on purpose. The editor's repository stays as it is: use a copy of it.
//
//   $env:EditorFolder = "<full path of the copy>"
//   dotnet run -c Release --project tools/Shvlchck.VoiceReferences -- tests/Shvlchck.Voices.Tests/References
using Shvlchck.VoiceReferences;

if (args is not [string folder])
{
    Console.Error.WriteLine("Name the folder for the files, which is tests/Shvlchck.Voices.Tests/References.");
    return 1;
}

Directory.CreateDirectory(folder);
References.Write(folder);
return 0;
