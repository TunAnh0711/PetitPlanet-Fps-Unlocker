using System;
using System.Globalization;

namespace PetitPlanetFpsUnlocker
{
    /// <summary>
    /// Lightweight UI localization supporting Vietnamese (vi), English (en), and Simplified Chinese (zh).
    /// </summary>
    public static class L10n
    {
        public const string LangVi = "vi";
        public const string LangEn = "en";
        public const string LangZh = "zh";

        private static string _currentLanguage = DetectDefaultLanguage();

        public static string CurrentLanguage
        {
            get { return _currentLanguage; }
            set { _currentLanguage = NormalizeLanguage(value); }
        }

        public static string DetectDefaultLanguage()
        {
            try
            {
                string iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                if (string.Equals(iso, LangVi, StringComparison.OrdinalIgnoreCase))
                    return LangVi;
                if (string.Equals(iso, LangZh, StringComparison.OrdinalIgnoreCase))
                    return LangZh;
            }
            catch (Exception)
            {
                // Fallback to English
            }
            return LangEn;
        }

        public static string NormalizeLanguage(string lang)
        {
            if (string.IsNullOrWhiteSpace(lang))
                return DetectDefaultLanguage();

            string trimmed = lang.Trim().ToLowerInvariant();
            if (trimmed == LangVi || trimmed.StartsWith("vi-", StringComparison.Ordinal))
                return LangVi;
            if (trimmed == LangZh || trimmed.StartsWith("zh-", StringComparison.Ordinal))
                return LangZh;
            if (trimmed == LangEn || trimmed.StartsWith("en-", StringComparison.Ordinal))
                return LangEn;

            return DetectDefaultLanguage();
        }

        public static string T(string vi, string en, string zh)
        {
            if (_currentLanguage == LangVi)
                return vi;
            if (_currentLanguage == LangZh)
                return zh;
            return en;
        }
    }
}
