// 270101_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>A room of a game, in which the listener and sounds can be. Outside is no room, so a game says null for it.</summary>
/// <remarks>
/// Make one for each room while the game loads. It costs almost nothing: only the room of the listener has an echo.
/// </remarks>
public sealed class SoundRoom
{
    private volatile SoundRoomSettings settings;

    /// <param name="settings">What the room sounds like.</param>
    /// <exception cref="ArgumentNullException">Thrown when there are no settings.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is outside the limits that a data file has.
    /// </exception>
    public SoundRoom(SoundRoomSettings settings)
    {
        SoundRoomSettings.ThrowIfWrong(settings);
        this.settings = settings;
    }

    /// <summary>Gets or sets what the room sounds like. When it changes while it is heard, the old echo fades into the new one.</summary>
    /// <exception cref="ArgumentNullException">Thrown when it is set to nothing.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is outside the limits that a data file has.
    /// </exception>
    public SoundRoomSettings Settings
    {
        get => settings;
        set
        {
            SoundRoomSettings.ThrowIfWrong(value);
            settings = value;
        }
    }
}
