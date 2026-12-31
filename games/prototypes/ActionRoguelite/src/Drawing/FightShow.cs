// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Digging;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Starts the effects of a fight: it listens to what happened in each step, and lets earth fly, figures flash and blades leave a band.</summary>
internal sealed class FightShow
{
    private const string BladeJoint = "blade";
    private const string ToolJoint = "tool";

    /// <summary>In tiles above the ground: about where a clod is hit, and where the flat band of a swing lies.</summary>
    private const float HitHeight = 0.35f;
    private const float BandHeight = 0.42f;

    /// <summary>More bursts than this in one step would only hide each other.</summary>
    private const int MostBurstsInOneStep = 10;

    private readonly EffectPlayer player;
    private readonly HeroineFigure heroine;
    private readonly EnemyFigures enemies;
    private readonly SoftWallsPicture walls;
    private readonly Dictionary<string, Swing> swings;
    private readonly Effect blow;
    private readonly Effect flash;
    private readonly Effect damage;
    private readonly Effect crumbs;
    private readonly Effect heroineHit;
    private readonly Effect slam;
    private readonly Effect dig;
    private readonly Effect heart;
    private readonly Effect wallHit;
    private readonly Effect wallBreaks;
    private PlayingEffect band;
    private int burstCount;

    /// <param name="look">How the fight looks.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="player">What plays the effects.</param>
    /// <param name="heroine">The figure of the heroine.</param>
    /// <param name="enemies">The figures of the enemies.</param>
    /// <param name="walls">The walls that break.</param>
    public FightShow(
        FightLookFile look, GameData data, EffectPlayer player, HeroineFigure heroine, EnemyFigures enemies, SoftWallsPicture walls)
    {
        this.player = player;
        this.heroine = heroine;
        this.enemies = enemies;
        this.walls = walls;
        swings = look.Swings.ToDictionary(
            pair => pair.Key, pair => new Swing(Read(pair.Value.Band), pair.Value.IsFlat, pair.Value.AtBlade is string atBlade ? Read(atBlade) : null));
        blow = Read(look.Effects.Blow);
        flash = Read(look.Effects.Flash);
        damage = Read(look.Effects.Damage);
        crumbs = Read(look.Effects.Crumbs);
        heroineHit = Read(look.Effects.HeroineHit);
        slam = Read(look.Effects.Slam);
        dig = Read(look.Effects.Dig);
        heart = Read(look.Effects.Heart);
        wallHit = Read(look.Effects.WallHit);
        wallBreaks = Read(look.Effects.WallBreaks);

        Effect Read(string fileName)
        {
            Effect effect = Effect.Read(data, fileName, ArtStyle.Cartoon);
            player.Prepare(effect);
            return effect;
        }
    }

    /// <summary>Shows what happened in a step. Call it after the figures moved, and before the effects do.</summary>
    /// <param name="visit">What happens in the room.</param>
    /// <param name="camera">The camera, because a blade is where it is seen.</param>
    public void Step(RoomVisit visit, Camera camera)
    {
        burstCount = 0;
        bool hasShownBlow = false;

        foreach (ref readonly FightEvent happened in visit.Fight.Events)
        {
            switch (happened.Kind)
            {
                case FightEventKind.Hit when happened.Fighter == visit.Heroine:
                    ShowHeroineHit(happened);
                    break;

                case FightEventKind.Hit:
                    ShowHit(happened, isFirst: !hasShownBlow);
                    hasShownBlow = true;
                    break;

                case FightEventKind.Beaten when happened.Fighter != visit.Heroine:
                    Burst(happened.Fighter, FindWay(happened));
                    break;

                case FightEventKind.MoveBegan when happened.Fighter != visit.Heroine && happened.Fighter.Part is RestPart:
                    // Somebody comes out of the ground or falls into a hole.
                    Burst(happened.Fighter, Vector2.Zero);
                    break;

                case FightEventKind.PartBegan when happened.Fighter != visit.Heroine && happened.Fighter.Part is StrikePart:
                    player.Start(slam, RoomShapes.ToWorld(happened.Fighter.Middle));
                    break;
            }
        }

        ShowSwing(visit, camera);
        ShowDigging(visit);
        ShowWalls(visit.SoftWalls);

        foreach (DroppedThing thing in visit.Enemies.PickedUp)
        {
            player.Start(heart, RoomShapes.ToWorld(visit.Feet, HitHeight * 2f)).Say("+1");
        }
    }

    /// <summary>Forgets the swing that went on, because another visit begins.</summary>
    public void Clear()
    {
        band.Stop();
        band = default;
    }

    private void ShowHeroineHit(in FightEvent happened)
    {
        PlayingEffect hit = player.Start(heroineHit, RoomShapes.ToWorld(happened.Place, HitHeight * 2f));
        hit.Adjust(size: 0.6f, strength: 0.7f);
        player.Start(flash, RoomShapes.ToWorld(happened.Fighter.Feet)).ShowOn(heroine.Look);
    }

    /// <summary>One thud for all who are hit at once, but everybody flashes.</summary>
    private void ShowHit(in FightEvent happened, bool isFirst)
    {
        Vector3 place = RoomShapes.ToWorld(happened.Place, HitHeight);

        if (isFirst)
        {
            player.Start(blow, place).PointAlong(ToWorldWay(FindWay(happened)));
        }

        if (enemies.Find(happened.Fighter) is EnemyFigure figure)
        {
            figure.Flash.Stop();
            figure.Flash = player.Start(flash, place);
            figure.Flash.ShowOn(figure.Look);
        }

        if (happened.Fighter.MostHealth > 1)
        {
            player.Start(damage, RoomShapes.ToWorld(happened.Fighter.Feet, HitHeight * 2f)).Say(happened.Damage);
        }
    }

    private void Burst(Fighter fighter, Vector2 way)
    {
        if (burstCount++ < MostBurstsInOneStep)
        {
            PlayingEffect burst = player.Start(crumbs, RoomShapes.ToWorld(fighter.Middle, HitHeight));
            burst.PointAlong(way == Vector2.Zero ? Vector3.UnitY : ToWorldWay(way));

            // Whoever is wide is also made of more earth.
            const float UsualWidth = 0.55f;
            burst.Adjust(size: MathF.Max(fighter.Body.X / UsualWidth, 1f));
        }
    }

    private void ShowSwing(RoomVisit visit, Camera camera)
    {
        Fighter fighter = visit.Heroine;

        if (fighter.Part is not StrikePart || !swings.TryGetValue(fighter.Move!, out Swing? swing))
        {
            band.End();
            band = default;
            return;
        }

        (Vector3 handle, Vector3 tip) = swing.IsFlat
            ? FindFlatBand(fighter)
            : (heroine.FindJoint(ToolJoint, camera), heroine.FindJoint(BladeJoint, camera));

        if (!band.IsPlaying)
        {
            band = player.Start(swing.Band, tip);

            if (swing.AtBlade is Effect atBlade)
            {
                player.Start(atBlade, tip);
            }
        }

        band.Swing(handle, tip);
    }

    /// <summary>The band goes from her right to her left over exactly the ground that the swing hits.</summary>
    private static (Vector3 Handle, Vector3 Tip) FindFlatBand(Fighter fighter)
    {
        HitArea area = Fight.FindHitArea(fighter)!.Value;
        float half = float.DegreesToRadians(area.Degrees / 2f);
        float share = MathF.Min(fighter.PartProgress * 1.15f, 1f);
        (float sine, float cosine) = MathF.SinCos(MathF.Atan2(area.Direction.Y, area.Direction.X) + float.Lerp(-half, half, share));
        Vector2 way = new Vector2(cosine, sine) * area.Tiles;
        return (RoomShapes.ToWorld(area.Place, BandHeight), RoomShapes.ToWorld(area.Place + way, BandHeight));
    }

    /// <summary>The soil flies behind her.</summary>
    private void ShowDigging(RoomVisit visit)
    {
        if (visit.DugHole is DugHole hole)
        {
            player.Start(dig, RoomShapes.ToWorld(hole.Place, BandHeight)).PointAlong(ToWorldWay(-visit.Heading));
        }
    }

    private void ShowWalls(SoftWalls softWalls)
    {
        foreach (ref readonly SoftWallHit hit in softWalls.Hits)
        {
            Vector3 middle = walls.GetPlace(hit.Tile);
            Vector3 from = RoomShapes.ToWorld(hit.From, middle.Y);
            Vector3 way = Vector3.Normalize(middle - from);
            FigureLook look = walls.Hit(hit.Tile);

            if (hit.IsBroken)
            {
                PlayingEffect breaking = player.Start(wallBreaks, middle);
                breaking.PointAlong(way);
                breaking.ShowOn(look);
            }
            else
            {
                player.Start(wallHit, middle - (way * 0.5f)).PointAlong(-way);
            }
        }
    }

    private static Vector2 FindWay(in FightEvent happened)
    {
        Vector2 way = happened.Fighter.Middle - (happened.Attacker?.Middle ?? happened.Fighter.Middle);
        return way == Vector2.Zero ? Vector2.Zero : Vector2.Normalize(way);
    }

    private static Vector3 ToWorldWay(Vector2 way)
    {
        return way == Vector2.Zero ? Vector3.UnitY : RoomShapes.ToWorld(way);
    }

    /// <summary>The effects of one of her swings.</summary>
    private sealed record Swing(Effect Band, bool IsFlat, Effect? AtBlade);
}
