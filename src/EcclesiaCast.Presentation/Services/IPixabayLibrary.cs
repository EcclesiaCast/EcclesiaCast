using System.Collections.ObjectModel;
using System.ComponentModel;
using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// What «Buscar fondos en Pixabay» needs from the program: the search, the
/// media library the results go into and its tabs. <c>MainViewModel</c> is the
/// real one; the screen benches and the tests give one that never reaches the
/// internet.
/// </summary>
public interface IPixabayLibrary : INotifyPropertyChanged
{
    /// <summary>The tabs of the media bar, for «Agregar a».</summary>
    ObservableCollection<string> MediaTabs { get; }

    /// <summary>The tab the downloads go into (the one open in the media bar).</summary>
    string SelectedMediaTab { get; set; }

    /// <summary>One page of results. Throws <see cref="PixabaySearchException"/> with what to tell the operator.</summary>
    Task<PixabayPage> SearchPixabayAsync(string query, bool photos, int page, CancellationToken cancel);

    /// <summary>Whether a file is already in the media library (for «Ya está en tus medios»).</summary>
    bool HasMediaFile(string path);

    /// <summary>Where a result is (or would be) saved.</summary>
    string PixabayFilePath(PixabayHit hit, string query);

    /// <summary>Downloads the chosen results into the open tab. Returns how many were added and how many failed.</summary>
    Task<(int Added, int Failed)> AddPixabayAsync(
        IReadOnlyList<PixabayHit> hits, string query, IProgress<string> progress, CancellationToken cancel);
}
