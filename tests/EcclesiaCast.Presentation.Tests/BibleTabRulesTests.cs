using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>What the Bible tab and its tools over the grid decide, the same on both windows (batch 21a).</summary>
public sealed class BibleTabRulesTests
{
    [Theory]
    [InlineData(BibleBoxKey.Enter, true, false, false, BibleBoxAction.Project)]
    [InlineData(BibleBoxKey.Enter, true, true, false, BibleBoxAction.Project)]
    [InlineData(BibleBoxKey.Enter, false, false, true, BibleBoxAction.LeaveIt)]
    [InlineData(BibleBoxKey.Down, true, true, true, BibleBoxAction.OpenHistory)]
    // With text the arrow is the box's; with a key held, or nothing projected yet, too.
    [InlineData(BibleBoxKey.Down, true, false, true, BibleBoxAction.LeaveIt)]
    [InlineData(BibleBoxKey.Down, false, true, true, BibleBoxAction.LeaveIt)]
    [InlineData(BibleBoxKey.Down, true, true, false, BibleBoxAction.LeaveIt)]
    public void Each_key_of_the_box_does_its_own(
        BibleBoxKey key, bool withoutModifiers, bool empty, bool hasHistory, BibleBoxAction action) =>
        Assert.Equal(action, BibleSearchKeys.ForBox(key, withoutModifiers, empty, hasHistory));

    [Theory]
    [InlineData(BibleHistoryListKey.Escape, true, BibleHistoryListAction.Close)]
    [InlineData(BibleHistoryListKey.Escape, false, BibleHistoryListAction.Close)]
    [InlineData(BibleHistoryListKey.Enter, true, BibleHistoryListAction.Project)]
    [InlineData(BibleHistoryListKey.Enter, false, BibleHistoryListAction.LeaveIt)]
    public void Each_key_of_the_history_does_its_own(BibleHistoryListKey key, bool chosen, BibleHistoryListAction action) =>
        Assert.Equal(action, BibleSearchKeys.ForHistory(key, chosen));

    [Theory]
    [InlineData(400, "🕘 Historial")]
    [InlineData(360, "🕘 Historial")]
    [InlineData(359, "🕘 Hist.")]
    [InlineData(246, "🕘 Hist.")]
    public void The_history_button_loses_its_word_in_a_narrow_row(double width, string label) =>
        Assert.Equal(label, MainLayout.BibleHistoryLabel(width));
}
