using System.Windows;
using System.Windows.Controls;
using EcclesiaCast.App.Controls;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.App.Views;

/// <summary>What an announcement with a QR code says: its title, its short text and what the code carries.</summary>
public sealed record QrAnnouncementAnswer(string Title, string Text, string Content);

/// <summary>
/// Asks for an announcement with a QR code (tanda X): the words and the code,
/// taken from the saved ones or written now (and kept, if asked). It also
/// changes only the code of a slide already made.
/// </summary>
public partial class QrAnnouncementWindow : Window
{
    private readonly bool _onlyCode;
    private bool _loading;

    private QrAnnouncementWindow(bool onlyCode, string content)
    {
        InitializeComponent();
        _onlyCode = onlyCode;
        if (onlyCode)
        {
            Title = "Cambiar el QR";
            WordsPanel.Visibility = Visibility.Collapsed;
        }
        else
        {
            TitleBox.Text = "Tiempo de ofrendas";
        }

        ContentBox.Text = content;
        LoadSaved(content);
        ShowCode();
        Loaded += (_, _) =>
        {
            var first = onlyCode ? ContentBox : TitleBox;
            first.Focus();
            first.SelectAll();
        };
    }

    /// <summary>The announcement asked for; null when cancelled.</summary>
    public static QrAnnouncementAnswer? Ask() =>
        Show(new QrAnnouncementWindow(onlyCode: false, string.Empty)) is { } window
            ? new QrAnnouncementAnswer(window.TitleBox.Text.Trim(), window.TextField.Text.Replace("\r", "").Trim(),
                window.ContentBox.Text.Trim())
            : null;

    /// <summary>Another link for a code that says <paramref name="current"/>; null when cancelled.</summary>
    public static string? AskCode(string current) =>
        Show(new QrAnnouncementWindow(onlyCode: true, current))?.ContentBox.Text.Trim();

    private static QrAnnouncementWindow? Show(QrAnnouncementWindow window)
    {
        // Over the sermon editor when it is asked from there.
        var app = Application.Current;
        window.Owner = app.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w != window) ?? app.MainWindow;
        return window.ShowDialog() == true ? window : null;
    }

    private void LoadSaved(string content)
    {
        _loading = true;
        var saved = SavedQrSettings.Current?.All ?? [];
        SavedCombo.ItemsSource = saved;
        SavedCombo.SelectedItem = saved.FirstOrDefault(q => q.Content == content);
        SavedPanel.Visibility = saved.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        DeleteButton.IsEnabled = SavedCombo.SelectedItem is not null;
        _loading = false;
    }

    private void SavedCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        DeleteButton.IsEnabled = SavedCombo.SelectedItem is not null;
        if (_loading || SavedCombo.SelectedItem is not SavedQr chosen)
            return;

        _loading = true;
        ContentBox.Text = chosen.Content;
        KeepCheck.IsChecked = false;
        _loading = false;
    }

    private void ContentBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        // A link typed over a saved one is no longer that one.
        if (!_loading && SavedCombo.SelectedItem is SavedQr chosen && chosen.Content != ContentBox.Text.Trim())
            SavedCombo.SelectedItem = null;
        ProblemText.Visibility = Visibility.Collapsed;
        ShowCode();
    }

    private void ShowCode()
    {
        for (var i = CodeHost.Children.Count - 1; i >= 0; i--)
        {
            if (CodeHost.Children[i] != NoCodeText)
                CodeHost.Children.RemoveAt(i);
        }

        var code = QrArt.Draw(ContentBox.Text, 180);
        NoCodeText.Visibility = code is null ? Visibility.Visible : Visibility.Collapsed;
        if (code is not null)
            CodeHost.Children.Add(code);
    }

    private void Keep_Changed(object sender, RoutedEventArgs e) =>
        KeepPanel.Visibility = KeepCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (SavedCombo.SelectedItem is not SavedQr chosen
            || MessageBox.Show(this, $"¿Borro «{chosen.Name}» de los QR guardados?", "Borrar QR guardado",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        SavedQrSettings.Current?.Delete(chosen.Name);
        LoadSaved(string.Empty);
    }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        var problem = !_onlyCode && string.IsNullOrWhiteSpace(TitleBox.Text) ? "Escribí un título."
            : string.IsNullOrWhiteSpace(ContentBox.Text) ? "Escribí el enlace o el texto del QR, o elegí uno guardado."
            : QrArt.PngDataUri(ContentBox.Text).Length == 0 ? "Es demasiado largo para un QR. Probá con un enlace más corto."
            : KeepCheck.IsChecked == true && string.IsNullOrWhiteSpace(NameBox.Text) ? "Poné un nombre para guardar el QR."
            : null;
        if (problem is not null)
        {
            ProblemText.Text = problem;
            ProblemText.Visibility = Visibility.Visible;
            return;
        }

        if (KeepCheck.IsChecked == true)
            SavedQrSettings.Current?.Save(NameBox.Text, ContentBox.Text);
        DialogResult = true;
    }
}
