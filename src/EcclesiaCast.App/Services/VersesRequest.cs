using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.Services;

/// <summary>What «Versículos de la Biblia…» asks: the passage, how many verses on each slide and their look.</summary>
public sealed record VersesRequest(string Passage, int PerSlide = 1, VerseLook Look = VerseLook.Sermon);
