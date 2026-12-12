using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

public sealed class RemoveKeysTests
{
    [Fact]
    public void On_a_Mac_cmd_and_borrar_remove()
    {
        Assert.True(RemoveKeys.BackspaceRemoves(PlatformSystem.Mac, commandHeld: true, otherModifiersHeld: false));
    }

    [Fact]
    public void On_a_Mac_borrar_alone_removes_nothing()
    {
        Assert.False(RemoveKeys.BackspaceRemoves(PlatformSystem.Mac, commandHeld: false, otherModifiersHeld: false));
    }

    [Fact]
    public void On_a_Mac_cmd_and_borrar_with_something_else_held_removes_nothing()
    {
        Assert.False(RemoveKeys.BackspaceRemoves(PlatformSystem.Mac, commandHeld: true, otherModifiersHeld: true));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void On_Windows_borrar_never_removes(bool command, bool others)
    {
        Assert.False(RemoveKeys.BackspaceRemoves(PlatformSystem.Windows, command, others));
    }
}
