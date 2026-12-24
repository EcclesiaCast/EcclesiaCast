using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>The session handed to yt-dlp, with made-up cookies.</summary>
public sealed class YouTubeSessionFileTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("ecclesiacast-sesion-").FullName;

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private static BrowserCookie Cookie(string domain, string name) =>
        new(domain, "/", name, "inventado-" + name, null, Secure: true, HttpOnly: false);

    [Fact]
    public async Task Only_YouTubes_and_Googles_cookies_go()
    {
        var path = await YouTubeSessionFile.WriteAsync(
            [Cookie(".youtube.com", "SID"), Cookie("accounts.google.com", "otra"), Cookie(".musica.com", "ajena")], _folder);

        var text = await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(_folder)));
        Assert.StartsWith(_folder, path);
        Assert.Contains("inventado-SID", text);
        Assert.Contains("inventado-otra", text);
        Assert.DoesNotContain("ajena", text);
    }

    [Theory]
    [InlineData("SID", true)]
    [InlineData("__Secure-1PSID", true)]
    [InlineData("__Secure-3PSID", true)]
    [InlineData("VISITOR_INFO1_LIVE", false)]
    public async Task Without_somebody_signed_in_nothing_is_written(string name, bool signedIn)
    {
        var path = await YouTubeSessionFile.WriteAsync([Cookie(".youtube.com", name)], _folder);

        Assert.Equal(signedIn, path is not null);
        Assert.Equal(signedIn ? 1 : 0, Directory.GetFiles(_folder).Length);
    }

    [Theory]
    [InlineData(".youtube.com", true)]
    [InlineData("accounts.google.com", true)]
    [InlineData(".YouTube.com", true)]
    [InlineData(".musica.com", false)]
    [InlineData("google.com.prueba.example", false)]
    public void What_is_of_the_session_is_known_by_its_domain(string domain, bool ofTheSession) =>
        Assert.Equal(ofTheSession, YouTubeSessionFile.IsGoogleDomain(domain));

    [Fact]
    public async Task A_file_that_cannot_be_written_leaves_nothing()
    {
        Directory.Delete(_folder);

        await Assert.ThrowsAnyAsync<IOException>(() => YouTubeSessionFile.WriteAsync([Cookie(".youtube.com", "SID")], _folder));
    }
}
