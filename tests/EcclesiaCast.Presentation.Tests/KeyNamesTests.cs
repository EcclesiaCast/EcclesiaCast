using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// The names of the keys: a text written as Windows says it turns into what a
/// Mac keyboard has, and on Windows it never changes by a letter.
/// </summary>
public sealed class KeyNamesTests
{
    [Theory]
    [InlineData("Ctrl+K", "⌘K")]
    [InlineData("Ctrl+Z", "⌘Z")]
    [InlineData("Ctrl+A", "⌘A")]
    [InlineData("Ctrl+Enter", "⌘+Enter")]
    [InlineData("Ctrl+clic", "⌘+clic")]
    [InlineData("Ctrl + rueda del mouse", "⌘ + rueda del mouse")]
    // Redo is ⇧⌘Z on a Mac.
    [InlineData("Ctrl+Y", "⌘⇧Z")]
    [InlineData("Ctrl+Z / Ctrl+Y deshacen y rehacen", "⌘Z / ⌘⇧Z deshacen y rehacen")]
    [InlineData("Supr: quitar", "⌘ + borrar: quitar")]
    [InlineData("Quitar el recuadro elegido (Suprimir)", "Quitar el recuadro elegido (⌘ + borrar)")]
    [InlineData("Suprimir lo quita.", "⌘ + borrar lo quita.")]
    [InlineData("Logo (F3)", "Logo (⌘3)")]
    [InlineData("Pantalla negra (F1)", "Pantalla negra (⌘1)")]
    [InlineData("(tecla F2)", "(tecla ⌘2)")]
    [InlineData("F4", "⌘4")]
    [InlineData("F1 Black · F2 Clear · F3 Logo", "⌘1 Black · ⌘2 Clear · ⌘3 Logo")]
    // F3 of the lyrics search is another key: it is told apart by its phrase.
    [InlineData("Enter la proyecta · ↓ o F3 la siguiente · ↑ la anterior · Esc borra.",
        "Enter la proyecta · ↓ o ⌘G la siguiente · ↑ o ⌘⇧G la anterior · Esc borra.")]
    [InlineData("arrastrar los archivos desde el Explorador hasta esta barra", "arrastrar los archivos desde el Finder hasta esta barra")]
    [InlineData("Imágenes, videos, PDF y PowerPoint, ordenados", "Imágenes, videos y PDF, ordenados")]
    [InlineData("Agregar imágenes, videos, PDF o PowerPoint…", "Agregar imágenes, videos o PDF…")]
    [InlineData("un video, una imagen, un PDF o un PowerPoint de la barra", "un video, una imagen, un PDF de la barra")]
    // Nobody calls a Mac «la PC» (batch 23).
    [InlineData("Modo PC de bajo rendimiento", "Modo de bajo rendimiento")]
    [InlineData("Con el modo PC de bajo rendimiento todo corta", "Con el modo de bajo rendimiento todo corta")]
    [InlineData("También podés probar con el nombre de la PC: ", "También podés probar con el nombre de la Mac: ")]
    [InlineData("Esta dirección no cambia al reiniciar la PC: se pega", "Esta dirección no cambia al reiniciar la Mac: se pega")]
    [InlineData("Si OBS está en otra PC de la red, usá esta: ", "Si OBS está en otra computadora de la red, usá esta: ")]
    [InlineData("no se graba ni sale de esta PC.", "no se graba ni sale de esta Mac.")]
    [InlineData("OBS en esta misma PC", "OBS en esta misma Mac")]
    [InlineData("En otra PC (con el número IP)", "En otra computadora (con el número IP)")]
    [InlineData("no sirve desde otra PC: usá ésta.", "no sirve desde otra computadora: usá ésta.")]
    [InlineData("Si la otra PC no encuentra a ésta", "Si la otra computadora no encuentra a ésta")]
    [InlineData("Trabaja más la PC mientras OBS la mira.", "Trabaja más la Mac mientras OBS la mira.")]
    public void On_a_Mac_the_text_says_what_that_keyboard_has(string windows, string mac) =>
        Assert.Equal(mac, KeyNames.Text(PlatformSystem.Mac, windows));

    [Theory]
    [InlineData("Ctrl+K busca en todo")]
    [InlineData("Ctrl+clic: sumar o sacar la segunda")]
    [InlineData("Supr: quitar de la lista")]
    [InlineData("Logo (F3)")]
    [InlineData("↓ o F3 la siguiente · ↑ la anterior")]
    [InlineData("desde el Explorador")]
    [InlineData("Imágenes, videos, PDF y PowerPoint")]
    [InlineData("")]
    public void On_Windows_the_text_comes_back_untouched(string text) =>
        Assert.Equal(text, KeyNames.Text(PlatformSystem.Windows, text));

    [Theory]
    [InlineData("Escribí un texto y apretá Enter")]
    [InlineData("Black")]
    [InlineData("Superior")]
    [InlineData("Ctrl")]
    [InlineData("F5 y F10 no son del programa")]
    public void A_text_with_no_key_name_is_never_changed(string text) =>
        Assert.Equal(text, KeyNames.Text(PlatformSystem.Mac, text));

    [Fact]
    public void A_key_name_is_never_left_half_done()
    {
        // «Ctrl+Enter» and a letter go through the same rule: no «⌘+nter» or «⌘E».
        var mac = KeyNames.Text(PlatformSystem.Mac, "Ctrl+Enter proyecta, Ctrl+E no existe");

        Assert.Equal("⌘+Enter proyecta, ⌘E no existe", mac);
    }
}
