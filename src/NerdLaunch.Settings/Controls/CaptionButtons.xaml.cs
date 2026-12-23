using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using NerdLaunch.Settings.Services;
using Windows.Foundation;
using Windows.Graphics;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Settings.Controls;

/// <summary>
/// The minimise, maximise and close buttons, drawn by the app so they can sit
/// inside the page's header row. Windows is told where each one is, so it
/// still does the work for the mouse, touch and pen: a click minimises, maximises
/// or closes, and pointing at maximise shows the snap layouts. The pointer
/// never reaches the XAML buttons, so their hover and pressed looks are set
/// from Windows' own pointer events. The Click handlers are for screen readers.
/// </summary>
public sealed partial class CaptionButtons : UserControl
{
    private const string MaximizeGlyphText = "\uE922";
    private const string RestoreGlyphText = "\uE923";

    // Where Windows was last told each button is.
    private readonly Dictionary<NonClientRegionKind, RectInt32> _regions = [];

    private Window? _window;
    private OverlappedPresenter? _presenter;
    private InputNonClientPointerSource? _pointerSource;
    private NonClientRegionKind? _pressed;
    private bool _pressCancelled;

    public CaptionButtons()
    {
        InitializeComponent();
        LayoutUpdated += (_, _) => UpdateRegions();
    }

    /// <summary>
    /// Connects the buttons to their window. Call once, when the window is made.
    /// </summary>
    public void Attach(Window window, OverlappedPresenter presenter)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(presenter);

        _window = window;
        _presenter = presenter;
        window.Activated += (_, e) => VisualStateManager.GoToState(
            this, e.WindowActivationState == WindowActivationState.Deactivated ? "WindowInactive" : "WindowActive", useTransitions: false);
        window.AppWindow.Changed += (_, e) =>
        {
            if (e.DidPresenterChange || e.DidSizeChange || e.DidVisibilityChange)
            {
                ClearPointerStates();
                UpdateMaximizeButton();
            }
        };
        UpdateMaximizeButton();

        _pointerSource = InputNonClientPointerSource.GetForWindowId(window.AppWindow.Id);
        _pointerSource.PointerEntered += (_, e) => ShowState(ButtonFor(e.RegionKind), "PointerOver");
        _pointerSource.PointerPressed += (_, e) =>
        {
            if (ButtonFor(e.RegionKind) is { } button)
            {
                _pressed = e.RegionKind;
                ShowState(button, "Pressed");
            }
        };
        _pointerSource.PointerMoved += (_, e) =>
        {
            if (!e.IsPointInRegion)
            {
                CancelPress();
            }
        };
        _pointerSource.PointerReleased += (_, e) =>
        {
            _pressed = null;
            _pressCancelled = false;
            ShowState(ButtonFor(e.RegionKind), e.IsPointInRegion ? "PointerOver" : "Normal");
            UpdateRegions();
        };
        _pointerSource.PointerExited += (_, e) => ShowState(ButtonFor(e.RegionKind), "Normal");

        // The page is laid out once more after its window has closed, and by then the
        // pointer source is closed too: using it would crash the app on its way out.
        window.Closed += (_, _) => _pointerSource = null;

        // A quick flick goes from the button to the page with nothing reported in between.
        window.Content.AddHandler(PointerMovedEvent, new PointerEventHandler(OnPagePointerMoved), handledEventsToo: true);
    }

    /// <summary>
    /// Tells Windows where the buttons are, in physical pixels, whenever they move.
    /// </summary>
    private void UpdateRegions()
    {
        if (_pointerSource is null || XamlRoot is null || _pressCancelled)
        {
            return;
        }

        UpdateRegion(NonClientRegionKind.Minimize, MinimizeButton);
        UpdateRegion(NonClientRegionKind.Maximize, MaximizeButton);
        UpdateRegion(NonClientRegionKind.Close, CloseButton);
    }

    private void UpdateRegion(NonClientRegionKind kind, Button button)
    {
        var bounds = BoundsOf(button);
        var scale = XamlRoot.RasterizationScale;
        var region = new RectInt32(
            (int)Math.Round(bounds.X * scale),
            (int)Math.Round(bounds.Y * scale),
            (int)Math.Round(bounds.Width * scale),
            (int)Math.Round(bounds.Height * scale));

        if (!_regions.TryGetValue(kind, out var current) || current != region)
        {
            _regions[kind] = region;
            _pointerSource!.SetRegionRects(kind, [region]);
        }
    }

    private void OnPagePointerMoved(object sender, PointerRoutedEventArgs e)
    {
        // The page can also report a move while the pointer is still on the button.
        if (_pressed is { } kind && !BoundsOf(ButtonFor(kind)!).Contains(e.GetCurrentPoint(null).Position))
        {
            CancelPress();
        }
    }

    /// <summary>
    /// Pressing a button, then moving off it before letting go, must do nothing.
    /// Windows misses a release over the page, and would count it when the
    /// pointer next came back to the button (closing the window, for example).
    /// So the button stops being one until the release has been reported.
    /// </summary>
    private void CancelPress()
    {
        if (_pressed is { } kind)
        {
            ClearPointerStates();
            _pressCancelled = true;
            _pointerSource?.ClearRegionRects(kind);
            _regions.Remove(kind);
        }
    }

    // Where a button is in the window.
    private static Rect BoundsOf(Button button) =>
        button.TransformToVisual(null).TransformBounds(new Rect(0, 0, button.ActualWidth, button.ActualHeight));

    private Button? ButtonFor(NonClientRegionKind kind) => kind switch
    {
        NonClientRegionKind.Minimize => MinimizeButton,
        NonClientRegionKind.Maximize => MaximizeButton,
        NonClientRegionKind.Close => CloseButton,
        _ => null,
    };

    private void ShowState(Button? button, string state)
    {
        // While a button is held down, the others don't light up.
        if (button is null || (_pressed is { } kind && button != ButtonFor(kind)))
        {
            return;
        }

        // Close is red under the pointer.
        var prefix = button == CloseButton && state != "Normal" ? "Close" : "";
        VisualStateManager.GoToState(button, prefix + state, useTransitions: false);
    }

    private void ClearPointerStates()
    {
        _pressed = null;
        ShowState(MinimizeButton, "Normal");
        ShowState(MaximizeButton, "Normal");
        ShowState(CloseButton, "Normal");
    }

    private void UpdateMaximizeButton()
    {
        var maximized = _presenter?.State == OverlappedPresenterState.Maximized;
        MaximizeGlyph.Glyph = maximized ? RestoreGlyphText : MaximizeGlyphText;
        AutomationProperties.SetName(MaximizeButton, Strings.Get(maximized ? "Caption_Restore" : "Caption_Maximize"));
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => _presenter?.Minimize();

    private void OnMaximizeClick(object sender, RoutedEventArgs e)
    {
        if (_presenter?.State == OverlappedPresenterState.Maximized)
        {
            _presenter.Restore();
        }
        else
        {
            _presenter?.Maximize();
        }
    }

    // The same message Windows sends for its own close button. Window.Close would
    // skip AppWindow.Closing, where the window's place is saved.
    private void OnCloseClick(object sender, RoutedEventArgs e) =>
        PostMessageW(WinRT.Interop.WindowNative.GetWindowHandle(_window), WM_CLOSE, 0, 0);
}
