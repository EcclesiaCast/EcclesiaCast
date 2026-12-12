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

    [Fact]
    public void Shows_the_address_and_that_it_does_not_change()
    {
        var vm = new BroadcastPagesViewModel(new FakeRemoteAccess(), _ => { }, new Clipboard());

        Assert.Equal("http://localhost:8090/salida?pin=7315", vm.BroadcastAddress);
        Assert.Equal(
            "Esta dirección no cambia al reiniciar la PC: se pega una sola vez en OBS o vMix. " +
            "Si OBS está en otra PC de la red, usá esta: http://IGLESIA-PC:8090/salida?pin=7315",
            vm.StableNote);
        Assert.Empty(vm.CopiedMessage);
    }

    [Fact]
    public void On_a_Mac_the_note_says_Mac_and_keeps_the_address_as_it_is()
    {
        var vm = new BroadcastPagesViewModel(new FakeRemoteAccess(), _ => { }, new Clipboard(), PlatformSystem.Mac);

        Assert.Equal(
            "Esta dirección no cambia al reiniciar la Mac: se pega una sola vez en OBS o vMix. " +
            "Si OBS está en otra computadora de la red, usá esta: http://IGLESIA-PC:8090/salida?pin=7315",
            vm.StableNote);
    }

    [Fact]
    public void Copies_the_address_and_says_nothing()
    {
        var clipboard = new Clipboard();
        var vm = new BroadcastPagesViewModel(new FakeRemoteAccess(), _ => { }, clipboard);

        vm.CopyBroadcast();

        Assert.Equal(["http://localhost:8090/salida?pin=7315"], clipboard.Copied);
        Assert.Empty(vm.CopiedMessage);
        // A clipboard held by another program is no error to show.
        new BroadcastPagesViewModel(new FakeRemoteAccess(), _ => { }, new Clipboard(fails: true)).CopyBroadcast();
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
        Assert.Equal("http://localhost:8090/salida?pin=2648", vm.BroadcastAddress);
        Assert.EndsWith("http://IGLESIA-PC:8090/salida?pin=2648", vm.StableNote);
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
        Assert.Equal("http://localhost:8090/salida?pin=7315", vm.BroadcastAddress);
        Assert.Empty(vm.CopiedMessage);
    }
}
