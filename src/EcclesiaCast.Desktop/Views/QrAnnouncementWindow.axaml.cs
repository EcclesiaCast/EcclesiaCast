using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// Asks for an announcement with a QR code, as <c>QrAnnouncementWindow</c> of
/// WPF: the words and the code, taken from the saved ones or written now (and
/// kept, if asked). It also changes only the code of a slide already made.
/// Nothing is written but by «Aceptar» and «Borrar».
/// </summary>
public sealed partial class QrAnnouncementWindow : Window
{
    private readonly bool _onlyCode;
    private readonly Func<string, bool> _confirmDelete;
    private bool _loading;

    /// <param name="onlyCode">Only the link of a slide already made is asked.</param>
    /// <param name="content">What that code carries now.</param>
    /// <param name="confirmDelete">The question before a saved code is deleted (the tests answer it).</param>
    public QrAnnouncementWindow(bool onlyCode = false, string content = "", Func<string, bool>? confirmDelete = null)
    {
        InitializeComponent();
        _onlyCode = onlyCode;
        _confirmDelete = confirmDelete ?? (name => Notice.Confirm(
            string.Format(Textos.Qr_Ventana_BorrarPregunta, name), Textos.Qr_Ventana_Borrar,
            Textos.Qr_Ventana_Cancelar, Textos.Qr_Ventana_BorrarTitulo));
        if (onlyCode)
        {
            Title = Textos.Qr_Ventana_Cambiar;
            WordsPanel.IsVisible = false;
        }
        else
        {
            TitleBox.Text = Textos.Qr_Ventana_TituloInicial;
        }

        ContentBox.Text = content;
        LoadSaved(content);
        ShowCode();

        SavedCombo.SelectionChanged += (_, _) => SavedChosen();
        // The property and not TextChanged, which Avalonia raises later: here the
        // combo lets go of the saved code as the letter is typed.
        ContentBox.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
                ContentChanged();
        };
        KeepCheck.IsCheckedChanged += (_, _) => KeepPanel.IsVisible = KeepCheck.IsChecked == true;
        // From a tick or the closed list Enter accepts, as in WPF.
        WpfEnter.ReachesTheDefaultButton(this, Accept);
        Opened += (_, _) =>
        {
            var first = onlyCode ? ContentBox : TitleBox;
            first.Focus();
            first.SelectAll();
        };
    }

    /// <summary>True when the operator accepted (WPF's DialogResult).</summary>
    public bool Accepted { get; private set; }

    /// <summary>What was asked for, once accepted.</summary>
    public QrAnnouncementAnswer Answer => new(
        (TitleBox.Text ?? string.Empty).Trim(),
        (TextField.Text ?? string.Empty).Replace("\r", "").Trim(),
        (ContentBox.Text ?? string.Empty).Trim());

    /// <summary>The announcement asked for; null when cancelled.</summary>
    public static QrAnnouncementAnswer? Ask()
    {
        // Over the sermon editor when it is asked from there.
        var window = new QrAnnouncementWindow();
        Modal.Run(window);
        return window.Accepted ? window.Answer : null;
    }

    /// <summary>Another link for a code that says <paramref name="current"/>; null when cancelled.</summary>
    public static string? AskCode(string current)
    {
        var window = new QrAnnouncementWindow(onlyCode: true, current);
        Modal.Run(window);
        return window.Accepted ? window.Answer.Content : null;
    }

    private void LoadSaved(string content)
    {
        _loading = true;
        var saved = SavedQrSettings.Current?.All ?? [];
        SavedCombo.ItemsSource = saved;
        SavedCombo.SelectedItem = saved.FirstOrDefault(q => q.Content == content);
        SavedPanel.IsVisible = saved.Count > 0;
        DeleteButton.IsEnabled = SavedCombo.SelectedItem is not null;
        _loading = false;
    }

    private void SavedChosen()
    {
        DeleteButton.IsEnabled = SavedCombo.SelectedItem is not null;
        if (_loading || SavedCombo.SelectedItem is not SavedQr chosen)
            return;

        _loading = true;
        ContentBox.Text = chosen.Content;
        KeepCheck.IsChecked = false;
        _loading = false;
    }

    private void ContentChanged()
    {
        // A link typed over a saved one is no longer that one.
        if (!_loading && SavedCombo.SelectedItem is SavedQr chosen
            && chosen.Content != (ContentBox.Text ?? string.Empty).Trim())
            SavedCombo.SelectedItem = null;
        ProblemText.IsVisible = false;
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
        NoCodeText.IsVisible = code is null;
        if (code is not null)
            CodeHost.Children.Add(code);
    }

    private void Delete_Click(object? sender, RoutedEventArgs e)
    {
        if (SavedCombo.SelectedItem is not SavedQr chosen || !_confirmDelete(chosen.Name))
            return;

        SavedQrSettings.Current?.Delete(chosen.Name);
        LoadSaved(string.Empty);
    }

    private void Accept_Click(object? sender, RoutedEventArgs e) => Accept();

    private void Accept()
    {
        var problem = QrAnnouncementRules.Problem(
            _onlyCode, TitleBox.Text, ContentBox.Text, KeepCheck.IsChecked == true, NameBox.Text);
        if (problem is not null)
        {
            ProblemText.Text = problem;
            ProblemText.IsVisible = true;
            return;
        }

        if (KeepCheck.IsChecked == true)
            SavedQrSettings.Current?.Save(NameBox.Text!, ContentBox.Text!);
        Accepted = true;
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();
}
