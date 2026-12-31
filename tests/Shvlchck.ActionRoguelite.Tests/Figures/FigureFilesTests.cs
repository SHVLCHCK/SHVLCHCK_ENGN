// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Art;
using Shvlchck.Games.ActionRoguelite.Art.Cartoon;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Figures.Files;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Figures;

/// <summary>Checks the real figures: a person, a clod, a rat on four legs and a giant.</summary>
public sealed class FigureFilesTests
{
    /// <summary>Everything of a figure is at most this many times its height away from where it stands. A tail and a raised shovel are far out.</summary>
    private const float FarthestPlace = 1.7f;

    /// <summary>
    /// A bone may become this many times as long. The pictures only stretch up to 1.3 times, and a hand or a foot covers the small gap after them.
    /// </summary>
    private const float LongestBone = 1.5f;

    private static readonly string ArtFolder = Path.Combine(SavedSchema.FindRepository(), "games", "prototypes", "ActionRoguelite", "art");

    [Fact]
    public void TheHeroineHasEveryMovementThatTheGamePlays()
    {
        using GameData data = OpenGame();
        FigureModel heroine = LoadHeroine(data);

        foreach (ToolEntry tool in data.Read(HeroineFile.FileName, HeroineFile.Format).Tools)
        {
            Assert.Contains(heroine.Movements[tool.Swing].Moments, moment => moment.Name == "blade-hits");
            Assert.Contains(data.Read("figures/heroine.json", FigureFile.Format).Build.Parts, part => part.OnlyWith == tool.Name);

            // The next swing may begin before the picture ends, but never before the blade has hit.
            float hitAfter = heroine.Movements[tool.Swing].Moments[0].At * heroine.Movements[tool.Swing].Seconds!.Value;
            Assert.True(hitAfter < tool.SecondsPerSwing, $"The {tool.Name} hits after {hitAfter} seconds.");
        }

        Assert.Contains("legs", heroine.Skeleton.Groups);
        Assert.NotNull(heroine.Movements["run"].RoundLength);
        Assert.NotNull(heroine.Movements["stand"].Seconds);
    }

    [Theory]
    [InlineData("shovel-swing")]
    [InlineData("pickaxe-swing")]
    public void BothHandsHoldTheToolDuringASwing(string swing)
    {
        using GameData data = OpenGame();
        FigureModel heroine = LoadHeroine(data);
        int tool = heroine.Skeleton.FindJoint("tool", "test");
        int hand = heroine.Skeleton.FindJoint("left-hand", "test");

        ForEveryMoment(heroine, swing, frames =>
        {
            float alongTool = Vector3.Transform(frames.Joints[hand].Place - frames.Joints[tool].Place, Quaternion.Conjugate(frames.Joints[tool].Turn)).Y;
            float away = Vector3.Distance(frames.Joints[hand].Place, frames.Joints[tool].Find(new Vector3(0f, alongTool, 0f)));
            Assert.True(away < 4f, $"The left hand is {away} away from the handle.");
        });
    }

    [Fact]
    public void AFootThatIsDownDoesNotSlide()
    {
        using GameData data = OpenGame();
        FigureModel heroine = LoadHeroine(data);
        FigureMovement run = heroine.Movements["run"];
        int foot = heroine.Skeleton.FindJoint("right-foot", "test");

        // While the foot is down, it goes back as far as she goes forward.
        float slides = MathF.Abs(GetForward(0.02f) - GetForward(0.16f) - (0.14f * run.RoundLength!.Value));

        Assert.True(slides < 1.5f, $"The foot slides by {slides}.");

        float GetForward(float moment)
        {
            JointPose[] pose = new JointPose[heroine.Skeleton.JointNames.Count];
            run.Apply(moment, pose);
            return pose[foot].Move.X;
        }
    }

    /// <summary>One format for a person, a rat, a clod and a giant. The game does not have the rat and the giant yet.</summary>
    [Theory]
    [InlineData("heroine")]
    [InlineData("clod")]
    [InlineData("rat")]
    [InlineData("landlord")]
    public void NoMovementTearsAFigureApart(string name)
    {
        using GameData art = GameData.OpenFolder(ArtFolder);
        using GameData game = OpenGame();
        CartoonFigureFile figure = art.Read($"figures/{name}.json", CartoonFigureFile.Format);
        FigureSkeleton skeleton = new(figure.Build, name);
        GameData withMovements = GameArt.PlannedFigureNames.Contains(name) ? art : game;
        MovementsFile movements = withMovements.Read($"figures/{name}-movements.json", MovementsFile.Format);
        FigureFile file = new()
        {
            Picture = "none.png",
            PixelsPerUnit = 1f,
            Height = figure.Height,
            DegreesFromAbove = figure.DegreesFromAbove,
            Build = figure.Build with { Parts = [] },
            Pictures = new Dictionary<string, PartPicture>(),
        };
        FigureModel model = new(file, movements, name, name, sheet: null);

        foreach (string movement in model.Movements.Keys)
        {
            ForEveryMoment(model, movement, frames =>
            {
                Assert.All(frames.Joints, joint => AssertIsNear(joint.Place));
                Assert.All(frames.Bones, bone => AssertIsNear(bone.End));
                Assert.True(LongestStretch(skeleton, frames) < LongestBone, $"A limb becomes {LongestStretch(skeleton, frames)} times as long in '{movement}'.");
            });
        }

        void AssertIsNear(Vector3 place)
        {
            Assert.True(place.Length() < FarthestPlace * figure.Height, $"Something is at {place}.");
        }
    }

    [Theory]
    [InlineData("rat")]
    [InlineData("landlord")]
    public void ThePlannedFiguresCanBeDrawnAndPlayed(string name)
    {
        using GameData art = GameData.OpenFolder(ArtFolder);
        CartoonSheet sheet = GameArt.DrawFigure(art, name);

        FigureModel model = new(sheet.Figure, art.Read($"figures/{name}-movements.json", MovementsFile.Format), name, name, sheet: null);

        Assert.True(model.Movements.Count >= 3);
        Assert.InRange(sheet.BytesOnTheCard, 1, GameArt.MostBytesOfAFigure);
    }

    [Fact]
    public void EveryPlannedFigureIsTested()
    {
        Assert.Equal(["rat", "landlord"], GameArt.PlannedFigureNames);
    }

    private static float LongestStretch(FigureSkeleton skeleton, FigureFrames frames)
    {
        return Enumerable.Range(0, frames.Bones.Length)
            .Select(bone => Vector3.Distance(frames.Bones[bone].Start, frames.Bones[bone].End) / skeleton.GetBoneLength(bone))
            .DefaultIfEmpty(1f).Max();
    }

    private static void ForEveryMoment(FigureModel model, string movement, Action<FigureFrames> check)
    {
        FigureFrames frames = new(model.Skeleton);

        for (int step = 0; step <= 40; step++)
        {
            JointPose[] pose = new JointPose[model.Skeleton.JointNames.Count];
            model.Movements[movement].Apply(step / 40f, pose);
            model.Skeleton.Solve(pose, new Vector3[model.Skeleton.SwingCount], frames);
            check(frames);
        }
    }

    private static FigureModel LoadHeroine(GameData data)
    {
        return new FigureModel(
            data.Read("figures/heroine.json", FigureFile.Format),
            data.Read("figures/heroine-movements.json", MovementsFile.Format),
            "figures/heroine.json",
            "figures/heroine-movements.json",
            sheet: null);
    }

    private static GameData OpenGame()
    {
        return GameData.Open(typeof(ActionRogueliteGame).Assembly);
    }
}
