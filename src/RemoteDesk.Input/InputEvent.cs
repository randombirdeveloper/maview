namespace RemoteDesk.Input;

public sealed record InputEvent(int X, int Y, int KeyCode)
{
    public InputActionKind ActionKind { get; init; } = InputActionKind.KeyOrButton;

    public int WheelDelta { get; init; }

    public int CharacterCode { get; init; }

    public bool IsShiftDown { get; init; }

    public bool IsControlDown { get; init; }

    public int ViewportWidth { get; init; } = 1280;

    public int ViewportHeight { get; init; } = 720;
}
