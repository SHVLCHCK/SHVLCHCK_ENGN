// 261230_code
// 261230_documentation
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Figures.Files;

namespace Shvlchck.ActionRoguelite.Tests.Figures;

/// <summary>A small figure with easy numbers: a body with two legs, a hand with a stick, another hand that can hold the stick, and a tail that swings.</summary>
internal static class TestFigure
{
    public const string FileName = "figures/test.json";
    public const string MovementsFileName = "figures/test-movements.json";

    public static FigureBuild Build { get; } = new()
    {
        Joints = new Dictionary<string, FigureJoint>
        {
            ["body"] = new() { At = [0, 10, 0], Group = "legs" },
            ["right-foot"] = new() { At = [0, 0, 2], Group = "legs" },
            ["left-foot"] = new() { At = [0, 0, -2], Group = "legs" },
            ["hand"] = new() { At = [5, 15, 0], On = "body", Group = "upper" },
            ["stick"] = new() { At = [5, 15, 0], On = "hand", Group = "upper" },
            ["other-hand"] = new() { At = [0, 15, -4], On = "body", Group = "upper", Holds = new() { On = "stick", At = [5, 12, 0] } },
            ["tail"] = new()
            {
                At = [-3, 10, 0], On = "body", Group = "upper", Swings = new() { End = [-3, 4, 0], SwingsPerSecond = 2, Calm = 0.3f, MostDegrees = 60 },
            },
        },
        Limbs = new Dictionary<string, FigureLimb>
        {
            ["right-leg"] = new() { On = "body", Points = [[0, 10, 2], [1, 5, 2], [0, 0, 2]], To = "right-foot" },
            ["left-leg"] = new() { On = "body", Points = [[0, 10, -2], [1, 5, -2], [0, 0, -2]], To = "left-foot" },
        },
        Parts =
        [
            new() { Picture = "leg", Limb = "left-leg", Bone = FigureBone.Upper, IsMirrored = true },
            new() { Picture = "leg", Limb = "right-leg", Bone = FigureBone.Upper },
            new() { Picture = "body", On = "body" },
            new() { Picture = "stick", On = "stick", Turned = [0, 0, 0], OnlyWith = "stick" },
        ],
    };

    public static FigureFile File { get; } = new()
    {
        Picture = "figures/test.png",
        PixelsPerUnit = 2f,
        Height = 20f,
        DegreesFromAbove = 0f,
        Build = Build,
        Pictures = new Dictionary<string, PartPicture>
        {
            ["leg"] = CreatePicture([0, -2.5f, 0], width: 4),
            ["body"] = CreatePicture([0, 4, 0], width: 12),
            ["stick"] = CreatePicture([0, 3, 0], width: 2),
        },
    };

    public static MovementsFile Movements { get; } = new()
    {
        Movements = new Dictionary<string, MovementEntry>
        {
            ["stand"] = new() { Seconds = 1f, Repeats = true, FlowSeconds = 0.1f, Poses = [CreatePose(0f, "body", 0f)] },
            ["run"] = new()
            {
                RoundLength = 10f,
                Repeats = true,
                FlowSeconds = 0.1f,
                LeftFollows = ["right-foot"],
                Moments = new Dictionary<string, float> { ["right-foot-down"] = 0f, ["left-foot-down"] = 0.5f },
                Poses = [CreatePose(0f, "right-foot", 3f), CreatePose(0.5f, "right-foot", -3f)],
            },
            ["blow"] = new()
            {
                Seconds = 0.5f,
                FlowSeconds = 0.1f,
                Moments = new Dictionary<string, float> { ["hits"] = 0.5f },
                Poses =
                [
                    new()
                    {
                        At = 0f,
                        Joints = new Dictionary<string, JointPoseEntry> { ["hand"] = new() { Move = [6, 0, 0] }, ["body"] = new() { Move = [2, 0, 0] } },
                    },
                ],
            },
        },
    };

    public static FigureSkeleton CreateSkeleton(FigureBuild? build = null)
    {
        return new FigureSkeleton(build ?? Build, FileName);
    }

    /// <summary>A figure without a graphics card, so it cannot be drawn.</summary>
    public static FigureModel CreateModel(FigureFile? file = null, MovementsFile? movements = null)
    {
        return new FigureModel(file ?? File, movements ?? Movements, FileName, MovementsFileName, sheet: null);
    }

    /// <summary>A pose that moves one joint forward.</summary>
    public static MovementPose CreatePose(float at, string joint, float forward)
    {
        return new MovementPose { At = at, Joints = new Dictionary<string, JointPoseEntry> { [joint] = new() { Move = [forward, 0, 0] } } };
    }

    /// <summary>A picture from the front, the side and the back. Each is in a column of its own.</summary>
    private static PartPicture CreatePicture(float[] middle, int width)
    {
        return new PartPicture
        {
            Middle = middle,
            Sides =
            [
                .. new[] { 0, 90, 180 }.Select((around, column) => new PartSide
                {
                    From = [around, 0],
                    Inside = [column * 100, 0, width, 10, width / 2f, 5],
                    Line = [column * 100, 50, width + 2, 12, (width / 2f) + 1f, 6],
                }),
            ],
        };
    }
}
