using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Threading;
using EcclesiaCast.Core.Spelling;
using Serilog;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The red wavy lines under the doubtful words of a text box
/// (<see cref="SpellChecking"/>). What was written is looked at a moment later,
/// on another thread and only the lines that changed; meanwhile the lines
/// already there move with their words.
/// </summary>
internal sealed class SpellingUnderline : Control
{
    /// <summary>How long after a change it is looked at: long enough not to check every letter.</summary>
    private static readonly TimeSpan Wait = TimeSpan.FromMilliseconds(250);

    private static readonly IBrush Red = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse("#FF5A5A"));

    private readonly TextBox _box;
    private readonly DispatcherTimer _timer;
    private readonly HashSet<string> _ignored = new(StringComparer.CurrentCultureIgnoreCase);
    private bool _checking;

    // The word being written is not marked until the caret leaves it, as in WPF.
    private bool _writing;
    private bool _caretFollowsText;

    // What was drawn last, while neither the letters nor the marks change.
    private Geometry? _lines;
    private TextLayout? _linesOf;

    // The part the scrolling leaves in sight: of a long sermon only that is drawn.
    private Rect _inSight = new(0, 0, double.MaxValue, double.MaxValue);

    public SpellingUnderline(TextBox box, TextPresenter letters)
    {
        _box = box;
        Letters = letters;
        IsHitTestVisible = false;
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = Wait };
        _timer.Tick += (_, _) => _ = CheckAsync();
        EffectiveViewportChanged += (_, e) =>
        {
            _inSight = e.EffectiveViewport;
            Redraw();
        };
    }

    public TextPresenter Letters { get; }

    public SpellingMarks Marks { get; } = new();

    public ISpellChecker? Checker { get; private set; }

    /// <summary>The menu being put together; the tests wait for it.</summary>
    public Task MenuOpening { get; set; } = Task.CompletedTask;

    /// <summary>How many times a menu was asked for: only the last one opens.</summary>
    public int MenusAsked { get; set; }

    /// <summary>The marked words in sight: all but the one being written.</summary>
    internal IEnumerable<TextRange> Shown =>
        _writing ? Marks.Marks.Where(m => !m.Touches(_box.CaretIndex)) : Marks.Marks;

    /// <summary>Everything written so far was looked at.</summary>
    internal bool IsQuiet => !_checking && Marks.Pending is null;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Checker = PlatformServices.Spelling;
        if (Checker is null)
            return;

        Checker.WordsChanged += OnWordsChanged;
        _box.PropertyChanged += OnBoxChanged;
        _box.LostFocus += OnLostFocus;
        Letters.PropertyChanged += OnLettersChanged;
        // While it was not on screen, the text or the dictionary may have changed.
        Marks.Change(_box.Text ?? string.Empty);
        Marks.ChangeAll();
        _timer.Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _timer.Stop();
        if (Checker is null)
            return;

        Checker.WordsChanged -= OnWordsChanged;
        _box.PropertyChanged -= OnBoxChanged;
        _box.LostFocus -= OnLostFocus;
        Letters.PropertyChanged -= OnLettersChanged;
        Checker = null;
    }

    /// <summary>«Ignorar en este texto»: in this box, until it closes.</summary>
    public void Ignore(string word)
    {
        _ignored.Add(word);
        Marks.Remove(_ignored.Contains);
        Redraw();
    }

    /// <summary>The word at the caret is not being written: it is marked like any other.</summary>
    public void StopWaiting()
    {
        if (!_writing)
            return;
        _writing = false;
        Redraw();
    }

    private void OnBoxChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TextBox.TextProperty)
        {
            Marks.Change(_box.Text ?? string.Empty);
            _writing = _box.IsFocused;
            _caretFollowsText = _writing;
            // Not started again with each letter: while one writes without
            // stopping, the line is looked at all the same.
            if (!_timer.IsEnabled)
                _timer.Start();
            Redraw();
        }
        else if (e.Property == TextBox.CaretIndexProperty && _writing)
        {
            // The caret moves with what is written; when it moves alone, out
            // of the word, the word is done.
            if (!_caretFollowsText)
                _writing = Marks.At(_box.CaretIndex) is not null && Marks.At(_box.CaretIndex) == Marks.At((int)e.OldValue!);
            _caretFollowsText = false;
            Redraw();
        }
    }

    private void OnLostFocus(object? sender, RoutedEventArgs e) => StopWaiting();

    /// <summary>Anything that may move the letters: the width, the size, the font…</summary>
    private void OnLettersChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != TextPresenter.CaretIndexProperty)
            InvalidateVisual();
    }

    private void OnWordsChanged(object? sender, EventArgs e) => Dispatcher.UIThread.Post(() =>
    {
        Marks.ChangeAll();
        _ = CheckAsync();
    });

    /// <summary>Looks at what changed. One at a time: what changes meanwhile waits for the next.</summary>
    internal async Task CheckAsync()
    {
        _timer.Stop();
        if (_checking || Checker is not { } checker || Marks.Take() is not { } range)
            return;

        _checking = true;
        try
        {
            var text = Marks.Text;
            var wrong = await Task.Run(() => checker.Check(text, range));
            if (Marks.Put(range, wrong.Where(w => !_ignored.Contains(text.Substring(w.Start, w.Length)))))
                Redraw();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo revisar la ortografía");
        }
        finally
        {
            _checking = false;
        }

        if (Marks.Pending is not null && Checker is not null)
            _timer.Start();
    }

    private void Redraw()
    {
        _lines = null;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (Marks.Marks.Count == 0 || Letters.Text != Marks.Text)
            return;

        var layout = Letters.TextLayout;
        var size = Math.Clamp(Letters.FontSize / 13, 1, 6);
        if (_lines is null || !ReferenceEquals(_linesOf, layout))
        {
            _lines = Lines(layout, size);
            _linesOf = layout;
        }

        using (context.PushTransform(Matrix.CreateTranslation(Letters.Bounds.Position - Bounds.Position)))
            context.DrawGeometry(null, new Pen(Red, size), _lines);
    }

    /// <summary>A wave under each word, one per line of the box the word is on.</summary>
    private StreamGeometry Lines(TextLayout layout, double size)
    {
        // While an accent is being put together (´ and then «a»), what is
        // already of it is in the letters at the caret, but not in the text.
        var composing = Letters.PreeditText?.Length ?? 0;
        var caret = Letters.CaretIndex;

        var lines = new StreamGeometry();
        using var pen = lines.Open();
        var top = 0d;
        using var marks = Shown.GetEnumerator();
        var any = marks.MoveNext();
        foreach (var line in layout.TextLines)
        {
            var end = line.FirstTextSourceIndex + line.Length;
            var y = top + Math.Min(line.Baseline + 2 * size, line.Height - size);
            while (any)
            {
                var start = marks.Current.Start + (marks.Current.Start >= caret ? composing : 0);
                var markEnd = start + marks.Current.Length;
                if (start >= end)
                    break;

                var from = Math.Max(start, line.FirstTextSourceIndex);
                if (top + line.Height >= _inSight.Top && top <= _inSight.Bottom)
                {
                    foreach (var bounds in line.GetTextBounds(from, Math.Min(markEnd, end) - from))
                        Wave(pen, bounds.Rectangle.Left, bounds.Rectangle.Right, y, size);
                }

                // The rest of a word cut in two goes on the next line.
                if (markEnd > end)
                    break;
                any = marks.MoveNext();
            }

            if (!any || top > _inSight.Bottom)
                break;
            top += line.Height;
        }

        return lines;
    }

    private static void Wave(StreamGeometryContext pen, double left, double right, double y, double size)
    {
        pen.BeginFigure(new Point(left, y + size), isFilled: false);
        var up = true;
        for (var x = left + 2 * size; x < right + size; x += 2 * size, up = !up)
            pen.LineTo(new Point(Math.Min(x, right), up ? y - size : y + size));
        pen.EndFigure(isClosed: false);
    }
}
