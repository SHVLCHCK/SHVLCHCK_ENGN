// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals;

/// <summary>Where a manual comes from: the folder in which it was written, or the pack inside an exported program.</summary>
internal interface IManualSource
{
    /// <summary>The pages.</summary>
    Manual Manual { get; }

    /// <summary>Finds where a link leads. A goal without a page and without an address is nowhere on the web, so only its words can be shown.</summary>
    LinkGoal FindGoal(ManualPage page, LinkText link);

    /// <summary>Reads the file of a picture.</summary>
    byte[] ReadPicture(ManualPage page, PictureText picture);
}
