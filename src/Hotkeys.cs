using System;
using System.Collections.Generic;

namespace PetitPlanetFpsUnlocker
{
    /// <summary>
    /// Global hotkey definitions for features used while the game is in the foreground
    /// (toggle overlay, toggle pin). A hotkey is packed as (modifiers &lt;&lt; 16) | virtualKey,
    /// 0 meaning "disabled". Only the values in <see cref="Supported"/> are accepted from config,
    /// so a corrupted config can never register an arbitrary system-wide key combination.
    /// </summary>
    public static class Hotkeys
    {
        public const int None = 0;

        public const uint ModAlt = 0x0001;
        public const uint ModControl = 0x0002;
        public const uint ModShift = 0x0004;
        public const uint ModNoRepeat = 0x4000;

        private const int VkF8 = 0x77;
        private const int VkF9 = 0x78;
        private const int VkF10 = 0x79;
        private const int VkO = 0x4F;

        public static readonly int F8 = Encode(0, VkF8);
        public static readonly int F9 = Encode(0, VkF9);
        public static readonly int F10 = Encode(0, VkF10);
        public static readonly int CtrlShiftO = Encode(ModControl | ModShift, VkO);
        public static readonly int AltO = Encode(ModAlt, VkO);

        /// <summary>Order defines the position in the Settings combo box.</summary>
        public static readonly int[] Supported = new int[]
        {
            None,
            F8,
            F9,
            F10,
            CtrlShiftO,
            AltO
        };

        public static int Encode(uint modifiers, int virtualKey)
        {
            return unchecked((int)(((modifiers & 0xFFFFu) << 16) | ((uint)virtualKey & 0xFFFFu)));
        }

        public static bool TryDecode(int code, out uint modifiers, out int virtualKey)
        {
            unchecked
            {
                modifiers = ((uint)code >> 16) & 0xFFFFu;
                virtualKey = (int)((uint)code & 0xFFFFu);
            }
            return code != None;
        }

        public static bool IsSupported(int code)
        {
            return Array.IndexOf(Supported, code) >= 0;
        }

        /// <summary>Returns the code unchanged when it is a known choice, otherwise the disabled value.</summary>
        public static int Normalize(int code)
        {
            return IsSupported(code) ? code : None;
        }

        /// <summary>
        /// True when both actions resolve to the same enabled key. Windows registers a hotkey
        /// once, so the second action would silently never fire; callers must reject this up front.
        /// </summary>
        public static bool IsConflict(int first, int second)
        {
            return first != None && first == second;
        }

        /// <summary>
        /// Language-neutral key caption such as "F9" or "Ctrl + Shift + O".
        /// Returns null for the disabled value so callers can supply a localised "Off".
        /// </summary>
        public static string Describe(int code)
        {
            uint mods;
            int vk;
            if (code == None || !TryDecode(code, out mods, out vk))
                return null;

            var parts = new List<string>();
            if ((mods & ModControl) != 0) parts.Add("Ctrl");
            if ((mods & ModShift) != 0) parts.Add("Shift");
            if ((mods & ModAlt) != 0) parts.Add("Alt");

            string key;
            if (vk >= 0x70 && vk <= 0x87)
                key = "F" + (vk - 0x6F).ToString(System.Globalization.CultureInfo.InvariantCulture);
            else if (vk >= 0x30 && vk <= 0x39)
                key = ((char)('0' + (vk - 0x30))).ToString();
            else if (vk >= 0x41 && vk <= 0x5A)
                key = ((char)('A' + (vk - 0x41))).ToString();
            else
                key = "0x" + vk.ToString("X", System.Globalization.CultureInfo.InvariantCulture);

            parts.Add(key);
            return string.Join(" + ", parts.ToArray());
        }
    }
}
