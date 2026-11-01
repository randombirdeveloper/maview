using RemoteDesk.Capture;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Desktop.Views;
using RemoteDesk.Domain;
using RemoteDesk.Input;
using Shouldly;
using Xunit;

namespace RemoteDesk.Leak.Tests;

public sealed class FrameGeometryAndResolutionTests
{
    [Fact]
    public void FrameGeometry_Resolve_Native_PreservesPhysicalDimensions()
    {
        var geom = FrameGeometry.Resolve(CaptureResolutionProfile.Native, 2560, 1440);
        geom.Width.ShouldBe(2560);
        geom.Height.ShouldBe(1440);
        geom.AspectRatio.ShouldBe(2560.0 / 1440.0, 0.001);
        geom.ByteCount.ShouldBe(2560 * 1440 * 4);
    }

    [Fact]
    public void FrameGeometry_Resolve_High1080p_Preserves16By9AspectRatio()
    {
        var geom = FrameGeometry.Resolve(CaptureResolutionProfile.High1080p, 2560, 1440);
        geom.Width.ShouldBe(1920);
        geom.Height.ShouldBe(1080);
    }

    [Fact]
    public void FrameGeometry_Resolve_Balanced720p_Preserves16By9AspectRatio()
    {
        var geom = FrameGeometry.Resolve(CaptureResolutionProfile.Balanced720p, 1920, 1080);
        geom.Width.ShouldBe(1280);
        geom.Height.ShouldBe(720);
    }

    [Fact]
    public void FrameGeometry_CreateProportional_WithUltrawide_MaintainsEvenDimensions()
    {
        var geom = FrameGeometry.CreateProportional(1920, 3440, 1440);
        geom.Width.ShouldBe(1920);
        geom.Height.ShouldBe(804);
        (geom.Height % 2).ShouldBe(0);
    }

    [Fact]
    public void ScreenCaptureSurface_Dispose_CanBeCalledSafely()
    {
        using var surface = new ScreenCaptureSurface();
        surface.Width.ShouldBe(0);
        surface.Height.ShouldBe(0);
    }

    [Fact]
    public async Task DesktopScreenFrameSource_CaptureLiveFrameAsync_WithCustomGeometry_RentsMatchingBuffer()
    {
        var pool = new FramePool();
        var fallback = new SimulatedDesktopFrameSource(pool);
        using var source = new DesktopScreenFrameSource(pool, fallback);
        var targetGeom = new FrameGeometry(1600, 900);
        using var lease = await source.CaptureLiveFrameAsync(SessionId.CreateNew(), targetGeom, TestContext.Current.CancellationToken);

        lease.Memory.Length.ShouldBe(targetGeom.ByteCount);
        pool.ActiveBufferCount.ShouldBe(1);
    }

    [Fact]
    public void LiveSessionStagePanel_MapPointToCanvas_WithCustomDimensions_MapsAccurately()
    {
        var canvasSize = (1920, 1080);
        var bounds = (960.0, 540.0);
        var pt = LiveSessionStagePanel.MapPointToCanvas((480, 270), bounds, canvasSize);

        pt.X.ShouldBe(960);
        pt.Y.ShouldBe(540);
    }

    [Fact]
    public void LiveFrameCanvasRenderer_UpdateFrame_WithCustomGeometry_AdaptsBitmapAndOverlay()
    {
        Avalonia.Skia.SkiaPlatform.Initialize();
        var renderer = new LiveFrameCanvasRenderer();
        var geom = new FrameGeometry(1920, 1080);
        var buffer = new byte[geom.ByteCount];
        var remoteCursor = new RemoteCursorState(true, 500, 500, 4, 10, CursorShapeKind.IBeam);

        renderer.UpdateFrame(buffer, geom, (500, 500), (false, 0, 0, false), remoteCursor);
        renderer.CurrentWidth.ShouldBe(1920);
        renderer.CurrentHeight.ShouldBe(1080);
        renderer.Bitmap.PixelSize.Width.ShouldBe(1920);
        renderer.Bitmap.PixelSize.Height.ShouldBe(1080);
    }
}
