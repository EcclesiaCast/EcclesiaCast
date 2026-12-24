using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The rows of the menu that are not a command of the view model, as
/// MainWindow.xaml.cs of WPF does them in its Click handlers. The rows of Ver
/// are in MainWindow.Layout.cs; «Celular», «OBS», «Estilos de la transmisión»
/// and the rest go straight to MainViewModel's commands from the menu itself.
/// </summary>
public sealed partial class MainWindow
{
    private IMainWindowDialogs? _dialogs;

    /// <summary>
    /// Who opens Ajustes, Pixabay, Acerca de, Transiciones, the comments and
    /// the browser (App.axaml.cs hands it over). Until then those rows do nothing.
    /// </summary>
    public void AttachDialogs(IMainWindowDialogs dialogs)
    {
        _dialogs = dialogs;

        // «Colaborar…» is there only when there is a page to send to, as in WPF.
        OperatorMenu.Donate.IsVisible = AppInfo.HasDonateUrl;
    }

    /// <summary>The colour or gradient picker of the background button over the slides.</summary>
    internal Core.Themes.BackgroundFill? PickFill(string forWhat, Core.Themes.BackgroundFill? current, string? textColor) =>
        _dialogs?.PickFill(forWhat, current, textColor);

    /// <summary>A row of the menu that the layout does not handle.</summary>
    /// <summary>«🎞 Fondos» of the media bar: the same window as the menu's «Buscar fondos en Pixabay».</summary>
    private void Pixabay_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => OnMenuRow(MenuRequest.Pixabay);

    private void Listening_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) =>
        _dialogs?.ShowListening();

    private void OnMultiviewRequested(object? sender, EventArgs e) => _dialogs?.ShowMultiview();

    private void OnMenuRow(MenuRequest request)
    {
        switch (request)
        {
            case MenuRequest.Settings:
                _dialogs?.ShowSettings();
                break;
            case MenuRequest.Exit:
                Close();
                break;
            case MenuRequest.Pixabay:
                _dialogs?.ShowPixabay();
                break;
            case MenuRequest.LearningMode:
                SetUiMode(advanced: false);
                break;
            case MenuRequest.AdvancedMode:
                SetUiMode(advanced: true);
                break;
            case MenuRequest.RestartSound:
                _vm?.RestartSound();
                break;
            case MenuRequest.PreviewFirst:
                AskToShowPreview();
                break;
            case MenuRequest.Transitions:
                _dialogs?.ShowTransitions();
                break;
            case MenuRequest.About:
                _dialogs?.ShowAbout();
                break;
            case MenuRequest.MissingOnMac:
                _dialogs?.ShowMissingOnMac();
                break;
            case MenuRequest.Feedback:
                _dialogs?.ShowFeedback();
                break;
            case MenuRequest.Guide:
                _dialogs?.OpenUrl(AppInfo.GuideUrl);
                break;
            case MenuRequest.Donate:
                if (AppInfo.HasDonateUrl)
                    _dialogs?.OpenUrl(AppInfo.DonateUrl);
                break;

            // Only offered where it can listen (HasFollowSong).
            case MenuRequest.Listening:
                _dialogs?.ShowListening();
                break;
            case MenuRequest.WelcomeTour:
                StartWelcomeTour();
                break;
            case MenuRequest.HelpMenuOpening:
                FillTutorials();
                break;
        }
    }

    /// <summary>
    /// Ayuda → «Tutoriales ▸» (<see cref="TutorialMenus"/>), filled when Ayuda
    /// opens, so a file dropped in the folder shows up at once.
    /// </summary>
    private void FillTutorials()
    {
        if (_vm is not { } vm)
            return;

        OperatorMenu.Tutorials.Items.Clear();
        AddRows(OperatorMenu.Tutorials.Items, TutorialMenus.Rows(vm, StartTutorial));
    }

    private void SetUiMode(bool advanced)
    {
        _uiMode?.Set(advanced);
        TickUiMode();
    }

    /// <summary>One of the two layouts ticked, as WPF's ApplyUiMode leaves them.</summary>
    private void TickUiMode()
    {
        var advanced = _uiMode?.IsAdvanced == true;
        OperatorMenu.SetChecked(MenuRequest.LearningMode, !advanced);
        OperatorMenu.SetChecked(MenuRequest.AdvancedMode, advanced);
    }
}
