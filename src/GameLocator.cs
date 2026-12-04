using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace PetitPlanetFpsUnlocker
{
    /// <summary>
    /// Discovers local Petit Planet installations across Global (Cognosphere) and CN (miHoYo) HoYoPlay
    /// registry paths, running game processes, the tool directory, and common default paths.
    /// </summary>
    public static class GameLocator
    {
        public const string ExecutableName = "PetitPlanet.exe";
        public const string ProcessName = "PetitPlanet";
        private const string UnityDllName = "UnityPlayer.dll";
        private const string DataFolderName = "PetitPlanet_Data";
        private const int MaxRegistryDepth = 6;

        internal static readonly string[] HoYoPlayRegistryRoots = new string[]
        {
            @"SOFTWARE\Cognosphere\HYP",
            @"SOFTWARE\miHoYo\HYP"
        };

        private static readonly string[] DefaultCandidatePaths = new string[]
        {
            @"C:\Program Files\HoYoPlay\games\Petit Planet Game\PetitPlanet.exe",
            @"C:\HoYoPlay\games\Petit Planet Game\PetitPlanet.exe",
            @"D:\HoYoPlay\games\Petit Planet Game\PetitPlanet.exe",
            @"C:\Program Files\miHoYo Launcher\games\Petit Planet Game\PetitPlanet.exe"
        };

        public static bool IsValidGameExecutable(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            try
            {
                if (!File.Exists(path))
                    return false;

                string fileName = Path.GetFileName(path);
                if (!string.Equals(fileName, ExecutableName, StringComparison.OrdinalIgnoreCase))
                    return false;

                string dir = Path.GetDirectoryName(path);
                if (string.IsNullOrEmpty(dir))
                    return false;

                return File.Exists(Path.Combine(dir, UnityDllName)) &&
                       Directory.Exists(Path.Combine(dir, DataFolderName));
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static string FindBestInstallation()
        {
            List<string> installs = FindInstallations();
            return installs.Count > 0 ? installs[0] : string.Empty;
        }

        public static List<string> FindInstallations()
        {
            var results = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Same directory as this executable (portable usage)
            try
            {
                string localCandidate = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ExecutableName);
                TryAddCandidate(localCandidate, results, seen);
            }
            catch (Exception)
            {
                // Ignore
            }

            // 2. Currently running PetitPlanet.exe process
            uint runningPid;
            string runningPath;
            if (TryFindRunningGame(out runningPid, out runningPath))
            {
                TryAddCandidate(runningPath, results, seen);
            }

            // 3. HoYoPlay registry entries (both Global Cognosphere and CN miHoYo)
            List<string> regCandidates = DiscoverFromHoYoPlayRegistry();
            for (int i = 0; i < regCandidates.Count; i++)
            {
                TryAddCandidate(regCandidates[i], results, seen);
            }

            // 4. Common default install locations
            for (int i = 0; i < DefaultCandidatePaths.Length; i++)
            {
                TryAddCandidate(DefaultCandidatePaths[i], results, seen);
            }

            return results;
        }

        public static bool TryFindRunningGame(out uint pid, out string exePath)
        {
            pid = 0;
            exePath = string.Empty;

            Process[] processes = null;
            try
            {
                processes = Process.GetProcessesByName(ProcessName);
                for (int i = 0; i < processes.Length; i++)
                {
                    Process proc = processes[i];
                    if (proc == null)
                        continue;

                    uint candidatePid = (uint)proc.Id;
                    string path = TryGetProcessImagePath(candidatePid);
                    if (!string.IsNullOrEmpty(path))
                    {
                        string fileName = Path.GetFileName(path);
                        if (string.Equals(fileName, ExecutableName, StringComparison.OrdinalIgnoreCase))
                        {
                            pid = candidatePid;
                            exePath = path;
                            return true;
                        }
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                if (processes != null)
                {
                    for (int i = 0; i < processes.Length; i++)
                    {
                        if (processes[i] != null)
                            processes[i].Dispose();
                    }
                }
            }

            return false;
        }

        internal static string TryGetProcessImagePath(uint pid)
        {
            if (pid == 0)
                return string.Empty;

            IntPtr handle = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (handle == IntPtr.Zero)
                return string.Empty;

            try
            {
                var sb = new StringBuilder(1024);
                uint size = (uint)sb.Capacity;
                if (NativeMethods.QueryFullProcessImageNameW(handle, 0, sb, ref size) && size > 0)
                {
                    return sb.ToString(0, (int)size);
                }
            }
            catch (Exception)
            {
                return string.Empty;
            }
            finally
            {
                NativeMethods.CloseHandle(handle);
            }

            return string.Empty;
        }

        internal static List<string> DiscoverFromHoYoPlayRegistry()
        {
            var found = new List<string>();
            for (int i = 0; i < HoYoPlayRegistryRoots.Length; i++)
            {
                try
                {
                    using (RegistryKey root = Registry.CurrentUser.OpenSubKey(HoYoPlayRegistryRoots[i], false))
                    {
                        if (root != null)
                            ScanRegistryKeyRecursive(root, 0, found);
                    }
                }
                catch (Exception)
                {
                    // Registry root unavailable or inaccessible
                }
            }
            return found;
        }

        private static void ScanRegistryKeyRecursive(RegistryKey key, int depth, List<string> found)
        {
            if (key == null || depth > MaxRegistryDepth)
                return;

            try
            {
                object val = key.GetValue("GameInstallPath");
                string installDir = val as string;
                if (!string.IsNullOrWhiteSpace(installDir))
                {
                    found.Add(Path.Combine(installDir.Trim(), ExecutableName));
                }
            }
            catch (Exception)
            {
                // Ignore inaccessible value
            }

            if (depth == MaxRegistryDepth)
                return;

            string[] subNames;
            try
            {
                subNames = key.GetSubKeyNames();
            }
            catch (Exception)
            {
                return;
            }

            for (int i = 0; i < subNames.Length; i++)
            {
                try
                {
                    using (RegistryKey sub = key.OpenSubKey(subNames[i], false))
                    {
                        if (sub != null)
                            ScanRegistryKeyRecursive(sub, depth + 1, found);
                    }
                }
                catch (Exception)
                {
                    // Skip unreadable subkey
                }
            }
        }

        internal static IntPtr FindVisibleUnityWindow(uint pid)
        {
            if (pid == 0)
                return IntPtr.Zero;

            IntPtr found = IntPtr.Zero;
            var classBuf = new StringBuilder(64);
            NativeMethods.EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                if (!NativeMethods.IsWindowVisible(hwnd))
                    return true;

                uint winPid;
                NativeMethods.GetWindowThreadProcessId(hwnd, out winPid);
                if (winPid != pid)
                    return true;

                classBuf.Length = 0;
                int len = NativeMethods.GetClassNameW(hwnd, classBuf, classBuf.Capacity);
                if (len > 0 && string.Equals(classBuf.ToString(0, len), "UnityWndClass", StringComparison.Ordinal))
                {
                    found = hwnd;
                    return false;
                }

                return true;
            }, IntPtr.Zero);

            return found;
        }

        private static void TryAddCandidate(string path, List<string> results, HashSet<string> seen)
        {
            if (!IsValidGameExecutable(path))
                return;

            try
            {
                string full = Path.GetFullPath(path);
                if (seen.Add(full))
                    results.Add(full);
            }
            catch (Exception)
            {
                // Ignore malformed path
            }
        }
    }
}
