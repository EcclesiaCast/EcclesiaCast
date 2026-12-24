using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The pictures and shapes of the slide on the air, for the stream page: it
/// lays out its own words, so it gets them as two transparent pictures the size
/// of the screen, one under the words and one over them, drawn as the
/// projector draws them (<see cref="PlatformServices.ElementsArt"/>). The page
/// asks by a key of their contents; each picture is drawn once, when first
/// asked for. UI thread only.
/// </summary>
public sealed class StreamElements
{
    private const int Kept = 12;

    private readonly Dictionary<string, (IReadOnlyList<SlideElement> Elements, bool Behind, SlideCanvas Canvas)> _known = [];
    private readonly Dictionary<string, byte[]> _drawn = [];

    /// <summary>The key of one side's elements; empty when the slide has none there.</summary>
    public string Key(IReadOnlyList<SlideElement>? elements, bool behind, bool vertical)
    {
        var side = elements?.Where(e => e.Behind == behind).ToList();
        if (side is null || side.Count == 0)
            return string.Empty;

        var canvas = vertical ? SlideCanvas.ForRatio(9.0 / 16) : SlideCanvas.Design;
        var text = JsonSerializer.Serialize(side) + behind + canvas.Width + "x" + canvas.Height;
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)), 0, 12).ToLowerInvariant();

        if (!_known.ContainsKey(key))
        {
            if (_known.Count >= Kept)
            {
                _known.Clear();
                _drawn.Clear();
            }

            _known[key] = (side, behind, canvas);
        }

        return key;
    }

    /// <summary>The PNG of a key given by <see cref="Key"/>; null for any other.</summary>
    public byte[]? Picture(string key)
    {
        if (_drawn.TryGetValue(key, out var drawn))
            return drawn;
        if (!_known.TryGetValue(key, out var known) || PlatformServices.ElementsArt is not { } draw)
            return null;

        return _drawn[key] = draw(known.Elements, known.Behind, known.Canvas);
    }
}
