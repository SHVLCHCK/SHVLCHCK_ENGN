// 270101_code
// 270101_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.PaintedPlaces.Tests;

/// <summary>A game with a hill by day and by night, and a room with rain behind its window.</summary>
internal sealed class TestPlaces : IDisposable
{
    public const int StepsPerSecond = 60;

    /// <summary>One pixel of the window is one pixel of the pictures.</summary>
    public static readonly ScreenSize Screen = new(200, 100);

    public const string Usual = """
        {
          "formatVersion": 1,
          "view": {
            "width": 200, "height": 100, "secondsOfDark": 0.5, "secondsOfLight": 0.4, "secondsOfThings": 0.2, "secondsOfTravel": 0.3,
            "sway": 40, "secondsOfSway": 0.2, "speedOfPeople": 0.9, "dimmedLight": 0.5, "dimmedCorners": 0.3, "secondsOfDimming": 0.2,
            "calmAir": 0.5, "haloStrength": 1
          },
          "pictures": {
            "hill": { "layers": [ { "picture": "back.png", "speed": 0 }, { "picture": "front.png", "speed": 0.5 }, { "picture": "front.png", "speed": 1, "isInFront": true } ] },
            "room": { "layers": [ { "picture": "back.png", "speed": 0.5 } ] }
          },
          "things": {
            "moon": { "picture": "hill", "layer": 0, "x": -60, "y": 60, "file": "thing.png" },
            "fire": { "picture": "hill", "layer": 1, "x": 20, "y": 0, "file": "thing.png", "frames": [ { "x": 0, "y": 0, "width": 10, "height": 20 }, { "x": 10, "y": 0, "width": 10, "height": 20 } ], "secondsPerFrame": 0.5 },
            "cup": { "picture": "room", "layer": 0, "x": 0, "y": 10, "file": "thing.png" }
          },
          "lights": {
            "day": { "light": "#ffffff" },
            "night": { "light": "#404060", "tint": "#c0c0ff", "contrast": 0.8, "darkCorners": 0.4 }
          },
          "air": {
            "rain": {
              "look": { "color": "#8899ff", "size": 1, "seconds": 1, "spread": 0, "speed": 0, "upwardSpeed": 0, "gravity": 100, "perSecond": 200 },
              "from": { "left": -100, "bottom": 100, "width": 200, "height": 0 }, "length": 8, "wind": 10, "layer": 0
            }
          },
          "places": {
            "hill-day": { "picture": "hill", "light": "day", "things": [ { "thing": "fire" } ], "instead": [ { "needs": ["late", "tired"], "place": "room" }, { "needs": ["late"], "place": "hill-night" } ] },
            "hill-night": {
              "picture": "hill", "light": "night", "up": 50,
              "things": [ { "thing": "moon", "shine": 1, "halo": 0.5 }, { "thing": "fire", "x": 60, "lamp": { "color": "#ffaa55", "reach": 80, "strength": 1, "flicker": 0.3 } } ]
            },
            "room": {
              "picture": "room", "light": "night", "up": 20, "upAtFirst": 80, "things": [ { "thing": "cup" } ], "air": ["rain"],
              "arrival": {
                "shake": 5, "secondsOfShake": 0.5, "from": { "left": -10, "bottom": 0, "width": 20, "height": 0 },
                "burst": { "color": "#aaaaaa", "size": 2, "seconds": 0.5, "spread": 0, "speed": 20, "upwardSpeed": 40, "gravity": 100, "count": 12 }
              }
            }
          }
        }
        """;

    private readonly TemporaryFolder folder = new();

    public TestPlaces()
    {
        new Image(40, 120).SavePng(folder.PathTo("back.png"));
        new Image(40, 60).SavePng(folder.PathTo("front.png"));
        new Image(20, 20).SavePng(folder.PathTo("thing.png"));
    }

    public PaintedPlaceSet Load(string contents = Usual)
    {
        File.WriteAllText(folder.PathTo("places.json"), contents);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return PaintedPlaceSet.Load(data, "places.json");
    }

    public PlaceShow Show(string place)
    {
        PlaceShow show = new(Load(), StepsPerSecond);
        show.GoTo(place);
        return show;
    }

    public static void Step(PlaceShow show, float seconds, float aside = 0f)
    {
        for (int step = 0; step < (int)MathF.Round(seconds * StepsPerSecond); step++)
        {
            show.Step(aside);
        }
    }

    public void Dispose()
    {
        folder.Dispose();
    }
}
