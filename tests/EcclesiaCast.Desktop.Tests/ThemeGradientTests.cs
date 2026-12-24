using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The gradient of a theme's background is set in the editor, as in WPF.</summary>
public sealed class ThemeGradientTests
{
    [AvaloniaFact]
    public void The_editor_turns_the_gradient_on_and_chooses_which_way_it_runs()
    {
        var (window, viewModel) = ThemeEditorSample.Make();
        viewModel.TransparentBackground = false;
        viewModel.GradientBackground = false;
        viewModel.SectionIndex = 2;
        window.Show();
        ScreenBenchTests.Settle();
        var check = window.FindControl<CheckBox>("GradientCheck")!;
        var panel = window.FindControl<StackPanel>("GradientPanel")!;
        Assert.False(panel.IsEnabled);

        check.IsChecked = true;
        window.FindControl<RadioButton>("GradientSideways")!.IsChecked = true;
        ScreenBenchTests.Settle();

        Assert.True(panel.IsEnabled);
        Assert.True(viewModel.GradientBackground);
        Assert.Equal(0, viewModel.GradientDirectionIndex);
        window.Close();
    }
}
