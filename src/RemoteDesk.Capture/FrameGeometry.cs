using System.Runtime.InteropServices;

namespace RemoteDesk.Capture;

[StructLayout(LayoutKind.Auto)]
public readonly record struct FrameGeometry(int Width, int Height)
{
    public const int BytesPerPixel = 4;
    public int Stride => Width * BytesPerPixel;
    public int ByteCount => Width * Height * BytesPerPixel;
    public double AspectRatio => Height > 0 ? (double)Width / Height : 16.0 / 9.0;

    public static FrameGeometry DefaultLive => new(DesktopScreenFrameSource.LiveWidth, DesktopScreenFrameSource.LiveHeight);

    public static FrameGeometry CreateProportional(int targetWidth, int screenWidth, int screenHeight)
    {
        if (screenWidth <= 0 || screenHeight <= 0 || targetWidth <= 0)
        {
            return DefaultLive;
        }

        var targetHeight = Math.Max(2, (int)Math.Round((double)targetWidth * screenHeight / screenWidth));
        targetHeight -= targetHeight % 2;
        return new FrameGeometry(targetWidth, targetHeight);
    }

    public static FrameGeometry Resolve(CaptureResolutionProfile profile, int screenWidth, int screenHeight) => profile switch
    {
        CaptureResolutionProfile.Native => new FrameGeometry(Math.Max(16, screenWidth), Math.Max(16, screenHeight)),
        CaptureResolutionProfile.High1080p => CreateProportional(1920, screenWidth, screenHeight),
        CaptureResolutionProfile.Balanced720p => CreateProportional(1280, screenWidth, screenHeight),
        _ => screenWidth <= 1920 ? new FrameGeometry(Math.Max(16, screenWidth), Math.Max(16, screenHeight)) : CreateProportional(1920, screenWidth, screenHeight)
    };
}
