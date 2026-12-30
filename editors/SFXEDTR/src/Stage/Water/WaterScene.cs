// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Floating;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The water of a place while somebody looks at it: its look, its rings, what floats on it, its waterfall and its splashes.</summary>
internal sealed class WaterScene
{
    private const int MostThings = 2500;

    /// <summary>What falls slower than this makes a ring, but no splash.</summary>
    private const float SlowestSplash = 2f;

    private readonly Backdrops backdrops;
    private readonly SpaceWaterEntry entry;
    private readonly WaterPlace place;
    private readonly EffectPlayer player;
    private EffectWater? water;
    private WaterRings? rings;
    private FloatingThings? things;
    private Effect? splash;
    private Effect? fall;

    /// <summary>For how long the water moves already, so that it does not jump back while somebody drags a slider.</summary>
    private double seconds;

    public WaterScene(Backdrops backdrops, SpaceWaterEntry entry, GraphicsDevice graphics)
    {
        this.backdrops = backdrops;
        this.entry = entry;
        place = backdrops.GetWaterPlace(entry);
        player = new EffectPlayer(graphics, ParticleView.Space, MostThings);
    }

    /// <summary>Whether a click throws a ball into the water. In the other places, it only makes a ring.</summary>
    public bool HasBalls => place.HasFloats;

    public bool HasRings => rings is { IsCalm: false };

    /// <summary>What floats, or null where nothing does.</summary>
    public FloatingThings? Things => things;

    /// <summary>The water as it was made last.</summary>
    public EffectWater? Water => water;

    /// <summary>What its own effects wished for in the last step, for sounds.</summary>
    public ReadOnlySpan<EffectWish> Wishes => player.Wishes;

    /// <summary>Where the river falls, or null where there is no fall.</summary>
    public RiverPlace? Fall => place.Fall;

    /// <summary>Uses an effect. Water changes how all of it looks, and everything else is shown on the usual water of the place.</summary>
    /// <param name="shown">The effect with its controls used.</param>
    /// <param name="parts">Its parts, or null for water.</param>
    /// <param name="style">The style.</param>
    public void SetUp(EffectFile shown, Effect? parts, ArtStyle style)
    {
        water = shown.Water is null ? backdrops.ReadWater(entry.UsualWater) : new EffectWater(shown);

        if (water is not null)
        {
            water.Height = entry.Height;
            water.River = place.River;
            water.Rings = rings;
            water.GoTo(seconds);
        }

        bool isFall = shown.Spot == EffectSpot.Waterfall;
        splash = parts is not null && !isFall ? parts : backdrops.Training.FindEffect(entry.Splash, style);
        Effect? wantedFall = isFall ? null : backdrops.Training.FindEffect(entry.Waterfall, style);

        if (wantedFall != fall)
        {
            fall = wantedFall;
            player.Clear();
            StartFall();
        }

        if (place.HasFloats)
        {
            things ??= place.CreateThings(FindWater);
        }
    }

    /// <summary>Makes the water calm again, and puts everything back that floats.</summary>
    public void Restart()
    {
        rings?.Clear();
        things?.Restart();
        player.Clear();
        StartFall();
    }

    public void Step(float stepSeconds, bool isCalm)
    {
        seconds += stepSeconds;
        player.IsCalm = isCalm;
        player.Step(stepSeconds);

        if (water is null)
        {
            return;
        }

        water.IsCalm = isCalm;
        water.Step(stepSeconds);

        if (things is not null)
        {
            things.Step(stepSeconds);

            foreach (Splash hit in things.Splashes)
            {
                ShowSplash(hit);
            }
        }
    }

    /// <summary>Draws the ground and everything that stands there or floats. The water comes later, so that it covers more.</summary>
    public void DrawGround(Frame frame)
    {
        place.Draw(frame);
        things?.Draw(frame);
    }

    /// <summary>Draws the water with its own effects.</summary>
    public void Draw(Frame frame)
    {
        if (water?.Waves is not null)
        {
            water.DrawSea(frame);
        }
        else if (water is not null && place.Water is Mesh area)
        {
            water.Draw(frame, area, new Vector3(0f, entry.Height, 0f));
        }

        player.Draw(frame, frame.Blend);
    }

    /// <summary>Finds where a click meets the water, which is not equally high everywhere.</summary>
    /// <returns>The X and Z, or null where there is no water.</returns>
    public Vector2? FindClicked(Camera camera, Vector2 spot, ScreenSize view)
    {
        const int Searches = 6;
        float height = entry.Height;
        Vector2? found = null;

        for (int search = 0; search < Searches; search++)
        {
            if (camera.ScreenToGround(spot, view, height) is not Vector3 onPlane)
            {
                return null;
            }

            found = new Vector2(onPlane.X, onPlane.Z);
            height = FindWater(found.Value)?.Height ?? height;
        }

        return found is Vector2 clicked && place.IsWater(clicked) ? clicked : null;
    }

    /// <summary>Throws something into the water: a ball that floats, or only what makes a ring.</summary>
    /// <returns>Whether there was water.</returns>
    public bool Touch(Vector2 spot)
    {
        if (!place.IsWater(spot))
        {
            return false;
        }

        if (things is not null)
        {
            things.DropBall(spot);
            return true;
        }

        MakeRing(spot, strength: 1f);
        return true;
    }

    /// <summary>Starts a ring. An effect cannot do that itself, so the game does it at the same moment.</summary>
    /// <param name="spot">The X and Z of its middle.</param>
    /// <param name="strength">How deep it is. 1 is as after a click.</param>
    public void MakeRing(Vector2 spot, float strength)
    {
        if (water is null || !place.IsWater(spot))
        {
            return;
        }

        rings ??= place.CreateRings();
        water.Rings = rings;
        water.Touch(spot, entry.TouchRadius, entry.TouchDepth * strength);
    }

    /// <summary>Finds the water at an X and Z.</summary>
    public WaterPoint? FindWater(Vector2 spot)
    {
        return water?.FindPoint(spot);
    }

    private void StartFall()
    {
        if (fall is not null && place.Fall is RiverPlace edge)
        {
            PlayingEffect playing = player.Start(fall, edge.Position, chance: 1);
            playing.PointAlong(new Vector3(edge.Direction.X, 0f, edge.Direction.Y));
        }
    }

    private void ShowSplash(Splash hit)
    {
        const float UsualSpeed = 5f;
        MakeRing(new Vector2(hit.Place.X, hit.Place.Z), Math.Clamp(hit.Speed / UsualSpeed, 0.1f, 1f));

        if (splash is not null && hit.Speed > SlowestSplash)
        {
            player.Start(splash, hit.Place);
        }
    }
}
