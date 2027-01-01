// 270101_code
// 270101_documentation
using Shvlchck.Core;
// Only with the times.
using Shvlchck.Games.Blank.BestTimes;
using Shvlchck.Games.Blank.Shared;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Blank.Play;

/// <summary>The place where the game is played. It is the first line of the title screen.</summary>
internal sealed class PlaySpace : ISpace, IDisposable
{
    private readonly PlayFile file;

    // Only with the times.
    private readonly PlayClock clock;

    // Only with the pictures.
    private readonly Village village;

    public PlaySpace(SpaceTools tools)
    {
        file = tools.Data.Read(PlayFile.FileName, PlayFile.Format);

        // Only with the times.
        clock = new PlayClock(tools);

        // Only with the pictures.
        village = new Village(tools);
    }

    public string TopText => file.TopText;

    public string HelpText
    {
        get
        {
            string text = file.HelpText;

            // Only with the pictures.
            text = $"{village.HelpText}  {text}";

            // Only with the times.
            text = $"{clock.Text}  {text}";

            return text;
        }
    }

    /// <summary>The rules go on by one step here. StepsPerSecond in the tools says how long it is.</summary>
    public void Step(InputState input)
    {
        // Only with the times.
        clock.Step(input);

        // Only with the pictures.
        village.Step(input);
    }

    /// <summary>Everything that the player sees is drawn here. The game has painted the background already.</summary>
    public void Draw(Frame frame, float blend)
    {
        // Only with the pictures.
        village.Draw(frame, blend);
    }

    /// <summary>What a test or the command run should know about, such as where the player is.</summary>
    public void ReportState(GameState state)
    {
        // Only with the times.
        clock.ReportState(state);

        // Only with the pictures.
        village.ReportState(state);
    }

    /// <summary>Frees what the place keeps on the graphics card, such as pictures. The game calls it when the player leaves.</summary>
    public void Dispose()
    {
        // Only with the pictures.
        village.Dispose();
    }
}
