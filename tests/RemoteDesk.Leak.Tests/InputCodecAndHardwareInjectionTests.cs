using RemoteDesk.Input;
using Shouldly;
using Xunit;

namespace RemoteDesk.Leak.Tests;

public sealed class InputCodecAndHardwareInjectionTests
{
    [Fact]
    public void InputEventCodec_EncodeAndDecode_PreservesAllFields()
    {
        var original = new InputEvent(640, 360, 0x41)
        {
            ActionKind = InputActionKind.KeyDown,
            WheelDelta = 120,
            CharacterCode = 'A',
            IsShiftDown = true,
            IsControlDown = true,
            ViewportWidth = 1920,
            ViewportHeight = 1080
        };

        var bytes = InputEventCodec.Encode(original);
        bytes.Length.ShouldBe(30);

        var decoded = InputEventCodec.Decode(bytes);
        decoded.X.ShouldBe(640);
        decoded.Y.ShouldBe(360);
        decoded.KeyCode.ShouldBe(0x41);
        decoded.ActionKind.ShouldBe(InputActionKind.KeyDown);
        decoded.WheelDelta.ShouldBe(120);
        decoded.CharacterCode.ShouldBe('A');
        decoded.IsShiftDown.ShouldBeTrue();
        decoded.IsControlDown.ShouldBeTrue();
        decoded.ViewportWidth.ShouldBe(1920);
        decoded.ViewportHeight.ShouldBe(1080);
    }

    [Fact]
    public void InputEventCodec_Decode_ShortBuffer_ReturnsSafeDefault()
    {
        var shortBuffer = new byte[10];
        var decoded = InputEventCodec.Decode(shortBuffer);
        decoded.ShouldNotBeNull();
        decoded.X.ShouldBe(0);
        decoded.Y.ShouldBe(0);
        decoded.KeyCode.ShouldBe(0);
    }

    [Fact]
    public void SendInputHardwareDispatcher_WhenDisabled_DoesNotThrow()
    {
        var dispatcher = new SendInputHardwareDispatcher { IsEnabled = false };
        var ev = new InputEvent(100, 100, 0x41) { ActionKind = InputActionKind.KeyDown };
        dispatcher.DispatchIfActive(ev);
        dispatcher.IsEnabled.ShouldBeFalse();
    }

    [Fact]
    public void CursorStateCodec_EncodeAndDecode_PreservesAllFields()
    {
        var original = new RemoteCursorState(true, 1024, 768, 4, 10, CursorShapeKind.IBeam);
        var bytes = CursorStateCodec.Encode(original);
        bytes.Length.ShouldBe(CursorStateCodec.PayloadSize);

        var decoded = CursorStateCodec.Decode(bytes);
        decoded.IsVisible.ShouldBeTrue();
        decoded.ScreenX.ShouldBe(1024);
        decoded.ScreenY.ShouldBe(768);
        decoded.HotspotX.ShouldBe(4);
        decoded.HotspotY.ShouldBe(10);
        decoded.ShapeKind.ShouldBe(CursorShapeKind.IBeam);
    }

    [Fact]
    public void CursorStateCodec_Decode_ShortBuffer_ReturnsHidden()
    {
        var shortBuffer = new byte[8];
        var decoded = CursorStateCodec.Decode(shortBuffer);
        decoded.IsVisible.ShouldBeFalse();
        decoded.ScreenX.ShouldBe(-1);
        decoded.ScreenY.ShouldBe(-1);
    }

    [Fact]
    public void Win32CursorCapture_CaptureCurrentState_ReturnsValidState()
    {
        var capture = new Win32CursorCapture();
        var state = capture.CaptureCurrentState();
        Enum.IsDefined(state.ShapeKind).ShouldBeTrue();
    }

    [Fact]
    public void SendInputHardwareDispatcher_DispatchSpecialAction_WhenDisabled_DoesNotThrow()
    {
        var dispatcher = new SendInputHardwareDispatcher { IsEnabled = false };
        dispatcher.DispatchSpecialAction(SpecialKeyAction.CtrlAltDel);
        dispatcher.DispatchSpecialAction(SpecialKeyAction.WinD);
        dispatcher.DispatchSpecialAction(SpecialKeyAction.WinL);
        dispatcher.DispatchSpecialAction(SpecialKeyAction.AltTab);
        dispatcher.DispatchSpecialAction(SpecialKeyAction.CtrlShiftEsc);
        dispatcher.IsEnabled.ShouldBeFalse();
    }
}
