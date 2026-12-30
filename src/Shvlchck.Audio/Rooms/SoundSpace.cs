// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Audio;

/// <summary>
/// Plays sounds that come from a place. There is a listener, who can be in a room, and doors between rooms. <see cref="SoundMixer.Space"/>
/// has it.
/// </summary>
/// <remarks>
/// In each step, a game says where the listener is with <see cref="MoveListener(Vector2)"/>, and then plays sounds with one line each:
/// <c>sounds.Space.Play(bang, new SoundPlace(position, reach: 20f))</c>.<br/>
/// A sound far away is quieter and duller, and one at the side is louder on that ear. One that moves sounds higher while it comes closer
/// and lower while it goes away. A sound in another room comes from the door.<br/>
/// Everything glides, so nothing clicks. Something that moves more than 4 meters at once counts as a jump, which does not change the pitch.<br/>
/// A game that never asks for it pays nothing, and its sounds stay exactly as they are.
/// </remarks>
public sealed class SoundSpace
{
    /// <summary>How far sound comes in a second.</summary>
    public const float MetersPerSecond = 343f;

    /// <summary>The most doors at once.</summary>
    public const int MostDoors = 64;

    /// <summary>The slowest and the fastest that <see cref="Speed"/> can be.</summary>
    public const float SlowestSpeed = 0.1f;

    /// <summary>The fastest that <see cref="Speed"/> can be.</summary>
    public const float FastestSpeed = 2f;

    /// <summary>The longest time, in seconds, for which <see cref="StepBack"/> keeps other sounds quiet.</summary>
    public const float LongestStepBack = 60f;

    private readonly SoundMixer mixer;
    private readonly SoundWay[] effectWays = CreateWays(SoundMixer.MostEffects);
    private readonly SoundWay[] loopWays = CreateWays(SoundMixer.MostLoops);
    private readonly SoundWay[] liveEffectWays = CreateWays(SoundMixer.MostLiveEffects);
    private readonly DoorWays doorWays = new();
    private readonly RoomChange rooms = new();
    private WholeFilter wholeFilter = new();
    private MusicDipper stepBackDipper = new();
    private MusicDip? stepBackDip;
    private long stepBackPairsLeft;

    private float metersPerUnit = 1f;
    private float pitchOfMovement = 1f;
    private float speed = 1f;
    private bool arrivesLate;
    private SoundRoom? listenerRoom;
    private SoundFilter? filter;

    internal SoundSpace(SoundMixer mixer, Lock access)
    {
        this.mixer = mixer;
        Access = access;
    }

    /// <summary>Gets or sets how many meters one unit of the game is. A game that counts in pixels needs a small number.</summary>
    /// <remarks>Only the pitch of moving sounds, the time that far ones take, and the way around corners use it.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not from 0.0001 to 10000.</exception>
    public float MetersPerUnit
    {
        get => Get(ref metersPerUnit);
        set => Set(ref metersPerUnit, value, 0.0001f, 10_000f, nameof(MetersPerUnit));
    }

    /// <summary>
    /// Gets or sets how much movement changes the pitch: 1 is as in the real world, 0 is not at all, and more is stronger.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not from 0 to 4.</exception>
    public float PitchOfMovement
    {
        get => Get(ref pitchOfMovement);
        set => Set(ref pitchOfMovement, value, 0f, 4f, nameof(PitchOfMovement));
    }

    /// <summary>
    /// Gets or sets how fast the world of the game runs. In slow motion, set it to the same number as the game, and all sounds with a
    /// place get slower and lower with it.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not from <see cref="SlowestSpeed"/> to <see cref="FastestSpeed"/>.
    /// </exception>
    public float Speed
    {
        get => Get(ref speed);
        set => Set(ref speed, value, SlowestSpeed, FastestSpeed, nameof(Speed));
    }

    /// <summary>
    /// Gets or sets whether a sound that starts far away is heard later, as thunder is after the lightning. It is off at first.
    /// </summary>
    public bool ArrivesLate
    {
        get => Get(ref arrivesLate);
        set
        {
            lock (Access)
            {
                arrivesLate = value;
            }
        }
    }

    /// <summary>
    /// Gets or sets the room of the listener, or null for outside. Its echo is heard for all sounds with a place. Going from one to the
    /// next takes a moment.
    /// </summary>
    public SoundRoom? ListenerRoom
    {
        get => Get(ref listenerRoom);
        set
        {
            lock (Access)
            {
                listenerRoom = value;
            }
        }
    }

    /// <summary>
    /// Gets or sets a filter for everything except the music, such as while the player is under water, or null for none. It also counts for
    /// sounds without a place and for voices.
    /// </summary>
    public SoundFilter? Filter
    {
        get => Get(ref filter);
        set
        {
            lock (Access)
            {
                filter = value;
            }
        }
    }

    /// <summary>The lock of the mixer.</summary>
    internal Lock Access { get; }

    internal Vector3 ListenerPosition { get; private set; }

    /// <summary>The way to the right of the listener, with a length of 1.</summary>
    internal Vector3 ListenerRight { get; private set; } = Vector3.UnitX;

    // What follows is shared by all sounds, because the mixer goes through them one after the other.

    /// <summary>The volume of all effects, for as many samples as a sound can need at once.</summary>
    internal float[] GroupVolumes { get; } = new float[SoundWay.MostPulled];

    internal float[] PulledSamples { get; } = new float[SoundWay.MostPulled * SoundMixer.ChannelCount];

    internal float[] LeftSamples { get; } = new float[SoundWay.MostPulled + SoundWay.KeptSamples];

    internal float[] RightSamples { get; } = new float[SoundWay.MostPulled + SoundWay.KeptSamples];

    internal float[] LeftBlock { get; } = new float[SoundWay.BlockLength];

    internal float[] RightBlock { get; } = new float[SoundWay.BlockLength];

    /// <summary>How much is left of sounds that step back, for each pair of samples of this part.</summary>
    internal float[] StepBackShares { get; } = new float[SoundMixer.LongestPart / SoundMixer.ChannelCount];

    /// <summary>What the music does because of a bang, or null.</summary>
    internal MusicDip? StepBackDip => stepBackPairsLeft > 0 ? stepBackDip : null;

    /// <summary>Says where the listener is in a flat world. Right is where x grows.</summary>
    /// <param name="position">Usually the middle of the picture, or the figure of the player.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a number is not a usual one.</exception>
    public void MoveListener(Vector2 position)
    {
        MoveListener(new Vector3(position, 0f), -Vector3.UnitZ, Vector3.UnitY);
    }

    /// <summary>Says where the listener is in a world with depth. Usually this is the camera.</summary>
    /// <param name="position">Where the listener is.</param>
    /// <param name="forward">Where the listener looks. It can have any length.</param>
    /// <param name="up">Where up is for the listener. It can have any length.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a number is not a usual one.</exception>
    public void MoveListener(Vector3 position, Vector3 forward, Vector3 up)
    {
        SoundPlace.ThrowIfWrong(position, nameof(position));
        SoundPlace.ThrowIfWrong(forward, nameof(forward));
        SoundPlace.ThrowIfWrong(up, nameof(up));
        Vector3 right = Vector3.Cross(forward, up);

        lock (Access)
        {
            ListenerPosition = position;

            // Somebody who looks straight up has no right side, so the one from before stays.
            if (right.LengthSquared() > 1e-12f)
            {
                ListenerRight = Vector3.Normalize(right);
            }
        }
    }

    /// <summary>Plays a sound once.</summary>
    /// <param name="sound">The sound.</param>
    /// <param name="place">Where it comes from. <see cref="PlayingSound.MoveTo(Vector3)"/> changes it later.</param>
    /// <param name="volume">How loud it is close by, from 0 for silent to 1 for as loud as in the file.</param>
    /// <param name="pitch">How fast it is played, from <see cref="SoundMixer.LowestPitch"/> to <see cref="SoundMixer.HighestPitch"/>.</param>
    /// <returns>The playing sound. Only a game that wants to move or stop it needs it.</returns>
    /// <exception cref="ArgumentNullException">Thrown when there is no sound.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when one of the numbers is outside its limits.</exception>
    public PlayingSound Play(Sound sound, SoundPlace place, float volume = 1f, float pitch = 1f)
    {
        return mixer.PlayPlacedEffect(sound, place, volume, pitch);
    }

    /// <summary>Plays a sound that is made while it plays. For the recipes of effects, <c>SoundMaker</c> does this.</summary>
    /// <param name="effect">What makes the sound. It must not be playing already.</param>
    /// <param name="place">Where it comes from.</param>
    /// <param name="volume">How loud it is close by, from 0 for silent to 1 for as loud as it was made.</param>
    /// <returns>The playing sound. Keep it for one that goes on, because only that can stop it.</returns>
    /// <exception cref="ArgumentNullException">Thrown when there is no effect.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the volume is not from 0 to 1.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <see cref="SoundMixer.MostLiveEffects"/> that go on are playing already.
    /// </exception>
    public PlayingSound Play(LiveEffect effect, SoundPlace place, float volume = 1f)
    {
        return mixer.PlayPlacedEffect(effect, place, volume);
    }

    /// <summary>Plays a sound again and again until it is stopped, such as a motor or a waterfall.</summary>
    /// <remarks>Start it once, not in every step, and keep what this returns, because only that can move or stop it.</remarks>
    /// <param name="sound">The sound. The end of what repeats should fit to its beginning.</param>
    /// <param name="place">Where it comes from. <see cref="PlayingSound.MoveTo(Vector3)"/> changes it later.</param>
    /// <param name="volume">How loud it is close by, from 0 for silent to 1 for as loud as in the file.</param>
    /// <param name="pitch">How fast it is played, from <see cref="SoundMixer.LowestPitch"/> to <see cref="SoundMixer.HighestPitch"/>.</param>
    /// <returns>The playing sound.</returns>
    /// <exception cref="ArgumentNullException">Thrown when there is no sound.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when one of the numbers is outside its limits.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <see cref="SoundMixer.MostLoops"/> are playing already and none of them is fading out.
    /// </exception>
    public PlayingSound PlayLoop(Sound sound, SoundPlace place, float volume = 1f, float pitch = 1f)
    {
        return mixer.PlayPlacedLoop(sound, place, volume, pitch);
    }

    /// <summary>Adds a doorway between two rooms in a world with depth.</summary>
    /// <param name="from">The room on one side, or null for outside.</param>
    /// <param name="to">The room on the other side, or null for outside.</param>
    /// <param name="position">The middle of the doorway.</param>
    /// <returns>The door, which can be closed.</returns>
    /// <exception cref="ArgumentException">Thrown when both sides are the same room.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a number is not a usual one.</exception>
    /// <exception cref="InvalidOperationException">Thrown when there are <see cref="MostDoors"/> already.</exception>
    public SoundDoor AddDoor(SoundRoom? from, SoundRoom? to, Vector3 position)
    {
        SoundPlace.ThrowIfWrong(position, nameof(position));

        if (from == to)
        {
            throw new ArgumentException("A door goes from one room to another one. Use null for outside, and one SoundRoom for each room.", nameof(to));
        }

        SoundDoor door = new(this, from, to, position);

        lock (Access)
        {
            doorWays.Add(door);
        }

        return door;
    }

    /// <summary>Adds a doorway between two rooms in a flat world.</summary>
    /// <param name="from">The room on one side, or null for outside.</param>
    /// <param name="to">The room on the other side, or null for outside.</param>
    /// <param name="position">The middle of the doorway.</param>
    /// <returns>The door, which can be closed.</returns>
    /// <exception cref="ArgumentException">Thrown when both sides are the same room.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a number is not a usual one.</exception>
    /// <exception cref="InvalidOperationException">Thrown when there are <see cref="MostDoors"/> already.</exception>
    public SoundDoor AddDoor(SoundRoom? from, SoundRoom? to, Vector2 position)
    {
        return AddDoor(from, to, new Vector3(position, 0f));
    }

    /// <summary>Takes all doors away, such as before the next level.</summary>
    public void RemoveDoors()
    {
        lock (Access)
        {
            doorWays.Clear();
        }
    }

    /// <summary>
    /// Lets the music get quieter for a moment, and all sounds whose place has <see cref="SoundPlace.StepsBack"/>, so that a bang has room.
    /// </summary>
    /// <param name="dip">How quiet they get, and how they come back.</param>
    /// <param name="seconds">How long the bang is loud, from 0 to <see cref="LongestStepBack"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when nothing says how.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is outside its limits.</exception>
    public void StepBack(MusicDip dip, float seconds = 0.2f)
    {
        ArgumentNullException.ThrowIfNull(dip);
        SoundMixer.ThrowIfOutside(seconds, 0f, LongestStepBack, nameof(seconds));

        lock (Access)
        {
            stepBackDip = dip;
            stepBackPairsLeft = Math.Max(1, (long)(seconds * SoundMixer.SamplesPerSecond));
        }
    }

    /// <summary>Finds how far a place is from the listener, in a straight line.</summary>
    internal float FindMeters(Vector3 position)
    {
        lock (Access)
        {
            return Vector3.Distance(position, ListenerPosition) * metersPerUnit;
        }
    }

    /// <summary>Gives the way of a sound that starts in a certain place of the mixer.</summary>
    internal SoundWay GetWay(SoundGroup group, int place)
    {
        return group switch
        {
            SoundGroup.Loops => loopWays[place],
            SoundGroup.LiveEffects => liveEffectWays[place],
            _ => effectWays[place],
        };
    }

    /// <summary>Gets ready for the next part of what is heard. The mixer holds its lock.</summary>
    internal void BeginPart(float effectsVolume, int pairs)
    {
        GroupVolumes.AsSpan().Fill(effectsVolume);
        stepBackDipper.Fill(StepBackShares.AsSpan(0, pairs), musicVolume: 1f, StepBackDip);
        doorWays.Update(ListenerPosition, listenerRoom);
        rooms.GoTo(listenerRoom?.Settings);
    }

    internal bool TryFindRoute(in SoundPlace place, out SoundRoute route)
    {
        return doorWays.TryFindRoute(place.Position, place.Room, out route);
    }

    /// <summary>Gives the samples that go into the room of the listener, or nothing when there is no room.</summary>
    internal Span<float> FindEchoInput(int firstPair, int count)
    {
        return rooms.IsHeard ? rooms.Input.Slice(firstPair, count) : default;
    }

    internal void AddEcho(Span<float> output)
    {
        if (rooms.IsHeard)
        {
            rooms.AddTo(output);
        }
    }

    /// <summary>Uses the filter for everything, and ends the part.</summary>
    internal void Finish(Span<float> output)
    {
        wholeFilter.Change(output, filter);
        stepBackPairsLeft = Math.Max(0, stepBackPairsLeft - (output.Length / SoundMixer.ChannelCount));
    }

    private static SoundWay[] CreateWays(int count)
    {
        return [.. Enumerable.Range(0, count).Select(_ => new SoundWay())];
    }

    private TValue Get<TValue>(ref TValue value)
    {
        lock (Access)
        {
            return value;
        }
    }

    private void Set(ref float field, float value, float lowest, float highest, string name)
    {
        SoundMixer.ThrowIfOutside(value, lowest, highest, name);

        lock (Access)
        {
            field = value;
        }
    }
}
