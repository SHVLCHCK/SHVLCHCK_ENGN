// 261229_code
// 261229_documentation
using System.Text;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The row of bricks that a glowing ball breaks.</summary>
public sealed class BrickTests : IDisposable
{
    private const string Folder = "effects/breaking-and-changing/";
    private const int LongestRound = 1200;

    private static readonly GameData Library =
        GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));

    private readonly HeadlessGame<EffectsEditor> editor;
    private readonly EditorHand hand;

    public BrickTests()
    {
        editor = HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1600, 900));
        hand = new EditorHand(editor);
        editor.Play("wait 2 steps");
    }

    public static TheoryData<string> BrickEffects => ["breaking-clay", "shattering-glass", "bursting-metal", "crumbling-earth"];

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    public void Dispose()
    {
        editor.Dispose();
    }

    [Theory]
    [MemberData(nameof(BrickEffects))]
    public void TheBallHitsTheBrickOfTheEffectFirstAndThenAllOthers(string name)
    {
        Open(name);
        PiecesPart own = Assert.Single(hand.File.Parts!.OfType<PiecesPart>(), part => part.Form == PieceForm.Own);

        Assert.True(Stage.HasBricks);
        Assert.Equal(own.Material, Stage.Bricks.First.Kind);

        foreach (BackdropKind backdrop in (BackdropKind[])[BackdropKind.Bricks, BackdropKind.Dark])
        {
            Stage.Show(hand.File, ArtStyle.Get(ArtStyleName.Realistic), backdrop, chance: 1);
            Assert.Equal(0, Stage.Bricks.HitCount);
            int most = 0;

            for (int step = 0; step < LongestRound && !Stage.Bricks.IsOver; step++)
            {
                Stage.Step(1f);
                most = Math.Max(most, Stage.Bricks.HitCount);
            }

            Assert.Equal(4, most);
        }
    }

    [Fact]
    public void EveryBrickBreaksWithAnEffectOfTheLibraryForItsMaterial()
    {
        BackdropsFile places = Library.Read(BackdropsFile.FileName, BackdropsFile.Format);
        BrickEntry[] row = [.. places.Bricks.Row];
        Assert.Equal(Enum.GetValues<EffectMaterial>().Order(), row.Select(brick => brick.Kind).Order());

        foreach (BrickEntry brick in row)
        {
            EffectFile file = Library.Read(brick.Effect, EffectFile.Format);
            Assert.Contains(file.Parts!.OfType<PiecesPart>(), part => part.Form == PieceForm.Own && part.Material == brick.Kind);
        }
    }

    /// <summary>The pieces of a figure are all there at once and as large as they were in it.</summary>
    [Fact]
    public void ThePiecesOfAThingCannotComeInAStream()
    {
        Open("breaking-clay");
        hand.GoTo(EditingWay.Parts);
        hand.Pick("part list", 0);

        Assert.True(hand.CanFind("Breaks like"));
        Assert.False(hand.CanFind("They come"));
    }

    [Theory]
    [MemberData(nameof(BrickEffects))]
    public void AVariationKeepsTheSizeOfThePiecesOfAThing(string name)
    {
        string text = Encoding.UTF8.GetString(Library.ReadBytes($"{Folder}{name}.json"));
        VariationMaker maker = new(text, ArtStyleName.Realistic, new HashSet<string>());

        for (int chance = 1; chance <= 50; chance++)
        {
            JsonNode changed = JsonNode.Parse(maker.Make(chance, new VariationWishes(1f)))!;
            JsonNode own = changed["parts"]!.AsArray().First(part => part!["form"]?.GetValue<string>() == "own")!;
            Assert.Equal("lateFade", own["size"]!.GetValue<string>());
        }
    }

    [Fact]
    public void ABrickOfAnotherMaterialBreaksWhenTheMaterialChanges()
    {
        Open("breaking-clay");
        string id = hand.File.Parts!.OfType<PiecesPart>().First(part => part.Form == PieceForm.Own).Id;

        hand.Document.History.Change("Material", PartEdits.SetValue(hand.Document.History.Current, id, "material", "\"glass\""));
        hand.Play("wait 3 steps");

        Assert.Equal(EffectMaterial.Glass, Stage.Bricks.First.Kind);
    }

    private void Open(string name)
    {
        editor.Game.Open(editor.Game.Library.Find($"{Folder}{name}.json")!);
        editor.Play("wait 2 steps");
    }
}
