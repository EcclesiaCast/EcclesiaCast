using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The new interface in the four languages: no text cut, covered or out of its
/// place. Each case is one screen, drawn first in Spanish (what is already so
/// there does not count) and then in the others. The pictures are left in
/// artifacts/idiomas/&lt;language&gt;/ to look at them.
/// </summary>
[Collection("Programa")]
public sealed class ClippingTests
{
    private static readonly string[] Others = ["en", "it", "pt-BR"];

    internal static string Folder { get; } = Path.Combine(
        Directory.GetParent(Directory.GetParent(RenderCases.Folder)!.FullName)!.FullName, "artifacts", "idiomas");

    // ── The screens of the bench ────────────────────────────────

    /// <summary>Every «…drawn» case of the screens bench, but those that draw only what is projected.</summary>
    public static TheoryData<string, string> BenchScreens()
    {
        var cases = new TheoryData<string, string>();
        foreach (var type in new[] { typeof(ScreenBenchTests), typeof(MainWindowScreenTests) })
        {
            foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                         .Where(m => m.Name.Contains("drawn") && !m.Name.Contains("on_the_screen") && !m.Name.StartsWith("One_slide"))
                         .OrderBy(m => m.Name, StringComparer.Ordinal))
            {
                var rows = Rows(method).Count;
                for (var row = 0; row < rows; row++)
                    cases.Add($"{type.Name}.{method.Name}", row.ToString());
            }
        }
        return cases;
    }

    private static List<object?[]> Rows(MethodInfo method)
    {
        return method.GetParameters().Length == 0
            ? [[]]
            : method.GetCustomAttributes<InlineDataAttribute>().Select(a => a.Data).ToList();
    }

    [AvaloniaTheory]
    [MemberData(nameof(BenchScreens))]
    public void A_screen_of_the_bench_fits_in_every_language(string screen, string row)
    {
        var parts = screen.Split('.');
        var type = parts[0] == nameof(ScreenBenchTests) ? typeof(ScreenBenchTests) : typeof(MainWindowScreenTests);
        var method = type.GetMethod(parts[1])!;
        var values = Rows(method)[int.Parse(row)];

        Check($"{method.Name}[{row}]", () =>
        {
            try
            {
                method.Invoke(Activator.CreateInstance(type), values);
            }
            catch (TargetInvocationException e) when (e.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            }
        });
    }

    // ── The operator's window ───────────────────────────────────

    [AvaloniaTheory]
    [InlineData(1366, 768, "TabQuick")]
    [InlineData(1366, 768, "TabOverlay")]
    [InlineData(1366, 768, "TabPlates")]
    [InlineData(1366, 768, "TabHighlight")]
    [InlineData(1366, 768, "TabNotes")]
    [InlineData(1366, 768, "TabMusic")]
    [InlineData(1366, 768, "TabTimes")]
    [InlineData(1366, 768, "TabCountdown")]
    [InlineData(1366, 768, "biblia-lista")]
    [InlineData(1366, 768, "biblia-grilla")]
    [InlineData(1920, 1080, "TabQuick")]
    [InlineData(1920, 1080, "TabOverlay")]
    [InlineData(1920, 1080, "TabPlates")]
    [InlineData(1920, 1080, "TabHighlight")]
    [InlineData(1920, 1080, "TabNotes")]
    [InlineData(1920, 1080, "TabMusic")]
    [InlineData(1920, 1080, "TabTimes")]
    [InlineData(1920, 1080, "TabCountdown")]
    [InlineData(1920, 1080, "biblia-lista")]
    [InlineData(1920, 1080, "biblia-grilla")]
    public void The_operator_window_fits_in_every_language(int width, int height, string state) =>
        Check($"principal {width} {state}", () =>
        {
            using var open = new MainWindowTests.OpenWindow(video: true);
            // Without the title bar of the system (39).
            open.Window.Width = width;
            open.Window.Height = height - 39;
            ScreenSamples.MainWindowSamples.OpenMediaBar(open.Vm);
            if (state == "biblia-lista")
                ScreenSamples.MainWindowSamples.OpenBibleList(open.Vm);
            else if (state == "biblia-grilla")
                ScreenSamples.MainWindowSamples.OpenBibleGrid(open.Vm);
            else
                open.Named<RadioButton>(state).IsChecked = true;
            ScreenBenchTests.Settle();

            ScreenBenchTests.Save(open.Window.CaptureRenderedFrame()!, $"principal-{width}-{state}");
        });

    // ── Settings ────────────────────────────────────────────────

    [AvaloniaTheory]
    [InlineData("GeneralPill")]
    [InlineData("ScreensPill")]
    [InlineData("SoundPill")]
    [InlineData("ListeningPill")]
    [InlineData("SongsPill")]
    [InlineData("TransitionsPill")]
    [InlineData("VideosPill")]
    [InlineData("PhonePill")]
    [InlineData("ShortcutsPill")]
    [InlineData("PerformancePill")]
    [InlineData("UpdatesPill")]
    [InlineData("LookPill")]
    public void A_section_of_Settings_fits_in_every_language(string section) =>
        Check($"ajustes {section}", () =>
        {
            using var program = new ProgramTests.TestProgram();
            var window = new SettingsWindow(
                new SettingsViewModel(
                    program.Services.GetRequiredService<MainViewModel>(),
                    program.Services.GetRequiredService<Presentation.Platform.IPlatformInfo>(),
                    program.Services.GetRequiredService<ISettingsStore>()),
                program.Services.GetRequiredService<UiModeChoice>(),
                program.Services.GetRequiredService<IColorPicker>(),
                program.Services.GetRequiredService<MenuDialogs>());
            window.Show();
            ScreenBenchTests.Settle();
            window.FindControl<RadioButton>(section)!.IsChecked = true;
            ScreenBenchTests.Settle();

            ScreenBenchTests.Save(window.CaptureRenderedFrame()!, $"ajustes-{section[..^4].ToLowerInvariant()}");
            window.Close();
        });

    // ── The comparison ──────────────────────────────────────────

    private static void Check(string screen, Action draw)
    {
        Dictionary<string, string> already, spanish;
        using (var pass = new LanguagePass("es"))
        {
            draw();
            already = new(pass.Problems);
            spanish = new(pass.Texts);
        }

        var wrong = new List<string>();
        foreach (var language in Others)
        {
            using var pass = new LanguagePass(language);
            try
            {
                draw();
            }
            catch (Exception e)
            {
                wrong.Add($"[{language}] no se pudo dibujar: {e.Message}");
                continue;
            }

            wrong.AddRange(pass.Problems.Where(p => !already.ContainsKey(p.Key)).Select(p => $"[{language}] {p.Value}"));
            // Said the same as in Spanish: perhaps a text nobody translated.
            Note($"iguales-{language}", screen, pass.Texts
                .Where(t => spanish.GetValueOrDefault(t.Key) == t.Value && t.Value.Count(char.IsLetter) > 3)
                .Select(t => t.Value));
        }

        Note("cortados-tambien-en-espanol", screen, already.Values);
        Note("recortes", screen, wrong);
        Assert.True(wrong.Count == 0, screen + "\n" + string.Join("\n", wrong));
    }

    private static void Note(string file, string screen, IEnumerable<string> lines)
    {
        var all = lines.Distinct().ToList();
        if (all.Count == 0)
            return;
        Directory.CreateDirectory(Folder);
        File.AppendAllText(Path.Combine(Folder, file + ".txt"),
            string.Concat(all.Select(l => $"{screen}\t{l.ReplaceLineEndings(" ")}\n")), Encoding.UTF8);
    }
}
