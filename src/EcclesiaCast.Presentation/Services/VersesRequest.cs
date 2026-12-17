using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// What «Versículos de la Biblia…» asks: the passage, how many verses on each
/// slide, their look, the Bible they are taken from (<see cref="Version"/>,
/// its abbreviation, «RVR»; null: the one in use) and, if one was chosen, a
/// second Bible to show each verse in both («NTV»).
/// </summary>
public sealed record VersesRequest(string Passage, int PerSlide = 1, VerseLook Look = VerseLook.Sermon, string? Second = null,
    string? Version = null);
