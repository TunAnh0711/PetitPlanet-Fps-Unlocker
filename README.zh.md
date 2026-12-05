# Petit Planet FPS Unlocker 星布谷地帧率解锁工具

[Tiếng Việt](README.md) | [English](README.en.md) | **中文**

一款用于解除 **Petit Planet（星布谷地）** 帧率上限的 Windows 工具，同时支持 **国际服（Cognosphere）** 与 **国服（miHoYo）**。全程 **纯外部内存读写，不注入任何 DLL**，内置 **外部内存关闭 VSync**、**自动附加（Auto-Attach）**、**后台省电**、**基于 Windows DXGI ETW 的真实帧率悬浮窗**，界面风格取自游戏内对话框。

> [!WARNING]
> 本工具为非官方第三方工具，与 miHoYo / HoYoverse / Cognosphere 无任何关联。任何对网络游戏内存的修改都可能违反服务条款（ToS）。请自行判断并承担使用风险。

---

## 界面截图

| 主菜单 | 高级设置 |
| :---: | :---: |
| ![主菜单](docs/menu_main.png) | ![高级设置](docs/menu_settings.png) |

| 首次启动的语言选择 | 帧率悬浮窗（背景透明） |
| :---: | :---: |
| ![语言选择](docs/menu_language.png) | ![悬浮窗](docs/overlay_fps.png) |

**游戏内实测截图 —— 悬浮窗显示实测 100 FPS / 目标 120：**

![游戏内实测](docs/ingame_proof.png)

---

## 功能详解

### 1. 帧率解锁（30 – 360 FPS）

工具在 `UnityPlayer.dll` 的 `.text` 段中通过 **字节特征码扫描** 定位 Unity 的 `Application.targetFrameRate` 变量，再用 `WriteProcessMemory` 把目标值写入游戏进程。

- 拖动滑块、直接输入数字，或点击快捷预设 **60 / 90 / 120 / 144 / 165 / 240**。
- **游戏运行中可实时调整**：同步周期 250 ms，拖动滑块的瞬间立即唤醒写入，无需等待下一个周期。
- 所有数值在写入前都会被限制在 `30–360` 区间内。

### 2. 外部内存关闭 VSync

当 `vSyncCount > 0` 时 Unity 会忽略 `targetFrameRate`，因此工具从进程外部直接强制 `QualitySettings.vSyncCount = 0`：

- 在 `.text` 中扫描读取 `QualitySettings` 的指令，沿指针链 `QualitySettings* → levels[level].vSyncCount` 定位。
- **按画质等级分别保存原始值**，取消勾选或退出工具时 **自动还原**，不在游戏内留下任何改动。
- 写入前校验 `level`、`stride`、`offset` 边界；超出 `0..4` 的值一律拒绝。

### 3. 不限帧（Unlimited）

写入 `-1`（Unity 自身的默认值）而不是强制某个上限，并同时自动关闭 VSync。适合希望游戏跑满硬件性能的场景。

### 4. 真实帧率悬浮窗（Windows DXGI ETW）

不 Hook、不注入。工具监听系统提供程序 `Microsoft-Windows-DXGI` 的 `Present` 事件（Event ID `42`/`54`，按 `PetitPlanet.exe` 的 PID 过滤）——与 **PresentMon / FrameView** 完全相同的机制。

- HUD **完全透明无背景**，只显示 **实测 FPS** 与 **目标 FPS**。
- **全屏任意拖动**，位置会被记住，下次打开自动恢复。
- **图钉按钮**：锁定位置并开启 **鼠标穿透**，绝不抢走游戏的点击；取消图钉即可再次拖动。
- 颜色阈值：达到目标 95% 以上为绿色，70% 以上为琥珀色，低于 70% 为红色。
- **托盘菜单**：无需打开主窗口即可锁定/解锁悬浮窗、**重置悬浮窗位置**。
- 若 ETW 无法启动（缺少管理员权限、会话已满），HUD 会显示 **`ETW 错误`** 而不是只显示 `--`。
- HUD **随显示器 DPI 缩放**，在 125% / 150% 屏幕上保持相同的物理尺寸。

### 5. 自动附加（Auto-Attach）

无需从工具启动游戏。照常用 HoYoPlay 启动，工具会自动发现进程并附加。

- 通过 **国际服**（`HKCU\SOFTWARE\Cognosphere\HYP`）与 **国服**（`HKCU\SOFTWARE\miHoYo\HYP`）注册表、正在运行的进程以及常见默认路径发现安装位置。
- 附加过程依然走 **完整** 的签名校验流程，没有任何捷径。
- **托盘菜单**：可在保留游戏运行的情况下 **停止解锁**，并随时 **重新附加**。

### 6. 后台省电（Power Save）与 CPU 优先级

- **Power Save**：切出游戏（Alt-Tab）时帧率自动降到后台值（`5–60`，默认 `10`），切回后恢复目标帧率。
- **CPU Priority**：将游戏进程优先级设为 `Idle` 到 `Realtime`（默认 `Normal`）。

### 7. 启动与显示选项

- **无边框窗口**（`-popupwindow`）、**全屏**（`-screen-fullscreen`）。
- **选择显示器**（`-monitor`）。
- **自定义窗口分辨率**（`640–7680`），启动后自动调整游戏窗口大小。
- **附加命令行参数** —— 会校验并拒绝换行符、空字符和未闭合的引号。

### 8. 游戏退出时自动关闭工具

在 **设置 → 游戏退出时自动关闭工具** 中开启。工具确认游戏进程退出后会自动关闭，无需手动清理。

### 9. 桌面快捷方式

点击左侧导航栏的 **↗** 按钮（或托盘菜单项）即可在桌面创建快捷方式。快捷方式使用 **`PetitPlanet.exe` 自身的图标**（`IconLocation` 直接指向游戏文件），因此显示的正是官方 Petit Planet 图标，无需复制任何图片。

### 10. 全局快捷键

游戏独占屏幕时也能操作悬浮窗，无需 Alt-Tab：

| 操作 | 设置中的可选项 |
| :--- | :--- |
| 开关帧率悬浮窗 | `F8`、`F9`、`F10`、`Ctrl + Shift + O`、`Alt + O` 或 **关闭** |
| 锁定 / 解锁悬浮窗 | 同上（默认 **关闭**） |

- 通过 `RegisterHotKey` 注册并带 **禁止连发** 标志，修改配置或退出时全部释放。
- 只接受上表中的组合；手工修改 `config.ini` 也无法注册任意系统级热键。
- 若组合已被其他程序占用，工具不会抢占，而是在状态栏提示冲突。
- 两个动作 **不能共用同一个按键** —— 保存设置时直接拦截；若手工把 `config.ini` 改成重复，工具会保留给悬浮窗开关并在状态栏提示。

### 11. 多语言 越南语 / English / 中文

- 首次启动会显示语言选择界面，选择后保存，不再重复询问。
- 随时可以通过导航栏的 `VI/EN/中` 按钮或设置界面切换。
- **全部** 引擎状态与错误信息（149 条）均已本地化。

### 12. 安全性

- **Authenticode（`WinVerifyTrust`）先于一切执行**：在解析 PE 或读取任何内容之前，**分别独立** 校验 `PetitPlanet.exe` 与 `UnityPlayer.dll`，两者互不背书。
- 接受 **国服（`miHoYo Co.,Ltd.`）** 与 **国际服（`COGNOSPHERE PTE. LTD.`）** 的官方签名，`UnityPlayer.dll` 另兼容 Unity 原厂签名。
- 文件被篡改、摘要错误、证书被吊销或过期、信任链失败 —— 一律 **硬拒绝，无法通过用户确认绕过**。
- 运行时交叉校验 `SizeOfImage` 与磁盘 PE、通过 `GetProcessTimes` 验证进程身份、校验 `.data` 边界与初始值 `-1`，一旦模块重载或数值异常立即停止写入。
- `targetFrameRate` 共有 **3 个特征码**（1 主 + 2 备用），全部要求 **唯一匹配**，多处匹配时拒绝定位而不是猜测。

### 13. 配置与诊断日志

- **配置**：`<exe 所在目录>\config.ini`，若该目录只读则自动回退到 `%LOCALAPPDATA%\PetitPlanetFpsUnlocker\config.ini`；使用 `File.Replace` 原子写入并保留 `.bak` 备份。
- **日志**：`%LOCALAPPDATA%\PetitPlanetFpsUnlocker\diagnostics.log`，超过 256 KB 自动轮转，**自动脱敏** `%USERPROFILE%` 与个人盘符路径，不记录启动参数，**不进行任何网络通信**。

---

## 安装

### 系统要求

| 项目 | 要求 |
| :--- | :--- |
| 操作系统 | Windows 10 / Windows 11（64 位） |
| 运行时 | `.NET Framework 4.8` —— Windows 自带，**无需安装** |
| 权限 | **管理员**（UAC）—— `PetitPlanet.exe` 以管理员权限运行，DXGI ETW 也需要管理员权限 |
| 体积 | 约 790 KB（单文件 `.exe`，字体与图片已内嵌） |

### 方式一 —— 下载预编译版本（推荐）

1. 打开仓库的 **Releases** 页面，下载 **两个文件**：
   - `PetitPlanetFpsUnlocker_Unified.exe`
   - `PetitPlanetFpsUnlocker_Unified.exe.sha256`
2. 将两个文件放在同一目录，在该目录打开 **PowerShell** 校验完整性：

```powershell
(Get-FileHash .\PetitPlanetFpsUnlocker_Unified.exe -Algorithm SHA256).Hash.ToLowerInvariant()
Get-Content .\PetitPlanetFpsUnlocker_Unified.exe.sha256
```

两处哈希必须 **完全一致**。若不一致，说明文件损坏或被篡改，请重新下载。

3. 运行 `PetitPlanetFpsUnlocker_Unified.exe`，同意 **UAC** 提示。
4. 若 Windows SmartScreen 弹出警告，选择 **更多信息 → 仍要运行**（工具未做商业代码签名，这是所有网络下载文件的默认提示）。

### 方式二 —— 从源码构建

无需 Visual Studio 或 .NET SDK，Windows 10/11 自带 64 位编译器。

```powershell
git clone https://github.com/TunAnh0711/PetitPlanet-Fps-Unlocker.git
cd PetitPlanet-Fps-Unlocker

# 运行全部 67 项离线自检
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1

# 构建单文件 .exe（字体与图片已内嵌）
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1 -OutputPath "dist\PetitPlanetFpsUnlocker_Unified.exe"
```

产物位于 `dist\PetitPlanetFpsUnlocker_Unified.exe`。当前构建：**0 警告**、**67/67 测试通过**。

---

## 使用方法

1. 运行工具（同意 UAC）。
2. 在首屏 **选择语言**。
3. 工具会自动通过 HoYoPlay 找到游戏。若未找到，点击 **自动查找** 或 **浏览...**，指向游戏目录中的 `PetitPlanet.exe`。
4. 选择目标帧率，或开启 **不限帧**。
5. 若想突破显示器刷新率，开启 **关闭 VSync**。
6. 点击 **启动并解锁帧率**。
   *或者* 照常用 HoYoPlay 启动游戏，让 **自动附加** 接管。
7. 开启 **帧率悬浮窗** 即可在游戏内看到真实帧率；拖到合适位置后点击 **图钉**。
8. 点击 **↗** 创建桌面快捷方式。
9. 在 **设置** 中为悬浮窗与锁定功能指定 **快捷键**，游戏中即可直接操作。

> 若帧率仍停留在 60 或恰好等于刷新率，请确认 **关闭 VSync** 已开启，且游戏确实由本工具接管。

---

## 配置项（`config.ini`）

| 键 | 类型 | 默认值 | 说明 |
| :--- | :--- | :--- | :--- |
| `GamePath` | string | 自动检测 | `PetitPlanet.exe` 路径 |
| `TargetFps` | int | `120` | 目标帧率（`30–360`） |
| `UnlimitedFps` | bool | `False` | 不限帧模式 |
| `DisableVSync` | bool | `False` | 外部内存关闭 VSync |
| `AutoAttach` | bool | `True` | 外部启动时自动附加 |
| `PowerSave` | bool | `False` | 后台省电 |
| `BackgroundFps` | int | `10` | 后台帧率（`5–60`） |
| `ShowFpsOverlay` | bool | `False` | 开启悬浮窗 |
| `OverlayX` / `OverlayY` | int | `-1` | 悬浮窗保存的位置 |
| `OverlayPinned` | bool | `False` | 悬浮窗图钉状态 |
| `HotkeyToggleOverlay` | int | `0` | 开关悬浮窗快捷键（`0` = 关闭） |
| `HotkeyTogglePin` | int | `0` | 锁定悬浮窗快捷键（`0` = 关闭） |
| `ProcessPriority` | int | `3` | `0`=Realtime … `5`=Low |
| `BorderlessWindow` | bool | `False` | `-popupwindow` |
| `FullscreenMode` | bool | `False` | `-screen-fullscreen 1` |
| `MonitorIndex` | int | `0` | `-monitor` |
| `UseCustomResolution` | bool | `False` | 启用自定义分辨率 |
| `CustomWidth` / `CustomHeight` | int | `1920`/`1080` | 窗口尺寸 |
| `Language` | string | 自动 | `vi` / `en` / `zh` |
| `LanguageChosen` | bool | `False` | 是否已完成首次语言选择 |
| `ExitOnGameExit` | bool | `False` | 游戏退出时自动关闭工具 |
| `MinimizeOnLaunch` | bool | `True` | 启动游戏后最小化 |
| `MinimizeToTrayOnClose` | bool | `True` | 关闭时隐藏到托盘 |
| `LaunchArgs` | string | 空 | 附加游戏参数 |

---

## 常见问题

**1. 帧率仍然是 60 或等于刷新率？**
在工具中开启 **关闭 VSync**，并确认游戏确实由本工具接管（而不是另外单独启动）。

**2. 关闭 VSync 会不会画面撕裂？**
- **G-Sync / FreeSync 显示器**：游戏内关闭 VSync + 显卡驱动开启 G-Sync/FreeSync + 目标帧率设为 `刷新率 − 3`（例如 144 Hz 设为 141）。
- 普通显示器：在驱动中为 `PetitPlanet.exe` 单独开启 Fast Sync（NVIDIA）或 Enhanced Sync（AMD）。

**3. 为什么需要管理员权限？**
`PetitPlanet.exe` 以管理员权限运行，工具必须具备同等权限才能打开进程并读写内存；DXGI ETW 同样需要管理员权限。

**4. 杀毒软件报警怎么办？**
由于使用了 `WriteProcessMemory`，部分杀毒引擎会产生启发式误报。全部源码都在 `src/` 目录，可以自行审阅，或用 `scripts/build.ps1` 自行编译。

**5. 游戏更新后提示"未匹配到帧率特征码"？**
说明游戏更换了 `UnityPlayer.dll`。工具选择 **拒绝写入** 而不是猜测地址，这是正确的行为。请提交 Issue 并附上 `diagnostics.log` 相关片段（个人路径已自动脱敏）。

**6. 监控出错后启动按钮为什么变灰？**
工具已停止写入，但 **不会强行关闭你的游戏**。按钮保持锁定以避免同时启动第二个游戏实例；关闭 `PetitPlanet.exe` 后会自动恢复。

---

## 致谢与许可

作者：**TunAnh0711** — [github.com/TunAnh0711](https://github.com/TunAnh0711)

基于 [MIT License](LICENSE) 发布。本工具只修改内存，不修改磁盘上的游戏文件，也不绕过任何保护机制。在网络游戏中使用第三方工具仍存在 ToS 风险，请自行判断。
