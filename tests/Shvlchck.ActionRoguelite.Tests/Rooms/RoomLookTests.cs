// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.GroundSigns;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Rooms;

/// <summary>Which level looks how, and whether the signs on the ground can be seen on all of them.</summary>
public sealed class RoomLookTests : IDisposable
{
    /// <summary>How far a sign has to be from the color of a ground. Black and white are 1.73 apart.</summary>
    private const float LeastDistance = 0.4f;

    private readonly TestGameFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void EveryLevelHasATunnelAndALightOfItsOwn()
    {
        using GameData data = TestRoom.OpenGame();
        RoomLookFile look = RoomLookFile.Load(data);
        LightsFile lights = LightsFile.Load(data, look);

        // The hall is the last one in the plan. It looks as its kind of room says.
        int levels = TestRoom.LoadTunnels(data).File.Plan.Levels.Count - 1;

        Assert.Equal(levels, look.Levels.Count);
        Assert.Equal(levels, look.Levels.Select(level => level.Tunnel).Distinct().Count());
        Assert.Equal(levels, look.Levels.Select(level => level.Light).Distinct().Count());
        Assert.All(look.Levels, level => Assert.Contains(level.Light, lights.Places.Keys));
        Assert.NotEqual(look.FindLight(0, RoomKinds.Fight), look.FindLight(0, RoomKinds.Rest));
        Assert.Contains(look.FindLight(levels, RoomKinds.Hall), lights.Places.Keys);
    }

    [Fact]
    public void EverythingThatStandsAroundHasAModel()
    {
        using GameData data = TestRoom.OpenGame();
        ModelsFile models = data.Read(ModelsFile.FileName, ModelsFile.Format);

        foreach (TunnelLook tunnel in RoomLookFile.Load(data).Tunnels.Values)
        {
            Assert.NotEmpty(tunnel.Things);
            Assert.All(tunnel.Things, thing => Assert.Contains(thing.Model, models.Models.Keys));
        }
    }

    /// <summary>The orange of an attack and the yellow of a wall that comes have to be seen at once on every ground.</summary>
    [Fact]
    public void TheSignsAreDifferentFromEveryGround()
    {
        using GameData data = TestRoom.OpenGame();
        SignLook signs = data.Read(FightLookFile.FileName, FightLookFile.Format).Signs;
        Color arrows = data.Read(HallLookFile.FileName, HallLookFile.Format).Walls.Arrows;

        foreach (TunnelLook tunnel in RoomLookFile.Load(data).Tunnels.Values)
        {
            string[] grounds = [tunnel.Look.Pictures.Ground, .. tunnel.Look.Kinds.Values.Select(kind => kind.Patch?.Picture).OfType<string>()];

            foreach (string picture in grounds.Distinct())
            {
                Vector3 ground = FindAverage(Image.FromPng(data.ReadBytes(picture), picture));
                Assert.True(Vector3.Distance(ground, ToVector(signs.Area)) > LeastDistance, $"The sign of an attack is lost on {picture}, which is {ground}.");
                Assert.True(Vector3.Distance(ground, ToVector(arrows)) > LeastDistance, $"The sign of a wall is lost on {picture}, which is {ground}.");
            }
        }
    }

    [Theory]
    [InlineData("\"tunnel\": \"sunken-cellar\"", "\"tunnel\": \"cellar\"", "no kind of tunnel 'cellar'")]
    [InlineData("\"rest\": {", "\"bed\": {", "no kind of room 'bed'")]
    public void AMistakeInTheLooksIsNamed(string old, string changed, string named)
    {
        folder.Change(RoomLookFile.FileName, old, changed);
        using GameData data = folder.Open();

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => RoomLookFile.Load(data));

        Assert.Contains(named, mistake.Message, StringComparison.Ordinal);
    }

    private static Vector3 FindAverage(Image picture)
    {
        Vector3 sum = Vector3.Zero;

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                sum += ToVector(picture.GetPixel(x, y));
            }
        }

        return sum / (picture.Width * picture.Height);
    }

    private static Vector3 ToVector(Color color)
    {
        return new Vector3(color.Red, color.Green, color.Blue);
    }
}
