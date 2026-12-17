namespace EcclesiaCast.Presentation.Services;

/// <summary>Opens the "bring my songs over" window (ProPresenter, EasyWorship, Holyrics, PowerPoint).</summary>
public interface ISongImportDialog
{
    /// <summary>
    /// Shows it modally; returns the status line, or null if nothing was imported.
    /// <paramref name="powerPoint"/> opens it on the PowerPoint choice.
    /// </summary>
    string? Show(bool powerPoint = false);
}
