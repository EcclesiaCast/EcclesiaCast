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

    /// <summary>
    /// The system's name of the screen at a place (x, y, width, height), the
    /// one the WPF program remembers. Without it a screen goes by its
    /// monitor's name.
    /// </summary>
    public Func<int, int, int, int, string?>? ScreenName { get; init; }

    /// <summary>The system's sound for a notice of each kind; without it (and outside a Mac) notices are silent.</summary>
    public Action<Presentation.Platform.NoticeKind>? NoticeSound { get; init; }

    /// <summary>What starts an update's setup.exe; without it the program does not update itself this way.</summary>
    public Core.Updates.IInstallerLauncher? Installer { get; init; }

    /// <summary>What the installer of this system left chosen (a Bible package to import).</summary>
    public IInstallerSettings? InstallerChoices { get; init; }

    /// <summary>
    /// Brings to the front the copy that already has the data folder, given the
    /// process number that copy wrote, if it wrote one (the WPF program does
    /// not). False when it cannot be found.
    /// </summary>
    public Func<int?, bool>? BringOtherCopy { get; init; }

    /// <summary>The browser: the web panel, YouTube over the internet and its account, the search of lyrics by a line.</summary>
    public IWebBrowserFactory? Web { get; init; }

    /// <summary>What draws the pages of a PDF; null leaves the program's own choice (the Mac's reader).</summary>
    public IDocumentRenderer? Documents { get; init; }

    /// <summary>PowerPoint, to bring its presentations in.</summary>
    public IDeckConverter? Decks { get; init; }

    /// <summary>What other programs are playing, and the computer's volume keys.</summary>
    public INowPlaying? NowPlaying { get; init; }

    /// <summary>Makes the capture of another program's window, when first needed.</summary>
    public Func<Services.IWindowFrames>? WindowCapture { get; init; }

    /// <summary>What «Seguir la canción» listens with.</summary>
    public SongListening? Listening { get; init; }

    /// <summary>The poster pictures of the library. Without it the cards show none of their own.</summary>
    public Func<IPlatformPaths, IThumbnailer>? Thumbnails { get; init; }

    /// <summary>The volume the system keeps for the whole program.</summary>
    public IProgramVolume? ProgramVolume { get; init; }

    /// <summary>Watching for the speakers being changed, so the sound follows.</summary>
    public SoundOutputWatch? SoundOutputs { get; init; }

    /// <summary>
    /// The mark another program of this system leaves on the data folder it has
    /// open (the WPF one), besides <see cref="EcclesiaCast.Presentation.Services.DataFolderLock"/>.
    /// Given the folder and how long to wait; null when it is taken.
    /// </summary>
    public Func<string, TimeSpan, IDisposable?>? LibraryLock { get; init; }
}

/// <summary>Starts and ends the watch over the system's sound outputs.</summary>
public sealed record SoundOutputWatch(Action Start, Action Stop);

/// <summary>The sound inputs, the speech recogniser's model and what listens with it.</summary>
public sealed record SongListening(
    ISoundInput Inputs, ISpeechEar Ear, Func<IUiDispatcher, ISongListener> NewListener);
