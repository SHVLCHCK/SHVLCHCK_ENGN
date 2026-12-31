// 261230_code
// 261230_documentation
namespace Shvlchck.Engine.Intro;

/// <summary>Why the intro is over.</summary>
internal enum IntroEnd
{
    /// <summary>It was shown to its end.</summary>
    Finished,

    /// <summary>The player pressed something.</summary>
    Skipped,

    /// <summary>The player closed the window.</summary>
    WindowClosed,

    /// <summary>The first picture did not come in time.</summary>
    NoPicture,

    /// <summary>The computer is too slow, so the pictures fell too far behind.</summary>
    TooSlow,

    /// <summary>It took longer than it can take when everything works.</summary>
    TooLong,
}
