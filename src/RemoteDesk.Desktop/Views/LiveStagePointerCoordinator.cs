using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Input;

namespace RemoteDesk.Desktop.Views;

internal sealed class LiveStagePointerCoordinator
{
    private readonly ActiveSessionController _controller;
    private readonly LiveFrameCanvasRenderer _canvasRenderer;
    private readonly Border _screenViewport;
    private readonly Image _screenImage;
    private readonly Func<Task> _onRenderFrame;
    private readonly Action<int, string> _onFeedback;
    private readonly Action _onToggleFullScreen;
    private readonly Func<bool> _isFullScreen;
    private (int Mode, bool Pressed, bool Dragging) _state;
    private (int X, int Y) _dragStart;
    private long _lastDragTick;

    public LiveStagePointerCoordinator(
        ActiveSessionController controller,
        LiveFrameCanvasRenderer canvasRenderer,
        Border screenViewport,
        Image screenImage,
        Func<Task> onRenderFrame,
        Action<int, string> onFeedback,
        Action onToggleFullScreen,
        Func<bool> isFullScreen)
    {
        _controller = controller;
        _canvasRenderer = canvasRenderer;
        _screenViewport = screenViewport;
        _screenImage = screenImage;
        _onRenderFrame = onRenderFrame;
        _onFeedback = onFeedback;
        _onToggleFullScreen = onToggleFullScreen;
        _isFullScreen = isFullScreen;
        WireEvents();
    }

    public (bool IsDragging, int StartX, int StartY, bool IsPressed) DragOverlayState =>
        (_state.Dragging && !_controller.IsWindowDragActive, _dragStart.X, _dragStart.Y, _state.Pressed);

    private void WireEvents()
    {
        _screenViewport.PointerPressed += OnPointerPressed;
        _screenViewport.PointerMoved += OnPointerMoved;
        _screenViewport.PointerReleased += OnPointerReleased;
        _screenViewport.PointerWheelChanged += OnWheelChanged;
        _screenViewport.KeyDown += OnKeyDown;
        _screenViewport.KeyUp += OnKeyUp;
        _screenViewport.TextInput += OnTextInput;
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _ = _screenViewport.Focus();
        e.Handled = true;
        e.Pointer.Capture(_screenViewport);
        var (pos, props) = (MapPointer(e), e.GetCurrentPoint(_screenImage).Properties);
        var kind = props.IsRightButtonPressed ? InputActionKind.RightButtonDown : (e.ClickCount >= 2 ? InputActionKind.LeftDoubleClick : InputActionKind.LeftButtonDown);
        (_state.Pressed, _state.Dragging, _dragStart, _state.Mode) = (true, false, pos, 3);
        DispatchAndRedraw(pos, kind, forceCapture: true);
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        var (pos, props) = (MapPointer(e), e.GetCurrentPoint(_screenImage).Properties);
        (_state.Pressed, _state.Dragging) = (props.IsLeftButtonPressed || props.IsRightButtonPressed, props.IsLeftButtonPressed);
        if (_state.Dragging) { _state.Mode = 4; }
        var shouldCapture = _state.Dragging && Environment.TickCount64 - _lastDragTick >= 20;
        if (shouldCapture) { _lastDragTick = Environment.TickCount64; }
        UpdateViewportCursor(_controller.LastRemoteCursor.ShapeKind);
        DispatchAndRedraw(pos, _state.Dragging ? InputActionKind.LeftButtonDrag : InputActionKind.PointerMove, shouldCapture);
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Pointer.Capture(null);
        e.Handled = true;
        var kind = e.InitialPressMouseButton == MouseButton.Right ? InputActionKind.RightButtonUp : InputActionKind.LeftButtonUp;
        (_state.Pressed, _state.Dragging, _state.Mode) = (false, false, 3);
        DispatchAndRedraw(MapPointer(e), kind, forceCapture: true);
    }

    private void OnWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        e.Handled = true;
        _ = _controller.TryInjectPointer(MapPointer(e), InputActionKind.MouseWheel, (int)(e.Delta.Y * 120));
        ScheduleFollowUp();
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11) { _onToggleFullScreen(); e.Handled = true; return; }
        if (e.Key == Key.Escape && _isFullScreen()) { _onToggleFullScreen(); e.Handled = true; return; }
        if (AvaloniaKeyMapper.ShouldDeferToTextInput(e.Key, e.KeyModifiers, e.KeySymbol)) { return; }
        var (vk, ctrl) = (AvaloniaKeyMapper.ToVirtualKey(e.Key), AvaloniaKeyMapper.IsCtrlShortcut(e.KeyModifiers));
        if (vk > 0) { _ = _controller.TryInjectKey(vk, isKeyDown: true, (0, e.KeyModifiers.HasFlag(KeyModifiers.Shift), ctrl)); }
        _state.Mode = 1;
        e.Handled = e.Key != Key.None;
        _onFeedback(1, e.Key.ToString());
        ScheduleFollowUp();
    }

    private void OnKeyUp(object? sender, KeyEventArgs e)
    {
        if (!AvaloniaKeyMapper.ShouldDeferToTextInput(e.Key, e.KeyModifiers, e.KeySymbol))
        {
            _ = _controller.TryInjectKey(AvaloniaKeyMapper.ToVirtualKey(e.Key), isKeyDown: false, (0, e.KeyModifiers.HasFlag(KeyModifiers.Shift), AvaloniaKeyMapper.IsCtrlShortcut(e.KeyModifiers)));
            e.Handled = true;
        }
    }

    private void OnTextInput(object? sender, TextInputEventArgs e)
    {
        var text = AvaloniaKeyMapper.FilterTextInput(e.Text);
        if (text.Length == 0) { return; }
        foreach (var ch in text) { _ = _controller.TryInjectKey(0, isKeyDown: true, (ch, false, false)); }
        _state.Mode = 1;
        e.Handled = true;
        _onFeedback(1, text);
        ScheduleFollowUp();
    }

    private void UpdateViewportCursor(CursorShapeKind shape)
    {
        var standard = shape switch
        {
            CursorShapeKind.IBeam => StandardCursorType.Ibeam,
            CursorShapeKind.Hand => StandardCursorType.Hand,
            CursorShapeKind.Wait => StandardCursorType.Wait,
            CursorShapeKind.Crosshair => StandardCursorType.Cross,
            CursorShapeKind.SizeAll => StandardCursorType.SizeAll,
            CursorShapeKind.SizeNorthSouth => StandardCursorType.SizeNorthSouth,
            CursorShapeKind.SizeWestEast => StandardCursorType.SizeWestEast,
            CursorShapeKind.SizeNorthEastSouthWest => StandardCursorType.TopRightCorner,
            CursorShapeKind.SizeNorthWestSouthEast => StandardCursorType.TopLeftCorner,
            CursorShapeKind.NotAllowed => StandardCursorType.No,
            _ => StandardCursorType.Arrow
        };
        _screenViewport.Cursor = new Cursor(standard);
    }

    private void DispatchAndRedraw((int X, int Y) pos, InputActionKind kind, bool forceCapture)
    {
        _ = _controller.TryInjectPointer(pos, kind);
        _canvasRenderer.RedrawOverlay(_controller.LastCursorPosition, DragOverlayState, _controller.LastRemoteCursor);
        if (kind != InputActionKind.PointerMove) { _onFeedback(_state.Mode, string.Empty); }
        _screenImage.InvalidateVisual();
        if (forceCapture) { ScheduleFollowUp(); }
    }

    private async void ScheduleFollowUp()
    {
        await Task.Delay(12).ConfigureAwait(true);
        await _onRenderFrame().ConfigureAwait(true);
        await Task.Delay(32).ConfigureAwait(true);
        await _onRenderFrame().ConfigureAwait(true);
    }

    private (int X, int Y) MapPointer(PointerEventArgs e)
    {
        var target = _screenImage.Bounds.Width > 1 && _screenImage.Bounds.Height > 1 ? (Visual)_screenImage : _screenViewport;
        var pt = e.GetPosition(target);
        return LiveSessionStagePanel.MapPointToCanvas((pt.X, pt.Y), (target.Bounds.Width, target.Bounds.Height), (_canvasRenderer.CurrentWidth, _canvasRenderer.CurrentHeight));
    }
}
