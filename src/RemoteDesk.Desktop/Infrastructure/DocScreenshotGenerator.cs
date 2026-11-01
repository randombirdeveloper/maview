using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Security.Consent;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Infrastructure;

internal static class DocScreenshotGenerator
{
    private static readonly PixelSize WindowSize = new(1260, 830);

    public static void Attach(MainWindow window, IClassicDesktopStyleApplicationLifetime desktop, IServiceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(desktop);
        ArgumentNullException.ThrowIfNull(provider);

        _ = Dispatcher.UIThread.InvokeAsync(async () =>
        {
            try
            {
                await ExecuteCaptureAsync(window, provider).ConfigureAwait(true);
            }
            finally
            {
                desktop.Shutdown(0);
            }
        });
    }

    private static async Task ExecuteCaptureAsync(MainWindow window, IServiceProvider provider)
    {
        var services = provider.GetRequiredService<DesktopAppServices>();
        var controller = provider.GetRequiredService<ActiveSessionController>();
        services.ConsentBridge.AttachHandler((p, _) => Task.FromResult(new ConsentDecision(true, p.RequestedAccess, DateTimeOffset.UtcNow)));
        await provider.GetRequiredService<SessionBootstrapSeeder>().InitializeAsync(CancellationToken.None);
        var outDir = Path.Combine(FindSolutionRoot(), "docs", "screenshots");
        Directory.CreateDirectory(outDir);
        if (window.Content is Grid root)
        {
            root.Background = ThemeBrushMap.Resolve(services.ThemeService.CurrentTheme, ThemeToken.Background);
            RenderTab(window, root, 0, Path.Combine(outDir, "workspace-preview.png"));
            await RenderLiveStageAsync(window, root, controller);
            RenderTab(window, root, 3, Path.Combine(outDir, "security-preview.png"));
            RenderTab(window, root, 2, Path.Combine(outDir, "history-preview.png"));
        }
    }

    private static void RenderTab(MainWindow window, Control root, int tabIndex, string outputPath)
    {
        window.SelectTab(tabIndex);
        SaveBitmap(root, WindowSize, outputPath);
    }

    private static async Task RenderLiveStageAsync(MainWindow window, Control root, ActiveSessionController controller)
    {
        var validCode = $"Mvw-{controller.CurrentPairingCode.Value}";
        await controller.StartOutgoingWithCodeAsync("739 104 825", validCode, CancellationToken.None);
        window.SelectTab(1);
        var target = Path.Combine(FindSolutionRoot(), "docs", "screenshots", "live-stage-preview.png");
        SaveBitmap(root, WindowSize, target);
        await controller.DisconnectActiveAsync(CancellationToken.None);
        await Task.Delay(200);
    }

    private static void SaveBitmap(Control visual, PixelSize size, string outputPath)
    {
        (visual.Width, visual.Height) = (size.Width, size.Height);
        visual.Measure(new Size(size.Width, size.Height));
        visual.Arrange(new Rect(0, 0, size.Width, size.Height));
        visual.UpdateLayout();
        using var rtb = new RenderTargetBitmap(size, new Vector(96, 96));
        rtb.Render(visual);
        using var fs = File.Create(outputPath);
        rtb.Save(fs);
    }

    private static string FindSolutionRoot()
    {
        var current = AppContext.BaseDirectory;
        while (!string.IsNullOrEmpty(current) && !File.Exists(Path.Combine(current, "RemoteDesk.sln")))
        {
            current = Path.GetDirectoryName(current) ?? string.Empty;
        }

        return current;
    }
}
