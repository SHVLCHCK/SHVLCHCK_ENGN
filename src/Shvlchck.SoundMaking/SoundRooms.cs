// 270101_code
// 270101_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>Reads what a room sounds like from the file of an effect, such as a cave that was made in SFXEDTR.</summary>
public static class SoundRooms
{
    /// <summary>Reads a room from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/cave.json</c>.</param>
    /// <returns>What it sounds like, with the controls of the file used. Give it to a <see cref="SoundRoom"/>.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or has no room.
    /// </exception>
    public static SoundRoomSettings Load(GameData data, string fileName)
    {
        EffectFile file = EffectReader.Read(data, fileName, style: null);
        return file.Room is RoomValues room
            ? Create(room)
            : throw new ShvlchckException(
                DataErrorCodes.MistakeInFile, $"{data.Describe(fileName)}: This effect has no room. Add 'room' to the file, or do not read it as a room.");
    }

    internal static SoundRoomSettings Create(RoomValues values)
    {
        return new SoundRoomSettings { Size = values.Size, Hardness = values.Hardness, Strength = values.Strength, Length = values.Length };
    }
}
