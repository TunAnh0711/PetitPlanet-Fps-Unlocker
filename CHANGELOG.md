# 更新日志 (Changelog)

本项目遵循 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/) 规范，版本号遵循 [语义化版本 (Semantic Versioning)](https://semver.org/lang/zh-CN/)。

> Ghi chú: các mục từ `1.1.0` trở đi được ghi bằng tiếng Việt (ngôn ngữ chính của bản fork này); các mục `1.0.1` / `1.0.0` giữ nguyên tiếng Trung như bản gốc.

## [1.3.2] - 2026-12-06

Bản phát hành hoàn thiện đồng bộ giao diện DPI cao, thay logo header mới, dọn cấu hình cũ, thống nhất tên tệp phát hành và mở rộng kiểm thử UI/Win32 offline.

### Thay đổi (Changed)
- **Logo header mới**: thay `src/Assets/logo_petit.png` bằng wordmark `PETIT PLANET` kèm mầm xanh (`584×224`, nền trong suốt) đặt trong khung pill kem (`HeaderLogoBadge`) đồng màu mascot bên thanh trái; dịch vị trí tiêu đề sang `x=144` và cập nhật ảnh `docs/menu_main.png`.
- **Ô nhập FPS bo tròn trên màn hình chính**: bọc `_numFps` trong `CozyField` cùng màu nền ngoài `PastelSage` để hoà liền mạch vào thẻ mục tiêu FPS (bỏ viền vuông `FixedSingle` cũ), đồng bộ với hộp thoại Cài đặt.
- **Scale DPI cao cho toàn bộ trang trí vẽ tay**: tách logic tính toạ độ thuần xác định `MainFormDecorLayout` (`src/MainForm.cs`) và `CozyToggleCardLayout` (`src/CozyControls.cs`) theo `CozyTheme.DpiScale` cho avatar rail, logo header, sao thẻ FPS/engine, ảnh hero (bo góc, vignette, pill trạng thái), viền cửa sổ, nhãn đơn vị FPS và `CozyToggleCard` — hiển thị cân đối ở 100% / 125% / 150% DPI.
- **Dọn key cũ `OverlayCorner`**: gỡ thuộc tính `OverlayCorner`, `ClampOverlayCorner` và việc ghi `OverlayCorner=` khỏi `AppConfig` và `Program.cs`; `AppConfig.ParseLines` âm thầm bỏ qua dòng `OverlayCorner=...` trong `config.ini` cũ mà không báo cảnh báo.
- **Thống nhất một tệp `.exe` duy nhất (`PetitPlanetFpsUnlocker.exe`)**: xoá `PetitPlanetFpsUnlocker_Unified.exe*` khỏi `dist/`, cập nhật `.github/workflows/build.yml`, `.github/RELEASE_BODY.md` và `README*.md` để chỉ build, băm SHA256 và phát hành `PetitPlanetFpsUnlocker.exe`.
- **Nâng phiên bản lên `1.3.2`** (`AssemblyInfo.cs`, `app.manifest`, `DiagLogger.ToolVersion`) và render lại 4 ảnh chụp trong `docs/`.

### Sửa lỗi (Fixed)
- **`CozyCard.OnPaint` không gọi `base.OnPaint(e)`**: khắc phục để các handler `Paint` trang trí (sao trên thẻ FPS & thẻ engine) luôn được vẽ đúng; đồng thời đồng bộ vị trí toggle của `CozyToggleCard` khi thay đổi DPI và giải phóng đầy đủ `StringFormat`.

### Công cụ & kiểm thử (Tooling & Tests)
- **73/73 bài kiểm thử offline** (`+6` bài mới `R2-01..R2-06` trong `tests/SelfTests.cs` & `scripts/test.ps1`): kiểm thử không tương tác trên STA cho `SettingsForm` (nạp, loại trừ lẫn nhau các tuỳ chọn hiển thị, lưu, `LanguageChanged`, `Dispose`), `CozyDropdown` (items, clamp index, sự kiện, `DrawToBitmap`), vòng đời Win32 `RegisterHotKey`/`UnregisterHotKey`/`WM_HOTKEY` & `MainForm`, dọn `OverlayCorner`, kiểm định đơn điệu `MainFormDecorLayout` & `CozyToggleCardLayout` ở 100%/125%/150% DPI, xác nhận `_numFps` nằm trong `CozyField` và render `FpsOverlayForm` theo tỉ lệ DPI.

## [1.3.0] - 2026-12-05

Bản phát hành làm lại tài liệu, không đổi logic engine.

### Thay đổi (Changed)
- **Phiên bản nâng lên 1.3.0**; thuộc tính file `AssemblyCompany` ghi công **TunAnh0711**.
- **README gọn hơn ~60%** (vi/en/zh): bỏ phần giải thích dài dòng, giữ bảng tính năng, bảo mật, cài đặt, FAQ.
- **Ảnh chụp mới** trong `docs/`: render lại từ bản build thật (thay ảnh cũ của 1.1.1).

### Sửa lỗi (Fixed)
- **Tích luỹ font khi đổi ngôn ngữ**: các nhãn dùng bộ đệm dùng chung theo (ngôn ngữ, cỡ chữ) thay vì tạo một bộ `Font` mới mỗi lần chuyển — chuyển Vi↔En không cấp phát lại, giải phóng khi đóng form.

## [1.1.1] - 2026-12-05

Bản vá hoàn thiện phần giao diện còn dang dở của 1.1.0: phím tắt toàn cục, ô nhập bo tròn, menu tray đầy đủ và vài lỗi hiển thị.

### Thêm mới (Added)
- **Phím tắt toàn cục** (`Hotkeys` + `RegisterHotKey`): bật/tắt Overlay và ghim/bỏ ghim ngay khi game đang chạy. Năm lựa chọn `F8` / `F9` / `F10` / `Ctrl + Shift + O` / `Alt + O`, hoặc Tắt. Chỉ những tổ hợp này được chấp nhận từ `config.ini`, nên file cấu hình bị sửa tay không thể đăng ký một phím hệ thống tùy ý. Đăng ký kèm cờ **không lặp**, tự nhả khi đổi cấu hình hoặc thoát, báo trên thanh trạng thái nếu tổ hợp đã bị ứng dụng khác chiếm.
- **Chọn phím tắt trong Cài đặt**: hàng "Phím tắt: Overlay / Ghim" với hai ô chọn.
- **Menu tray mở rộng**: ghim/bỏ ghim Overlay, **đặt lại vị trí** Overlay, và **dừng mở khóa / gắn lại** vào game đang chạy mà không cần khởi động lại tool.
- **`CozyDropdown`**: ô chọn bo tròn vẽ hoàn toàn bằng bảng màu trong game — `ComboBox` gốc luôn tự vẽ khung vuông và bỏ qua `BackColor` khi bật visual styles; danh sách xổ ra dùng tông kem – mật ong.
- **`CozyField`**: ô nhập số và văn bản được bọc trong khung kem bo tròn thay vì hộp vuông của Win32.

### Sửa lỗi (Fixed)
- **Overlay**: toạ độ âm (màn hình phụ nằm bên trái/trên màn hình chính) không còn bị coi là "chưa lưu vị trí" — giá trị chưa đặt nay là `int.MinValue` thay cho `-1`.
- **Overlay**: khi ETW không khởi động được, HUD ghi `ETW LỖI` cạnh dòng mục tiêu thay vì chỉ hiện `--`.
- **ETW**: dọn handle của phiên cũ khi vòng `ProcessTrace` tự kết thúc, tránh rò rỉ và ghi đè handle khi bật lại overlay.
- **Thanh trạng thái**: phản ánh đúng kết quả VSync — `VSync: đã tắt` chỉ khi thực sự ghi được, `VSync: KHÔNG khả dụng` khi không định vị được ô nhớ, thay vì lặp lại lựa chọn của người dùng.
- **Độ phân giải tùy chỉnh**: áp dụng lại tối đa 5 lần sau khi vào game (một số bản build đọc lại cấu hình hiển thị từ registry vài giây sau màn hình tiêu đề).
- **Đổi ngôn ngữ**: font cũ không còn bị giải phóng khi control vẫn tham chiếu — trước đây có thể làm chữ trên nút/nhãn biến mất.
- **Tích lũy font khi đổi ngôn ngữ**: mỗi lần chuyển ngôn ngữ tạo một bộ `Font` mới giữ đến khi thoát. Nay các nhãn dùng **bộ đệm dùng chung** theo (ngôn ngữ, cỡ chữ) — chuyển Vi/En không cấp phát lại gì, Zh chỉ thêm bộ CJK; tổng số font có hạn và được giải phóng khi đóng form.
- **`AssemblyCompany`**: hiển thị `TunAnh0711` thay vì tên fork gốc trong thuộc tính file.
- **DPI**: `AutoScaleMode.Dpi` + `AutoScaleDimensions(96,96)` cho cửa sổ chính, Cài đặt và chọn ngôn ngữ; bo góc cửa sổ được áp lại theo DPI thực qua `ApplyRoundedRegion`.
- **Icon thanh điều hướng**: bánh răng và mũi tên vẽ bằng vector (`NavGlyph`) thay vì glyph `⚙` / `↗` phụ thuộc font hệ thống.
- **Cài đặt → Ghim Overlay** không có tác dụng khi HUD đang mở: trạng thái ghim chỉ được áp lúc tạo form. Nay `ApplyOverlayEnabledState` đồng bộ cho form đang tồn tại.
- **Hai hành động dùng chung một phím tắt**: Windows chỉ đăng ký một lần nên hành động thứ hai im lặng không chạy, và thông báo lại đổ lỗi cho "ứng dụng khác". Cài đặt chặn ngay khi Lưu (`Hotkeys.IsConflict`); `config.ini` sửa tay thành trùng thì giữ phím cho Overlay và báo đúng lý do.
- **Ô chọn phím tắt quá hẹp**: `Ctrl + Shift + O` (94 px) bị cắt thành `Ctrl + Shift + …` trong ô 120 px. Nới cả hai ô lên 140 px.
- **Đổi độ phân giải tùy chỉnh giữa phiên**: resize ngay khi Lưu Cài đặt rồi tiếp tục áp lại như sau khi khởi động.
- **HUD không scale theo DPI**: bitmap luôn 186×78 px vật lý nên nhỏ trên màn 125% / 150%. Nay dựng theo DPI màn hình (`OnHandleCreated` / `OnDpiChanged`), toạ độ và kích thước nút ghim scale theo.

### Công cụ & kiểm thử (Tooling & Tests)
- **67 bài kiểm thử offline** (thêm `Unified 10–11`): đóng gói/giải mã phím tắt, allowlist cấu hình, toạ độ overlay âm và câu chữ trạng thái VSync.
- `build.ps1 -ScreenshotBuild`: build không kèm manifest UAC để `--shot` chạy được mà không bị chặn elevation; `--shot` không còn hiện hộp thoại lỗi chặn tiến trình, chỉ ghi log.
- `DiagLogger.LogException` ghi thêm 3 khung stack đầu — đủ để truy vết lỗi GDI+/WinForms từ `diagnostics.log`.
- `--shot` trả exit code `2` khi có ảnh render lỗi, để CI không xuất bản ảnh thiếu.

## [1.1.0] - 2026-12-05

Bản **Unified Cozy Edition** — gộp toàn bộ tính năng mở khóa FPS, tắt VSync ngoài RAM, Auto-Attach, Power Save, overlay DXGI ETW và giao diện theo hộp thoại trong game vào một công cụ duy nhất.

### Thêm mới (Added)
- **Giao diện theo hộp thoại trong game**: bảng màu lấy trực tiếp từ hộp thoại *Nhắc Nhở* của Petit Planet — nền gỗ nâu đậm `#3B322C`, card kem `#F1EBD7`, nút pill nâu `#4A3F37` kèm badge icon kem (dấu ✓ / ✕ vẽ bằng vector). Bo góc lớn (22–28 px) cho mọi cửa sổ.
- **Font iCiel Pony (`iCielPony.ttf`)**: dùng cho toàn bộ giao diện tiếng Việt và tiếng Anh, nhúng thẳng vào `.exe` (nạp bằng `AddMemoryFont`, tự fallback sang file tạm + `AddFontFile` và tự dọn khi thoát). Font phủ **đủ 100% dấu tiếng Việt** (đã kiểm tra 624 codepoint). Tiếng Trung dùng HanWangMingBlack.
- **Màn hình chọn ngôn ngữ trước menu chính (`LanguageForm`)**: hiện ở lần mở đầu tiên (cờ `LanguageChosen` trong `config.ini`), ba lựa chọn Việt / English / 简体中文, chọn xong mới vào menu; có thể đổi lại sau trong Cài đặt.
- **Overlay viết lại (`FpsOverlayForm`)**: nền **trong suốt hoàn toàn** (không khung), chỉ hiển thị **FPS thực** và **FPS mục tiêu**; **kéo thả tự do** trên toàn màn hình (lưu `OverlayX`/`OverlayY`), nút **ghim** chuyển sang chế độ khoá + **xuyên chuột** (`WS_EX_TRANSPARENT` bật/tắt động qua `SetWindowLong`), đổi màu theo ngưỡng 95% / 70% FPS mục tiêu.
- **Tự thoát khi tắt game (`ExitOnGameExit`)**: khi engine xác nhận tiến trình game đã thoát, tool tự đóng (nếu bật trong Cài đặt).
- **Lối tắt Desktop (`ShortcutService`)**: tạo `.lnk` qua `WScript.Shell` (gọi bằng reflection, không cần COM interop), `TargetPath` trỏ tới tool, `IconLocation` trỏ thẳng `PetitPlanet.exe,0` để lối tắt dùng **đúng logo Petit Planet**. Có nút ↗ trên thanh điều hướng và mục trong menu tray.
- **Việt hoá toàn bộ thông điệp engine**: 149 chuỗi trạng thái/lỗi trong `FpsUnlockerEngine` (từ chối chữ ký, PE, pattern, biên bộ nhớ, khởi chạy, attach, thoát game…) nay đi qua `L10n.T(vi, en, zh)` — không còn chuỗi tiếng Trung cứng nào lọt ra thanh trạng thái.

### Điều khiển VSync ngoài RAM (`VSyncController`)
- **Điều khiển VSync ngoài RAM (`VSyncController`)**: quét pattern `QualitySettings.vSyncCount` trong `.text`, đi theo con trỏ `QualitySettings* → levels[currentLevel].vSyncCount`, ép `vSyncCount = 0` khi bật **Tắt VSync** hoặc **Không giới hạn**, lưu giá trị gốc theo từng quality level và **tự khôi phục** khi bỏ chọn hoặc thoát. Có kiểm tra biên `level`/`stride`/`offset` và giới hạn giá trị hợp lệ `0..4`.
- **Chế độ Không giới hạn (Unlimited FPS)**: ghi `-1` (giá trị gốc của Unity) thay vì ép trần, kèm tự động tắt VSync.
- **Overlay đo FPS thật qua Windows DXGI ETW (`EtwFpsMonitor`)**: phiên real-time `PetitPlanetFpsUnlocker_DXGI_ETW`, provider `Microsoft-Windows-DXGI` (Keyword `0x02`), event `42`/`54` lọc theo PID, timestamp QPC; tính FPS trung bình cửa sổ trượt 1 giây, frame time (ms) và **1% low**. Không hook, không inject DLL.
- **HUD overlay xuyên chuột (`FpsOverlayForm`)**: cửa sổ layered alpha từng pixel (`UpdateLayeredWindow`), `WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOPMOST`, tự bám 4 góc cửa sổ `UnityWndClass`, đổi màu theo ngưỡng FPS mục tiêu.
- **Auto-Attach**: tự gắn vào game khi người dùng mở qua HoYoPlay, có kiểm tra PID đã bỏ qua và chống gắn trùng; vẫn đi qua **đầy đủ** cổng Authenticode + PE + pattern.
- **`GameLocator`**: dò cài đặt qua registry `HKCU\SOFTWARE\Cognosphere\HYP` (Global) và `HKCU\SOFTWARE\miHoYo\HYP` (CN), tiến trình đang chạy và các đường dẫn mặc định; xác thực thư mục bằng sự hiện diện của `UnityPlayer.dll` + `PetitPlanet_Data`.
- **Power Save & CPU Priority**: tự hạ về FPS nền (`5–60`) khi game mất focus, đặt priority tiến trình (`Idle → Realtime`).
- **Tùy chọn hiển thị (`GameDisplayService`)**: `-popupwindow`, `-screen-fullscreen`, `-monitor`, độ phân giải cửa sổ tùy chỉnh `640–7680`, kèm resize cửa sổ game sau khi khởi chạy.
- **Đa ngôn ngữ `vi` / `en` / `zh` (`L10n`)**: tự nhận theo `CurrentUICulture`, lưu lựa chọn vào config, đổi ngôn ngữ trực tiếp trong Hộp thoại Cài đặt.
- **Giao diện Cozy Botanical Bento**: `CozyTheme` (bảng màu, nạp font nhúng, ảnh nhúng) + `CozyControls` (card bo tròn, slider, toggle switch), logo, mascot Aqibao, sao pastel, artwork nền.
- **Hộp thoại Cài đặt nâng cao (`SettingsForm`)**: Auto-Attach, FPS nền, góc overlay, priority, hiển thị, tray, ngôn ngữ.
- **Chế độ `--shot <dir>`**: xuất ảnh chụp Menu chính / Cài đặt / Overlay ra PNG (dùng để tạo ảnh trong `docs/`).
- **Nhúng tài nguyên khi build**: `build.ps1` nhúng font hiển thị + toàn bộ ảnh vào `.exe` (`/resource:`), giữ tính chất **một file duy nhất**.

### Thay đổi (Changed)
- **Đa pattern**: thêm `SecondaryPattern1` / `SecondaryPattern2` dự phòng cho `targetFrameRate`, cả 3 đều yêu cầu khớp **duy nhất** và trỏ cùng một RVA.
- **Allowlist nhà phát hành**: chấp nhận thêm **`COGNOSPHERE PTE. LTD.`** (bản Global) cho cả `PetitPlanet.exe` và `UnityPlayer.dll`, bên cạnh `miHoYo Co.,Ltd.` và chữ ký Unity chuẩn.
- **Chu kỳ đồng bộ**: `250 ms` mỗi vòng, đánh thức tức thì qua `FpsChangedEvent` khi người dùng kéo slider (không phải chờ hết chu kỳ).
- **Bộ test**: mở rộng từ 56 lên **65 bài kiểm thử offline** (thêm nhóm `Unified 01–09`: đa vùng ký, đa pattern, trích xuất VSync từ PE, VSyncController ngoài, Unlimited/PowerSave/Priority, Attach, config hiển thị & L10n, kiểm tra read-only trên bản cài thật, FpsFrameTracker & overlay).
- **Kích thước**: `.exe` hợp nhất ~`780 KB` (font + ảnh nhúng), vẫn zero-dependency trên .NET Framework 4.8.

### Sửa lỗi (Fixed)
- Loại bỏ đường dẫn tuyệt đối trên máy phát triển (`C:\Users\admin\Downloads\...`) khỏi danh sách fallback font Trung văn trong `CozyTheme`; nay chỉ nạp từ `fonts\HanWangMingBlack-Regular.ttf` cạnh `.exe`.

### Bảo mật (Security)
- Giữ nguyên toàn bộ cam kết của `1.0.1`: Authenticode chạy **trước** khi parse PE/đọc FVI, hard-reject không thể bỏ qua, `SetLastError(0)` trước mỗi `WinVerifyTrust`, phân loại 9 trạng thái tin cậy, chống hạ cấp danh tính tiến trình, kiểm tra `SizeOfImage` runtime, giới hạn biên `.data` và giá trị khởi tạo `-1`.
- Mọi tính năng mới (VSync, Unlimited, Priority, Attach) đều nằm sau cùng một cổng kiểm định; không có đường tắt nào bỏ qua kiểm tra chữ ký hay biên bộ nhớ.

## [1.0.1] - 2026-12-05

### 新增与安全强化 (Added & Security Hardening)
- **受控管理员启动与先验签后解析的双文件 Authenticode 校验（A1 / P0-1 / P0-2）**：保持 UAC `requireAdministrator` 清单以匹配游戏权限；启动前先对 `PetitPlanet.exe` 与同目录 `UnityPlayer.dll` **各自独立**执行 Windows Authenticode 校验（互不背书），仅在两文件均通过身份策略后才解析 PE32+ x64 结构与辅助 `FileVersionInfo`（绝不以版本资源作为信任依据）。国服官方包两者签名发布者均为 `miHoYo Co.,Ltd.`，`UnityPlayer.dll` 另兼容合法 Unity 原厂签名（`Unity Technologies ApS` / `Unity Technologies`）。每次调用 `WinVerifyTrust` 前执行 `kernel32!SetLastError(0)` 清零线程残留错误码，独立保存并按 4 级优先级分类 `HRESULT` 与 `LastError`（防止残留错误码导致无签名误判或污染成功结果）；修正 `WTD_CACHE_ONLY_URL_RETRIEVAL` 为官方值 `0x00001000` 并开启本地缓存整链吊销检查（`WTD_REVOKE_WHOLECHAIN` + `WTD_REVOCATION_CHECK_CHAIN_EXCLUDE_ROOT | WTD_CACHE_ONLY_URL_RETRIEVAL`，启动路径不联网拉取吊销列表；注：当本地缓存无可用吊销记录时 Windows `WinVerifyTrust` 仍可能直接返回成功，不必然产生 `RevocationUnknown`）。建立 9 类 `AuthenticodeTrustStatus` 枚举：摘要错误/篡改、已确认吊销、证书过期、信任链失败及未知 HRESULT 硬拒绝不可绕过；无签名、其他有效发布者与独立状态 `RevocationUnknown` 不自动信任，仅提供当次内存确认（绝不绕过 PE/RVA/内存边界校验）。
- **防重复启动、进程退出精确判定与身份防降级（C1/C2/C3 / P0-3 / P1-1）**：进程枚举失败时明确中止启动（不再静默放行）；引入 `ProcessCheckStatus` 严格区分 `WAIT_OBJECT_0`（已退出）、`WAIT_TIMEOUT`（运行中）与 `WAIT_FAILED`（检查失败，停写且绝不误触发 `GameExited`）；`GetProcessTimes` 获取 `StartTimeUtc` 失败时立即拒绝任何内存读写并优先保留原始进程句柄追踪退出，禁止退化为仅凭 PID 判定；`CreateProcessW` 后会话构造完整包入 `try/catch` 回滚；旧会话锁外派发退出事件前二次核对会话序号。
- **便携优先与配置备份脱敏保护（B1 / P1-6）**：继续优先使用同目录 `<ExeDir>\config.ini`（同卷 `File.Replace` 替换，跨卷采用非原子先备份后复制回退，恢复失败时严格保留 `.bak` 并回报脱敏路径；`AppConfig` 面向用户的错误与备份路径提示复用 `DiagLogger.RedactSensitivePaths` 统一脱敏 `%USERPROFILE%`、`Users` 目录及非用户本地盘符目录，且不影响实际文件 I/O 路径），只读目录自动安全回退并单向非覆盖迁移至 `%LOCALAPPDATA%\PetitPlanetFpsUnlocker\config.ini`。
- **本地诊断日志与版本元数据（R7）**：新增线程安全的本地诊断日志（`%LOCALAPPDATA%\PetitPlanetFpsUnlocker\diagnostics.log`，256 KB 滚动轮转，脱敏 `%USERPROFILE%`、`Users` 目录及本地盘符目录路径，不记录 `LaunchArgs` 且无网络功能）；新增 `AssemblyInfo` 版本元数据（`1.0.1.0`）及长状态文本 `AutoEllipsis` + `ToolTip` 悬浮提示；删除仓库根目录旧版 `PetitPlanetFpsUnlocker.exe`。

### 修复 (Fixed)
- **P0 修复**：修复 `FpsUnlockerEngine.ResolveFpsRva` 中 `.data` 区段、文件偏移与初始值 `-1` 校验在未命中条件时被跳过并错误返回 `true` 的严重缺陷；补齐 PE32+（`Machine == 0x8664`、`Magic == 0x020B`）、节数上限（`<= 96`）、重复 `.text`/`.data` 节拒绝、`.data` 虚拟边界校验及零溢出边界计算，并增加 `2022.3.43f1` 已验证 Unity 版本标识与提示。
- **P0 修复**：为特征码扫描补齐唯一性校验（`FindUniquePattern`），存在多处匹配时拒绝自动选择首个匹配项。
- **P0 修复**：运行时每个监控周期重新校验已加载 `UnityPlayer.dll` 的模块基址与大小，并在首次加载时将其 `SizeOfImage` 与磁盘 PE `OptionalHeader.SizeOfImage` 交叉核验（不一致即停止写入）；遇到 `ERROR_INVALID_HANDLE` 或 `WAIT_FAILED` 停止读写且不误报游戏退出；分离读/写/异常值错误计数，避免错误写入或误报成功。
- **P1 修复**：重构进程监控会话生命周期，引入会话 ID 隔离、`Join(3000)` 超时保护与工作线程 `finally` 独占资源释放，避免旧会话回调污染或提前释放句柄导致竞争与崩溃。
- **P1 修复**：`MainForm` 界面预览改为异步扫描 `UnityPlayer.dll` 并通过独立锁缓存（`DllScanCache`）避免重复扫描 33 MB 模块或阻塞引擎状态锁（启动时执行启动前复核）；FPS 滑块与数字输入改为 `400 ms` 防抖保存并在失焦/启动/关闭时立即落盘，统一 `Dispose(bool)` 释放顺序与 `BeginInvoke` 退出安全检查。
- **P1 修复**：修正 `CreateProcessW` 命令行参数为可变 `StringBuilder`，按 Windows `CommandLineToArgvW` 规则严格转义空格、引号与尾随反斜杠，并直接拒绝含 `\r`、`\n`、`\0` 或未闭合引号的启动参数。
- **P1 修复**：`AppConfig.Save` 改为同卷校验 + `File.Replace` 原子替换写入（仅在跨卷或平台不支持时先备份再安全回退），写入失败时完整保留原有 `config.ini` 并清理临时文件；读取损坏配置时保留其余有效项并给出恢复提示。

### 安全与工程改进 (Security & Engineering)
- 强化 `.github/workflows/build.yml`：全部第三方 Action 固定为完整 commit SHA 与版本注释，配置工作流 `concurrency` 防并发竞态，默认 `contents: read`（仅 `release` Job 授予 `contents: write`），构建产物校验非空后自动生成并上传 `PetitPlanetFpsUnlocker.exe.sha256` 校验文件，发布前校验哈希一致性并防止覆盖已有 Release。
- 扩充零依赖离线自动化测试套件（`tests/SelfTests.cs` 与 `scripts/test.ps1`）至 **56 项离线自检**（含 4 项真实 Windows API 离线测试与 52 项单元/Mock 测试，覆盖 PE32/非 AMD64/重复节/边界 fuzzing、`WinVerifyTrust` 调用前 `SetLastError(0)` 清零与 4 级分类优先级、先验签后 PE/FVI 调用顺序、会话隔离与 `Join` 超时句柄保护、`WAIT_FAILED` 与 `GetProcessTimes` 身份防降级、`AppConfig` 原子替换/备份恢复与面向用户路径脱敏、只读迁移及命令行注入防护等场景；不包含真实游戏运行期内存写入实测）。
- 新增 `.gitattributes` 统一源码与脚本换行规范，并更新中英文 README、Release 说明中的 `v1.0.1` 能力说明与 SHA256 校验指南。

## [1.0.0] - 2026-12-04

### 新增 (Added)
- 基于 Windows 原生 WinForms（.NET Framework 4.8）的独立 x64 图形界面工具，零额外运行时依赖。
- 通过扫描本地 `UnityPlayer.dll` `.text` 段特征码动态定位 Unity `Application.targetFrameRate` RVA，并校验 `.data` 段初始值为 `-1` 后再应用写入（实测适配 Unity `2022.3.43f1`）。
- 支持 `30 ~ 360 FPS` 自由滑动/输入以及 `60 / 90 / 120 / 144 / 165 / 240` 一键预设，游戏运行中也可实时调整帧率。
- 支持记住游戏路径、目标帧率、可选启动参数与托盘偏好（持久化至同目录 `config.ini`）。
- 支持启动游戏后自动最小化到系统托盘、点关闭隐藏到托盘，以及右键托盘快捷切换帧率。
- 提供 `scripts/build.ps1` 一键编译脚本与 GitHub Actions 自动构建工作流。
