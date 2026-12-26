using HerdrRing.Core;

namespace HerdrRing.Tests;

public class SlotMemoryTests
{
    [Fact]
    public void Click_uses_what_was_drawn()
    {
        var memory = new SlotMemory<string>();
        memory.Drawn(0, "t1");
        memory.Drawn(1, "t2");
        Assert.Equal("t1", memory.Clicked(0));
        memory.Drawn(0, "t2");
        Assert.Equal("t2", memory.Clicked(0));
        memory.Drawn(0, null);
        Assert.Null(memory.Clicked(0));
        Assert.Null(memory.Clicked(5));
    }
}
