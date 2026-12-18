using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Themes.Fluent;
using Valyrian.Runtime.Modules;

namespace Valyrian.Packages.AvaloniaPkg
{
    [ValyrianModule("UI", Description = "Desktop windows with Avalonia")]
    public static class ValyrianUI
    {
        // Launch a basic desktop window with a title and size
        public static void CreateWindow(string title, int width, int height, Action<Panel>? onInit = null)
        {
            // Basic headless or desktop Avalonia initialization in C#
            AppBuilder.Configure<Application>()
                .UsePlatformDetect()
                .SetupWithoutStarting();

            var window = new Window
            {
                Title = title,
                Width = width,
                Height = height
            };

            if (onInit != null)
            {
                var panel = new StackPanel();
                onInit(panel);
                window.Content = panel;
            }

            // Run the window main loop
            var desktop = new Avalonia.Controls.ApplicationLifetimes.ClassicDesktopStyleApplicationLifetime
            {
                Args = Array.Empty<string>(),
                MainWindow = window
            };
            
            desktop.Start(Array.Empty<string>());
        }
    }
}