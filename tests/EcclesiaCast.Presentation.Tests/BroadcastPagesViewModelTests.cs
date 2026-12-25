using EcclesiaCast.Core.Remote;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

[Collection("ViewModels")]
public sealed class BroadcastPagesViewModelTests
{
    private sealed class Clipboard(bool fails = false) : IClipboardText
    {
        public List<string> Copied { get; } = [];

        public void SetText(string text)
        {
            if (fails)
                throw new InvalidOperationException("tomado por otro programa");
            Copied.Add(text);
        }
    }

    [Theory]
    [InlineData(PlatformSystem.Windows, "Windows", "macOS")]
    [InlineData(PlatformSystem.Mac, "macOS", "Windows")]
    public void The_firewall_note_speaks_of_the_system_it_runs_on(PlatformSystem system, string named, string other)
    {
        var vm = new BroadcastPagesViewModel(new FakeRemoteAccess(), _ => { }, new Clipboard(), system);

        Assert.Contains(named, vm.FirewallNote);
        Assert.DoesNotContain(other, vm.FirewallNote);
        Assert.Empty(vm.CopiedMessage);
    }

    [Fact]
    public void An_address_is_copied_as_it_is_and_says_so()
    {
        var clipboard = new Clipboard();
        var vm = new BroadcastPagesViewModel(new FakeRemoteAccess(), _ => { }, clipboard);

        Assert.Equal("✓ Copiada.", vm.CopyAddress("http://IGLESIA-PC:8090/salida?pin=7315"));

        Assert.Equal(["http://IGLESIA-PC:8090/salida?pin=7315"], clipboard.Copied);
        Assert.Equal("No se pudo copiar ahora: probá de nuevo.",
            new BroadcastPagesViewModel(new FakeRemoteAccess(), _ => { }, new Clipboard(fails: true)).CopyAddress("x"));
    }

    [Theory]
    [InlineData("Bible", "/biblia")]
    [InlineData("Songs", "/canciones")]
    [InlineData("Announcements", "/anuncios")]
    public void Copies_the_page_of_each_layer(string button, string path)
    {
        var clipboard = new Clipboard();
        var vm = new BroadcastPagesViewModel(new FakeRemoteAccess(), _ => { }, clipboard);

        vm.CopyChannel(button);

        Assert.Equal([$"http://localhost:8090/salida{path}?pin=7315"], clipboard.Copied);
        Assert.Equal("✓ Copiada. Pegala en un «Browser Source» nuevo de OBS.", vm.CopiedMessage);
    }

    [Fact]
    public void A_layer_that_could_not_be_copied_says_so()
    {
        var vm = new BroadcastPagesViewModel(new FakeRemoteAccess(), _ => { }, new Clipboard(fails: true));

        vm.CopyChannel("Bible");

        Assert.Equal("No se pudo copiar ahora: probá de nuevo.", vm.CopiedMessage);
    }

    [Fact]
    public void Changing_the_obs_pin_asks_keeps_it_and_shows_the_new_addresses()
    {
        var kept = new List<string>();
        var vm = new BroadcastPagesViewModel(new FakeRemoteAccess(), kept.Add, new Clipboard());

        using var notices = new ScriptedNotices().Yes();
        Assert.True(vm.ChangeObsPin());

        Assert.Equal("Cambiar el PIN de OBS", Assert.Single(notices.Asked).Title);
        Assert.Equal(["2648"], kept);
        Assert.Equal("http://localhost:8090/salida?pin=2648", vm.AddressFor("/salida", StreamHost.ThisPc));
        Assert.Equal("✓ PIN de OBS cambiado. Copiá las direcciones nuevas.", vm.CopiedMessage);
    }

    [Fact]
    public void Saying_no_to_the_obs_pin_changes_nothing()
    {
        var access = new FakeRemoteAccess();
        var kept = new List<string>();
        var vm = new BroadcastPagesViewModel(access, kept.Add, new Clipboard());

        using (new ScriptedNotices().No())
            Assert.False(vm.ChangeObsPin());

        Assert.Empty(kept);
        Assert.Equal("7315", access.ObsPin);
        Assert.Empty(vm.CopiedMessage);
    }
}
