using EcclesiaCast.Core.Remote;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// The server as the phone and stream windows read it, written by hand:
/// nothing listens and no port is opened.
/// </summary>
internal sealed class FakeRemoteAccess : IRemoteAccess
{
    public string Address => "http://192.168.0.25:8090";

    public string Pin { get; private set; } = "4821";

    public string ObsPin { get; private set; } = "7315";

    public string NameAddress => "http://IGLESIA-PC.local:8090";

    public string BroadcastAddress => $"http://localhost:8090/salida?pin={ObsPin}";

    public string NetworkBroadcastAddress => $"http://IGLESIA-PC:8090/salida?pin={ObsPin}";

    public string StreamAddressFor(string path, StreamHost where) =>
        StreamAddress.Build(where, "IGLESIA-PC", "192.168.0.25", 8090, path, ObsPin);

    public string BroadcastAddressFor(OutputChannel channel) =>
        $"http://localhost:8090{OutputChannels.Path(channel)}?pin={ObsPin}";

    public string ChangePin() => Pin = "5930";

    public string ChangeObsPin() => ObsPin = "2648";
}

[Collection("ViewModels")]
public sealed class RemoteControlViewModelTests
{
    private sealed class OnMac : IPlatformInfo
    {
        public PlatformSystem System => PlatformSystem.Mac;

        public bool IsAvailable(Feature feature) => true;
    }

    [Fact]
    public void Shows_the_address_the_pin_and_the_name_of_the_computer()
    {
        var vm = new RemoteControlViewModel(new FakeRemoteAccess(), _ => { }, new AllFeatures());

        Assert.Equal("http://192.168.0.25:8090", vm.Address);
        Assert.Equal("4821", vm.Pin);
        Assert.Contains("También podés probar con el nombre de la PC: http://IGLESIA-PC.local:8090 (suele", vm.NameNote);
    }

    [Fact]
    public void The_qr_code_is_a_png_of_the_address()
    {
        var vm = new RemoteControlViewModel(new FakeRemoteAccess(), _ => { }, new AllFeatures());

        Assert.NotNull(vm.QrPng);
        Assert.Equal([0x89, (byte)'P', (byte)'N', (byte)'G'], vm.QrPng![..4]);
        Assert.Equal(RemoteControlViewModel.QrCode("http://192.168.0.25:8090"), vm.QrPng);
    }

    [Fact]
    public void The_note_of_the_network_is_the_one_of_each_system()
    {
        Assert.StartsWith("La primera vez, Windows",
            new RemoteControlViewModel(new FakeRemoteAccess(), _ => { }, new AllFeatures()).NetworkNote);
        Assert.Equal(RemoteControlViewModel.MacNetworkNote,
            new RemoteControlViewModel(new FakeRemoteAccess(), _ => { }, new OnMac()).NetworkNote);
    }

    [Fact]
    public void On_a_Mac_the_name_note_says_Mac_and_keeps_the_computer_s_own_name()
    {
        var note = new RemoteControlViewModel(new FakeRemoteAccess(), _ => { }, new OnMac()).NameNote;

        Assert.Contains("También podés probar con el nombre de la Mac: http://IGLESIA-PC.local:8090 (suele", note);
        Assert.DoesNotContain("de la PC", note);
    }

    [Fact]
    public void Changing_the_pin_asks_keeps_it_and_shows_it()
    {
        var access = new FakeRemoteAccess();
        var kept = new List<string>();
        var vm = new RemoteControlViewModel(access, kept.Add, new AllFeatures());
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        using var notices = new ScriptedNotices().Yes();
        Assert.True(vm.ChangePin());

        Assert.Equal("Cambiar el PIN del celular", Assert.Single(notices.Asked).Title);
        Assert.Equal(["5930"], kept);
        Assert.Equal("5930", vm.Pin);
        Assert.Contains(nameof(vm.Pin), changed);
    }

    [Fact]
    public void Saying_no_changes_nothing()
    {
        var access = new FakeRemoteAccess();
        var kept = new List<string>();
        var vm = new RemoteControlViewModel(access, kept.Add, new AllFeatures());

        using (new ScriptedNotices().No())
            Assert.False(vm.ChangePin());

        Assert.Empty(kept);
        Assert.Equal("4821", access.Pin);
        Assert.Equal("4821", vm.Pin);
    }
}
