using System;
using System.IO;
using System.Reflection;

namespace PetitPlanetFpsUnlocker
{
    /// <summary>
    /// Creates a Desktop shortcut to this tool that reuses PetitPlanet.exe's own icon,
    /// so the shortcut shows the exact official Petit Planet logo without shipping a copy of it.
    /// </summary>
    public static class ShortcutService
    {
        public const string ShortcutFileName = "Petit Planet FPS.lnk";

        public static string DesktopShortcutPath
        {
            get
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                if (string.IsNullOrEmpty(desktop))
                    desktop = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return Path.Combine(desktop, ShortcutFileName);
            }
        }

        public static bool ShortcutExists()
        {
            try
            {
                return File.Exists(DesktopShortcutPath);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Creates (or overwrites) the Desktop shortcut.
        /// </summary>
        /// <param name="gameExePath">PetitPlanet.exe used purely as the icon source; may be empty.</param>
        public static bool TryCreateDesktopShortcut(string gameExePath, out string createdPath, out string error)
        {
            createdPath = null;
            error = null;

            string targetExe = null;
            try
            {
                targetExe = Assembly.GetExecutingAssembly().Location;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }

            if (string.IsNullOrEmpty(targetExe) || !File.Exists(targetExe))
            {
                error = L10n.T(
                    "Không xác định được đường dẫn của chính chương trình.",
                    "Could not resolve this executable's own path.",
                    "无法确定程序自身路径。");
                return false;
            }

            string lnkPath;
            try
            {
                lnkPath = DesktopShortcutPath;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }

            object shell = null;
            object shortcut = null;

            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null)
                {
                    error = L10n.T(
                        "Windows Script Host không khả dụng trên máy này.",
                        "Windows Script Host is not available on this machine.",
                        "此计算机上没有可用的 Windows Script Host。");
                    return false;
                }

                shell = Activator.CreateInstance(shellType);
                shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    BindingFlags.InvokeMethod,
                    null,
                    shell,
                    new object[] { lnkPath });

                if (shortcut == null)
                {
                    error = L10n.T(
                        "Không tạo được đối tượng lối tắt.",
                        "Could not create the shortcut object.",
                        "无法创建快捷方式对象。");
                    return false;
                }

                Type shortcutType = shortcut.GetType();
                SetProperty(shortcutType, shortcut, "TargetPath", targetExe);
                SetProperty(shortcutType, shortcut, "WorkingDirectory", Path.GetDirectoryName(targetExe));
                SetProperty(shortcutType, shortcut, "Description", "Petit Planet FPS Unlocker");
                SetProperty(shortcutType, shortcut, "IconLocation", ResolveIconLocation(gameExePath, targetExe));
                SetProperty(shortcutType, shortcut, "WindowStyle", 1);

                shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);

                if (!File.Exists(lnkPath))
                {
                    error = L10n.T(
                        "Tệp lối tắt không được tạo.",
                        "The shortcut file was not created.",
                        "快捷方式文件未能创建。");
                    return false;
                }

                createdPath = lnkPath;
                DiagLogger.LogInfo("Shortcut", "Desktop shortcut created: " + lnkPath);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                DiagLogger.LogException("Shortcut", "TryCreateDesktopShortcut", ex);
                return false;
            }
            finally
            {
                ReleaseComObject(shortcut);
                ReleaseComObject(shell);
            }
        }

        /// <summary>
        /// Prefers the game's own executable as the icon source ("logo giống hệt PetitPlanet"),
        /// falling back to this tool's own icon when the game path is unknown.
        /// </summary>
        private static string ResolveIconLocation(string gameExePath, string ownExePath)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(gameExePath) && File.Exists(gameExePath))
                    return gameExePath + ",0";
            }
            catch (Exception)
            {
                // fall through to own icon
            }

            return ownExePath + ",0";
        }

        private static void SetProperty(Type type, object instance, string name, object value)
        {
            type.InvokeMember(name, BindingFlags.SetProperty, null, instance, new object[] { value });
        }

        private static void ReleaseComObject(object comObject)
        {
            if (comObject == null)
                return;

            try
            {
                if (System.Runtime.InteropServices.Marshal.IsComObject(comObject))
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(comObject);
            }
            catch (Exception)
            {
                // Best effort
            }
        }
    }
}
