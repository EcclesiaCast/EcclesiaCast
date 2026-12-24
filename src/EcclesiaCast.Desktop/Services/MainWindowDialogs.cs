using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// What the operator's window opens from its menu without a command of the
/// view model, where WPF's MainWindow does it in its own code
/// (Settings_Click, Pixabay_Click, About_Click…). Behind an interface so the
/// window's tests can see what was asked without opening anything.
/// </summary>
public interface IMainWindowDialogs
{
    /// <summary>Archivo → «Ajustes…»: not modal, and only one.</summary>
    void ShowSettings();

    /// <summary>Fondos → «Buscar fondos en Pixabay…»: not modal, and only one.</summary>
    void ShowPixabay();

    /// <summary>Ver → «Multivista…» and the ⧉ of the box: not modal, and only one.</summary>
    void ShowMultiview();

    /// <summary>Proyección → «Seguir la canción…»: not modal, and only one.</summary>
    void ShowListening();

    /// <summary>Ayuda → «Acerca de EcclesiaCast».</summary>
    void ShowAbout();

    /// <summary>Ayuda → «Qué falta en Mac».</summary>
    void ShowMissingOnMac();

    /// <summary>Proyección → «Transiciones…».</summary>
    void ShowTransitions();

    /// <summary>Ayuda → «Enviar comentarios…».</summary>
    void ShowFeedback();

    /// <summary>
    /// «Color o degradé…» of the background button: the picker, which waits for
    /// the answer; null when it was closed without choosing.
    /// </summary>
    BackgroundFill? PickFill(string forWhat, BackgroundFill? current, string? textColor);

    /// <summary>The guide or the page to chip in, in the browser.</summary>
    void OpenUrl(string url);

    /// <summary>
    /// Before the window closes: the comments, when it is their turn
    /// (<see cref="FeedbackSession.TakeClosingTurn"/>). Returns when answered.
    /// </summary>
    void AskOnClosing();
}

/// <summary>The real ones: the windows of batches 15 to 18.</summary>
public sealed class MainWindowDialogs(
    SettingsDialog settings,
    IPixabayWindow pixabay,
    MenuDialogs menus,
    FeedbackDialogs feedback,
    IShell shell,
    MultiviewDialog multiview,
    ListeningDialog listening) : IMainWindowDialogs
{
    public void ShowSettings() => settings.Show();

    public void ShowListening() => listening.Show();

    public void ShowMultiview() => multiview.Show();

    public void ShowPixabay() => pixabay.Show();

    public void ShowAbout() => menus.ShowAbout();

    public void ShowMissingOnMac() => menus.ShowMissingOnMac();

    public void ShowTransitions() => menus.ShowTransitions();

    public void ShowFeedback() => feedback.ShowFromMenu();

    public BackgroundFill? PickFill(string forWhat, BackgroundFill? current, string? textColor) =>
        menus.PickFill(forWhat, current, textColor);

    public void OpenUrl(string url) => shell.OpenUrl(url);

    public void AskOnClosing() => feedback.AskOnClosing();
}
