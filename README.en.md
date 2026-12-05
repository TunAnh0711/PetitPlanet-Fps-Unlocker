# Petit Planet FPS Unlocker

[Tiếng Việt](README.md) | **English** | [中文](README.zh.md)

Unlocks the frame rate of **Petit Planet (星布谷地)** on Windows — Global and CN builds. **100% external memory, no DLL injection**. UI styled after the game's own dialog.

> [!WARNING]
> Unofficial third-party tool, not affiliated with miHoYo / HoYoverse / Cognosphere. Any memory tool for an online game carries ToS risk — use at your own discretion.

| Main menu | FPS overlay |
| :---: | :---: |
| ![Main menu](docs/menu_main.png) | ![Overlay](docs/overlay_fps.png) |

## Features

| Feature | Details |
| :--- | :--- |
| **FPS unlock** | 30–360, adjustable while the game runs; quick presets 60/90/120/144/165/240 |
| **Unlimited** | Writes `-1` (Unity's own uncapped value) + disables VSync |
| **External VSync off** | Forces `QualitySettings.vSyncCount = 0`, saves per-level originals and restores them |
| **Real FPS overlay** | Measured via DXGI ETW (PresentMon-style) — transparent, draggable, click-through pin, DPI-aware |
| **Auto-Attach** | Launch via HoYoPlay as usual; the tool attaches by itself |
| **Power Save** | Alt-Tab drops FPS to a background level (5–60), restores on focus |
| **Global hotkeys** | Toggle/pin the overlay while the game holds focus (`F8/F9/F10/Ctrl+Shift+O/Alt+O`) |
| **Extras** | Desktop shortcut, VI/EN/中文 localization, auto-exit on game exit, display options |

## Safety

- **Authenticode first** for both `PetitPlanet.exe` and `UnityPlayer.dll`; only miHoYo / COGNOSPHERE / Unity signatures are accepted.
- Anything abnormal → **hard refusal**, no user prompt can override it.
- 3 byte patterns must each match uniquely; out-of-bounds memory stops all writes immediately.

## Install

- **Windows 10/11 64-bit**, Administrator rights, .NET Framework 4.8 (built in) — a single `.exe`.
- Grab `PetitPlanetFpsUnlocker_Unified.exe` + `.sha256` from **Releases**, verify the hash, then run:

```powershell
(Get-FileHash .\PetitPlanetFpsUnlocker_Unified.exe -Algorithm SHA256).Hash.ToLowerInvariant()
Get-Content .\PetitPlanetFpsUnlocker_Unified.exe.sha256
```

- Build it yourself: `powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1` — no Visual Studio needed. Offline tests: `.\scripts\test.ps1` (67/67).

## Usage

1. Run the tool → pick a language → it finds the game automatically (or press **Detect**).
2. Pick a target FPS; enable **Disable VSync** if needed.
3. Click **Launch & Unlock** — or let Auto-Attach catch the game started from HoYoPlay.
4. Enable the **FPS overlay**, drag it into place, then pin it.

## FAQ

- **Stuck at 60 FPS?** Enable Disable VSync and make sure the game is controlled by the tool.
- **Why Administrator?** The game runs elevated — the tool needs matching rights for memory access; ETW requires it too.
- **Antivirus flags it?** Heuristics on `WriteProcessMemory`. Source is in `src/` — build it yourself.
- **Pattern mismatch after a game update?** The tool refuses to write rather than guess — that's correct. Open an Issue with `diagnostics.log`.

Full config lives in `config.ini` next to the exe (falls back to `%LOCALAPPDATA%` if read-only); log at `%LOCALAPPDATA%\PetitPlanetFpsUnlocker\diagnostics.log`.

## Credits

By **TunAnh0711** — [MIT license](LICENSE).
