// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.SoundMaking;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>
/// How it sounds below the ground: the echo of each kind of tunnel, and her steps on its ground. All sounds of a room come from where she is,
/// so that they are as loud as before and only get the echo.
/// </summary>
internal sealed class Acoustics
{
    private const float Reach = 100f;
    private const float StepVolume = 0.35f;

    private readonly SoundMixer mixer;
    private readonly SoundMaker maker;
    private readonly Dictionary<TunnelLook, (SoundRoom Room, SoundRecipe Step)> tunnels = [];
    private (SoundRoom Room, SoundRecipe Step) here;
    private Vector2 feet;

    public Acoustics(GameData data, SoundMixer mixer, SoundMaker maker, IEnumerable<TunnelLook> looks)
    {
        this.mixer = mixer;
        this.maker = maker;

        foreach (TunnelLook tunnel in looks)
        {
            tunnels.Add(tunnel, (new SoundRoom(RoomReader.Read(data, tunnel.Echo)), SoundRecipe.Read(data, tunnel.Step)));
        }

        FindPlace = _ => Here;
    }

    /// <summary>Gives each sound of the effects its place.</summary>
    public Func<EffectWish, SoundPlace?> FindPlace { get; }

    private SoundPlace Here => new(feet, Reach, here.Room);

    /// <summary>Says in which tunnel she is, and where.</summary>
    public void Listen(TunnelLook tunnel, Vector2 place)
    {
        here = tunnels[tunnel];
        feet = place;
        mixer.Space.MoveListener(place);
        mixer.Space.ListenerRoom = here.Room;
    }

    /// <summary>Lets one step be heard.</summary>
    public void Step()
    {
        maker.Play(here.Step, Here, StepVolume);
    }

    /// <summary>Lets a made sound be heard where she is, with the echo of the place.</summary>
    public void Play(SoundRecipe recipe, float volume)
    {
        maker.Play(recipe, Here, volume);
    }
}
