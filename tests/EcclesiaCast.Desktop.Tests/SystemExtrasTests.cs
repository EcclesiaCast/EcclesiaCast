using Avalonia.Headless.XUnit;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Presentation.Platform;
using LibVLCSharp.Shared;
using Microsoft.Extensions.DependencyInjection;
using MediaType = EcclesiaCast.Core.Media.MediaType;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Posters, the program's volume and the watch over the speakers, with pretend ones.</summary>
[Collection("Programa")]
public sealed class SystemExtrasTests
{
    [AvaloniaFact]
    public void The_parts_of_the_system_are_the_ones_used()
    {
        var volume = new FakeVolume();
        var started = 0;
        var thumbnails = new FakeThumbnails();
        var parts = new SystemParts
        {
            Thumbnails = _ => thumbnails,
            ProgramVolume = volume,
            SoundOutputs = new SoundOutputWatch(() => started++, () => { }),
        };
        using var program = new ProgramTests.TestProgram(parts);

        Assert.Same(thumbnails, program.Services.GetRequiredService<IThumbnailer>());
        Assert.Same(volume, PlatformServices.ProgramVolume);
        Assert.Equal(1, started);
    }

    [AvaloniaFact]
    public void Without_them_there_is_no_program_volume_and_no_posters()
    {
        using var program = new ProgramTests.TestProgram();

        Assert.IsType<AvaloniaThumbnailer>(program.Services.GetRequiredService<IThumbnailer>());
        Assert.Null(PlatformServices.ProgramVolume);
    }

    private sealed class FakeVolume : IProgramVolume
    {
        public void Apply(float volume)
        {
        }
    }

    private sealed class FakeThumbnails : IThumbnailer
    {
        public string Directory => string.Empty;

        public string? Create(string sourcePath, MediaType type, LibVLC? videoEngine) => null;

        public void Delete(string? thumbnailPath)
        {
        }

        public void DeleteOrphans(IEnumerable<string?> referenced)
        {
        }
    }
}
