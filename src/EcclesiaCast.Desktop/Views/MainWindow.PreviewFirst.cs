using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «Ver antes de proyectar»: the question when the PREVIEW is out of sight,
/// and Enter. What the option does is MainViewModel.PreviewFirst; the double
/// clicks are in the blocks that hold the cards.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>Enter is down and already projected: held, it does not go on projecting.</summary>
    private bool _enterConfirmed;

    /// <summary>How the question is asked; the tests answer in its place. -1 when it is closed.</summary>
    internal Func<string, string, IReadOnlyList<string>, int> AskForPreview { get; set; } = (title, message, options) =>
    {
        var question = new ChoiceWindow(title, message, options);
        Modal.Run(question);
        return question.Chosen;
    };

    /// <summary>
    /// Turned on (menu or box under the slides) with the PREVIEW out of sight:
    /// without it the option shows nothing, so the operator is asked.
    /// </summary>
    private void AskToShowPreview()
    {
        if (_vm is not { PreviewBeforeProject: true } vm)
            return;

        // Merged, it is a tab that is not on show; split, its box can be showing the stage or the stream.
        var split = _layout.OutputSplit;
        var hidden = split ? !vm.PreviewIsNext : vm.MergedTab != 1;
        if (!hidden)
            return;

        var message = !split ? Textos.Antes_Pregunta_Unidos
            : vm.PreviewShowsBroadcast ? Textos.Antes_Pregunta_Transmision
            : Textos.Antes_Pregunta_Escenario;
        var chosen = AskForPreview(Textos.Antes_Casilla, message,
            [split ? Textos.Antes_Pregunta_SiDiapositivas : Textos.Antes_Pregunta_SiPreview, Textos.Antes_Pregunta_No]);
        if (chosen != 0)
            return;

        vm.SplitPreviewMode = 0;
        if (!split)
            ChangeLayout(() => _layout.OutputSplit = true);
    }

    private void AttachPreviewFirst()
    {
        SlideView.PreviewFirstClicked += (_, _) => AskToShowPreview();
        AddHandler(KeyUpEvent, (_, e) =>
        {
            if (e.Key == Key.Enter)
                _enterConfirmed = false;
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        Deactivated += (_, _) => _enterConfirmed = false;
    }

    /// <summary>
    /// Enter, with the option on: projects what the PREVIEW shows. Only from
    /// the slides themselves; in a box, a list or on any other button, Enter
    /// keeps doing what it does there.
    /// </summary>
    private bool ConfirmPreviewWithEnter(KeyEventArgs e, MainViewModel vm)
    {
        if (!vm.PreviewBeforeProject || e.KeyModifiers != KeyModifiers.None)
            return false;

        // The key held down repeats: one Enter, one projection.
        if (_enterConfirmed)
            return true;

        var source = e.Source;
        var confirmed = source switch
        {
            // On the marked card, or on the one the focus was left on after projecting it.
            Button { DataContext: SlideItemViewModel card } =>
                card.IsLive ? vm.ConfirmPreviewedSlide() : vm.ConfirmSlide(card),
            Button { DataContext: VerseOption verse } => vm.ConfirmVerse(verse),
            // On the card of the picture or video waiting on the PREVIEW.
            Button { DataContext: MediaItem media } => vm.ConfirmMedia(media),
            _ when ReferenceEquals(source, this) || source is ScrollViewer { Name: "SlidesScroll" } =>
                vm.ConfirmPreviewedSlide(),
            _ => false,
        };
        _enterConfirmed = confirmed;
        return confirmed;
    }
}
