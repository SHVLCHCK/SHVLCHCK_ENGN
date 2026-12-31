// 261230_code
// 261230_documentation
namespace Shvlchck.Engine.Intro;

/// <summary>The speakers that play the sound of the intro.</summary>
internal interface IIntroSound
{
    /// <summary>How much of the sound the speakers took, in seconds, or null without speakers.</summary>
    double? PlayedSeconds { get; }

    /// <summary>Starts, or goes on after a pause. It is called for every picture.</summary>
    void Play();

    /// <summary>Stops for a while.</summary>
    void Pause();
}
