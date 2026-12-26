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
    // ── Modo PC de bajo rendimiento ──────────────────────────────

    /// <summary>
    /// Lightens the operator's panels and cuts the projector's transitions for
    /// computers without a graphics card. See <see cref="PerformanceMode"/>.
    /// </summary>
    [ObservableProperty]
    private bool _isLowPerformance;

    partial void OnIsLowPerformanceChanged(bool value)
    {
        _settings.Set(LowPerformance.SettingKey, value ? "1" : "0");
        PerformanceMode.Set(value);

        // The message is for a change the operator makes, not for starting up.
        if (!_startingUp)
            StatusText = Keys(value
                ? Textos.Rendimiento_Prendido
                : Textos.Rendimiento_Apagado);
    }

    private bool _startingUp = true;

    private void LoadLowPerformance()
    {
        // The installer asks once and leaves its answer in the registry; it
        // only counts until the operator has chosen something here.
        var initial = LowPerformance.InitialSetting(_settings.Get(LowPerformance.SettingKey), _installer.ReadChoice(LowPerformance.InstallerValueName));
        if (initial is not null)
            _settings.Set(LowPerformance.SettingKey, initial);

        // The installer also asks whether to count (anonymously) that the program is used.
        var usage = UsageCount.InitialSetting(_settings.Get(UsageCount.EnabledKey), _installer.ReadChoice(UsageCount.InstallerValueName));
        if (usage is not null)
            _settings.Set(UsageCount.EnabledKey, usage);

        IsLowPerformance = LowPerformance.IsOn(_settings.Get(LowPerformance.SettingKey));
        _startingUp = false;
    }

}
