using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.Services;

/// <summary>
/// What «Versículos de la Biblia…» asks: the passage, how many verses on each
/// slide, their look and, if one was chosen, a second Bible to show each
/// verse in both (its abbreviation, «NTV»).
/// </summary>
public sealed record VersesRequest(string Passage, int PerSlide = 1, VerseLook Look = VerseLook.Sermon, string? Second = null);
