using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Diagnostics;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Logos;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Performance;
using EcclesiaCast.Core.Playlists;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Stage;
using EcclesiaCast.Core.Timing;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

public sealed partial class MainViewModel
{
    // ── Logos ────────────────────────────────────────────────────

    private const string ActiveLogoKey = "logo.active";

    /// <summary>The church's logos, in the order set in the manager.</summary>
    public ObservableCollection<Logo> Logos { get; } = [];

    [ObservableProperty]
    private Logo? _selectedLogo;

    /// <summary>Name shown next to the Logo button; falls back when none is set up.</summary>
    public string ActiveLogoName => SelectedLogo?.Name ?? Textos.Logos_SinLogo;

    /// <summary>True when the active logo is a file that can go behind the lyrics.</summary>
    public bool CanUseLogoAsBackground => SelectedLogo?.CanBeBackground == true;

    /// <summary>Marks that the starter logo was created, so deleting it sticks.</summary>
    private const string LogosSeededKey = "logo.seeded";

    private void LoadLogos(int? keepId)
    {
        keepId ??= SelectedLogo?.Id
            ?? (int.TryParse(_settings.Get(ActiveLogoKey), out var saved) ? saved : null);

        // What the church had chosen before this load; the starter logo below
        // does not count as a choice.
        var chosenBefore = keepId;

        // First run: leave one text logo in place so F3 shows something, and
        // so the manager opens with an example instead of an empty list.
        if (_settings.Get(LogosSeededKey) is null)
        {
            _settings.Set(LogosSeededKey, "1");
            if (_logos.GetAll().Count == 0)
            {
                var starter = _logos.Save(new Logo
                {
                    Name = "Reunión general", // no se traduce (se guarda en la biblioteca)
                    Kind = LogoKind.Text,
                    Text = "Bienvenidos", // no se traduce (se guarda y se proyecta)
                    Order = 0,
                });
                keepId ??= starter.Id;
            }
        }

        // The EcclesiaCast logo with its name (tanda Q, rule changed in tanda S
        // de la 1.6.1): once in every installation, last in the list. It is
        // chosen only when no logo had been chosen. Deleted, it stays deleted.
        if (AddDefaultLogo(chosenBefore) is { } added)
            keepId = added.Id;

        Logos.Clear();
        foreach (var logo in _logos.GetAll())
            Logos.Add(logo);

        SelectedLogo = Logos.FirstOrDefault(l => l.Id == keepId) ?? Logos.FirstOrDefault();
    }

    /// <summary>Where the picture of the default logo is copied: outside the program's folder, which every update replaces.</summary>
    private static string DefaultLogoPath => Path.Combine(PlatformServices.Paths.DataFolder, "logos", DefaultLogo.FileName);

    /// <summary>
    /// Adds the EcclesiaCast logo when it is due (<see cref="DefaultLogo.ShouldAdd"/>).
    /// If the picture cannot be written it is tried again next time.
    /// </summary>
    /// <returns>The logo when it came in and has to be chosen; otherwise null.</returns>
    private Logo? AddDefaultLogo(int? chosenBefore)
    {
        // Tanda Q copied the picture only when it added the logo: if the file
        // is there, this installation already got it (and maybe deleted it).
        if (!DefaultLogo.ShouldAdd(_settings.Get(DefaultLogo.OfferedKey), File.Exists(DefaultLogoPath)))
        {
            if (string.IsNullOrEmpty(_settings.Get(DefaultLogo.OfferedKey)))
                _settings.Set(DefaultLogo.OfferedKey, "1");
            return null;
        }

        var existing = _logos.GetAll();

        try
        {
            var path = DefaultLogoPath;
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                if (PlatformServices.DefaultLogoPicture?.Invoke() is not { } picture)
                    return null;
                using var source = picture;
                using var target = File.Create(path);
                source.CopyTo(target);
            }

            var logo = _logos.Save(DefaultLogo.Create(path, existing));
            _settings.Set(DefaultLogo.OfferedKey, "1");
            Log.Information("Logo de EcclesiaCast agregado al final de la lista");
            return DefaultLogo.ShouldSelect(chosenBefore, existing) ? logo : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warning(ex, "No se pudo agregar el logo de EcclesiaCast");
            return null;
        }
    }

    partial void OnSelectedLogoChanged(Logo? value)
    {
        _presentation.SetActiveLogo(value);
        OnPropertyChanged(nameof(ActiveLogoName));
        OnPropertyChanged(nameof(CanUseLogoAsBackground));

        if (value is not null)
            _settings.Set(ActiveLogoKey, value.Id.ToString());
    }

    /// <summary>Picks a logo from the button's dropdown and shows it right away.</summary>
    [RelayCommand]
    private void SelectLogo(Logo? logo)
    {
        if (logo is null)
            return;

        SelectedLogo = logo;

        // Already on the logo? Switching one for the other is the whole point.
        if (!IsLogoActive)
        {
            ToggleLogo();
        }
        else
        {
            _presentation.HideNamePlate();
            _patternOutput.Happens(ScreenEvent.LogoChosen);
            StatusText = string.Format(Textos.Logos_Elegido, logo.Name);
        }
    }

    /// <summary>
    /// Right-click on a picture or video → «Usar como logo». It only adds the
    /// logo to the list: switching the screen to it is F3's job, and doing it
    /// here would blank the output in the middle of a service.
    /// </summary>
    [RelayCommand]
    private async Task UseMediaAsLogoAsync(MediaItem? item)
    {
        // A rendered PDF/PPT page, or the video made from a GIF, goes away
        // with its media, which would leave the logo pointing at a missing file.
        if (item is null
            || item.Type is not (MediaType.Image or MediaType.Video)
            || string.IsNullOrWhiteSpace(item.Path)
            || DocumentImporter.IsRenderedPage(item.Path)
            || GifImporter.IsConverted(item.Path))
            return;

        var existing = Logos.FirstOrDefault(l =>
            l.Kind != LogoKind.Text && string.Equals(l.Path, item.Path, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            SelectedLogo = existing;
            StatusText = string.Format(Textos.Logos_YaEra, existing.Name, Keys("F3"));
            return;
        }

        var isVideo = item.Type == MediaType.Video;

        // A brand-new poster, not the card's thumbnail: deleting the logo
        // deletes its poster, and the card still needs its own.
        var poster = isVideo
            ? await Task.Run(() => _thumbnails.Create(item.Path, MediaType.Video, _video.Instance))
            : null;

        var created = _logos.Save(new Logo
        {
            Name = item.Name,
            Kind = isVideo ? LogoKind.Video : LogoKind.Image,
            Path = item.Path,
            PosterPath = poster,
            Scaling = item.Scaling,
            Muted = true,
            Order = Logos.Count,
        });

        LoadLogos(created.Id);
        RefreshLightCopies();
        StatusText = string.Format(Textos.Logos_Agregado, created.Name, Keys("F3"));
    }
}
