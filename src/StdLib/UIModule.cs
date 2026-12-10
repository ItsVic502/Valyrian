using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System;

namespace Valyrian.StdLib;

public static class UIModule
{
    public static void startWindow(string title, int width, int height)
    {
        ValyrianApp.WindowTitle = title;
        ValyrianApp.WindowWidth = width;
        ValyrianApp.WindowHeight = height;

        AppBuilder.Configure<ValyrianApp>()
            .UsePlatformDetect()
            .LogToTrace()
            .StartWithClassicDesktopLifetime(Array.Empty<string>());
    }
}

public class ValyrianApp : Application
{
    internal static string WindowTitle { get; set; } = "Valyrian UI Window";
    internal static int WindowWidth { get; set; } = 500;
    internal static int WindowHeight { get; set; } = 350;

    public override void Initialize()
    {
        // Initialize the Avalonia application.
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new Window
            {
                Title = WindowTitle,
                Width = WindowWidth,
                Height = WindowHeight,
                Content = new TextBlock
                {
                    Text = "Hello from Valyrian UI powered by Avalonia!",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    FontSize = 18
                }
            };
            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }
}