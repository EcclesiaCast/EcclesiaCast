using EcclesiaCast.App.Views;

namespace EcclesiaCast.App.Services;

public sealed class QrAnnouncementDialogService : IQrAnnouncementDialog
{
    public QrAnnouncementAnswer? Ask() => QrAnnouncementWindow.Ask();
}
