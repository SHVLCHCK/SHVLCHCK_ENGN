// 261229_code
// 261229_documentation
using Shvlchck.Core.Input;

namespace Shvlchck.Core.Tests;

public sealed class ChosenControlsTests
{
    private readonly ChosenControls controls = new(new InputFile
    {
        Actions = new Dictionary<string, IReadOnlyList<InputControl>>
        {
            ["jump"] = [InputControl.KeySpace, InputControl.KeyW, InputControl.GamepadSouth],
            ["look"] = [InputControl.MouseRight],
            ["nothing"] = [],
        },
    });

    [Fact]
    public void ChangingOneDeviceLeavesTheOthers()
    {
        Assert.False(controls.IsChanged("jump"));

        controls.Change("jump", ControlDevice.Keyboard, [InputControl.KeyJ]);

        Assert.Equal([InputControl.KeyJ, InputControl.GamepadSouth], controls.GetControls("jump"));
        Assert.Equal([InputControl.KeySpace, InputControl.KeyW, InputControl.GamepadSouth], controls.GetFirstControls("jump"));
        Assert.True(controls.IsChanged("jump"));

        controls.Reset("jump");
        Assert.False(controls.IsChanged("jump"));
    }

    [Fact]
    public void OnlyControlsOfTheDeviceAreTaken()
    {
        Assert.Throws<ArgumentException>(() => controls.Change("jump", ControlDevice.Keyboard, []));
        Assert.Throws<ArgumentException>(() => controls.Change("jump", ControlDevice.Mouse, [InputControl.KeyJ]));
        Assert.Contains("Did you mean 'jump'", Assert.Throws<ShvlchckException>(() => controls.GetControls("jmp")).Message);
    }

    [Fact]
    public void AHelpLineNamesTheDeviceInUse()
    {
        Assert.Equal("Space", controls.GetName("jump"));

        controls.FindGamepadUse = () => true;

        Assert.True(controls.IsGamepadInUse);
        Assert.Equal("A button", controls.GetName("jump"));
        Assert.Equal(ControlDevice.Mouse, ChosenControls.FindDevice(controls.GetControls("look")[0]));
        Assert.Equal(controls.Describe(InputControl.MouseRight), controls.GetName("look"));
        Assert.Equal("none", controls.GetName("nothing"));
    }

    [Fact]
    public void AKeyIsNamedAsItIsPrintedWhenTheFontHasIt()
    {
        controls.FindPrint = control => control switch
        {
            InputControl.KeyY => "z",
            InputControl.KeySemicolon => "ö",
            InputControl.KeyComma => ",",
            InputControl.GamepadSouth => "Cross",
            _ => null,
        };

        Assert.Equal("Z", controls.Describe(InputControl.KeyY));
        Assert.Equal("Comma", controls.Describe(InputControl.KeyComma));
        Assert.Equal("Cross", controls.Describe(InputControl.GamepadSouth));
        Assert.Equal("Semicolon", controls.Describe(InputControl.KeySemicolon));
        Assert.Equal("Ö", controls.Describe(InputControl.KeySemicolon, _ => true));
        Assert.Equal("Semicolon", controls.Describe(InputControl.KeySemicolon, _ => false));
    }

    [Fact]
    public void EveryControlHasANameAndIsFoundByItsNameInFiles()
    {
        InputControl[] all = Enum.GetValues<InputControl>();

        Assert.All(all, control =>
        {
            Assert.NotEmpty(ControlNames.GetUsualName(control));
            Assert.Equal(control, ControlNames.FindByNameInFiles(ControlNames.GetNameInFiles(control)));
        });
        Assert.Equal("keyJ", ControlNames.GetNameInFiles(InputControl.KeyJ));
        Assert.Null(ControlNames.FindByNameInFiles("keyWarp"));

        InputControl[] plain = [.. all.Where(control => !ControlNames.IsSteering(control))];
        Assert.Equal(plain.Length, plain.Select(ControlNames.GetUsualName).Distinct().Count());
        Assert.All(all.Except(plain), control => Assert.Equal(control, ControlNames.ToSteering(ControlNames.ToPlain(control))));
    }

    [Fact]
    public void ListeningIsForOneStep()
    {
        Assert.False(controls.TakeListening());
        controls.ListenInNextStep();
        Assert.True(controls.TakeListening());
        Assert.False(controls.TakeListening());
    }

    [Fact]
    public void AGameWithoutActionsHasNone()
    {
        Assert.Empty(new ChosenControls(null).ActionNames);
    }
}
