using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// The texts the main view model writes that name keys or the system (batch
/// 22a): on Windows they are the ones of always, on a Mac they say that
/// keyboard's keys.
/// </summary>
[Collection("ViewModels")]
public sealed class MainViewModelKeyTextsTests : IDisposable
{
    private readonly ViewModelWorld _world = new();

    public void Dispose() => _world.Dispose();

    [Fact]
    public void On_Windows_the_texts_are_the_ones_of_always()
    {
        var vm = _world.Build(new AllFeatures());

        Assert.Equal("Creá una canción con «➕ Agregar», o escribí un texto rápido y presioná Ctrl+Enter.", vm.StatusText);
        Assert.Equal("Deshacer el último cambio de la canción (Ctrl+Z)", vm.UndoSongHint);
        Assert.Equal("Rehacer lo que se deshizo (Ctrl+Y)", vm.RedoSongHint);
        Assert.EndsWith("Ctrl+K busca en todo.", vm.BibleStatusText);
        Assert.Contains("No toca el volumen de Windows", vm.OutputVolumeHint);
        Assert.Contains("salida de audio de Windows", vm.RestartSoundHint);
        Assert.Equal("Ctrl+Z", vm.Keys("Ctrl+Z"));
    }

    [Fact]
    public void On_a_Mac_the_texts_that_are_there_from_the_start_say_the_keys_of_that_keyboard()
    {
        var vm = _world.Build(new MacLike());

        Assert.Equal("Creá una canción con «➕ Agregar», o escribí un texto rápido y presioná ⌘+Enter.", vm.StatusText);
        Assert.Equal("Deshacer el último cambio de la canción (⌘Z)", vm.UndoSongHint);
        Assert.Equal("Rehacer lo que se deshizo (⌘⇧Z)", vm.RedoSongHint);
        Assert.EndsWith("⌘K busca en todo.", vm.BibleStatusText);
        Assert.Contains("No toca el volumen de la Mac", vm.OutputVolumeHint);
        Assert.Contains("salida de audio de la Mac", vm.RestartSoundHint);
        Assert.DoesNotContain("Windows", vm.OutputVolumeHint + vm.RestartSoundHint);
    }

    [Theory]
    [InlineData(false, "Ctrl+Z / Ctrl+Y deshacen y rehacen")]
    [InlineData(true, "⌘Z / ⌘⇧Z deshacen y rehacen")]
    public void The_lock_of_the_slides_names_undo_and_redo_with_the_keys_of_the_system(bool mac, string expected)
    {
        var vm = _world.Build(mac ? new MacLike() : new AllFeatures());
        vm.SlidesOrderLocked = true;

        vm.SlidesOrderLocked = false;

        Assert.Contains(expected, vm.StatusText);
        Assert.Equal(mac ? "No hay cambios para deshacer en esta canción (⌘Z)" : "No hay cambios para deshacer en esta canción (Ctrl+Z)", vm.UndoSongHint);
        Assert.Equal(mac ? "No hay nada para rehacer (⌘⇧Z)" : "No hay nada para rehacer (Ctrl+Y)", vm.RedoSongHint);

        vm.SlidesOrderLocked = true;
        Assert.EndsWith(mac ? "para usar ⌘Z / ⌘⇧Z." : "para usar Ctrl+Z / Ctrl+Y.", vm.UndoSongHint);
    }
}
