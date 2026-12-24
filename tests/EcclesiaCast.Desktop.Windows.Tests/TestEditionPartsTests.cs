using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Platform.Windows.Listening;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Windows.Tests;

/// <summary>What the test edition says of the Windows parts it cannot see from its project.</summary>
public sealed class TestEditionPartsTests
{
    [Fact]
    public void The_speech_model_it_shares_is_the_one_the_ear_looks_for()
    {
        var before = PlatformServices.PathsIfSet;
        // Any folder will do: only the name of the file is compared.
        PlatformServices.Paths = new EcclesiaCast.Platform.Mac.MacPlatformPaths();
        try
        {
            Assert.Equal(TestEditionPaths.SpeechModel, Path.GetFileName(SpeechEar.ModelPath));
        }
        finally
        {
            if (before is not null)
                PlatformServices.Paths = before;
        }
    }
}
