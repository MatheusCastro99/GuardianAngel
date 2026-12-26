using Microsoft.Maui.LifecycleEvents;
using Microsoft.Maui.Platform;
using Microsoft.UI.Windowing;
using Windows.Graphics;

namespace GuardianAngel.WinUI
{
    /// <summary>
    /// Opens the app window at 1200 x 800 device-independent units, capped to the screen's work area and centred in it,
    /// so the Add task form shows its Appointment option without scrolling (#230). Applied once, when the window is
    /// created, so a size the user picks afterwards is left alone. Windows only.
    /// </summary>
    public static class WinUIWindowSize
    {
        private const int OpeningWidth = 1200;
        private const int OpeningHeight = 800;

        public static void Register(MauiAppBuilder builder)
        {
            builder.ConfigureLifecycleEvents(events =>
                events.AddWindows(windows => windows.OnWindowCreated(SizeToScreen)));
        }

        private static void SizeToScreen(Microsoft.UI.Xaml.Window window)
        {
            DisplayArea display = DisplayArea.GetFromWindowId(window.AppWindow.Id, DisplayAreaFallback.Nearest);
            RectInt32 workArea = display.WorkArea;

            //AppWindow and the work area are in physical pixels
            float density = window.GetDisplayDensity();
            int width = Math.Min((int)Math.Round(OpeningWidth * density), workArea.Width);
            int height = Math.Min((int)Math.Round(OpeningHeight * density), workArea.Height);

            //The work area X and Y are desktop coordinates (negative on a screen left of or above the primary one), so no
            //display origin is added to them. Checked on two screens: the API reference calls them offsets within the display.
            window.AppWindow.MoveAndResize(new RectInt32(
                workArea.X + (workArea.Width - width) / 2,
                workArea.Y + (workArea.Height - height) / 2,
                width,
                height));
        }
    }
}
