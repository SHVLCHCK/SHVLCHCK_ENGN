// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Games.Spaces;
using Shvlchck.Walk.Playing;
using Shvlchck.Walk.Walks;

namespace Shvlchck.Walk.Tests;

public sealed class ButtonsTests : IDisposable
{
    private readonly GameData data = GameData.Open(typeof(SpacesGame).Assembly);
    private readonly ChosenControls controls;

    public ButtonsTests()
    {
        controls = new ChosenControls(data.Read(InputFile.FileName, InputFile.Format));
    }

    public void Dispose()
    {
        data.Dispose();
    }

    [Theory]
    [InlineData("fireball", "Keyboard", InputControl.KeyL)]
    [InlineData("fireball", "Gamepad", InputControl.GamepadNorth)]
    [InlineData("fireball", "Mouse", InputControl.KeyL)]
    [InlineData("choose", "Mouse", InputControl.MouseLeft)]
    [InlineData("menu-up", "Gamepad", InputControl.GamepadUp)]
    [InlineData("move-up", "Gamepad", InputControl.GamepadLeftStickSteerUp)]
    [InlineData("move-up", "Keyboard", InputControl.KeyW)]
    public void EachDeviceHasItsOwnButton(string action, string manner, InputControl expected)
    {
        Assert.Equal(expected, Buttons.Find(controls, action, Enum.Parse<Manner>(manner)));
    }

    [Fact]
    public void AnActionWithoutAButtonIsNamed()
    {
        ChosenControls without = new(new InputFile { Actions = new Dictionary<string, IReadOnlyList<InputControl>> { ["jump"] = [] } });

        LostException error = Assert.Throws<LostException>(() => Buttons.Find(without, "jump", Manner.Keyboard));

        Assert.Equal("No key or button does 'jump'.", error.Message);
    }
}
