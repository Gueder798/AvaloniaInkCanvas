using Avalonia;
using Avalonia.Headless;

namespace Gueder798.AvaloniaInkCanvas.Tests;

public static class HeadlessTestApp
{
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<Application>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions
            {
                UseHeadlessDrawing = false,
            });
    }
}
