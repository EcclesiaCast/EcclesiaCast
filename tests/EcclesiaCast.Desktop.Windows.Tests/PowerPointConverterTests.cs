using System.Runtime.InteropServices;
using EcclesiaCast.Platform.Windows;

namespace EcclesiaCast.Desktop.Windows.Tests;

/// <summary>How the converter treats the decks, with a pretend PowerPoint: the real one is never opened.</summary>
public sealed class PowerPointConverterTests
{
    [Fact]
    public void A_deck_PowerPoint_cannot_save_is_still_closed()
    {
        var presentations = new Presentations();

        Assert.Null(PowerPointConverter.SaveAs(presentations, "anuncios.pptx", 32, ".pdf"));

        Assert.True(presentations.Opened!.Closed);
    }

    [Fact]
    public void Macros_are_off_while_converting_and_as_before_afterwards()
    {
        var application = new Application { AutomationSecurity = 1 };

        var before = PowerPointConverter.DisableMacros(application);
        Assert.Equal(3, application.AutomationSecurity);
        PowerPointConverter.RestoreMacros(application, before);

        Assert.Equal(1, application.AutomationSecurity);
    }

    [Theory]
    // Presentations open, already running before; is it closed?
    [InlineData(2, true, false)]
    [InlineData(2, false, false)]
    [InlineData(0, false, true)]
    // It does not say how many: only the one started from here is closed.
    [InlineData(null, true, false)]
    [InlineData(null, false, true)]
    public void The_operators_PowerPoint_is_left_open(int? open, bool alreadyRunning, bool closed)
    {
        var application = new RunningApplication(open);

        PowerPointConverter.QuitIfIdle(application, alreadyRunning);

        Assert.Equal(closed, application.Closed);
    }

    public sealed class Application
    {
        public int AutomationSecurity { get; set; }
    }

    public sealed class RunningApplication(int? open)
    {
        public bool Closed { get; private set; }

        public OpenPresentations Presentations =>
            open is { } count ? new(count) : throw new COMException("PowerPoint está ocupado");

        public void Quit() => Closed = true;
    }

    public sealed record OpenPresentations(int Count);

    public sealed class Presentations
    {
        public Presentation? Opened { get; private set; }

        public Presentation Open(string path, bool readOnly, bool untitled, bool withWindow) => Opened = new();
    }

    public sealed class Presentation
    {
        public bool Closed { get; private set; }

        public void SaveAs(string target, int format, int embedFonts) => throw new COMException("No se pudo guardar");

        public void Close() => Closed = true;
    }
}
