using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Ui;

namespace EcclesiaCast.Core.Tests.Ui;

public class CustomShortcutsTests
{
    private sealed class MemorySettings : ISettingsStore
    {
        public Dictionary<string, string> Values { get; } = [];

        public string? Get(string key) => Values.GetValueOrDefault(key);

        public void Set(string key, string value) => Values[key] = value;
    }

    [Theory]
    [InlineData(false, false, "F5")]
    [InlineData(false, false, "F12")]
    [InlineData(true, false, "F7")]
    [InlineData(true, false, "1")]
    [InlineData(true, false, "B")]
    [InlineData(true, true, "K")]
    [InlineData(true, true, "3")]
    public void Free_keys_can_be_given(bool ctrl, bool shift, string key) =>
        Assert.Null(ShortcutRules.Check(ctrl, shift, alt: false, key));

    [Theory]
    [InlineData(false, false, "F1")]
    [InlineData(false, false, "F2")]
    [InlineData(false, false, "F3")]
    [InlineData(false, false, "F4")]
    [InlineData(false, false, "F10")]
    [InlineData(false, false, "Escape")]
    [InlineData(false, false, "Return")]
    [InlineData(false, false, "Left")]
    [InlineData(false, false, "Space")]
    [InlineData(true, false, "OemComma")]
    [InlineData(false, false, "B")]
    [InlineData(false, true, "B")]
    [InlineData(false, false, "1")]
    [InlineData(true, false, "K")]
    [InlineData(true, false, "F")]
    [InlineData(true, false, "Z")]
    [InlineData(true, false, "Y")]
    [InlineData(true, false, "A")]
    [InlineData(true, false, "C")]
    [InlineData(true, false, "V")]
    [InlineData(true, false, "X")]
    [InlineData(true, true, "Z")]
    [InlineData(false, false, "F13")]
    public void Keys_the_program_already_uses_are_refused(bool ctrl, bool shift, string key) =>
        Assert.NotNull(ShortcutRules.Check(ctrl, shift, alt: false, key));

    [Fact]
    public void Alt_is_refused_because_it_opens_the_menus() =>
        Assert.Contains("Alt", ShortcutRules.Check(ctrl: true, shift: false, alt: true, "B"));

    [Fact]
    public void The_refusal_says_what_the_key_already_does() =>
        Assert.Contains("Black", ShortcutRules.Check(false, false, false, "F1"));

    [Theory]
    [InlineData("F7")]
    [InlineData("Ctrl+1")]
    [InlineData("Ctrl+Shift+B")]
    public void A_gesture_survives_its_text(string text) =>
        Assert.Equal(text, ShortcutGesture.Parse(text)?.ToString());

    [Fact]
    public void Two_actions_cannot_share_a_key()
    {
        var map = new ShortcutMap();
        Assert.Null(map.Set(ShortcutCatalog.StopwatchToggle, new ShortcutGesture(false, false, "F5")));

        var problem = map.Set(ShortcutCatalog.CountdownStop, new ShortcutGesture(false, false, "F5"), id => "el cronómetro");

        Assert.Contains("el cronómetro", problem);
        Assert.Null(map.For(ShortcutCatalog.CountdownStop));
        Assert.Equal(ShortcutCatalog.StopwatchToggle, map.ActionFor(new ShortcutGesture(false, false, "F5")));
    }

    [Fact]
    public void Giving_an_action_a_new_key_frees_the_old_one()
    {
        var map = new ShortcutMap();
        map.Set(ShortcutCatalog.StopwatchToggle, new ShortcutGesture(false, false, "F5"));
        map.Set(ShortcutCatalog.StopwatchToggle, new ShortcutGesture(false, false, "F6"));

        Assert.Null(map.ActionFor(new ShortcutGesture(false, false, "F5")));
        Assert.Null(map.Set(ShortcutCatalog.CountdownStop, new ShortcutGesture(false, false, "F5")));
    }

    [Fact]
    public void Keys_are_saved_and_read_back()
    {
        var settings = new MemorySettings();
        var map = new ShortcutMap();
        map.Set(ShortcutCatalog.StageLayoutPrefix + "Cantantes", new ShortcutGesture(true, false, "1"));
        map.Set(ShortcutCatalog.CountdownAdd30, new ShortcutGesture(false, false, "F8"));
        map.Save(settings);

        var read = ShortcutMap.Load(settings);

        Assert.Equal(new ShortcutGesture(true, false, "1"), read.For(ShortcutCatalog.StageLayoutPrefix + "Cantantes"));
        Assert.Equal(new ShortcutGesture(false, false, "F8"), read.For(ShortcutCatalog.CountdownAdd30));
    }

    [Fact]
    public void Nothing_is_assigned_until_the_operator_chooses() =>
        Assert.Equal(0, ShortcutMap.Load(new MemorySettings()).Count);

    [Fact]
    public void Damaged_or_forbidden_saved_keys_are_left_out()
    {
        Assert.Equal(0, ShortcutMap.Parse("{no es json").Count);

        var read = ShortcutMap.Parse("""{"stopwatch.toggle":"F1","countdown.stop":"Ctrl+Q","section.next":"Ctrl+Q"}""");

        Assert.Null(read.For(ShortcutCatalog.StopwatchToggle));
        Assert.Equal(1, read.Count);
    }

    [Fact]
    public void A_deleted_stage_layout_lets_go_of_its_key()
    {
        var map = new ShortcutMap();
        map.Set(ShortcutCatalog.StageLayoutPrefix + "Viejo", new ShortcutGesture(true, false, "2"));
        map.Set(ShortcutCatalog.StageLayoutPrefix + "Cantantes", new ShortcutGesture(true, false, "1"));

        Assert.True(map.ForgetMissingStageLayouts(["Cantantes"]));

        Assert.Null(map.ActionFor(new ShortcutGesture(true, false, "2")));
        Assert.NotNull(map.For(ShortcutCatalog.StageLayoutPrefix + "Cantantes"));
        Assert.False(map.ForgetMissingStageLayouts(["Cantantes"]));
    }

    [Fact]
    public void The_list_has_one_line_per_stage_layout()
    {
        var all = ShortcutCatalog.All(["Cantantes", "Predicador"]);

        Assert.Equal(ShortcutCatalog.Fixed.Count + 2, all.Count);
        Assert.Contains(all, a => a.Id == ShortcutCatalog.StageLayoutPrefix + "Predicador");
        Assert.Equal("Predicador", ShortcutCatalog.StageLayoutOf(ShortcutCatalog.StageLayoutPrefix + "Predicador"));
        Assert.Null(ShortcutCatalog.StageLayoutOf(ShortcutCatalog.StopwatchToggle));
    }
}
