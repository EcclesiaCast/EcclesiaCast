using System.Windows;
using System.Windows.Controls;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.Views;

/// <summary>
/// «Versículos de la Biblia…»: the passage, how many verses go on each slide,
/// their look, the Bible they are taken from and a second one. A passage that
/// is not there is said under the box and the window stays open to correct it.
/// </summary>
public partial class VersesPromptWindow : Window
{
    private readonly Func<string, string?, string?> _problemOf;
    private readonly List<string> _versions;
    private bool _filling;

    private const string NoSecond = "Ninguna";

    public VersesPromptWindow(string title, string message, VersesRequest start, bool withOptions,
        Func<string, string?, string?> problemOf, IReadOnlyList<string> versions)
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

        // A version that is no longer installed still shows, so editing a
        // passage does not drop it without asking.
        _versions = versions.Distinct().ToList();
        foreach (var kept in new[] { start.Version, start.Second })
        {
            if (!string.IsNullOrWhiteSpace(kept) && !_versions.Contains(kept))
                _versions.Add(kept);
        }

        _filling = true;
        VersionCombo.ItemsSource = _versions;
        VersionCombo.SelectedItem = !string.IsNullOrWhiteSpace(start.Version) ? start.Version : _versions.FirstOrDefault();
        VersionPanel.Visibility = _versions.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        _filling = false;
        FillSeconds(start.Second);

        Loaded += (_, _) =>
        {
            PassageBox.Focus();
            PassageBox.SelectAll();
        };
    }

    public VersesRequest? Answer { get; private set; }

    private string? ChosenVersion => VersionCombo.SelectedItem as string;

    /// <summary>The second version offers every Bible but the one chosen as the first.</summary>
    private void FillSeconds(string? keep)
    {
        var choices = new List<string> { NoSecond };
        choices.AddRange(_versions.Where(v => v != ChosenVersion));

        _filling = true;
        SecondCombo.ItemsSource = choices;
        SecondCombo.SelectedItem = !string.IsNullOrWhiteSpace(keep) && choices.Contains(keep) ? keep : NoSecond;
        SecondPanel.Visibility = choices.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        _filling = false;
    }

    private void VersionCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_filling)
            return;

        // Choosing as the first the one that was the second leaves no second.
        FillSeconds(SecondCombo.SelectedItem as string);
    }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        var passage = PassageBox.Text.Trim();
        var problem = passage.Length == 0 ? "Escribí un pasaje, por ejemplo «Juan 2:3-7»." : _problemOf(passage, ChosenVersion);
        if (problem is not null)
        {
            ProblemText.Text = problem;
            ProblemText.Visibility = Visibility.Visible;
            PassageBox.Focus();
            PassageBox.SelectAll();
            return;
        }

        Answer = new VersesRequest(passage, (int)Math.Round(PerSlideField.Value),
            BibleLookRadio.IsChecked == true ? VerseLook.Bible : VerseLook.Sermon,
            SecondCombo.SelectedItem is string second && second != NoSecond ? second : null,
            ChosenVersion);
        DialogResult = true;
    }
}
