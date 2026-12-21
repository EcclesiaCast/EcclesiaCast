using System.Text.RegularExpressions;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The stream styles window of WPF keeps its own logic (batch 28g, rule 11);
/// the Mac's is <see cref="BroadcastStyleViewModel"/>. What WPF writes in its
/// code (the names of the movements, the line under the transitions of each
/// layer) is read from its source here, so a change on one side only fails.
/// </summary>
public sealed partial class BroadcastStyleParityTests
{
    [GeneratedRegex(@"\(BroadcastTextEffect\.(?<effect>\w+), ""(?<name>[^""]+)""\)")]
    private static partial Regex EffectRow();

    [GeneratedRegex(@"TransitionsHint\.Text = _channel switch\s*\{(?<arms>.*?)\};", RegexOptions.Singleline)]
    private static partial Regex HintSwitch();

    [GeneratedRegex(@"(?:OutputChannel\.(?<channel>\w+)|_) => ""(?<text>[^""]+)""")]
    private static partial Regex HintArm();

    [Fact]
    public void The_movements_have_the_names_and_the_order_of_wpf()
    {
        var wpf = EffectRow().Matches(WpfCode())
            .Select(m => (Enum.Parse<BroadcastTextEffect>(m.Groups["effect"].Value), m.Groups["name"].Value))
            .ToList();

        Assert.NotEmpty(wpf);
        Assert.Equal(wpf, BroadcastStyleViewModel.Effects.Select(e => (e.Effect, e.Name)));
    }

    [AvaloniaFact]
    public void Each_layer_explains_its_transitions_as_in_wpf()
    {
        var arms = HintArm().Matches(HintSwitch().Match(WpfCode()).Groups["arms"].Value);
        Assert.Equal(4, arms.Count);

        using var sample = new StylesSample();
        var (_, viewModel) = sample.Make();
        foreach (Match arm in arms)
        {
            // The last arm («_») is the announcements'.
            viewModel.Channel = arm.Groups["channel"].Success
                ? Enum.Parse<OutputChannel>(arm.Groups["channel"].Value)
                : OutputChannel.Announcements;
            Assert.Equal(arm.Groups["text"].Value, viewModel.TransitionsReadout().Hint);
        }
    }

    private static string WpfCode() =>
        File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.App", "Views", "BroadcastStyleWindow.xaml.cs"));

    private static string Root
    {
        get
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "EcclesiaCast.slnx")))
                folder = folder.Parent;
            return folder!.FullName;
        }
    }
}
