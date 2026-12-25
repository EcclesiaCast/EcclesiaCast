using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Services;

/// <summary>«Anuncio con QR…» in its window (WPF's QrAnnouncementDialogService).</summary>
public sealed class AvaloniaQrAnnouncementDialog : IQrAnnouncementDialog
{
    public QrAnnouncementAnswer? Ask() => QrAnnouncementWindow.Ask();
}
