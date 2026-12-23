namespace EcclesiaCast.Desktop;

/// <summary>
/// What only one system can give and this project must not know about, because
/// it needs that system's own packages. The project of each system
/// (EcclesiaCast.Desktop.Windows) fills it and hands it over in
/// <see cref="Program.Run"/>. A part that is null is a function that does not
/// exist: its buttons do not appear. Run by itself, as on a Mac today, this
/// program has none.
/// </summary>
public sealed class SystemParts
{
    public static SystemParts None { get; } = new();

    /// <summary>The browser of the web panel.</summary>
    public IWebBrowserFactory? Web { get; init; }
}
