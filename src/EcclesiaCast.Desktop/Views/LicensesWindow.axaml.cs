using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «Acerca de» → «Licencias de terceros»: THIRD-PARTY-NOTICES.md of the
/// repository (embedded in the program, so there is one copy to keep), shown
/// as plain text.
/// </summary>
public sealed partial class LicensesWindow : Window
{
    private const string Resource = "THIRD-PARTY-NOTICES.md";

    public LicensesWindow()
    {
        InitializeComponent();
        NoticesText.Text = Plain(Notices());
    }

    /// <summary>The file as it is in the repository.</summary>
    internal static string Notices()
    {
        using var stream = typeof(LicensesWindow).Assembly.GetManifestResourceStream(Resource)
            ?? throw new InvalidOperationException($"Falta {Resource} dentro del programa");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>
    /// Without the marks of Markdown (#, **, `, the angles of an address), and
    /// each paragraph or bullet in one line, to wrap at the window's width.
    /// </summary>
    internal static string Plain(string markdown)
    {
        var text = markdown.Replace("\r\n", "\n");
        text = Regex.Replace(text, "(?<!\n)\n(?!\n|- |#)[ ]*", " ");
        text = Regex.Replace(text, "^#+ ", string.Empty, RegexOptions.Multiline);
        text = Regex.Replace(text, "<(https?://[^>]+)>", "$1");
        return text.Replace("**", string.Empty).Replace("`", string.Empty).TrimEnd();
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
