using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PetitPlanetFpsUnlocker
{
    /// <summary>
    /// Petit Planet in-game dialog palette (dark wood shell, cream card, brown pills),
    /// embedded iCiel Pony display typography, and embedded asset cache (logo, mascot, stars, hero, icons).
    /// </summary>
    internal static class CozyTheme
    {
        // ---------------------------------------------------------------
        // Wood & cream palette, sampled from the in-game "Nhắc Nhở" dialog
        // ---------------------------------------------------------------
        public static readonly Color ShellBg = Color.FromArgb(59, 50, 44);           // #3B322C dark wood shell
        public static readonly Color ShellBgDeep = Color.FromArgb(47, 39, 33);       // #2F2721 deeper wood (edges)
        public static readonly Color RailBg = Color.FromArgb(52, 44, 39);            // #342C27 rail
        public static readonly Color CardWhite = Color.FromArgb(241, 235, 215);      // #F1EBD7 cream card
        public static readonly Color CardBorder = Color.FromArgb(217, 207, 178);     // #D9CFB2 cream border
        public static readonly Color FieldFill = Color.FromArgb(253, 250, 242);      // #FDFAF2 input field

        // Cream variants used as card fills / badges
        public static readonly Color PastelSage = Color.FromArgb(233, 226, 205);     // #E9E2CD
        public static readonly Color PastelHoney = Color.FromArgb(228, 217, 188);    // #E4D9BC
        public static readonly Color PastelSky = Color.FromArgb(234, 226, 203);      // #EAE2CB
        public static readonly Color PastelBlush = Color.FromArgb(224, 213, 186);    // #E0D5BA
        public static readonly Color PastelLavender = Color.FromArgb(230, 220, 194); // #E6DCC2
        public static readonly Color PastelCream = Color.FromArgb(233, 225, 200);    // #E9E1C8

        // Ink
        public static readonly Color InkPrimary = Color.FromArgb(74, 63, 55);        // #4A3F37 brown ink (on cream)
        public static readonly Color InkSecondary = Color.FromArgb(110, 97, 87);     // #6E6157 soft brown
        public static readonly Color InkMuted = Color.FromArgb(138, 125, 112);       // #8A7D70 muted
        public static readonly Color InkOnDark = Color.FromArgb(245, 239, 220);      // #F5EFDC cream ink (on wood)

        // Pills & accents
        public static readonly Color PillDark = Color.FromArgb(74, 63, 55);          // #4A3F37 reference button
        public static readonly Color PillDarkHover = Color.FromArgb(94, 81, 71);     // #5E5147
        public static readonly Color PillDarkPressed = Color.FromArgb(58, 49, 42);   // #3A312A

        public static readonly Color MeadowGreen = Color.FromArgb(110, 139, 78);     // #6E8B4E moss accent
        public static readonly Color MeadowGreenHover = Color.FromArgb(93, 122, 63);// #5D7A3F
        public static readonly Color MeadowGreenDark = Color.FromArgb(76, 99, 53);   // #4C6335 ink
        public static readonly Color SunnyGold = Color.FromArgb(192, 138, 62);       // #C08A3E amber
        public static readonly Color SunnyGoldDark = Color.FromArgb(138, 97, 39);    // #8A6127
        public static readonly Color CoralSoft = Color.FromArgb(180, 84, 74);        // #B4544A
        public static readonly Color ToggleOffTrack = Color.FromArgb(207, 197, 170);// #CFC5AA

        private static readonly object _initLock = new object();
        private static bool _initialized;

        private static PrivateFontCollection _displayCollection;
        private static PrivateFontCollection _chineseFontCollection;
        private static readonly List<IntPtr> _pinnedFontBuffers = new List<IntPtr>();
        private static readonly List<string> _tempFontFiles = new List<string>();

        private static FontFamily _displayFamily;
        private static FontFamily _chineseFamily;

        private static readonly Dictionary<string, Image> _imageCache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

        public static void EnsureInitialized()
        {
            if (_initialized)
                return;

            lock (_initLock)
            {
                if (_initialized)
                    return;

                _displayFamily = LoadEmbeddedFont("iCielPony.ttf", out _displayCollection);
                _chineseFamily = LoadExternalChineseFont(out _chineseFontCollection);

                _initialized = true;
            }
        }

        /// <summary>Large display type: window titles, hero numbers, dialog headings.</summary>
        public static Font CreateTitleFont(float sizePt)
        {
            return CreateDisplayFont(sizePt);
        }

        /// <summary>Emphasised label / button caption.</summary>
        public static Font CreateSemiBoldFont(float sizePt)
        {
            return CreateDisplayFont(sizePt);
        }

        /// <summary>Body copy, captions and status lines.</summary>
        public static Font CreateBodyFont(float sizePt)
        {
            return CreateDisplayFont(sizePt);
        }

        /// <summary>iCiel Pony regular (single weight family; never request faux bold).</summary>
        public static Font CreateDisplayFont(float sizePt)
        {
            EnsureInitialized();

            if (L10n.CurrentLanguage == L10n.LangZh)
            {
                if (_chineseFamily != null)
                    return new Font(_chineseFamily, sizePt, FontStyle.Regular, GraphicsUnit.Point);
                return new Font("Microsoft YaHei UI", sizePt, FontStyle.Bold, GraphicsUnit.Point);
            }

            if (_displayFamily != null)
                return new Font(_displayFamily, sizePt, FontStyle.Regular, GraphicsUnit.Point);

            // Last-resort fallback so the UI stays usable if the font resource is missing.
            return new Font("Segoe UI", sizePt, FontStyle.Bold, GraphicsUnit.Point);
        }

        public static Font CreateDisplayBoldFont(float sizePt)
        {
            return CreateDisplayFont(sizePt);
        }

        // -------------------------------------------------------------------
        // DPI helpers: the app is PerMonitorV2 aware, fonts are in points (so they grow with
        // DPI on their own) while every hard-coded pixel below must be scaled explicitly.
        // -------------------------------------------------------------------
        public static float DpiScale(Control control)
        {
            try
            {
                int dpi = control.DeviceDpi;
                return dpi > 0 ? dpi / 96f : 1f;
            }
            catch (Exception)
            {
                return 1f;
            }
        }

        public static int Scale(int value96, Control control)
        {
            return (int)Math.Round(value96 * DpiScale(control));
        }

        /// <summary>
        /// Applies (or re-applies after a resize / monitor change) the rounded window shape.
        /// Radius is expressed in 96-DPI pixels and scaled to the window's current DPI.
        /// </summary>
        public static void ApplyRoundedRegion(Form form, int radius96)
        {
            if (form == null || form.IsDisposed)
                return;

            try
            {
                int radius = Scale(radius96, form);
                using (GraphicsPath path = CreateRoundedRectPath(new Rectangle(0, 0, form.ClientSize.Width, form.ClientSize.Height), radius))
                    form.Region = new Region(path);
            }
            catch (Exception ex)
            {
                DiagLogger.LogException("Theme", "ApplyRoundedRegion", ex);
            }
        }

        /// <summary>
        /// Bold CJK face used for Chinese UI and for Chinese script that must match the weight of
        /// the Latin display font. Prefers the optional external HanWangMingBlack font, then
        /// Microsoft YaHei UI (ships with Windows 10/11), then the system UI font.
        /// </summary>
        public static Font CreateChineseFont(float sizePt, bool bold)
        {
            EnsureInitialized();

            try
            {
                if (_chineseFamily != null)
                    return new Font(_chineseFamily, sizePt, FontStyle.Regular, GraphicsUnit.Point);

                using (var probe = new FontFamily("Microsoft YaHei UI"))
                {
                    return new Font(probe, sizePt, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
                }
            }
            catch (Exception)
            {
                return new Font(SystemFonts.MessageBoxFont.FontFamily, sizePt, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
            }
        }

        public static Image GetAssetImage(string resourceName)
        {
            EnsureInitialized();
            lock (_initLock)
            {
                Image cached;
                if (_imageCache.TryGetValue(resourceName, out cached))
                    return cached;

                Image loaded = LoadEmbeddedImage(resourceName);
                _imageCache[resourceName] = loaded;
                return loaded;
            }
        }

        public static GraphicsPath CreateRoundedRectPath(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return path;

            int r = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2);
            if (r <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            int d = r * 2;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static GraphicsPath CreateRoundedRectPath(RectangleF bounds, float radius)
        {
            var path = new GraphicsPath();
            if (bounds.Width <= 0f || bounds.Height <= 0f)
                return path;

            float r = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2f);
            if (r <= 0.1f)
            {
                path.AddRectangle(bounds);
                return path;
            }

            float d = r * 2f;
            path.AddArc(bounds.X, bounds.Y, d, d, 180f, 90f);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270f, 90f);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0f, 90f);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        /// <summary>
        /// Loads an embedded OTF/TTF. GDI+ PrivateFontCollection is reliable with AddFontFile for
        /// CFF-flavoured OpenType, so AddMemoryFont is tried first and a temp-file install is the fallback.
        /// </summary>
        private static FontFamily LoadEmbeddedFont(string resourceName, out PrivateFontCollection collection)
        {
            collection = null;
            byte[] bytes = ReadEmbeddedBytes(resourceName);
            if (bytes == null || bytes.Length == 0)
                return null;

            // 1) In-memory install (no disk footprint)
            try
            {
                IntPtr memPtr = Marshal.AllocCoTaskMem(bytes.Length);
                Marshal.Copy(bytes, 0, memPtr, bytes.Length);
                _pinnedFontBuffers.Add(memPtr);

                var memCollection = new PrivateFontCollection();
                memCollection.AddMemoryFont(memPtr, bytes.Length);
                if (memCollection.Families != null && memCollection.Families.Length > 0)
                {
                    collection = memCollection;
                    return memCollection.Families[0];
                }
                memCollection.Dispose();
            }
            catch (Exception ex)
            {
                DiagLogger.LogException("Theme", "AddMemoryFont:" + resourceName, ex);
            }

            // 2) Temp-file install (handles CFF/OTF tables AddMemoryFont refuses)
            string tempPath = null;
            try
            {
                tempPath = Path.Combine(Path.GetTempPath(), "PetitPlanetFpsUnlocker_" + Guid.NewGuid().ToString("N") + Path.GetExtension(resourceName));
                File.WriteAllBytes(tempPath, bytes);

                var fileCollection = new PrivateFontCollection();
                fileCollection.AddFontFile(tempPath);
                if (fileCollection.Families != null && fileCollection.Families.Length > 0)
                {
                    _tempFontFiles.Add(tempPath);
                    collection = fileCollection;
                    return fileCollection.Families[0];
                }
                fileCollection.Dispose();
            }
            catch (Exception ex)
            {
                DiagLogger.LogException("Theme", "AddFontFile:" + resourceName, ex);
            }

            if (tempPath != null)
            {
                try { File.Delete(tempPath); } catch { }
            }

            return null;
        }

        private static byte[] ReadEmbeddedBytes(string resourceName)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream stream = asm.GetManifestResourceStream(resourceName))
                {
                    if (stream == null)
                        return null;

                    byte[] bytes = new byte[stream.Length];
                    int read = 0;
                    while (read < bytes.Length)
                    {
                        int n = stream.Read(bytes, read, bytes.Length - read);
                        if (n <= 0)
                            break;
                        read += n;
                    }
                    return bytes;
                }
            }
            catch (Exception ex)
            {
                DiagLogger.LogException("Theme", "ReadEmbeddedBytes:" + resourceName, ex);
                return null;
            }
        }

        private static FontFamily LoadExternalChineseFont(out PrivateFontCollection collection)
        {
            collection = null;
            string[] candidates = new string[]
            {
                Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fonts"), "HanWangMingBlack-Regular.ttf"),
                Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fonts"), "HanWangMingBlack Regular.ttf")
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                try
                {
                    if (File.Exists(candidates[i]))
                    {
                        collection = new PrivateFontCollection();
                        collection.AddFontFile(candidates[i]);
                        if (collection.Families != null && collection.Families.Length > 0)
                            return collection.Families[0];
                    }
                }
                catch (Exception)
                {
                    // Fallback gracefully
                }
            }
            return null;
        }

        private static Image LoadEmbeddedImage(string resourceName)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream stream = asm.GetManifestResourceStream(resourceName))
                {
                    if (stream == null)
                        return null;

                    using (Image raw = Image.FromStream(stream))
                    {
                        return new Bitmap(raw);
                    }
                }
            }
            catch (Exception ex)
            {
                DiagLogger.LogException("Theme", "LoadEmbeddedImage:" + resourceName, ex);
                return null;
            }
        }

        /// <summary>Removes temp font copies created by the AddFontFile fallback.</summary>
        internal static void CleanupTempFonts()
        {
            lock (_initLock)
            {
                for (int i = 0; i < _tempFontFiles.Count; i++)
                {
                    try { File.Delete(_tempFontFiles[i]); } catch { }
                }
                _tempFontFiles.Clear();
            }
        }
    }
}
