using System;
using System.Collections.Generic;
using System.Text;

namespace PetitPlanetFpsUnlocker
{
    /// <summary>
    /// Builds safe Unity display launch arguments (borderless window, fullscreen, monitor selection)
    /// and optionally resizes a windowed game window to a requested custom resolution after startup.
    /// </summary>
    public static class GameDisplayService
    {
        public const int MinResolution = 640;
        public const int MaxResolution = 7680;

        /// <summary>
        /// Composes extra Unity command-line flags based on user display preferences,
        /// appended cleanly to any custom user launch arguments.
        /// </summary>
        public static string ComposeLaunchArguments(AppConfig config)
        {
            if (config == null)
                return string.Empty;

            var parts = new List<string>();

            if (config.BorderlessWindow && !config.FullscreenMode)
            {
                parts.Add("-popupwindow");
            }

            if (config.FullscreenMode)
            {
                parts.Add("-screen-fullscreen 1");
            }
            else if (config.BorderlessWindow || config.UseCustomResolution)
            {
                parts.Add("-screen-fullscreen 0");
            }

            if (config.UseCustomResolution && !config.FullscreenMode &&
                config.CustomWidth >= MinResolution && config.CustomHeight >= MinResolution)
            {
                parts.Add(string.Format("-screen-width {0}", config.CustomWidth));
                parts.Add(string.Format("-screen-height {0}", config.CustomHeight));
            }

            if (config.MonitorIndex > 0)
            {
                parts.Add(string.Format("-monitor {0}", config.MonitorIndex));
            }

            if (!string.IsNullOrWhiteSpace(config.LaunchArgs))
            {
                parts.Add(config.LaunchArgs.Trim());
            }

            return string.Join(" ", parts.ToArray());
        }

        /// <summary>
        /// Resizes the game's visible UnityWndClass window client area to the requested width and height.
        /// </summary>
        public static bool TryResizeGameWindow(uint pid, int targetWidth, int targetHeight)
        {
            if (pid == 0 || targetWidth < MinResolution || targetHeight < MinResolution)
                return false;

            IntPtr hwnd = GameLocator.FindVisibleUnityWindow(pid);
            if (hwnd == IntPtr.Zero)
                return false;

            NativeMethods.RECT winRect;
            NativeMethods.RECT clientRect;
            if (!NativeMethods.GetWindowRect(hwnd, out winRect) || !NativeMethods.GetClientRect(hwnd, out clientRect))
                return false;

            int borderW = (winRect.Right - winRect.Left) - (clientRect.Right - clientRect.Left);
            int borderH = (winRect.Bottom - winRect.Top) - (clientRect.Bottom - clientRect.Top);
            if (borderW < 0) borderW = 0;
            if (borderH < 0) borderH = 0;

            int newW = targetWidth + borderW;
            int newH = targetHeight + borderH;

            return NativeMethods.SetWindowPos(
                hwnd,
                IntPtr.Zero,
                winRect.Left,
                winRect.Top,
                newW,
                newH,
                NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE);
        }

        public static uint PriorityIndexToWin32Class(int priorityIndex)
        {
            switch (priorityIndex)
            {
                case 0: return NativeMethods.REALTIME_PRIORITY_CLASS;
                case 1: return NativeMethods.HIGH_PRIORITY_CLASS;
                case 2: return NativeMethods.ABOVE_NORMAL_PRIORITY_CLASS;
                case 3: return NativeMethods.NORMAL_PRIORITY_CLASS;
                case 4: return NativeMethods.BELOW_NORMAL_PRIORITY_CLASS;
                default: return NativeMethods.IDLE_PRIORITY_CLASS;
            }
        }
    }
}
