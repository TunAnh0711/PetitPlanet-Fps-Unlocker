# Petit Planet FPS Unlocker

[Tiếng Việt](README.md) | **English** | [中文](README.zh.md)

A frame-rate unlocker for **Petit Planet (星布谷地)** on Windows, supporting both the **Global (Cognosphere)** and **CN (miHoYo)** builds. It runs **100% in external memory — no DLL injection** and ships with **in-RAM VSync override**, **Auto-Attach**, **background power saving**, a **real FPS overlay driven by Windows DXGI ETW**, and an interface styled after the game's own dialog.

> [!WARNING]
> This is an unofficial third-party tool, not affiliated with miHoYo / HoYoverse / Cognosphere. Any tool that touches the memory of an online game carries inherent risk under the Terms of Service. Use it at your own discretion and responsibility.

---

## Screenshots

| Main menu | Advanced settings |
| :---: | :---: |
| ![Main menu](docs/menu_main.png) | ![Advanced settings](docs/menu_settings.png) |

| First-run language picker | FPS overlay (transparent) |
| :---: | :---: |
| ![Language picker](docs/menu_language.png) | ![Overlay](docs/overlay_fps.png) |

**In-game proof — the overlay reporting 100 measured FPS against a 120 target:**

![In-game proof](docs/ingame_proof.png)

---

## Feature details

### 1. FPS unlock (30 – 360 FPS)

The tool locates Unity's `Application.targetFrameRate` inside `UnityPlayer.dll` with a **byte-pattern scan** over the `.text` section, then writes the requested value into the game process with `WriteProcessMemory`.

- Drag the slider, type a number, or use the quick presets **60 / 90 / 120 / 144 / 165 / 240**.
- **Adjustable while the game runs**: a 250 ms sync loop, woken instantly the moment you drag the slider instead of waiting for the next tick.
- Every value is clamped into `30–360` before it is written.

### 2. In-RAM VSync override

Unity ignores `targetFrameRate` whenever `vSyncCount > 0`, so the tool forces `QualitySettings.vSyncCount = 0` from outside the process:

- Scans for the `QualitySettings` reader in `.text` and walks the pointer chain `QualitySettings* → levels[level].vSyncCount`.
- **Saves the original value per quality level** and **restores it automatically** when you untick the option or exit — nothing is left modified in the game.
- Bounds-checks `level`, `stride` and `offset` before writing; values outside `0..4` are rejected.

### 3. Unlimited FPS

Writes `-1` — Unity's own default — instead of forcing a ceiling, and disables VSync along with it. Use it when you want the game to run as fast as the machine allows.

### 4. Real FPS overlay (Windows DXGI ETW)

No hooking, no injection. The tool listens to `Present` events from the OS provider `Microsoft-Windows-DXGI` (Event ID `42`/`54`, filtered to the `PetitPlanet.exe` PID) — the same mechanism used by **PresentMon / FrameView**.

- A **fully transparent HUD** showing only the **measured FPS** and the **target FPS**.
- **Drag it anywhere** on screen; the position is remembered for next time.
- **Pin button**: locks the HUD in place and makes it **click-through** so it never steals a click from the game. Unpin to move it again.
- Colour thresholds: green at ≥ 95% of target, amber at ≥ 70%, red below that.
- **Tray menu**: pin/unpin and **reset the overlay position** without opening the main window.
- If ETW cannot start (no admin rights, session limit), the HUD shows **`ETW ERR`** instead of a bare `--`.
- The HUD **scales with the monitor DPI**, keeping its physical size on 125% / 150% displays.

### 5. Auto-Attach

You do not have to launch the game from the tool. Start it through HoYoPlay as usual and the tool finds the process and attaches by itself.

- Discovers installations through the **Global** (`HKCU\SOFTWARE\Cognosphere\HYP`) and **CN** (`HKCU\SOFTWARE\miHoYo\HYP`) registries, the running process, and common default paths.
- Attaching still goes through the **full** signature verification gate — there is no shortcut.
- **Tray menu**: **stop unlocking** while keeping the game running, and **re-attach** at any time.

### 6. Power Save & CPU priority

- **Power Save**: when you Alt-Tab away the frame rate drops to a background value (`5–60`, default `10`); switching back restores the target.
- **CPU Priority**: sets the game process priority from `Idle` to `Realtime` (default `Normal`).

### 7. Launch & display options

- **Borderless window** (`-popupwindow`), **Fullscreen** (`-screen-fullscreen`).
- **Monitor selection** (`-monitor`).
- **Custom windowed resolution** (`640–7680`), resizing the game window after launch.
- **Extra command-line arguments** — validated, rejecting newlines, NUL characters and unclosed quotes.

### 8. Exit with the game

Enable **Settings → Exit tool when the game closes**. Once the tool confirms the game process has exited, it closes itself — nothing left to clean up by hand.

### 9. Desktop shortcut

Press the **↗** rail button (or the tray menu item) to create a Desktop shortcut. The shortcut uses **`PetitPlanet.exe`'s own icon** (`IconLocation` points straight at the game file), so it shows the exact official Petit Planet logo without copying any artwork.

### 10. Global hotkeys

Drive the overlay while the game owns the screen — no Alt-Tab:

| Action | Choices in Settings |
| :--- | :--- |
| Toggle the FPS overlay | `F8`, `F9`, `F10`, `Ctrl + Shift + O`, `Alt + O`, or **Off** |
| Pin / unpin the overlay | same list (default **Off**) |

- Registered with `RegisterHotKey` plus the **no-repeat** flag and released cleanly on config change or exit.
- Only the combinations above are accepted from `config.ini`; a hand-edited file cannot register an arbitrary system-wide key.
- If another app already owns the combination the tool never steals it — the conflict is reported in the status bar.
- The two actions **cannot share one hotkey** — Settings blocks it on Save; a hand-edited duplicate in `config.ini` keeps the key on the overlay toggle and is reported in the status bar.

### 11. Vietnamese / English / 中文

- The first launch shows a language picker, saved and never asked again.
- Switch at any time with the `VI/EN/中` rail button or inside Settings.
- **Every** engine status and error message (149 strings) is localised.

### 12. Security

- **Authenticode (`WinVerifyTrust`) runs first**, before any PE parsing or read: `PetitPlanet.exe` and `UnityPlayer.dll` are verified **independently** — neither vouches for the other.
- Accepts the official signatures of **CN (`miHoYo Co.,Ltd.`)** and **Global (`COGNOSPHERE PTE. LTD.`)**, plus standard Unity signatures for `UnityPlayer.dll`.
- Tampered files, bad digests, revoked or expired certificates and broken chains are **hard-rejected and cannot be bypassed by user confirmation**.
- Runtime `SizeOfImage` is cross-checked against the on-disk PE, process identity is verified through `GetProcessTimes`, `.data` bounds and the `-1` initial value are validated, and writing stops immediately on module reload or an abnormal value.
- **Three byte patterns** for `targetFrameRate` (one primary, two fallbacks); every pattern must match **exactly once** — multiple matches are refused rather than guessed.

### 13. Configuration & diagnostics

- **Config**: `<exe folder>\config.ini`, falling back to `%LOCALAPPDATA%\PetitPlanetFpsUnlocker\config.ini` when the exe folder is read-only. Written with atomic `File.Replace` plus a `.bak` backup.
- **Log**: `%LOCALAPPDATA%\PetitPlanetFpsUnlocker\diagnostics.log`, rotated at 256 KB, **automatically redacting** `%USERPROFILE%` and personal drive paths, never logging launch arguments, and **never touching the network**.

---

## Installation

### Requirements

| Item | Requirement |
| :--- | :--- |
| OS | Windows 10 / Windows 11 (64-bit) |
| Runtime | `.NET Framework 4.8` — built into Windows, **nothing to install** |
| Privileges | **Administrator** (UAC) — `PetitPlanet.exe` runs elevated and DXGI ETW requires administrative rights |
| Size | ~790 KB (a single `.exe` with fonts and images embedded) |

### Option 1 — Download the prebuilt binary (recommended)

1. Open the repo's **Releases** page and download **both files**:
   - `PetitPlanetFpsUnlocker_Unified.exe`
   - `PetitPlanetFpsUnlocker_Unified.exe.sha256`
2. Put them in the same folder, open **PowerShell** there and verify integrity:

```powershell
(Get-FileHash .\PetitPlanetFpsUnlocker_Unified.exe -Algorithm SHA256).Hash.ToLowerInvariant()
Get-Content .\PetitPlanetFpsUnlocker_Unified.exe.sha256
```

Both hashes must be **identical**. If they differ, the file is corrupt or tampered with — download it again.

3. Run `PetitPlanetFpsUnlocker_Unified.exe` and accept the **UAC** prompt.
4. If Windows SmartScreen warns you, choose **More info → Run anyway** (the tool is not commercially code-signed, which is the default warning for any file downloaded from the Internet).

### Option 2 — Build from source

No Visual Studio or .NET SDK required. Windows 10/11 already ships a 64-bit compiler.

```powershell
git clone https://github.com/TunAnh0711/PetitPlanet-Fps-Unlocker.git
cd PetitPlanet-Fps-Unlocker

# Run the full 67-test offline suite
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1

# Build a single .exe with fonts and images embedded
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1 -OutputPath "dist\PetitPlanetFpsUnlocker_Unified.exe"
```

The result is `dist\PetitPlanetFpsUnlocker_Unified.exe`. Current build: **0 warnings**, **67/67 tests passing**.

---

## Usage

1. Run the tool (accept UAC).
2. **Pick a language** on the first screen.
3. The tool finds the game through HoYoPlay automatically. If not, click **Detect** or **Browse...** and point it at `PetitPlanet.exe` inside your game folder.
4. Choose a target FPS — or enable **Unlimited**.
5. Enable **Disable VSync** if you want to exceed the monitor refresh rate.
6. Click **Launch & Unlock FPS**.
   *Or* start the game through HoYoPlay as usual and let **Auto-Attach** take over.
7. Enable the **FPS overlay** to see real FPS in game; drag it where you want and press **pin**.
8. Press **↗** to create a Desktop shortcut.
9. In **Settings**, assign **hotkeys** for the overlay and its pin to control them in-game.

> If FPS still sits at 60 or exactly at your refresh rate, double-check that **Disable VSync** is on and that the game is actually being driven by the tool.

---

## Configuration (`config.ini`)

| Key | Type | Default | Meaning |
| :--- | :--- | :--- | :--- |
| `GamePath` | string | auto | Path to `PetitPlanet.exe` |
| `TargetFps` | int | `120` | Target frame rate (`30–360`) |
| `UnlimitedFps` | bool | `False` | Unlimited mode |
| `DisableVSync` | bool | `False` | In-RAM VSync override |
| `AutoAttach` | bool | `True` | Attach to an externally launched game |
| `PowerSave` | bool | `False` | Drop FPS in the background |
| `BackgroundFps` | int | `10` | Background FPS (`5–60`) |
| `ShowFpsOverlay` | bool | `False` | Enable the overlay |
| `OverlayX` / `OverlayY` | int | `-1` | Saved overlay position |
| `OverlayPinned` | bool | `False` | Overlay pinned state |
| `HotkeyToggleOverlay` | int | `0` | Hotkey to toggle the overlay (`0` = off) |
| `HotkeyTogglePin` | int | `0` | Hotkey to pin the overlay (`0` = off) |
| `ProcessPriority` | int | `3` | `0`=Realtime … `5`=Low |
| `BorderlessWindow` | bool | `False` | `-popupwindow` |
| `FullscreenMode` | bool | `False` | `-screen-fullscreen 1` |
| `MonitorIndex` | int | `0` | `-monitor` |
| `UseCustomResolution` | bool | `False` | Enable custom resolution |
| `CustomWidth` / `CustomHeight` | int | `1920`/`1080` | Windowed size |
| `Language` | string | auto | `vi` / `en` / `zh` |
| `LanguageChosen` | bool | `False` | First-run language already chosen |
| `ExitOnGameExit` | bool | `False` | Close the tool with the game |
| `MinimizeOnLaunch` | bool | `True` | Minimise on game launch |
| `MinimizeToTrayOnClose` | bool | `True` | Hide to tray on close |
| `LaunchArgs` | string | empty | Extra game arguments |

---

## FAQ

**1. FPS is still 60 or exactly my refresh rate.**
Turn on **Disable VSync** in the tool, and make sure the game is actually being driven by it (not started in parallel).

**2. Won't disabling VSync cause tearing?**
- **G-Sync / FreeSync monitors**: disable in-game VSync, enable G-Sync/FreeSync in the driver, and set the target to `refresh rate − 3` (e.g. 141 on a 144 Hz panel).
- Standard monitors: enable Fast Sync (NVIDIA) or Enhanced Sync (AMD) for `PetitPlanet.exe`.

**3. Why does it need Administrator rights?**
`PetitPlanet.exe` runs elevated, so the tool needs matching elevation to open the process and read/write memory; DXGI ETW also requires administrative rights.

**4. My antivirus flags it.**
`WriteProcessMemory` triggers heuristics in some AV engines. The entire source lives in `src/` — read it, or build it yourself with `scripts/build.ps1`.

**5. The game updated and it reports "no FPS pattern match".**
The game changed `UnityPlayer.dll`. The tool **refuses to write** rather than guess — that is the intended behaviour. Open an issue with the relevant `diagnostics.log` excerpt (personal paths are already redacted).

**6. Why is the Launch button greyed out after a monitoring error?**
The tool stopped writing but did **not** kill your game. The button stays locked to prevent a duplicate second instance and re-enables once you close `PetitPlanet.exe`.

---

## Credits & License

Author: **TunAnh0711** — [github.com/TunAnh0711](https://github.com/TunAnh0711)

Released under the [MIT License](LICENSE). The tool only writes to memory; it does not modify game files on disk and does not bypass any protection mechanism. Using third-party tools with online games still carries risk under the ToS — use your own judgement.
