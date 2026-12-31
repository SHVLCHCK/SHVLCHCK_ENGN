// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Art;
using Shvlchck.Games.ActionRoguelite.Art.Cartoon;
using Shvlchck.Games.ActionRoguelite.Drawing;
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
            Assert.Contains(heroine.Movements[tool.Swing].Moments, moment => moment.Name == "strike");
            Assert.Contains(data.Read("figures/heroine.json", FigureFile.Format).Build.Parts, part => part.OnlyWith == tool.Name);
        }

        Assert.Superset(new HashSet<string> { RoomVisit.Roll, RoomVisit.Dig, "hit", "beaten", "eat", "climb-rope" }, heroine.Movements.Keys.ToHashSet());

        Assert.Contains("legs", heroine.Skeleton.Groups);
        Assert.NotNull(heroine.Movements["run"].RoundLength);
        Assert.NotNull(heroine.Movements["stand"].Seconds);
    }

    /// <summary>What she wears is seen on her, and only while she wears it.</summary>
    [Fact]
    public void EveryHatAndAllBootsAreOnTheHeroine()
    {
        using GameData data = OpenGame();
        IReadOnlyList<FigurePart> parts = data.Read("figures/heroine.json", FigureFile.Format).Build.Parts;
        IReadOnlyDictionary<string, ItemEntry> items = data.Read(ItemsFile.FileName, ItemsFile.Format).Items;

        Assert.All(items.Where(item => item.Value.Kind == "hat"), hat => Assert.Contains(parts, part => part.OnlyWith == hat.Key && part.On == "head"));

        foreach (string boots in items.Where(item => item.Value.Kind == "boots").Select(item => item.Key).Append("own-boots"))
        {
            Assert.Equal(["left-foot", "right-foot"], parts.Where(part => part.OnlyWith == boots).Select(part => part.On!).Order());
        }

        foreach (JarEntry jar in data.Read(HeroineFile.FileName, HeroineFile.Format).Jars)
        {
            Assert.Contains(parts, part => part.OnlyWith == jar.Move && part.On == "left-hand");
        }
    }

    [Fact]
    public void WhoeverTalksHasTheirMovementsAndAMouth()
    {
        using GameData data = OpenGame();
        FigureEntry[] people =
        [
            data.Read(NightLookFile.FileName, NightLookFile.Format).Visitor,
            .. data.Read(VillageFile.FileName, VillageFile.Format).Villagers.Select(villager => villager.Look),
        ];

        foreach (FigureEntry person in people)
        {
            FigureModel model = Load(data, person.Figure, person.Movements);
            Assert.True(model.Movements["stand"].Repeats);
            Assert.True(model.Movements["talk"].Repeats);
            Assert.Contains(data.Read(person.Figure, FigureFile.Format).Build.Parts, part => part.OnlyWith == "open-mouth");
        }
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

    /// <summary>Each part of a move begins in the picture when it begins in the rules, so the picture needs a moment for it.</summary>
    [Fact]
    public void EveryMoveOfTheFightHasAMovementWithItsMoments()
    {
        using GameData data = OpenGame();
        FightFiles files = FightFiles.Load(data);
        FightLookFile look = data.Read(FightLookFile.FileName, FightLookFile.Format);

        foreach (string move in files.Heroine.Tools.Select(tool => tool.Swing).Concat(files.Heroine.Jars.Select(jar => jar.Move)).Append(RoomVisit.Roll).Append(RoomVisit.Dig))
        {
            AssertFits(LoadHeroine(data), move);
        }

        foreach ((string name, EnemySettings enemy) in files.Enemies.Enemies)
        {
            FigureEntry entry = look.Enemies[name];
            FigureModel model = Load(data, entry.Figure, entry.Movements);
            Assert.Superset(new HashSet<string> { "stand", "run", "hit", "beaten" }, model.Movements.Keys.ToHashSet());

            IEnumerable<string> ofStages = (enemy.Stages ?? []).SelectMany(stage => stage.Moves.Append(stage.BeginsWith!));

            foreach (string move in (enemy.Attacks ?? []).Select(attack => attack.Move).Concat(ofStages).Concat(enemy.GameBegins!).Distinct())
            {
                AssertFits(model, move);
            }
        }

        void AssertFits(FigureModel model, string move)
        {
            IReadOnlyList<MovePart> parts = files.Moves.GetMove(move);
            float last = 0f;

            for (int index = 0; index < parts.Count; index++)
            {
                float begins = MoveTiming.Find(model.Movements[move], parts, index, 0f);
                float ends = MoveTiming.Find(model.Movements[move], parts, index, 1f);
                Assert.True(begins >= last && ends > begins, $"Part {index} of '{move}' goes from {begins} to {ends}.");
                last = begins;
            }

            Assert.Equal(1f, MoveTiming.Find(model.Movements[move], parts, parts.Count - 1, 1f), 0.001f);
        }
    }

    /// <summary>One format for a person, a rat, a clod and a giant.</summary>
    [Theory]
    [InlineData("heroine", "heroine")]
    [InlineData("clod", "clod")]
    [InlineData("big-clod", "big-clod")]
    [InlineData("rat", "rat")]
    [InlineData("boar", "boar")]
    [InlineData("toad", "toad")]
    [InlineData("lantern-mole", "lantern-mole")]
    [InlineData("landlord", "landlord")]
    [InlineData("visitor", "villager")]
    [InlineData("villager-baker", "villager")]
    [InlineData("villager-smith", "villager")]
    [InlineData("villager-beekeeper", "villager")]
    [InlineData("villager-grandmother", "villager")]
    public void NoMovementTearsAFigureApart(string name, string moves)
    {
        using GameData art = GameData.OpenFolder(ArtFolder);
        using GameData game = OpenGame();
        CartoonFigureFile figure = art.Read($"figures/{name}.json", CartoonFigureFile.Format);
        FigureSkeleton skeleton = new(figure.Build, name);
        MovementsFile movements = game.Read($"figures/{moves}-movements.json", MovementsFile.Format);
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
        return Load(data, "figures/heroine.json", "figures/heroine-movements.json");
    }

    private static FigureModel Load(GameData data, string figure, string movements)
    {
        return new FigureModel(data.Read(figure, FigureFile.Format), data.Read(movements, MovementsFile.Format), figure, movements, sheet: null);
    }

    private static GameData OpenGame()
    {
        return GameData.Open(typeof(ActionRogueliteGame).Assembly);
    }
}
