using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// What a slide displays: the main text, an optional caption (e.g. a Bible
/// reference like "Juan 3:16 · RVC"), an optional secondary text — the same
/// verse in a second Bible version — and the theme that styles it all.
/// A null theme renders with <see cref="SlideTheme.Fallback"/>.
/// <paramref name="BesideNamePlate"/> is true for the quick text: a name plate
/// does not hide it, it moves up to leave the plate room
/// (<see cref="QuickTextBesidePlate"/>). Songs and verses are hidden under a plate.
/// </summary>
public sealed record SlideContent(
    string MainText,
    string? Caption = null,
    string? SecondaryText = null,
    SlideTheme? Theme = null,
    SlideOverride? Override = null,
    bool BesideNamePlate = false);
