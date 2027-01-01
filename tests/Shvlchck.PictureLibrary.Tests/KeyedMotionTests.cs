// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.PixelArt;
using Shvlchck.PixelArt.Side.Files;
using Shvlchck.PixelArt.Side.Puppets;

namespace Shvlchck.PictureLibrary.Tests;

/// <summary>What movements seen from above and from the side share, tested with those from the side.</summary>
public sealed class KeyedMotionTests
{
    [Fact]
    public void AMovementIsMadeAfterTheOneThatItCopies()
    {
        IReadOnlyDictionary<string, Motion> motions = Build(
            ("copy", CreateMotion() with { Keys = [CreateCopy(0f, "walk"), CreatePose(6f, hipsX: 9f)] }),
            ("walk", CreateMotion() with { Keys = [CreatePose(0f, hipsX: 5f)] }));

        Assert.Equal(5f, motions["copy"].GetPose(0f)[PoseChannel.HipsX]);
        Assert.Equal(9f, motions["copy"].GetPose(6f)[PoseChannel.HipsX]);
    }

    [Fact]
    public void TheFarLegDoesTheSameSomePicturesLater()
    {
        MotionFile walk = CreateMotion() with
        {
            Repeats = true,
            FarLegFollowsAfterFrames = 4,
            Keys = [CreatePose(0f, hipsX: 0f), CreatePose(4f, hipsX: 0f) with { NearFoot = new Foot { X = 8f, Y = 2f, Tilt = 10f } }],
        };

        Motion motion = Build(("walk", walk))["walk"];

        for (float frame = 0f; frame < 8f; frame++)
        {
            Assert.Equal(
                motion.GetPose(frame)[PoseChannel.NearFootX], motion.GetPose((frame + 4f) % 8f)[PoseChannel.FarFootX], tolerance: 0.001f);
        }
    }

    [Theory]
    [InlineData("circle", "It copies a pose from itself, by way of circle.")]
    [InlineData("unknown", "There is no movement 'jump'.")]
    [InlineData("order", "The key pose at 2 comes after the one at 4. Put them in order.")]
    [InlineData("empty", "It has a list without key poses.")]
    [InlineData("leg", "'farLegFollowsAfterFrames' works only in a movement that repeats.")]
    [InlineData("missing", "No key pose names HipsX")]
    public void AMistakeNamesTheFileAndSaysWhatToDo(string name, string message)
    {
        MotionFile usual = CreateMotion();
        MotionFile wrong = name switch
        {
            "circle" => usual with { Keys = [CreateCopy(0f, name)] },
            "unknown" => usual with { After = "jump" },
            "order" => usual with { Keys = [CreatePose(4f, hipsX: 0f), CreatePose(2f, hipsX: 0f)] },
            "empty" => usual with { Keys = [] },
            "leg" => usual with { FarLegFollowsAfterFrames = 2 },
            _ => usual with { Keys = [CreatePose(0f, hipsX: 0f) with { Hips = null }] },
        };

        ShvlchckException error = Assert.Throws<ShvlchckException>(() => Build((name, wrong)));

        Assert.Equal(MotionLibrary.ErrorCode, error.Code);
        Assert.Contains($"motions/{name}.json: {message}", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WhatComesBeforeIsPlayedFirstAndALoopSeveralTimes()
    {
        Dictionary<string, MotionFile> files = new()
        {
            ["stand"] = CreateMotion() with { Repeats = true },
            ["jump"] = CreateMotion() with { After = "stand" },
            ["fall"] = CreateMotion() with { After = "jump", Repeats = true },
        };

        Assert.Equal(Enumerable.Repeat("stand", 5), EarlierMotions.Find("stand", name => files[name]));
        Assert.Equal(
            [.. Enumerable.Repeat("stand", 5), "stand", "jump", .. Enumerable.Repeat("fall", 5)],
            EarlierMotions.Find("fall", name => files[name]));
    }

    [Theory]
    [InlineData(null, null, null, "It needs either 'keys' or 'like', and not both.")]
    [InlineData("arm", null, null, "It moves like 'arm', which has no keys of its own in this movement.")]
    [InlineData("leg", 2, null, "'framesLater' works only in a movement that repeats.")]
    [InlineData(null, null, new float[0], "It has no keys. Add at least one, or remove the part.")]
    [InlineData(null, null, new[] { 3f, 3f }, "Its keys must be in their order.")]
    [InlineData(null, null, new[] { 3f, 4f }, null)]
    [InlineData("leg", null, null, null)]
    public void TheMovementOfAPartIsChecked(string? like, int? framesLater, float[]? keyFrames, string? mistake)
    {
        Dictionary<string, FigureTrack> tracks = new() { ["leg"] = CreateTrack(null, null, [0f]), ["arm"] = CreateTrack("leg", null, null) };

        Assert.Equal(mistake, FigureTrackCheck.FindMistake(CreateTrack(like, framesLater, keyFrames), tracks, repeats: false));
    }

    private static FigureTrack CreateTrack(string? like, int? framesLater, IReadOnlyList<float>? keyFrames)
    {
        return new FigureTrack { Like = like, FramesLater = framesLater, Keys = keyFrames?.Select(at => new FigureKey { At = at }).ToList() };
    }

    private static IReadOnlyDictionary<string, Motion> Build(params (string Name, MotionFile File)[] files)
    {
        return new MotionLibrary().Build(files.ToDictionary(file => file.Name, file => file.File));
    }

    private static MotionFile CreateMotion()
    {
        return new MotionFile { Frames = 8, FramesPerSecond = 10, Repeats = false, Moments = [], Keys = [CreatePose(0f, hipsX: 0f)] };
    }

    private static KeyPose CreateCopy(float at, string motion)
    {
        return new KeyPose { At = at, Copy = new CopiedPose { Motion = motion, Frame = 0f } };
    }

    private static KeyPose CreatePose(float at, float hipsX)
    {
        Foot foot = new() { X = 0f, Y = 0f, Tilt = 0f };
        Arm arm = new() { Swing = 0f, Bend = 0f, Out = 0f };
        Grip grip = new() { At = 0f, Hold = 1f };
        return new KeyPose
        {
            At = at,
            Hips = new Place { X = hipsX, Y = 20f },
            Turn = 0f,
            Lean = 0f,
            HeadTilt = 0f,
            NearFoot = foot,
            FarFoot = foot,
            NearArm = arm,
            FarArm = arm,
            Shovel = new ShovelPlace { From = ShovelOrigin.Shoulder, X = 0f, Y = 0f, Angle = 0f },
            NearGrip = grip,
            FarGrip = grip,
        };
    }
}
