namespace RemoteDesk.Input;

internal sealed class Win32DesktopInputDispatcher
{
    private IntPtr _excludedHwnd;
    private IntPtr _dragWindow;
    private IntPtr _activeControl;
    private (int X, int Y) _dragStartScreen;
    private (int Left, int Top) _dragWindowOrigin;

    public bool IsWindowDragActive => _dragWindow != IntPtr.Zero;

    public void AttachExcludedWindow(IntPtr windowHandle)
    {
        _excludedHwnd = windowHandle;
        if (windowHandle == IntPtr.Zero)
        {
            ResetDragState();
        }
    }

    public void ResetDragState()
    {
        _dragWindow = IntPtr.Zero;
        _activeControl = IntPtr.Zero;
    }

    public static (int X, int Y) MapToScreen(
        (int X, int Y) viewportPt,
        (int Width, int Height) viewportSize,
        (int Width, int Height) screenSize) =>
        MapToVirtualScreen(viewportPt, viewportSize, (0, 0, screenSize.Width, screenSize.Height));

    public static (int X, int Y) MapToVirtualScreen(
        (int X, int Y) viewportPt,
        (int Width, int Height) viewportSize,
        (int Left, int Top, int Width, int Height) screenBounds)
    {
        var vw = Math.Max(1, viewportSize.Width);
        var vh = Math.Max(1, viewportSize.Height);
        var sw = Math.Max(1, screenBounds.Width);
        var sh = Math.Max(1, screenBounds.Height);
        var relX = (int)Math.Clamp((long)viewportPt.X * sw / vw, 0, sw - 1);
        var relY = (int)Math.Clamp((long)viewportPt.Y * sh / vh, 0, sh - 1);
        return (screenBounds.Left + relX, screenBounds.Top + relY);
    }

    public void DispatchIfActive(InputEvent inputEvent)
    {
        if (!OperatingSystem.IsWindows() ||
            _excludedHwnd == IntPtr.Zero ||
            inputEvent.ActionKind == InputActionKind.KeyOrButton)
        {
            return;
        }

        var screenPt = MapToScreen(
            (inputEvent.X, inputEvent.Y),
            (inputEvent.ViewportWidth, inputEvent.ViewportHeight),
            Win32InputNative.GetScreenDimensions());
        DispatchAction(inputEvent, screenPt);
    }

    private void DispatchAction(InputEvent inputEvent, (int X, int Y) screenPt)
    {
        switch (inputEvent.ActionKind)
        {
            case InputActionKind.LeftButtonDown:
                HandleLeftDown(screenPt);
                break;
            case InputActionKind.LeftButtonDrag:
                HandleLeftDrag(screenPt);
                break;
            case InputActionKind.LeftButtonUp:
                HandleLeftUp(screenPt);
                break;
            default:
                DispatchSecondaryAction(inputEvent, screenPt);
                break;
        }
    }

    private void DispatchSecondaryAction(InputEvent inputEvent, (int X, int Y) screenPt)
    {
        var rootHwnd = Win32InputNative.FindTopWindowBehind(_excludedHwnd, screenPt);
        var target = Win32InputNative.ResolveChildControl(rootHwnd, screenPt);
        if (target != IntPtr.Zero)
        {
            _activeControl = target;
        }

        switch (inputEvent.ActionKind)
        {
            case InputActionKind.PointerMove:
                Win32InputNative.PostClientMouseMessage(target, screenPt, (Win32InputNative.WmMouseMove, IntPtr.Zero));
                break;
            case InputActionKind.LeftDoubleClick:
                HandleDoubleClick(rootHwnd, target, screenPt);
                break;
            case InputActionKind.RightButtonDown:
                Win32InputNative.PromoteWindowBehindExcluded(rootHwnd, _excludedHwnd);
                Win32InputNative.ActivateTargetControl(rootHwnd, target);
                Win32InputNative.PostClientMouseMessage(target, screenPt, (Win32InputNative.WmRButtonDown, Win32InputNative.MkRButton));
                break;
            case InputActionKind.RightButtonUp:
                Win32InputNative.PostClientMouseMessage(target, screenPt, (Win32InputNative.WmRButtonUp, IntPtr.Zero));
                break;
            default:
                DispatchWheelOrKey(inputEvent, screenPt, target);
                break;
        }
    }

    private void DispatchWheelOrKey(InputEvent inputEvent, (int X, int Y) screenPt, IntPtr target)
    {
        var keyTarget = _activeControl != IntPtr.Zero ? _activeControl : target;
        if (inputEvent.ActionKind == InputActionKind.MouseWheel)
        {
            Win32InputNative.PostWheelMessage(keyTarget, screenPt, inputEvent.WheelDelta);
            return;
        }

        var isKeyDown = inputEvent.ActionKind == InputActionKind.KeyDown;
        if (isKeyDown || inputEvent.ActionKind == InputActionKind.KeyUp)
        {
            Win32InputNative.PostKeyMessage(keyTarget, inputEvent.KeyCode, isKeyDown);
        }
    }

    private void HandleLeftDown((int X, int Y) screenPt)
    {
        var rootHwnd = Win32InputNative.FindTopWindowBehind(_excludedHwnd, screenPt);
        Win32InputNative.PromoteWindowBehindExcluded(rootHwnd, _excludedHwnd);
        var hitCode = Win32InputNative.HitTestWindow(rootHwnd, screenPt);
        if (Win32InputNative.TryDispatchWindowCommand(rootHwnd, hitCode))
        {
            _dragWindow = IntPtr.Zero;
            return;
        }

        if (hitCode == Win32InputNative.HtCaption &&
            Win32InputNative.TryGetWindowOrigin(rootHwnd, out var origin))
        {
            _dragWindow = rootHwnd;
            _dragStartScreen = screenPt;
            _dragWindowOrigin = origin;
            return;
        }

        _dragWindow = IntPtr.Zero;
        _activeControl = Win32InputNative.ResolveChildControl(rootHwnd, screenPt);
        Win32InputNative.ActivateTargetControl(rootHwnd, _activeControl);
        Win32InputNative.PostClientMouseMessage(_activeControl, screenPt, (Win32InputNative.WmMouseMove, IntPtr.Zero));
        Win32InputNative.PostClientMouseMessage(_activeControl, screenPt, (Win32InputNative.WmLButtonDown, Win32InputNative.MkLButton));
    }

    private void HandleLeftDrag((int X, int Y) screenPt)
    {
        if (_dragWindow != IntPtr.Zero)
        {
            var nextX = _dragWindowOrigin.Left + (screenPt.X - _dragStartScreen.X);
            var nextY = _dragWindowOrigin.Top + (screenPt.Y - _dragStartScreen.Y);
            Win32InputNative.MoveWindowAsync(_dragWindow, nextX, nextY);
            return;
        }

        var target = _activeControl != IntPtr.Zero
            ? _activeControl
            : Win32InputNative.ResolveTargetControl(_excludedHwnd, screenPt);
        Win32InputNative.PostClientMouseMessage(
            target,
            screenPt,
            (Win32InputNative.WmMouseMove, Win32InputNative.MkLButton));
    }

    private void HandleLeftUp((int X, int Y) screenPt)
    {
        if (_dragWindow != IntPtr.Zero)
        {
            _dragWindow = IntPtr.Zero;
            return;
        }

        var target = _activeControl != IntPtr.Zero
            ? _activeControl
            : Win32InputNative.ResolveTargetControl(_excludedHwnd, screenPt);
        Win32InputNative.PostClientMouseMessage(
            target,
            screenPt,
            (Win32InputNative.WmLButtonUp, IntPtr.Zero));
    }

    private static void HandleDoubleClick(IntPtr rootHwnd, IntPtr target, (int X, int Y) screenPt)
    {
        if (Win32InputNative.HitTestWindow(rootHwnd, screenPt) == Win32InputNative.HtCaption)
        {
            Win32InputNative.ToggleWindowMaximize(rootHwnd);
            return;
        }

        Win32InputNative.PostClientMouseMessage(
            target,
            screenPt,
            (Win32InputNative.WmLButtonDblClk, Win32InputNative.MkLButton));
        Win32InputNative.PostClientMouseMessage(
            target,
            screenPt,
            (Win32InputNative.WmLButtonUp, IntPtr.Zero));
    }
}
