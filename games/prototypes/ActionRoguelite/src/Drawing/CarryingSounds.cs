// 261231_code
// 261231_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.InventoryViews;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Lets things be heard, on the page with the bag and while she walks.</summary>
/// <param name="look">The names of the sounds.</param>
/// <param name="data">The game's data.</param>
/// <param name="mixer">What plays them.</param>
internal sealed class CarryingSounds(BagSounds look, GameData data, SoundMixer mixer)
{
    private const float Volume = 0.5f;

    private readonly Sound move = Sound.Load(data, look.Move);
    private readonly Sound refuse = Sound.Load(data, look.Refuse);
    private readonly Sound take = Sound.Load(data, look.Take);
    private readonly Sound eat = Sound.Load(data, look.Eat);

    /// <summary>Plays what the page has just done.</summary>
    public void Play(InventoryDeed deed)
    {
        Play(deed switch
        {
            InventoryDeed.Moved => move,
            InventoryDeed.Refused => refuse,
            InventoryDeed.Used => eat,
            _ => null,
        });
    }

    /// <summary>Plays what has just happened with her things in the room.</summary>
    public void Play(RoomVisit visit)
    {
        if (visit.IsNewsNew)
        {
            Play(visit.News.Kind switch
            {
                CarryingNewsKind.Took => take,
                CarryingNewsKind.Ate => eat,
                CarryingNewsKind.None => null,
                _ => refuse,
            });
        }
    }

    private void Play(Sound? sound)
    {
        if (sound is not null)
        {
            mixer.PlayEffect(sound, Volume);
        }
    }
}
