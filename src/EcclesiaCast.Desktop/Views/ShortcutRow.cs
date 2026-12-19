using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Views;

/// <summary>One line of Ajustes → Atajos: the action and its key.</summary>
public sealed class ShortcutRow(ShortcutAction action, ShortcutGesture? key, bool startsGroup) : ObservableObject
{
    private ShortcutGesture? _key = key;
    private bool _capturing;

    public ShortcutAction Action { get; } = action;

    public bool StartsGroup { get; } = startsGroup;

    public bool HasKey => _key is not null && !_capturing;

    public string KeyText => _capturing
        ? Textos.Ajustes_Atajos_Apreta
        : _key is not { } set ? Textos.Ajustes_Atajos_SinAtajo
        : ShortcutKeys.Works(set) ? ShortcutKeys.Display(set)
        : string.Format(Textos.Ajustes_Atajos_NoEnMac, ShortcutKeys.Display(set));

    public void StartCapture() => Change(() => _capturing = true);

    public void StopCapture() => Change(() => _capturing = false);

    public void SetKey(ShortcutGesture? gesture) => Change(() =>
    {
        _key = gesture;
        _capturing = false;
    });

    private void Change(Action change)
    {
        change();
        OnPropertyChanged(nameof(KeyText));
        OnPropertyChanged(nameof(HasKey));
    }
}
