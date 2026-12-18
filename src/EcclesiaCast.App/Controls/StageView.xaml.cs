using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using EcclesiaCast.App.Services;
using EcclesiaCast.App.ViewModels;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Stage;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// What the musicians and the preacher see, laid out as the operator drew it:
/// each box of the chosen <see cref="StageLayout"/> shows one thing (the live
/// words, what comes next, the time, the stopwatch...). Deliberately plain,
/// because it is read from a distance and under stage lights.
/// The stage window shows it full screen; the operator's preview shows the
/// same control shrunk, so what the operator checks is what the stage gets.
/// </summary>
public partial class StageView : UserControl
{
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly List<StageBoxView> _boxes = [];
    private ProjectionViewModel? _vm;

    public StageView()
    {
        InitializeComponent();

        _clock.Tick += (_, _) =>
        {
            foreach (var box in _boxes)
                box.Tick();
        };

        // The clock only runs while the control is on screen somewhere, and
        // only then does it follow the shape of the stage screen.
        Loaded += (_, _) =>
        {
            _clock.Start();
            OutputCanvas.Stage.Changed -= OnStageCanvasChanged;
            OutputCanvas.Stage.Changed += OnStageCanvasChanged;
            if (_built != OutputCanvas.Stage.Current)
                Build();
            foreach (var box in _boxes)
                box.Tick();
        };
        Unloaded += (_, _) =>
        {
            _clock.Stop();
            OutputCanvas.Stage.Changed -= OnStageCanvasChanged;
        };

        DataContextChanged += OnDataContextChanged;
    }

    /// <summary>Which arrangement is drawn; the operator picks it under ▾ Escenario.</summary>
    public static readonly DependencyProperty LayoutProperty =
        DependencyProperty.Register(nameof(Layout), typeof(StageLayout), typeof(StageView),
            new PropertyMetadata(null, (d, _) => ((StageView)d).Build()));

    public StageLayout? Layout
    {
        get => (StageLayout?)GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }

    /// <summary>The canvas the boxes were last laid out on.</summary>
    private SlideCanvas _built = SlideCanvas.Design;

    private void OnStageCanvasChanged(object? sender, EventArgs e) => Build();

    /// <summary>
    /// Lays the boxes out on the shape of the stage screen (tanda T): its own
    /// monitor, or its own area, never the shape of the LED. The boxes are
    /// drawn over 1920×1080 in the editor and stretched to it, as the boxes of
    /// a song's design are; their letters keep their size.
    /// </summary>
    private void Build()
    {
        Surface.Children.Clear();
        _boxes.Clear();

        var canvas = OutputCanvas.Stage.Current;
        _built = canvas;
        Surface.Width = canvas.Width;
        Surface.Height = canvas.Height;

        if (Layout is not { } layout)
            return;

        foreach (var box in layout.Boxes)
        {
            var view = new StageBoxView(box, _vm, canvas);
            _boxes.Add(view);
            Surface.Children.Add(view);
        }
    }

    // ── Contenido ────────────────────────────────────────────────

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_vm is not null)
            _vm.PropertyChanged -= OnProjectionChanged;
        _vm = e.NewValue as ProjectionViewModel;
        if (_vm is not null)
            _vm.PropertyChanged += OnProjectionChanged;

        // The boxes hold the projection they were built with.
        Build();
    }

    private void OnProjectionChanged(object? sender, PropertyChangedEventArgs e)
    {
        // The video frame changes on every frame and is drawn by the mirror
        // box through its own binding; redrawing the text for it would be waste.
        if (e.PropertyName == nameof(ProjectionViewModel.LiveFrame))
            return;

        foreach (var box in _boxes)
            box.Refresh();
    }
}
