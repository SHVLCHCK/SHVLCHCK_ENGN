// 270101_code
// 270101_documentation
using Shvlchck.Editors.IMGEDTR.Manual;

// Makes every picture of the manual again. With words, it makes only those with one of them in their name.
foreach (ManualPicture picture in ManualPicture.All.Where(picture => args.Length == 0 || args.Any(word => picture.File.Contains(word, StringComparison.OrdinalIgnoreCase))))
{
    File.WriteAllBytes(Path.Combine(ManualFolder.Pages, picture.File), picture.Take());
    Console.WriteLine(picture.File);
}
