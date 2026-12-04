using System;
using System.Collections.Generic;

namespace PetitPlanetFpsUnlocker
{
    /// <summary>
    /// Describes the Unity QualitySettings pointer RVA and struct layout extracted from UnityPlayer.dll.
    /// </summary>
    public sealed class VSyncLayout
    {
        public bool IsValid { get; internal set; }
        public uint QualitySettingsRva { get; internal set; }
        public uint CurrentLevelOffset { get; internal set; }
        public uint LevelsOffset { get; internal set; }
        public uint LevelStride { get; internal set; }
        public uint VSyncCountOffset { get; internal set; }

        public static readonly VSyncLayout Empty = new VSyncLayout { IsValid = false };
    }

    /// <summary>
    /// Externally reads and overrides Unity's QualitySettings.vSyncCount via ReadProcessMemory/WriteProcessMemory,
    /// saving each quality level's original value so it can be restored cleanly when VSync override is turned off.
    /// </summary>
    internal sealed class VSyncController
    {
        private const int MaxQualityLevels = 32;
        private const int MaxSaneVSyncCount = 4;
        private const long MinValidUserPointer = 0x10000L;

        // Pattern in Unity 2022.3.x UnityPlayer.dll (.text) that reads QualitySettings.vSyncCount:
        //  0: 48 8B 15 ?? ?? ?? ??   mov rdx, [rip + QualitySettings]
        //  7: 48 85 D2               test rdx, rdx
        // 10: 74 ??                  je ...
        // 12: 48 63 42 ??            movsxd rax, dword ptr [rdx + current_level]
        // 16: 48 69 C8 ?? ?? ?? ??   imul rcx, rax, level_stride
        // 23: 48 8B 42 ??            mov rax, qword ptr [rdx + levels]
        // 27: 8B ?? 01 ?? ?? ?? ??   mov reg, dword ptr [rcx + rax + vsync_count]
        internal static readonly int[] VSyncPattern = new int[]
        {
            0x48, 0x8B, 0x15, -1, -1, -1, -1,
            0x48, 0x85, 0xD2,
            0x74, -1,
            0x48, 0x63, 0x42, -1,
            0x48, 0x69, 0xC8, -1, -1, -1, -1,
            0x48, 0x8B, 0x42, -1,
            0x8B, -1, 0x01, -1, -1, -1, -1
        };

        private readonly Dictionary<int, int> _savedVSyncByLevel = new Dictionary<int, int>();

        public bool IsCurrentlyOverriding
        {
            get { return _savedVSyncByLevel.Count > 0; }
        }

        public void Reset()
        {
            _savedVSyncByLevel.Clear();
        }

        /// <summary>
        /// Scans UnityPlayer.dll's .text section on disk for the QualitySettings vSyncCount reader.
        /// QualitySettings* is a zero-initialized global pointer in .data's virtual range (BSS).
        /// </summary>
        public static bool TryExtractFromPe(
            byte[] data,
            uint textVa,
            uint textRaw,
            int scanLength,
            uint dataVa,
            uint dataVSize,
            uint parsedImageSize,
            out VSyncLayout layout)
        {
            layout = VSyncLayout.Empty;

            if (data == null || scanLength < VSyncPattern.Length || textRaw > (uint)data.Length)
                return false;

            int matchCount;
            int matchIdx = FpsUnlockerEngine.FindUniquePattern(data, (int)textRaw, scanLength, VSyncPattern, out matchCount);
            if (matchCount != 1 || matchIdx < 0)
                return false;

            if ((long)matchIdx + VSyncPattern.Length > (long)textRaw + (long)scanLength)
                return false;

            // Instruction 0: 48 8B 15 [disp32] (7 bytes)
            ulong matchRvaU = (ulong)textVa + (ulong)((long)matchIdx - (long)textRaw);
            int disp = BitConverter.ToInt32(data, matchIdx + 3);
            long candidateRvaSigned = (long)matchRvaU + 7L + (long)disp;
            if (candidateRvaSigned <= 0 || candidateRvaSigned > (long)parsedImageSize - 8L)
                return false;

            uint candidateRva = (uint)candidateRvaSigned;

            // QualitySettings* must reside in .data virtual range (including BSS)
            if (candidateRva < dataVa || (ulong)(candidateRva - dataVa) + 8UL > dataVSize)
                return false;

            uint currentLevelOffset = data[matchIdx + 15];
            uint levelsOffset = data[matchIdx + 26];
            uint levelStride = BitConverter.ToUInt32(data, matchIdx + 19);
            uint vsyncCountOffset = BitConverter.ToUInt32(data, matchIdx + 30);

            if (currentLevelOffset == 0 || levelsOffset == 0 ||
                levelStride < 8 || levelStride > 0x4000 ||
                (ulong)vsyncCountOffset + 4UL > levelStride)
            {
                return false;
            }

            layout = new VSyncLayout
            {
                IsValid = true,
                QualitySettingsRva = candidateRva,
                CurrentLevelOffset = currentLevelOffset,
                LevelsOffset = levelsOffset,
                LevelStride = levelStride,
                VSyncCountOffset = vsyncCountOffset
            };
            return true;
        }

        /// <summary>
        /// Walks QualitySettings* -> levels[currentLevel].vSyncCount in the target process and applies
        /// or restores the VSync override. Returns true if the slot was resolved and checked/updated.
        /// </summary>
        public bool Apply(
            IProcessBackend backend,
            IntPtr processHandle,
            IntPtr unityBase,
            uint unitySize,
            VSyncLayout layout,
            bool disableVSync)
        {
            if (backend == null || processHandle == IntPtr.Zero || layout == null || !layout.IsValid)
                return false;

            IntPtr vsyncAddr;
            int currentLevel;
            int currentCount;
            if (!TryResolveVSyncSlot(backend, processHandle, unityBase, unitySize, layout, out vsyncAddr, out currentLevel, out currentCount))
                return false;

            if (disableVSync)
            {
                if (currentCount != 0)
                {
                    _savedVSyncByLevel[currentLevel] = currentCount;
                    return WriteInt32(backend, processHandle, vsyncAddr, 0);
                }
                return true;
            }
            else
            {
                int saved;
                if (_savedVSyncByLevel.TryGetValue(currentLevel, out saved))
                {
                    _savedVSyncByLevel.Remove(currentLevel);
                    if (currentCount == 0 && saved > 0 && saved <= MaxSaneVSyncCount)
                    {
                        return WriteInt32(backend, processHandle, vsyncAddr, saved);
                    }
                }
                return true;
            }
        }

        public void RestoreActive(
            IProcessBackend backend,
            IntPtr processHandle,
            IntPtr unityBase,
            uint unitySize,
            VSyncLayout layout)
        {
            if (_savedVSyncByLevel.Count == 0)
                return;

            try
            {
                Apply(backend, processHandle, unityBase, unitySize, layout, false);
            }
            catch (Exception)
            {
                // Best-effort restore on stop/exit
            }
            finally
            {
                _savedVSyncByLevel.Clear();
            }
        }

        internal static bool TryResolveVSyncSlot(
            IProcessBackend backend,
            IntPtr processHandle,
            IntPtr unityBase,
            uint unitySize,
            VSyncLayout layout,
            out IntPtr vsyncAddr,
            out int currentLevel,
            out int currentCount)
        {
            vsyncAddr = IntPtr.Zero;
            currentLevel = -1;
            currentCount = -1;

            if (unityBase == IntPtr.Zero || unitySize < 8 || layout == null || !layout.IsValid)
                return false;

            if ((ulong)layout.QualitySettingsRva + 8UL > unitySize)
                return false;

            long ptrSlotAddr;
            try
            {
                ptrSlotAddr = checked(unityBase.ToInt64() + (long)layout.QualitySettingsRva);
                if (ptrSlotAddr <= 0)
                    return false;
            }
            catch (OverflowException)
            {
                return false;
            }

            long settingsPtr;
            if (!ReadInt64(backend, processHandle, new IntPtr(ptrSlotAddr), out settingsPtr) || settingsPtr < MinValidUserPointer)
                return false;

            long currentLevelAddr;
            long levelsPtrAddr;
            try
            {
                currentLevelAddr = checked(settingsPtr + (long)layout.CurrentLevelOffset);
                levelsPtrAddr = checked(settingsPtr + (long)layout.LevelsOffset);
            }
            catch (OverflowException)
            {
                return false;
            }

            int level;
            if (!ReadInt32(backend, processHandle, new IntPtr(currentLevelAddr), out level))
                return false;

            if (level < 0 || level >= MaxQualityLevels)
                return false;

            long levelsPtr;
            if (!ReadInt64(backend, processHandle, new IntPtr(levelsPtrAddr), out levelsPtr) || levelsPtr < MinValidUserPointer)
                return false;

            long resolvedVsyncAddr;
            try
            {
                resolvedVsyncAddr = checked(levelsPtr + (long)level * (long)layout.LevelStride + (long)layout.VSyncCountOffset);
                if (resolvedVsyncAddr < MinValidUserPointer)
                    return false;
            }
            catch (OverflowException)
            {
                return false;
            }

            int count;
            if (!ReadInt32(backend, processHandle, new IntPtr(resolvedVsyncAddr), out count))
                return false;

            if (count < 0 || count > MaxSaneVSyncCount)
                return false;

            vsyncAddr = new IntPtr(resolvedVsyncAddr);
            currentLevel = level;
            currentCount = count;
            return true;
        }

        private static bool ReadInt32(IProcessBackend backend, IntPtr handle, IntPtr addr, out int value)
        {
            value = 0;
            byte[] buf = new byte[4];
            int bytesRead;
            int err;
            if (!backend.ReadMemory(handle, addr, buf, 4, out bytesRead, out err) || bytesRead != 4)
                return false;

            value = BitConverter.ToInt32(buf, 0);
            return true;
        }

        private static bool ReadInt64(IProcessBackend backend, IntPtr handle, IntPtr addr, out long value)
        {
            value = 0;
            byte[] buf = new byte[8];
            int bytesRead;
            int err;
            if (!backend.ReadMemory(handle, addr, buf, 8, out bytesRead, out err) || bytesRead != 8)
                return false;

            value = BitConverter.ToInt64(buf, 0);
            return true;
        }

        private static bool WriteInt32(IProcessBackend backend, IntPtr handle, IntPtr addr, int value)
        {
            byte[] buf = BitConverter.GetBytes(value);
            int bytesWritten;
            int err;
            return backend.WriteMemory(handle, addr, buf, 4, out bytesWritten, out err) && bytesWritten == 4;
        }
    }
}
