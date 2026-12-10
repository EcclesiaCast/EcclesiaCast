using System.Windows;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.Views;

/// <summary>
/// «Versículos de la Biblia…»: the passage, how many verses go on each slide
/// and their look. A passage that is not there is said under the box and the
/// window stays open to correct it.
/// </summary>
public partial class VersesPromptWindow : Window
{
    private readonly Func<string, string?> _problemOf;

    public VersesPromptWindow(string title, string message, VersesRequest start, bool withOptions, Func<string, string?> problemOf)
    {
        InitializeComponent();
        _problemOf = problemOf;
        Title = title;
        MessageText.Text = message;
        PassageBox.Text = start.Passage;
        PerSlideField.Value = Math.Clamp(start.PerSlide, 1, 10);
        BibleLookRadio.IsChecked = start.Look == VerseLook.Bible;
        SermonLookRadio.IsChecked = start.Look != VerseLook.Bible;
        OptionsPanel.Visibility = withOptions ? Visibility.Visible : Visibility.Collapsed;

        Loaded += (_, _) =>
        {
            PassageBox.Focus();
            PassageBox.SelectAll();
        };
    }

    public VersesRequest? Answer { get; private set; }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        var passage = PassageBox.Text.Trim();
        var problem = passage.Length == 0 ? "Escribí un pasaje, por ejemplo «Juan 2:3-7»." : _problemOf(passage);
        if (problem is not null)
        {
            ProblemText.Text = problem;
            ProblemText.Visibility = Visibility.Visible;
            PassageBox.Focus();
            PassageBox.SelectAll();
            return;
        }

        Answer = new VersesRequest(passage, (int)Math.Round(PerSlideField.Value),
            BibleLookRadio.IsChecked == true ? VerseLook.Bible : VerseLook.Sermon);
        DialogResult = true;
    }
}
