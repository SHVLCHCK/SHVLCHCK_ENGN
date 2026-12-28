// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Telling;
using Shvlchck.Graphics;
using Shvlchck.Voices;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>Everything that the game reads from its data files.</summary>
/// <param name="Story">All scenes.</param>
/// <param name="Cast">Who can be on the stage.</param>
/// <param name="Places">Where the story happens.</param>
/// <param name="Stage">Where people stand, and how they move.</param>
/// <param name="Reading">How the text looks, and how fast the story goes on.</param>
/// <param name="Sounds">The sounds, the echoes and the song.</param>
/// <param name="Menus">The menus.</param>
/// <param name="Bank">The voices.</param>
/// <param name="Feelings">How feelings change the voices.</param>
internal sealed record GameFiles(
    Story Story,
    CastFile Cast,
    PlacesFile Places,
    StageFile Stage,
    ReadingFile Reading,
    SoundsFile Sounds,
    MenusFile Menus,
    VoiceBank Bank,
    FeelingsFile Feelings)
{
    private const string VoicesName = "voices/voices.json";
    private const string WordsName = "voices/words.json";
    private const string FeelingsName = "voices/feelings.json";

    /// <summary>Reads all files, and reports what is wrong in them before the player could get there.</summary>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake.</exception>
    public static GameFiles Read(GameData data)
    {
        CastFile cast = data.Read(CastFile.FileName, CastFile.Format);
        ReadingFile reading = data.Read(ReadingFile.FileName, ReadingFile.Format);

        GameFiles files = new(
            Story.Read(data, cast, reading.Box, StoryRule.All),
            cast,
            data.Read(PlacesFile.FileName, PlacesFile.Format),
            data.Read(StageFile.FileName, StageFile.Format),
            reading,
            data.Read(SoundsFile.FileName, SoundsFile.Format),
            data.Read(MenusFile.FileName, MenusFile.Format),
            VoiceBank.Load(data, VoicesName, WordsName),
            data.Read(FeelingsName, FeelingsFile.Format));

        // This font only measures, and does not need the graphics card.
        StoryCheck check = new(data, files, Font.Load(data, reading.Box.Font, graphics: null));

        foreach (IGrouping<string, string> mistakes in check.FindMistakes().GroupBy(mistake => mistake.File, mistake => mistake.Text))
        {
            throw DataMistake.In(mistakes.Key, mistakes);
        }

        return files;
    }
}
