# Petit Planet FPS Unlocker 星布谷地帧率解锁工具

[Tiếng Việt](README.md) | [English](README.en.md) | **中文**

解除 **Petit Planet（星布谷地）** 帧率上限的 Windows 工具，国际服与国服通吃。**纯外部内存读写，不注入 DLL**，界面风格与游戏内对话框一致。

> [!WARNING]
> 非官方第三方工具，与 miHoYo / HoYoverse / Cognosphere 无关联。修改网络游戏内存存在违反 ToS 的风险，请自行判断。

| 主界面 | 帧率悬浮窗 |
| :---: | :---: |
| ![主界面](docs/menu_main.png) | ![悬浮窗](docs/overlay_fps.png) |

## 功能

| 功能 | 说明 |
| :--- | :--- |
| **解锁帧率** | 30–360，游戏运行中实时可调；快捷 60/90/120/144/165/240 |
| **不限帧** | 写入 `-1`（Unity 原生值）并自动关闭 VSync |
| **外部关 VSync** | 强制 `QualitySettings.vSyncCount = 0`，按画质档保存原值并自动恢复 |
| **真实帧率悬浮窗** | 基于 DXGI ETW（同 PresentMon）——全透明、自由拖动、锁定穿透、随 DPI 缩放 |
| **自动附加** | 照常从 HoYoPlay 启动游戏，工具自动附加 |
| **后台省电** | Alt-Tab 自动降帧（5–60），回来自动恢复 |
| **全局热键** | 游戏中直接开关 / 锁定悬浮窗（`F8/F9/F10/Ctrl+Shift+O/Alt+O`） |
| **其他** | 桌面快捷方式、VI/EN/中文 多语言、随游戏退出自动关闭、显示选项 |

## 安全

- **先验签**：`PetitPlanet.exe` 与 `UnityPlayer.dll` 分别做 Authenticode 校验，只接受 miHoYo / COGNOSPHERE / Unity 签名。
- 任何异常一律**硬拒绝**，无法用人工确认绕过。
- 3 组特征码必须唯一匹配；内存边界异常立即停止写入。

## 安装

- **Windows 10/11 64 位**、管理员权限、.NET Framework 4.8（系统自带）——单个 `.exe`。
- 从 **Releases** 下载 `PetitPlanetFpsUnlocker_Unified.exe` + `.sha256`，校验哈希后运行：

```powershell
(Get-FileHash .\PetitPlanetFpsUnlocker_Unified.exe -Algorithm SHA256).Hash.ToLowerInvariant()
Get-Content .\PetitPlanetFpsUnlocker_Unified.exe.sha256
```

- 自行编译：`powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1`，无需 Visual Studio。离线测试：`.\scripts\test.ps1`（67/67）。

## 使用

1. 运行工具 → 选择语言 → 自动定位游戏（找不到就点 **自动查找**）。
2. 选择目标帧率，需要时开启 **关闭 VSync**。
3. 点 **启动并解锁** —— 或让自动附加接管从 HoYoPlay 启动的游戏。
4. 开启 **帧率悬浮窗**，拖到合适位置后锁定。

## 常见问题

- **一直 60 帧？** 开启关闭 VSync，并确认游戏正由工具控制。
- **为什么需要管理员？** 游戏以提升权限运行，工具必须同级别才能读写内存；ETW 同样需要。
- **杀毒报警？** 针对 `WriteProcessMemory` 的启发式误报。源码在 `src/`，可自行编译。
- **游戏更新后特征码不匹配？** 工具拒绝写入而不是乱猜——这是正确行为。提交 Issue 并附上 `diagnostics.log`。

完整配置在 exe 同目录的 `config.ini`（只读时自动改用 `%LOCALAPPDATA%`）；日志位于 `%LOCALAPPDATA%\PetitPlanetFpsUnlocker\diagnostics.log`。

## 署名

作者 **TunAnh0711** —— [MIT 许可证](LICENSE)。
