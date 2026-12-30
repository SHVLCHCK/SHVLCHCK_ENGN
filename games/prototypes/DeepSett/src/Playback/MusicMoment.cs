// 261226_code
// 261226_documentation
namespace Shvlchck.Games.DeepSett.Playback;

/// <summary>
/// Something that can have a short tune. The songs play only one at a time, so when several happen in the same step, the last one of
/// these counts.
/// </summary>
internal enum MusicMoment
{
    /// <summary>Something hurt the hero, and she goes on.</summary>
    Hit,

    /// <summary>The hero got an item.</summary>
    Item,

    /// <summary>The hero rested at a campfire.</summary>
    Rest,

    /// <summary>The giant honey badger noticed the hero.</summary>
    BadgerAppears,

    /// <summary>The giant honey badger gave up.</summary>
    BadgerBeaten,

    /// <summary>The hero was beaten.</summary>
    Beaten,

    /// <summary>The hero finished a quest.</summary>
    QuestFinished,
}
