// 270101_code
// 270101_documentation
using System.Collections;
using Shvlchck.Walk.Playing;

namespace Shvlchck.Walk.Tests;

public sealed class DoingsTests
{
    private readonly List<string> done = [];

    [Fact]
    public void AnInnerDoingComesBeforeTheRest()
    {
        Doings doings = new(Outer());

        Assert.True(doings.GoOn());
        Assert.Equal(["before", "inner 1"], done);
        Assert.True(doings.GoOn());
        Assert.Equal(["before", "inner 1", "inner 2"], done);
        Assert.False(doings.GoOn());
        Assert.Equal(["before", "inner 1", "inner 2", "after"], done);
    }

    [Fact]
    public void NothingToDoTakesNoStep()
    {
        Assert.False(new Doings(Person.Wait(0)).GoOn());
    }

    [Fact]
    public void WaitingTakesItsSteps()
    {
        Doings doings = new(Person.Wait(2));

        Assert.True(doings.GoOn());
        Assert.True(doings.GoOn());
        Assert.False(doings.GoOn());
    }

    private IEnumerable Outer()
    {
        done.Add("before");
        yield return Inner();
        done.Add("after");
    }

    private IEnumerable Inner()
    {
        done.Add("inner 1");
        yield return null;
        done.Add("inner 2");
        yield return null;
    }
}
