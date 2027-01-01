// 270101_code
// 261230_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Fights;

/// <summary>All clouds of a fight, from the oldest to the newest.</summary>
internal sealed class LeftClouds(Fight fight, FightGround ground, List<PendingHit> hits, int stepsPerSecond)
{
    private readonly List<Cloud> clouds = [];
    private readonly Stack<Cloud> unused = [];
    private int lastNumber;

    public ReadOnlySpan<Cloud> All => CollectionsMarshal.AsSpan(clouds);

    public void Leave(Fighter owner, string name, CloudSettings settings, string move, Vector2 place)
    {
        MakeRoomForOne(name, settings.MostAtOnce ?? CloudSettings.UsuallyMostAtOnce);
        Cloud cloud = unused.Count > 0 ? unused.Pop() : new Cloud();
        cloud.Begin(++lastNumber, name, settings, owner, move, place, stepsPerSecond);
        owner.ThingCount++;
        clouds.Add(cloud);
        fight.Note(new FightEvent(FightEventKind.CloudLeft, owner, owner, move, 0, place, name));
    }

    public void Step()
    {
        for (int index = clouds.Count - 1; index >= 0; index--)
        {
            clouds[index].GoOn();

            if (clouds[index].IsOver)
            {
                Forget(index);
            }
        }

        foreach (Cloud cloud in clouds)
        {
            if (cloud.Growth >= 1f)
            {
                FindHits(cloud);
            }
        }
    }

    private void MakeRoomForOne(string name, int most)
    {
        int count = 0;
        int oldest = -1;

        for (int index = clouds.Count - 1; index >= 0; index--)
        {
            if (clouds[index].Name == name)
            {
                count++;
                oldest = index;
            }
        }

        if (count >= most)
        {
            Forget(oldest);
        }
    }

    private void Forget(int index)
    {
        clouds[index].Owner.ThingCount--;
        unused.Push(clouds[index]);
        clouds.RemoveAt(index);
    }

    /// <summary>Somebody who rolls through a cloud avoids no attack, so nothing is noted about them.</summary>
    private void FindHits(Cloud cloud)
    {
        Blow blow = cloud.Settings.Blow;
        float tiles = cloud.Settings.Tiles;

        foreach (Fighter target in ground.FindNear(new Rectangle(cloud.Place, cloud.Place).Grow(tiles)))
        {
            bool canHit = target.CanBeHit && target != cloud.Owner && (target.Side != cloud.Side || blow.HitsOwnSide);

            if (canHit
                && AreaCheck.IsWithin(cloud.Place, tiles, target.Rectangle)
                && ground.CanReach(cloud.Place, target)
                && cloud.NoteHurt(target.Number))
            {
                Vector2 direction = FightGround.FindDirection(cloud.Place, target.Center, otherwise: new Vector2(0f, -1f));
                hits.Add(new PendingHit(cloud.Owner, target, blow, cloud.Move, cloud.Name, cloud.Place, direction));
            }
        }
    }
}
