using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Core.Updates;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The window of the update of the Mac (batch 25). The steps behind it are a
/// fake: nothing is downloaded and nothing closes.
/// </summary>
public sealed class UpdateWindowTests
{
    private sealed class FakeSteps : IMacUpdateSteps
    {
        public MacAppPlace Where { get; set; } = new(MacAppPlaceKind.Replaceable, "/Applications/EcclesiaCast.app");

        public Exception? PrepareFails { get; set; }

        public Exception? CloseFails { get; set; }

        public bool Ready { get; set; }

        public bool IsProjecting { get; set; }

        public List<string> Done { get; } = [];

        public MacAppPlace Place() => Where;

        public bool IsReady(UpdateOffer offer) => Ready;

        public Task PrepareAsync(UpdateOffer offer, IProgress<UpdateProgress> progress, CancellationToken cancellation)
        {
            Done.Add($"prepare {offer.Version}");
            if (PrepareFails is not null)
                return Task.FromException(PrepareFails);

            Ready = true;
            return Task.CompletedTask;
        }

        public void CloseAndUpdate(UpdateOffer offer)
        {
            if (CloseFails is not null)
                throw CloseFails;
            Done.Add($"close {offer.Version}");
        }

        public void OpenUrl(string url) => Done.Add($"open {url}");
    }

    private static UpdateOffer Offer() => new(
        AppVersion.TryParse("1.6.0")!, "v1.6.0", false, "• Algo nuevo.\n\nCon detalles.",
        new ReleaseAsset("EcclesiaCast-1.6.0-mac-chip-apple.zip", "https://example.com/mac.zip", 10, new string('a', 64)),
        "• Algo nuevo.");

    private static (UpdateWindow Window, FakeSteps Steps) Open(FakeSteps? steps = null)
    {
        steps ??= new FakeSteps();
        var window = new UpdateWindow(Offer(), "1.5.0", steps);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, steps);
    }

    private static T Named<T>(Window window, string name) where T : Control =>
        window.FindControl<T>(name) ?? throw new InvalidOperationException(name);

    private static void Click(Window window, string name)
    {
        Named<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void It_first_offers_the_three_ways_out_and_the_short_list()
    {
        var (window, _) = Open();

        Assert.Equal(Textos.Actualizar_Titulo, Named<TextBlock>(window, "TitleText").Text);
        Assert.Equal("Tenés la 1.5.0 · La nueva es la 1.6.0", Named<TextBlock>(window, "VersionsText").Text);
        Assert.Equal("• Algo nuevo.", Named<SelectableTextBlock>(window, "NotesText").Text);
        Assert.True(Named<Button>(window, "SkipButton").IsVisible);
        Assert.Equal(Textos.Actualizar_Ahora, Named<Button>(window, "MainButton").Content);
        Assert.Equal(Textos.Actualizar_MasTarde, Named<Button>(window, "SecondButton").Content);
        window.Close();
    }

    [AvaloniaFact]
    public void Updating_downloads_and_then_offers_closing_now_or_when_the_program_closes()
    {
        var (window, steps) = Open();

        Click(window, "MainButton");

        Assert.Equal(["prepare 1.6.0"], steps.Done);
        Assert.Equal(Textos.Actualizar_Lista_Titulo, Named<TextBlock>(window, "TitleText").Text);
        Assert.Equal(Textos.Actualizar_CerrarYActualizar, Named<Button>(window, "MainButton").Content);
        Assert.Equal(Textos.Actualizar_AlCerrar, Named<Button>(window, "SecondButton").Content);
        Assert.False(Named<Button>(window, "SkipButton").IsVisible);

        Click(window, "MainButton");
        Assert.Equal(["prepare 1.6.0", "close 1.6.0"], steps.Done);
        window.Close();
    }

    [AvaloniaFact]
    public void A_version_already_downloaded_opens_ready()
    {
        var (window, _) = Open(new FakeSteps { Ready = true });

        Assert.Equal(Textos.Actualizar_Lista_Titulo, Named<TextBlock>(window, "TitleText").Text);
        window.Close();
    }

    [AvaloniaFact]
    public void Opened_from_the_dmg_or_downloads_it_explains_and_sends_to_the_guide_without_downloading()
    {
        var (window, steps) = Open(new FakeSteps
        {
            Where = new MacAppPlace(MacAppPlaceKind.ReadOnly, "/Volumes/EcclesiaCast/EcclesiaCast.app"),
        });

        Click(window, "MainButton");

        Assert.Empty(steps.Done);
        Assert.Equal(Textos.Actualizar_Lugar_SoloLectura, Named<TextBlock>(window, "MessageText").Text);
        Assert.Equal(Textos.Actualizar_VerGuia, Named<Button>(window, "MainButton").Content);

        Click(window, "MainButton");
        Assert.Equal([$"open {AppInfo.MacGuideUrl}"], steps.Done);
        window.Close();
    }

    [AvaloniaFact]
    public void Without_permission_on_the_folder_it_names_it_and_offers_the_page()
    {
        var (window, steps) = Open(new FakeSteps
        {
            Where = new MacAppPlace(MacAppPlaceKind.NoPermission, "/Applications/EcclesiaCast.app"),
        });

        Click(window, "MainButton");

        Assert.Contains("«/Applications»", Named<TextBlock>(window, "MessageText").Text);
        Click(window, "MainButton");
        Assert.Equal([$"open {AppInfo.DownloadPageUrl}"], steps.Done);
        window.Close();
    }

    [AvaloniaFact]
    public void A_failed_download_says_so_in_words_and_offers_to_try_again()
    {
        var (window, _) = Open(new FakeSteps { PrepareFails = UpdateException.DownloadFailed() });

        Click(window, "MainButton");

        Assert.Equal(Textos.Actualizar_Error_Descarga, Named<TextBlock>(window, "ErrorText").Text);
        Assert.Equal(Textos.Actualizar_Reintentar, Named<Button>(window, "MainButton").Content);
        window.Close();
    }

    [AvaloniaFact]
    public void While_projecting_closing_to_update_is_asked_first()
    {
        using (new AnsweringNotices(yes: false))
        {
            var (window, steps) = Open(new FakeSteps { Ready = true, IsProjecting = true });
            Click(window, "MainButton");

            Assert.Empty(steps.Done);
            Assert.Equal(Textos.Actualizar_Lista_Titulo, Named<TextBlock>(window, "TitleText").Text);
            window.Close();
        }

        using (new AnsweringNotices(yes: true))
        {
            var (window, steps) = Open(new FakeSteps { Ready = true, IsProjecting = true });
            Click(window, "MainButton");

            Assert.Equal(["close 1.6.0"], steps.Done);
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_copy_of_the_library_that_fails_keeps_the_program_open_and_says_why()
    {
        var (window, _) = Open(new FakeSteps
        {
            Ready = true,
            CloseFails = new UpdateException(UpdateFailure.Backup, "sin copia"),
        });

        Click(window, "MainButton");

        Assert.Equal(Textos.Actualizar_Error_Copia, Named<TextBlock>(window, "ErrorText").Text);
        window.Close();
    }

    [AvaloniaFact]
    public void Skipping_the_version_is_told_and_closes()
    {
        var (window, _) = Open();
        var skipped = false;
        window.SkipRequested += (_, _) => skipped = true;

        Click(window, "SkipButton");

        Assert.True(skipped);
        Assert.False(window.IsVisible);
    }

    [Fact]
    public void The_avalonia_program_updates_itself_only_on_a_mac()
    {
        Assert.Equal(OperatingSystem.IsMacOS(), new AvaloniaPlatformInfo().IsAvailable(Feature.Updates));
    }
}
