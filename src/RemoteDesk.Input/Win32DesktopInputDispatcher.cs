namespace RemoteDesk.Input;

internal sealed class Win32DesktopInputDispatcher
{
    private readonly HashSet<IntPtr> _excludedWindows = [];
    private IntPtr _primaryExcludedHwnd;
    private IntPtr _dragWindow;
    private IntPtr _activeControl;
    private IntPtr _focusedControl;
    private int _activeNonClientHit;
    private bool _isShiftDown;
    private bool _isCtrlDown;
    private (int X, int Y) _dragStartScreen;
    private (int Left, int Top) _dragWindowOrigin;

    public bool IsWindowDragActive => _dragWindow != IntPtr.Zero;
    public IntPtr PrimaryExcludedWindow => _primaryExcludedHwnd;
    public IntPtr ActiveControl => _activeControl;

    public void AttachExcludedWindow(IntPtr windowHandle)
    {
        if (windowHandle == IntPtr.Zero)
        {
            _excludedWindows.Clear();
            _primaryExcludedHwnd = IntPtr.Zero;
            ResetDragState();
            return;
        }

        _ = _excludedWindows.Add(windowHandle);
        if (_primaryExcludedHwnd == IntPtr.Zero)
        {
            _primaryExcludedHwnd = windowHandle;
        }
    }

    public void ResetDragState()
    {
        _dragWindow = IntPtr.Zero;
        _activeControl = IntPtr.Zero;
        _focusedControl = IntPtr.Zero;
        _activeNonClientHit = 0;
        _isShiftDown = false;
        _isCtrlDown = false;
    }

    public void SelectActiveControl(IntPtr rootHwnd, IntPtr controlHwnd, bool forceActivate = false)
    {
        _activeControl = controlHwnd;
        if (controlHwnd != IntPtr.Zero && (forceActivate || _focusedControl != controlHwnd))
        {
            Win32InputNative.ActivateTargetControl(rootHwnd, controlHwnd);
            _focusedControl = controlHwnd;
        }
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
            _primaryExcludedHwnd == IntPtr.Zero ||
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
        var rootHwnd = Win32InputNative.FindTopWindowBehind(_primaryExcludedHwnd, screenPt);
        var target = Win32InputNative.ResolveChildControl(rootHwnd, screenPt);
        switch (inputEvent.ActionKind)
        {
            case InputActionKind.PointerMove:
                Win32InputNative.PostClientMouseMessage(target, screenPt, (Win32InputNative.WmMouseMove, IntPtr.Zero));
                break;
            case InputActionKind.LeftDoubleClick:
                HandleDoubleClick(rootHwnd, target, screenPt);
                break;
            case InputActionKind.RightButtonDown:
                Win32InputNative.PromoteWindowBehindExcluded(rootHwnd, _primaryExcludedHwnd);
                SelectActiveControl(rootHwnd, target, forceActivate: true);
                Win32InputNative.PostClientMouseMessage(target, screenPt, (Win32InputNative.WmRButtonDown, Win32InputNative.MkRButton));
                break;
            case InputActionKind.RightButtonUp:
                Win32InputNative.PostClientMouseMessage(target != IntPtr.Zero ? target : _activeControl, screenPt, (Win32InputNative.WmRButtonUp, IntPtr.Zero));
                break;
            default:
                DispatchWheelOrKey(inputEvent, screenPt, (rootHwnd, target));
                break;
        }
    }

    private void DispatchWheelOrKey(InputEvent inputEvent, (int X, int Y) screenPt, (IntPtr Root, IntPtr Target) resolved)
    {
        if (inputEvent.ActionKind == InputActionKind.MouseWheel)
        {
            var wheelTarget = resolved.Target != IntPtr.Zero ? resolved.Target : _activeControl;
            Win32InputNative.PostWheelMessage(wheelTarget, screenPt, inputEvent.WheelDelta);
            return;
        }

        if (inputEvent.ActionKind is InputActionKind.KeyDown or InputActionKind.KeyUp)
        {
            DispatchKeyboardToActive(inputEvent, resolved);
        }
    }

    private void DispatchKeyboardToActive(InputEvent inputEvent, (IntPtr Root, IntPtr Target) resolved)
    {
        var isKeyDown = inputEvent.ActionKind == InputActionKind.KeyDown;
        if (inputEvent.KeyCode == 0x10) { _isShiftDown = isKeyDown; }
        if (inputEvent.KeyCode == 0x11) { _isCtrlDown = isKeyDown; }
        if (inputEvent.KeyCode == 0x12 || inputEvent.CharacterCode > 0) { _isCtrlDown = false; }
        if (_activeControl == IntPtr.Zero && resolved.Target != IntPtr.Zero)
        {
            SelectActiveControl(resolved.Root, resolved.Target);
        }

        var modifiers = (inputEvent.IsShiftDown || _isShiftDown, inputEvent.IsControlDown || _isCtrlDown);
        Win32InputNative.DispatchKeyboardEvent(_activeControl, inputEvent, modifiers);
    }

    private void HandleLeftDown((int X, int Y) screenPt)
    {
        (_dragWindow, _activeNonClientHit) = (IntPtr.Zero, 0);
        var rootHwnd = Win32InputNative.FindTopWindowBehind(_primaryExcludedHwnd, screenPt);
        Win32InputNative.PromoteWindowBehindExcluded(rootHwnd, _primaryExcludedHwnd);
        var hitCode = Win32InputNative.HitTestWindow(rootHwnd, screenPt);
        if (Win32InputNative.TryDispatchWindowCommand(rootHwnd, hitCode) || TryBeginCaptionDrag(rootHwnd, hitCode, screenPt)) { return; }
        SelectActiveControl(rootHwnd, Win32InputNative.ResolveChildControl(rootHwnd, screenPt), forceActivate: true);
        if (TryDispatchNonClientLeftDown(rootHwnd, hitCode, screenPt)) { return; }
        Win32InputNative.PostClientMouseMessage(_activeControl, screenPt, (Win32InputNative.WmMouseMove, IntPtr.Zero));
        Win32InputNative.PostClientMouseMessage(_activeControl, screenPt, (Win32InputNative.WmLButtonDown, Win32InputNative.MkLButton));
    }

    private bool TryBeginCaptionDrag(IntPtr rootHwnd, int hitCode, (int X, int Y) screenPt)
    {
        if (hitCode != Win32InputNative.HtCaption) { return false; }
        Win32InputNative.ActivateTargetControl(rootHwnd, rootHwnd);
        _dragWindow = Win32InputNative.TryGetWindowOrigin(rootHwnd, out var origin) ? rootHwnd : IntPtr.Zero;
        (_dragStartScreen, _dragWindowOrigin) = (screenPt, origin);
        return true;
    }

    private bool TryDispatchNonClientLeftDown(IntPtr rootHwnd, int rootHit, (int X, int Y) screenPt)
    {
        var targetHit = Win32InputNative.HitTestWindow(_activeControl, screenPt);
        var (ncTarget, ncHit) = Win32InputNative.IsNonClientInteractiveHit(targetHit)
            ? (_activeControl, targetHit)
            : (Win32InputNative.IsNonClientInteractiveHit(rootHit) ? (rootHwnd, rootHit) : (IntPtr.Zero, 0));
        if (ncTarget == IntPtr.Zero) { _activeNonClientHit = 0; return false; }
        _activeControl = ncTarget;
        _activeNonClientHit = ncHit;
        Win32InputNative.PostNonClientMouseMessage(ncTarget, screenPt, (Win32InputNative.WmNcLButtonDown, ncHit));
        return true;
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
            : Win32InputNative.ResolveTargetControl(_primaryExcludedHwnd, screenPt);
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
            : Win32InputNative.ResolveTargetControl(_primaryExcludedHwnd, screenPt);
        if (_activeNonClientHit > 0)
        {
            Win32InputNative.PostNonClientMouseMessage(target, screenPt, (Win32InputNative.WmNcLButtonUp, _activeNonClientHit));
            _activeNonClientHit = 0;
        }

        Win32InputNative.PostClientMouseMessage(
            target,
            screenPt,
            (Win32InputNative.WmLButtonUp, IntPtr.Zero));
    }

    private void HandleDoubleClick(IntPtr rootHwnd, IntPtr target, (int X, int Y) screenPt)
    {
        Win32InputNative.PromoteWindowBehindExcluded(rootHwnd, _primaryExcludedHwnd);
        if (Win32InputNative.HitTestWindow(rootHwnd, screenPt) == Win32InputNative.HtCaption)
        {
            Win32InputNative.ToggleWindowMaximize(rootHwnd);
            return;
        }

        SelectActiveControl(rootHwnd, target);
        Win32InputNative.PostClientDoubleClick(target, screenPt);
    }
}
