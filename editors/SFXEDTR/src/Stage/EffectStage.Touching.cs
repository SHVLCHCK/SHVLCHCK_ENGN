// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <content>What the pointer does in the view: it hits, touches water, pulls the ball, draws marks and turns the camera.</content>
internal sealed partial class EffectStage
{
    /// <summary>Hits the effect in the middle of the side that looks to the other figure.</summary>
    public void HitMiddle()
    {
        if (CanBeHit)
        {
            duel.HitMiddle();
        }
    }

    /// <summary>Throws something into the water: a ball that floats, or what makes a ring. Where there is no water, nothing happens.</summary>
    /// <param name="spot">The spot in the view, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    /// <returns>Whether there was water.</returns>
    public bool TouchWaterAt(Vector2 spot, ScreenSize view)
    {
        return water?.FindClicked(AimSpaceCamera(), spot, view) is Vector2 place && water.Touch(place);
    }

    /// <summary>Throws something into the water where the camera looks.</summary>
    public bool TouchWaterInMiddle()
    {
        return water?.Touch(FindMiddleOfWater()) ?? false;
    }

    /// <summary>Touches something at the flat pond, such as the water into which the figure then jumps.</summary>
    /// <param name="spot">The spot in the view, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    /// <returns>Whether something happened.</returns>
    public bool TouchPondAt(Vector2 spot, ScreenSize view)
    {
        return pond is not null && AimFlatCamera(view).ScreenToWorld(spot, view) is Vector3 place && pond.Touch(new Vector2(place.X, place.Y));
    }

    /// <summary>Touches what the camera of the flat pond looks at.</summary>
    public void TouchPondInMiddle()
    {
        pond?.Touch(pond.Middle - Vector2.UnitX);
    }

    /// <summary>Holds the ball of the meadow, when it is there.</summary>
    /// <param name="spot">The spot in the view, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    /// <returns>Whether the ball was there.</returns>
    public bool HoldBall(Vector2 spot, ScreenSize view)
    {
        bool isThere = meadow?.IsOnBall(AimSpaceCamera(), spot, view) ?? false;

        if (isThere)
        {
            meadow!.PullBall(AimSpaceCamera(), spot, view);
        }

        return isThere;
    }

    /// <summary>Pulls the ball to a spot of the view.</summary>
    public void PullBall(Vector2 spot, ScreenSize view)
    {
        meadow?.PullBall(AimSpaceCamera(), spot, view);
    }

    /// <summary>Lets the ball go, which rolls on.</summary>
    public void LetBallGo()
    {
        if (meadow is not null)
        {
            meadow.Ball.Target = null;
        }
    }

    /// <summary>Pushes the ball away from the camera, for somebody without a mouse.</summary>
    public void KickBall()
    {
        const float Speed = 5f;

        if (meadow is not null)
        {
            AimSpaceCamera();
            Vector3 way = meadow.Ball.Position - spaceView.Eye;
            meadow.Ball.Kick(Vector2.Normalize(new Vector2(way.X, way.Z)) * Speed);
        }
    }

    /// <summary>Begins to leave marks in the ground with the mouse.</summary>
    /// <param name="spot">The spot in the view, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    /// <returns>Whether there is ground that can show them.</returns>
    public bool BeginMarks(Vector2 spot, ScreenSize view)
    {
        return marks?.BeginDrawing(AimSpaceCamera(), spot, view) ?? false;
    }

    /// <summary>Leaves marks up to a spot of the view. Call it once in every step.</summary>
    public void DrawMarks(Vector2 spot, ScreenSize view)
    {
        marks?.DrawTo(AimSpaceCamera(), spot, view);
    }

    /// <summary>Turns the camera around the water or the things that wear a material.</summary>
    /// <param name="way">How far the mouse went, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    public void TurnCamera(Vector2 way, ScreenSize view)
    {
        const float DegreesForWholeHeight = 120f;

        if (pond is not null)
        {
            float unitsPerPixel = FindViewHeight(view) / view.Height;
            pond.Turn(new Vector2(-way.X, way.Y) * unitsPerPixel);
            return;
        }

        Vector2 degrees = way / view.Height * DegreesForWholeHeight;
        spaceView.Turn(-degrees.X, degrees.Y);
    }

    /// <summary>Gives the X and Z of the spot at which the camera looks.</summary>
    private Vector2 FindMiddleOfWater()
    {
        return new Vector2(Space!.Camera.TargetX ?? 0f, Space.Camera.TargetZ ?? 0f);
    }

    /// <summary>Hits the effect at a place of the view, as something in a game would hit a shield.</summary>
    /// <param name="spot">The spot in the view, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    /// <returns>Whether something was there.</returns>
    public bool HitAt(Vector2 spot, ScreenSize view)
    {
        if (!CanBeHit)
        {
            return false;
        }

        if (Space is not null)
        {
            // Any two points of the line below the mouse do, as long as the first one is nearer.
            const float NearZ = 0.5f;
            Camera camera = AimSpaceCamera();
            Vector3? near = camera.ScreenToWorld(spot, view, NearZ);
            Vector3? far = camera.ScreenToWorld(spot, view, -NearZ);

            return near is Vector3 first && far is Vector3 second
                && (camera.GetDistance(first, view) < camera.GetDistance(second, view) ? duel.HitAlong(first, second) : duel.HitAlong(second, first));
        }

        if (AimFlatCamera(view).ScreenToWorld(spot, view) is not Vector3 place)
        {
            return false;
        }

        // Seen from above, height goes up the picture as well.
        float depth = Backdrop == BackdropKind.Place ? FindTrainingSpot().Y : 0f;
        Vector3 found = new(place.X, place.Y - depth, depth);
        return duel.HitAlong(found, found);
    }
}
