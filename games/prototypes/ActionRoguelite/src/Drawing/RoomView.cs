// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Where the camera is and what the light is like. A key goes to the next of each, so that they can be compared.</summary>
internal sealed class RoomView
{
    private readonly ViewsFile views;
    private readonly LightsFile lights;
    private RoomVisit shownVisit;
    private FollowCamera camera;
    private int viewIndex;
    private string placeLight;

    /// <summary>Which of the lights that are the same everywhere, or -1 for that of the place.</summary>
    private int lightIndex = -1;

    /// <param name="views">The ways of looking into a room.</param>
    /// <param name="lights">The kinds of light.</param>
    /// <param name="visit">The visit with which the game begins.</param>
    /// <param name="placeLight">The name of the light that its room has.</param>
    public RoomView(ViewsFile views, LightsFile lights, RoomVisit visit, string placeLight)
    {
        this.views = views;
        this.lights = lights;
        this.placeLight = placeLight;
        shownVisit = visit;
        camera = new FollowCamera(View.Camera, FindTarget(visit.Feet));
        Light = LightEntry.CreateLight();
    }

    /// <summary>How the camera looks now.</summary>
    public ViewEntry View => views.Views[viewIndex];

    /// <summary>Which kind of light there is now.</summary>
    public LightEntry LightEntry => lightIndex < 0 ? lights.Places[placeLight] : lights.Lights[lightIndex];

    /// <summary>The same light for the engine.</summary>
    public Light Light { get; private set; }

    /// <summary>The direction on the ground that goes away from the viewer.</summary>
    public Vector3 Away => camera.UpOnScreen;

    /// <summary>Turns where the player steers into a direction on the map, so that up is always up on the picture.</summary>
    public Vector2 Steer(Vector2 direction)
    {
        Vector3 way = (camera.RightOnScreen * direction.X) + (camera.UpOnScreen * direction.Y);
        return new Vector2(way.X, -way.Z);
    }

    /// <summary>Goes after her for one step.</summary>
    public void Follow(Vector2 feet, float seconds)
    {
        camera.Follow(FindTarget(feet), seconds);
    }

    /// <summary>Looks at once at her when she is in another room. She stands somewhere else there, and the camera should not fly to her.</summary>
    /// <param name="visit">The visit.</param>
    /// <param name="ownLight">The name of the light that its room has.</param>
    public void Show(RoomVisit visit, string ownLight)
    {
        if (visit != shownVisit)
        {
            shownVisit = visit;
            camera.JumpTo(FindTarget(visit.Feet));
        }

        if (ownLight != placeLight)
        {
            placeLight = ownLight;
            Light = LightEntry.CreateLight();
        }
    }

    /// <summary>Goes to the next way of looking into the room.</summary>
    public void ShowNextView(Vector2 feet)
    {
        viewIndex = (viewIndex + 1) % views.Views.Count;
        camera = new FollowCamera(View.Camera, FindTarget(feet));
    }

    /// <summary>Goes to the next kind of light. After the last one comes that of the place again.</summary>
    public void ShowNextLight()
    {
        lightIndex = lightIndex == lights.Lights.Count - 1 ? -1 : lightIndex + 1;
        Light = LightEntry.CreateLight();
    }

    /// <summary>Gives the camera for drawing.</summary>
    /// <param name="blend">How far the drawn moment is between the last two steps.</param>
    public Camera GetCamera(float blend)
    {
        return camera.GetCamera(blend);
    }

    /// <summary>In a large room the camera goes along with her, but never so far that much of the dark around the room is in the picture.</summary>
    private Vector3 FindTarget(Vector2 feet)
    {
        Vector2 roomSize = shownVisit.Room.Size;
        Vector2 middle = roomSize / 2f;
        Vector2 most = Vector2.Max((roomSize - new Vector2(views.ShowsTiles[0], views.ShowsTiles[1])) / 2f, Vector2.Zero);
        Vector2 place = Vector2.Clamp(feet, middle - most, middle + most);
        return RoomShapes.ToWorld(place, views.LooksAbove);
    }
}
