using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace PetitPlanetFpsUnlocker
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = "PetitPlanetFpsUnlocker_SingleInstance_Mutex";

        /// <summary>True for `--shot` runs: log errors instead of showing modal dialogs that would block.</summary>
        private static bool _headless;
        private static int _shotFailures;

        [STAThread]
        private static void Main(string[] args)
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Self-render screenshot mode: `--shot <outputDir>` renders MainForm, SettingsForm, and FpsOverlayForm to PNGs.
            if (args != null && args.Length >= 2 && string.Equals(args[0], "--shot", StringComparison.OrdinalIgnoreCase))
            {
                _headless = true;
                RenderUiScreenshots(args[1]);

                // A failed render must fail the run, otherwise CI would publish missing screenshots.
                if (_shotFailures > 0)
                    Environment.ExitCode = 2;
                return;
            }

            bool createdNew;
            using (var mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(
                        L10n.T(
                            "Petit Planet FPS Unlocker đã đang chạy. Vui lòng kiểm tra biểu tượng ở khay hệ thống.",
                            "Petit Planet FPS Unlocker is already running. Check the system tray.",
                            "《星布谷地》帧率解锁工具已在运行中，请检查右下角系统托盘图标。"),
                        L10n.T("Thông báo", "Notice", "提示"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                DiagLogger.LogInfo("App", "Application started.");

                // First launch: ask for the UI language before the main menu appears.
                if (!IsLanguageChosen())
                {
                    using (var picker = new LanguageForm())
                    {
                        if (picker.ShowDialog() != DialogResult.OK)
                        {
                            DiagLogger.LogInfo("App", "Language selection cancelled; exiting.");
                            return;
                        }
                    }
                }

                Application.Run(new MainForm());
                CozyTheme.CleanupTempFonts();
            }
        }

        /// <summary>Reads config.ini only to decide whether the first-run language gate is needed.</summary>
        private static bool IsLanguageChosen()
        {
            try
            {
                string loadWarning;
                AppConfig cfg = AppConfig.Load(out loadWarning);
                return cfg.LanguageChosen;
            }
            catch (Exception ex)
            {
                DiagLogger.LogException("App", "IsLanguageChosen", ex);
                return true; // Never block startup on a config read failure.
            }
        }

        private static void RenderUiScreenshots(string outputDir)
        {
            Directory.CreateDirectory(outputDir);
            L10n.CurrentLanguage = L10n.LangVi;

            string detected = GameLocator.FindBestInstallation();
            string samplePath = string.IsNullOrEmpty(detected)
                ? @"C:\Program Files\HoYoPlay\games\Petit Planet Game\PetitPlanet.exe"
                : detected;

            // 1. Main cozy Bento dashboard (Vietnamese)
            CaptureForm("menu_main", outputDir, delegate
            {
                using (var main = new MainForm())
                {
                    main.SuppressRuntimeTimersForScreenshot = true;
                    main.StartPosition = FormStartPosition.Manual;
                    main.Location = new Point(-32000, -32000);
                    main.ShowInTaskbar = false;
                    main.Show();
                    main.ConfigurePreviewStateForScreenshot(samplePath, L10n.LangVi);
                    Application.DoEvents();
                    main.Refresh();
                    SaveFormImage(main, Path.Combine(outputDir, "menu_main.png"));
                    main.Hide();
                }
            });

            // 2. Settings cozy Bento dialog
            var sampleCfg = new AppConfig
            {
                AutoAttach = true,
                BackgroundFps = 10,
                ShowFpsOverlay = true,
                OverlayCorner = 0,
                ProcessPriority = 3,
                BorderlessWindow = true,
                FullscreenMode = false,
                MonitorIndex = 0,
                UseCustomResolution = false,
                CustomWidth = 1920,
                CustomHeight = 1080,
                MinimizeOnLaunch = true,
                MinimizeToTrayOnClose = true,
                Language = L10n.LangVi
            };
            CaptureForm("menu_settings", outputDir, delegate
            {
                using (var settings = new SettingsForm(sampleCfg))
                {
                    settings.StartPosition = FormStartPosition.Manual;
                    settings.Location = new Point(-32000, -32000);
                    settings.ShowInTaskbar = false;
                    settings.Show();
                    Application.DoEvents();
                    settings.Refresh();
                    SaveFormImage(settings, Path.Combine(outputDir, "menu_settings.png"));
                    settings.Hide();
                }
            });

            // 3. Language picker (first-run gate) preview
            CaptureForm("menu_language", outputDir, delegate
            {
                using (var lang = new LanguageForm())
                {
                    lang.StartPosition = FormStartPosition.Manual;
                    lang.Location = new Point(-32000, -32000);
                    lang.ShowInTaskbar = false;
                    lang.Show();
                    Application.DoEvents();
                    lang.Refresh();
                    SaveFormImage(lang, Path.Combine(outputDir, "menu_language.png"));
                    lang.Hide();
                }
            });

            // 4. Background-free FPS HUD (transparent PNG: real FPS + target only)
            CaptureForm("overlay_fps", outputDir, delegate
            {
                using (var overlay = new FpsOverlayForm())
                {
                    var sampleMetrics = new FpsMetrics
                    {
                        CurrentFps = 143.8,
                        FrameTimeMs = 6.95,
                        OnePercentLowFps = 132.0,
                        HasRecentFrames = true,
                        IsEtwActive = true
                    };
                    overlay.UpdateDisplay(sampleMetrics, 144, false);
                    using (Bitmap hud = overlay.RenderHudBitmap())
                    {
                        hud.Save(Path.Combine(outputDir, "overlay_fps.png"), ImageFormat.Png);
                    }
                }
            });
        }

        /// <summary>
        /// Renders one shot; a failure is logged with its control name instead of aborting the whole
        /// batch (and instead of popping a modal dialog that would hang a non-interactive run).
        /// </summary>
        private static void CaptureForm(string name, string outputDir, Action render)
        {
            try
            {
                render();
                DiagLogger.LogInfo("Shot", "Rendered " + name + ".png");
            }
            catch (Exception ex)
            {
                _shotFailures++;
                DiagLogger.LogException("Shot", "Render " + name, ex);
            }
        }

        private static void SaveFormImage(Form form, string path)
        {
            using (var bmp = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            DiagLogger.LogException("App", "UI ThreadException", e.Exception);
            if (_headless)
                return;

            string msg = e.Exception != null ? e.Exception.Message : "Unknown error";
            MessageBox.Show(
                L10n.T("Lỗi không mong đợi: ", "Unexpected error: ", "程序发生未预期异常：") + msg,
                L10n.T("Lỗi", "Error", "错误"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception;
            DiagLogger.LogException("App", "AppDomain UnhandledException", ex);
            if (_headless)
            {
                Environment.ExitCode = 2;
                return;
            }

            string msg = ex != null ? ex.Message : "Unknown error";
            MessageBox.Show(
                L10n.T("Lỗi nghiêm trọng, chương trình sẽ thoát: ", "Fatal error: ", "程序遇到严重错误即将退出：") + msg,
                L10n.T("Lỗi", "Error", "错误"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
