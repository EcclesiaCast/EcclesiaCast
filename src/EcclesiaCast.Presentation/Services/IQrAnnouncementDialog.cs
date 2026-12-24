namespace EcclesiaCast.Presentation.Services;

/// <summary>What an announcement with a QR code says: its title, its short text and what the code carries.</summary>
public sealed record QrAnnouncementAnswer(string Title, string Text, string Content);

/// <summary>«Anuncio con QR…» (tanda X): the window that asks for its words and its code.</summary>
public interface IQrAnnouncementDialog
{
    /// <summary>The announcement asked for; null when cancelled.</summary>
    QrAnnouncementAnswer? Ask();
}
