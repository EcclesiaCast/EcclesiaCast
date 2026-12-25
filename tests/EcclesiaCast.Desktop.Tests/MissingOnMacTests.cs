using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using EcclesiaCast.Desktop.Views;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Ayuda → «Qué falta en Mac» and «Licencias de terceros».</summary>
public sealed class MissingOnMacTests
{
    /// <summary>
    /// For each part of 1.6 still missing, one of its screen's texts in
    /// <see cref="MacPending"/>. Porting a part takes its texts out of there,
    /// and then this fails until its line leaves <see cref="MissingOnMac"/>.
    /// </summary>
    private static readonly Dictionary<string, string> Signs = new()
    {
        // The Multivista is there since batch 28h, without the cell of OBS: its row keeps
        // another name until the stream is seen inside the program, which is this line.
        ["Transmision"] = "Multivista (público, escenario y OBS)…",
        ["Qr"] = "Nuevo anuncio con QR…",
        ["Placas"] = "Tamaño de la placa",
    };

    [AvaloniaFact]
    public void The_list_drops_what_the_Mac_already_has()
    {
        var listed = MissingOnMac.Groups.SelectMany(g => g.Items).ToList();
        Assert.Equal(listed.Count, listed.Select(i => i.Id).Distinct().Count());

        var ported = listed.Where(i => Signs.TryGetValue(i.Id, out var sign) && !MacPending.Has(sign)).ToList();
        Assert.True(ported.Count == 0, "Ya no está pendiente, sacalo de MissingOnMac: "
            + string.Join(", ", ported.Select(i => i.Id)));
    }

    [AvaloniaFact]
    public void The_window_shows_every_item_with_its_text()
    {
        var window = new MissingOnMacWindow("1.7.0");
        window.Show();
        var shown = window.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
        window.Close();

        Assert.Contains("Versión 1.7.0", shown);
        foreach (var item in MissingOnMac.Groups.SelectMany(g => g.Items))
        {
            Assert.Contains(item.Title, shown);
            Assert.Contains(item.Detail, shown);
            Assert.DoesNotContain("⟦", item.Detail);
        }
    }

    /// <summary>ecclesiacast.org/mac.html says the same: nothing already ported, and nothing left out.</summary>
    [Fact]
    public void The_web_page_has_the_same_list()
    {
        var page = File.ReadAllText(Path.Combine(RepoRoot(), "sitio", "mac.html"));
        var list = page[page.IndexOf("Qué no tiene todavía la versión para Mac", StringComparison.Ordinal)..];
        list = list[..list.IndexOf("</ul>", StringComparison.Ordinal)];
        Assert.Equal(
            MissingOnMac.Groups.SelectMany(g => g.Items).Select(i => $"<li><strong>{i.Title}:</strong>"),
            Regex.Matches(list, "<li>(<strong>[^<]*</strong>)?").Select(m => m.Value));
    }

    [AvaloniaFact]
    public void The_licenses_name_every_package_that_goes_in_the_dmg()
    {
        var window = new LicensesWindow();
        window.Show();
        var shown = window.FindControl<SelectableTextBlock>("NoticesText")!.Text!;
        window.Close();

        Assert.DoesNotContain("**", shown);
        var notices = LicensesWindow.Notices();
        var root = RepoRoot();
        var packages = new[] { "Desktop", "Presentation", "Data" }
            .Select(p => File.ReadAllText(Path.Combine(root, "src", $"EcclesiaCast.{p}", $"EcclesiaCast.{p}.csproj")))
            .SelectMany(project => Regex.Matches(project, "<PackageReference Include=\"([^\"]+)\""))
            .Select(match => match.Groups[1].Value)
            // Only for Windows, or only to build.
            .Where(name => name is not "VideoLAN.LibVLC.Windows" and not "Microsoft.EntityFrameworkCore.Design")
            .Distinct()
            .ToList();

        // Named in full, or by the family the notices name («Entity Framework Core»).
        var families = new Dictionary<string, string>
        {
            ["Microsoft.EntityFrameworkCore.Sqlite"] = "Entity Framework Core",
            ["Microsoft.Extensions.DependencyInjection.Abstractions"] = "Microsoft.Extensions.DependencyInjection",
        };
        var missing = packages.Where(p => !notices.Contains(families.GetValueOrDefault(p, p))).ToList();
        Assert.True(missing.Count == 0, "Faltan en THIRD-PARTY-NOTICES.md: " + string.Join(", ", missing));
        Assert.Contains("yt-dlp", notices);
    }

    /// <summary>
    /// Every license file the notices name («`Apache-2.0.txt`») is in
    /// mac/licencias and bundle.sh copies it into Contents/Resources/licencias.
    /// </summary>
    [Fact]
    public void Every_license_file_the_notices_name_goes_in_the_app()
    {
        var root = RepoRoot();
        var mac = Path.Combine(root, "src", "EcclesiaCast.Desktop", "mac");
        var bundle = File.ReadAllText(Path.Combine(mac, "bundle.sh"));
        var named = Regex.Matches(LicensesWindow.Notices(), @"`([\w.-]+\.(?:txt|md))`")
            .Select(m => m.Groups[1].Value)
            // The fonts, the Bibles and the backgrounds carry theirs in their own folders.
            .Where(name => name is not "OFL.txt" and not "LICENCIAS.md" and not "LICENCIA.md")
            .Distinct()
            .ToList();

        Assert.Contains("Apache-2.0.txt", named);
        foreach (var name in named)
        {
            Assert.True(File.Exists(Path.Combine(mac, "licencias", name)), $"Falta mac/licencias/{name}");
            Assert.Contains($"licencias/{name}", bundle);
        }
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EcclesiaCast.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("No encontré la raíz del repositorio");
    }
}
