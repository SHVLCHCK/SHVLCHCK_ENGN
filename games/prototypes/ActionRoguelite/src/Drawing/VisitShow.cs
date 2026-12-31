// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Starts the effects of a night that have nothing to do with a blow: what waits for her, what she eats and what she chooses.</summary>
internal sealed class VisitShow
{
    /// <summary>In tiles above the ground: about the middle of a chest, and a little above her head.</summary>
    private const float ThingHeight = 0.45f;
    private const float WordHeight = 1.1f;

    /// <summary>In a room, the words and the light of an upgrade are nearer to the camera than in the library.</summary>
    private const float SizeOfUpgrade = 0.6f;

    private readonly EffectPlayer player;
    private readonly Effect waits;
    private readonly Effect found;
    private readonly Effect ate;
    private readonly Effect upgraded;
    private readonly EffectScreen lastHeart;
    private readonly float lastHeartShare;
    private PlayingEffect waiting;
    private PlayingEffect upgrade;

    /// <param name="look">Which effects there are.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="player">What plays the effects.</param>
    public VisitShow(NightEffects look, GameData data, EffectPlayer player)
    {
        this.player = player;
        waits = Read(look.Waits);
        found = Read(look.Found);
        ate = Read(look.Ate);
        upgraded = Read(look.Upgraded);
        lastHeart = EffectScreen.Read(data, look.LastHeart);
        lastHeart.HideAtOnce();
        lastHeartShare = look.LastHeartShare;

        Effect Read(string fileName)
        {
            Effect effect = Effect.Read(data, fileName, ArtStyle.Cartoon);
            player.Prepare(effect);
            return effect;
        }
    }

    /// <summary>Whether something waits for her that shines.</summary>
    public bool IsSomethingWaiting => waiting.IsPlaying;

    /// <summary>Whether the edges of the picture say that she has only one heart left.</summary>
    public bool IsLastHeartShown => lastHeart.IsVisible;

    /// <summary>Forgets the last visit.</summary>
    public void Clear()
    {
        waiting.Stop();
        waiting = default;
        upgrade.Stop();
        upgrade = default;
    }

    /// <summary>Shows what happened in a step.</summary>
    /// <param name="visit">What happens in the room.</param>
    /// <param name="isCalm">Whether the edges of the picture must not beat, because the player wants it.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Step(RoomVisit visit, bool isCalm, float seconds)
    {
        ShowThing(visit);

        if (visit.IsNewsNew && visit.News.Kind == CarryingNewsKind.Ate)
        {
            player.Start(ate, RoomShapes.ToWorld(visit.Feet, WordHeight)).Say($"+{visit.Files.Extras.CakeHearts}");
        }

        ShowLastHeart(visit, isCalm, seconds);
    }

    /// <summary>Shows that she chose an upgrade.</summary>
    /// <param name="visit">Where she is.</param>
    /// <param name="name">The name of the upgrade.</param>
    public void ShowUpgrade(RoomVisit visit, string name)
    {
        // A chest gives another one right after the fight, and two words in one place cannot be read.
        upgrade.Stop();
        upgrade = player.Start(upgraded, RoomShapes.ToWorld(visit.Feet));
        upgrade.Adjust(size: SizeOfUpgrade);
        upgrade.Say(name);
    }

    /// <summary>Lets the edges of the picture say that she has only one heart left.</summary>
    public void UseScreen(Frame frame)
    {
        lastHeart.Use(frame);
    }

    /// <summary>It only shines after the fight, so that it is no light among the signs of the enemies. A visitor is somebody and not a thing.</summary>
    private void ShowThing(RoomVisit visit)
    {
        if (visit.ThingPlace is not { } place || visit.Room.File.Kind == RoomKinds.Visitor)
        {
            return;
        }

        if (visit.HasJustFoundThing)
        {
            waiting.End();
            waiting = default;
            player.Start(found, RoomShapes.ToWorld(place, ThingHeight));
        }
        else if (visit.IsWon && !visit.HasFoundThing && !waiting.IsPlaying)
        {
            waiting = player.Start(waits, RoomShapes.ToWorld(place, ThingHeight));
        }
    }

    private void ShowLastHeart(RoomVisit visit, bool isCalm, float seconds)
    {
        lastHeart.IsCalm = isCalm;
        lastHeart.Share = lastHeartShare;

        if (visit.Heroine is { Health: 1, MostHealth: > 1 } && !visit.IsWon)
        {
            lastHeart.Show();
        }
        else
        {
            lastHeart.Hide();
        }

        lastHeart.Step(seconds);
    }
}
