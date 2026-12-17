using System.Windows;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Views;

/// <summary>
/// «¿Querés enviarnos algún comentario?» Everything it says and decides is in
/// <see cref="FeedbackViewModel"/>.
/// </summary>
public partial class FeedbackWindow : Window
{
    private readonly FeedbackViewModel _form;
    private bool _closed;

    public FeedbackWindow(FeedbackViewModel form)
    {
        InitializeComponent();
        _form = form;
        DataContext = form;
    }

    private void Preview_Click(object sender, RoutedEventArgs e) => _form.TogglePreview();

    private void Skip_Click(object sender, RoutedEventArgs e) => Finish();

    private async void Send_Click(object sender, RoutedEventArgs e)
    {
        ShowEmailAsk(false);
        switch (await _form.SendAsync())
        {
            case FeedbackSendResult.Empty:
                CommentBox.Focus();
                break;
            case FeedbackSendResult.AskedForEmail:
                ShowEmailAsk(true);
                break;
            case FeedbackSendResult.Sent:
                Finish();
                break;
        }
    }

    private void AddEmail_Click(object sender, RoutedEventArgs e)
    {
        _form.AddEmail();
        ShowEmailAsk(false);
        EmailBox.Focus();
    }

    /// <summary>The question takes the place of the buttons, and Enter then means «Agregar correo».</summary>
    private void ShowEmailAsk(bool show)
    {
        EmailAsk.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        BottomButtons.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
        SendButton.IsDefault = !show;
        AddEmailButton.IsDefault = show;
        if (show)
            AddEmailButton.Focus();
    }

    private void Finish()
    {
        // Closed with the X while it was sending: nobody is waiting for an answer.
        if (!_closed)
            DialogResult = _form.Sent;
    }

    protected override void OnClosed(EventArgs e)
    {
        _closed = true;
        _form.Closed();
        base.OnClosed(e);
    }
}
