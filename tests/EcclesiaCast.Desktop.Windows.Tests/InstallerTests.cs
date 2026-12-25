using System.Text.RegularExpressions;
using EcclesiaCast.Core.Updates;
using EcclesiaCast.Platform.Windows;

namespace EcclesiaCast.Desktop.Windows.Tests;

/// <summary>
/// What the installer of both interfaces (1.8.0) and the program have to agree
/// on, read from the script: nothing is built, installed nor run here.
/// </summary>
public sealed class InstallerTests
{
    private static readonly string Root = FindRoot();
    private static readonly string Script = Read("installer/EcclesiaCast.iss");
    private static readonly string Assembly = Read("installer/armar-dos-interfaces.ps1");
    private static readonly string Release = Read(".github/workflows/release.yml");
    private static readonly string[] OnlyPrevious = File.ReadAllLines(Path.Combine(Root, "installer", "archivos-interfaz-anterior.txt"));

    private static readonly string Program = OtherCopy.ProgramProcessName + ".exe";
    private static readonly string Previous = OtherCopy.PreviousProcessName + ".exe";

    [Fact]
    public void It_updates_the_versions_already_installed_in_their_place()
    {
        // None of these can change: another AppId or folder would install a second program.
        Assert.Contains("AppId={{8C3F1B36-4B8A-4C0E-9E4E-2A4A0D6B9E11}", Script);
        Assert.Contains(@"DefaultDirName={autopf}\{#AppName}", Script);
        Assert.Contains(@"Name: ""{group}\{#AppName}""; Filename: ""{app}\" + Program + "\"", Script);
        Assert.Contains(@"Name: ""{autodesktop}\{#AppName}""; Filename: ""{app}\" + Program + "\"", Script);
        Assert.Contains(@"UninstallDisplayIcon={app}\" + Program, Script);
    }

    [Fact]
    public void An_update_from_inside_the_program_opens_it_again()
    {
        Assert.Contains("/RELANZAR", UpdateInstaller.InstallerArguments);
        Assert.Contains("CompareText(ParamStr(I), '/RELANZAR')", Script);
        Assert.Contains("\"\"\"{app}\\" + Program + "\"\"\"", Script);
        // The name every version looks for among the files of a release.
        Assert.Contains("OutputBaseFilename=EcclesiaCast-{#AppVersion}-setup", Script);
    }

    [Fact]
    public void The_new_interface_takes_the_name_of_the_program_and_the_one_before_another()
    {
        Assert.Contains($"'EcclesiaCast.Desktop.Windows.exe') '{Program}'", Assembly);
        Assert.Contains($"(Join-Path $old '{Program}') '{Previous}'", Assembly);
        Assert.Contains(@"Name: ""{group}\{#AccesoAnterior}""; Filename: ""{app}\" + Previous + "\"", Script);
    }

    [Fact]
    public void Nothing_of_the_library_is_named_by_the_installer()
    {
        var orders = string.Join('\n', Script.Split('\n').Where(line => !line.TrimStart().StartsWith(';')));

        Assert.DoesNotMatch(new Regex("appdata", RegexOptions.IgnoreCase), orders);
        // What it deletes is always inside the program's folder, or the shortcut that is retired.
        var deleted = Regex.Matches(orders, @"^Type: \w+; Name: ""([^""]+)""", RegexOptions.Multiline);
        Assert.NotEmpty(deleted);
        Assert.All(deleted, d => Assert.True(
            d.Groups[1].Value.StartsWith(@"{app}\", StringComparison.Ordinal)
            || d.Groups[1].Value == @"{group}\{#AccesoAnterior}.lnk", d.Value));
    }

    [Fact]
    public void Without_asking_for_both_the_installer_is_the_one_of_always()
    {
        var plain = WithoutTheNewPart(Script);

        Assert.DoesNotContain("Anterior", plain.Replace("#define AccesoAnterior \"EcclesiaCast (interfaz anterior)\"", ""));
        Assert.DoesNotContain("[InstallDelete]", plain);
        Assert.DoesNotContain("AllowCancelDuringInstall", plain);
        Assert.Contains("#define Publicado \"..\\publish\"", plain);
    }

    [Fact]
    public void Only_from_1_8_0_on_a_release_carries_both()
    {
        Assert.Contains("-ge [version]'1.8.0') { 'ambas' } else { 'wpf' }", Release);
        foreach (var step in Release.Split("      - name: "))
        {
            if (step.Contains("armar-dos-interfaces.ps1") || step.Contains("/DInterfaces=ambas"))
                Assert.Contains("if: steps.version.outputs.interfaces == 'ambas'", step);
            if (step.StartsWith("Publish (self", StringComparison.Ordinal) || step.StartsWith("Build installer\n", StringComparison.Ordinal))
                Assert.Contains("if: steps.version.outputs.interfaces == 'wpf'", step);
        }
    }

    /// <summary>The two expressions of «Resolve version», run here with the same engine PowerShell uses.</summary>
    [Theory]
    [InlineData("1.7.0", "wpf")]
    [InlineData("1.7.12", "wpf")]
    [InlineData("1.7.0-prueba.9", "wpf")]
    [InlineData("1.8.0-beta.1", "ambas")]
    [InlineData("1.8.0", "ambas")]
    [InlineData("1.10.0", "ambas")]
    [InlineData("2.0.0+abc", "ambas")]
    [InlineData("1.8", null)]
    [InlineData("v1.8.0", null)]
    [InlineData("1.8.0'; exit", null)]
    public void Each_version_gets_its_interfaces_or_stops(string version, string? expected)
    {
        var valid = Regex.Match(Release, @"if \(\$v -notmatch '([^']+)'\) \{ throw").Groups[1].Value;
        var suffix = Regex.Match(Release, @"\(\$v -replace '([^']+)', ''\) -ge").Groups[1].Value;
        Assert.NotEmpty(valid);
        Assert.NotEmpty(suffix);

        var interfaces = !Regex.IsMatch(version, valid) ? null
            : Version.Parse(Regex.Replace(version, suffix, "")) >= new Version("1.8.0") ? "ambas" : "wpf";

        Assert.Equal(expected, interfaces);
    }

    [Fact]
    public void A_folder_that_is_not_the_one_asked_for_stops_the_installer()
    {
        foreach (var file in new[] { Program, "EcclesiaCast.Desktop.Windows.dll", Previous })
            Assert.Contains($"!FileExists(Armado + \"\\{file}\")", Script);
        Assert.Contains($"\"nueva\" && FileExists(Armado + \"\\{Previous}\")", Script);
    }

    [Fact]
    public void What_leaves_with_the_interface_before_is_only_its_own()
    {
        Assert.Contains(Previous, OnlyPrevious);
        Assert.Contains("EcclesiaCast.App.dll", OnlyPrevious);
        Assert.Contains("PresentationFramework.dll", OnlyPrevious);
        // The program itself and what the new interface uses stay.
        Assert.DoesNotContain(Program, OnlyPrevious);
        var used = Directory.EnumerateFiles(AppContext.BaseDirectory, "*.dll")
            .Select(Path.GetFileName).Where(f => f!.StartsWith("EcclesiaCast.", StringComparison.Ordinal) || f.StartsWith("Avalonia", StringComparison.Ordinal));
        Assert.Empty(OnlyPrevious.Intersect(used, StringComparer.OrdinalIgnoreCase));
        Assert.All(OnlyPrevious, f => Assert.Matches(@"\A([A-Za-z-]+\\)?[A-Za-z0-9_.-]+\.(dll|exe|json|pdb)\z", f));
    }

    [Fact]
    public void With_no_copy_open_there_is_no_window_to_bring()
    {
        Assert.False(OtherCopy.BringToFront(["EcclesiaCast.NoExiste", "EcclesiaCast.Tampoco"], onlyIfAlone: true));
    }

    /// <summary>The script as Inno Setup sees it with no /DInterfaces: without its #ifdef Interfaces blocks.</summary>
    private static string WithoutTheNewPart(string script)
    {
        var kept = new List<string>();
        var depth = 0;
        foreach (var line in script.Split('\n'))
        {
            var word = line.TrimStart();
            if (depth > 0)
                depth += word.StartsWith("#if", StringComparison.Ordinal) ? 1 : word.StartsWith("#endif", StringComparison.Ordinal) ? -1 : 0;
            else if (word.StartsWith("#ifdef Interfaces", StringComparison.Ordinal))
                depth = 1;
            else if (!word.StartsWith(';'))
                kept.Add(line);
        }

        Assert.Equal(0, depth);
        return string.Join('\n', kept);
    }

    private static string Read(string path) => File.ReadAllText(Path.Combine(Root, path)).Replace("\r\n", "\n");

    private static string FindRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "EcclesiaCast.slnx")))
            folder = folder.Parent;
        return folder!.FullName;
    }
}
