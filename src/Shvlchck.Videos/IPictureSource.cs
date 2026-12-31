// 261230_code
// 261230_documentation
namespace Shvlchck.Videos;

/// <summary>Gives the pictures of a video in their order. The only real one is <see cref="VideoStream"/>, and tests have a pretend one.</summary>
internal interface IPictureSource
{
    /// <summary>How long the video is.</summary>
    double Seconds { get; }

    /// <summary>How long one picture is shown.</summary>
    double SecondsPerPicture { get; }

    /// <summary>Whether all pictures were taken.</summary>
    bool IsFinished { get; }

    /// <summary>Gives the next picture without taking it, or null when none is ready.</summary>
    /// <exception cref="InvalidOperationException">There will be no more, because something failed. The reason is inside.</exception>
    VideoPicture? Peek();

    /// <summary>Takes the picture that <see cref="Peek"/> gave. Give it back with <see cref="Return"/>.</summary>
    VideoPicture Take();

    /// <summary>Lets the memory of a picture be used again.</summary>
    void Return(VideoPicture picture);
}
