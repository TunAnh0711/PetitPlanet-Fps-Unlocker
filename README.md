# Petit Planet FPS Unlocker

**Tiếng Việt** | [English](README.en.md) | [中文](README.zh.md)

Công cụ mở khóa giới hạn khung hình cho **Petit Planet (星布谷地)** trên Windows, hỗ trợ cả bản **Global (Cognosphere)** và **CN (miHoYo)**. Chạy **100% external memory — không inject DLL**, có **tắt VSync ngoài RAM**, **Auto-Attach**, **tiết kiệm điện nền**, **overlay đo FPS thật qua Windows DXGI ETW** và giao diện theo đúng phong cách hộp thoại trong game.

> [!WARNING]
> Đây là công cụ bên thứ ba không chính thức, không liên kết với miHoYo / HoYoverse / Cognosphere. Mọi công cụ can thiệp bộ nhớ game trực tuyến đều tiềm ẩn rủi ro theo Điều khoản Dịch vụ. Hãy cân nhắc và tự chịu trách nhiệm khi sử dụng.

---

## Ảnh chụp giao diện

| Menu chính | Cài đặt nâng cao |
| :---: | :---: |
| ![Menu chính](docs/menu_main.png) | ![Cài đặt nâng cao](docs/menu_settings.png) |

| Chọn ngôn ngữ (lần mở đầu) | Overlay đo FPS (nền trong suốt) |
| :---: | :---: |
| ![Chọn ngôn ngữ](docs/menu_language.png) | ![Overlay](docs/overlay_fps.png) |

**Minh chứng hoạt động trong game — overlay hiển thị 100 FPS thực / mục tiêu 120:**

![Minh chứng trong game](docs/ingame_proof.png)

---

## Tính năng chi tiết

### 1. Mở khóa FPS (30 – 360 FPS)

Công cụ tìm biến `Application.targetFrameRate` của Unity trong `UnityPlayer.dll` bằng **quét mẫu byte (pattern scan)** trên section `.text`, rồi ghi giá trị mong muốn vào bộ nhớ tiến trình game bằng `WriteProcessMemory`.

- Kéo thanh trượt, gõ số trực tiếp hoặc bấm nút nhanh **60 / 90 / 120 / 144 / 165 / 240**.
- **Chỉnh được khi game đang chạy**: vòng đồng bộ 250 ms, và đánh thức tức thì ngay khi bạn kéo thanh trượt (không phải chờ hết chu kỳ).
- Mọi giá trị đều được kẹp vào khoảng hợp lệ `30–360` trước khi ghi.

### 2. Tắt VSync ngoài RAM

Unity bỏ qua `targetFrameRate` khi `vSyncCount > 0`, nên công cụ ép thẳng `QualitySettings.vSyncCount = 0` từ bên ngoài:

- Quét mẫu lệnh đọc `QualitySettings` trong `.text`, đi theo chuỗi con trỏ `QualitySettings* → levels[level].vSyncCount`.
- **Lưu giá trị gốc của từng quality level** và **tự khôi phục** khi bạn bỏ chọn hoặc thoát tool — không để lại thay đổi trong game.
- Kiểm tra biên `level`, `stride`, `offset` trước khi ghi; giá trị ngoài khoảng `0..4` bị từ chối.

### 3. Không giới hạn FPS (Unlimited)

Ghi `-1` — đúng giá trị gốc của Unity — thay vì ép một con số trần, đồng thời tự bật tắt VSync. Dùng khi bạn muốn game chạy hết khả năng của máy.

### 4. Overlay đo FPS thật (Windows DXGI ETW)

Không hook, không inject. Tool lắng nghe sự kiện `Present` từ provider hệ điều hành `Microsoft-Windows-DXGI` (Event ID `42`/`54`, lọc đúng PID của `PetitPlanet.exe`) — cùng cơ chế với **PresentMon / FrameView**.

- HUD **nền trong suốt hoàn toàn**, chỉ hiển thị **FPS thực** và **FPS mục tiêu**.
- **Kéo thả tự do** trên toàn màn hình; vị trí được lưu cho lần mở sau.
- **Nút ghim**: khoá HUD tại chỗ và bật **xuyên chuột** để không bao giờ cướp click của game. Bỏ ghim để kéo lại.
- Màu đổi theo ngưỡng: xanh khi đạt ≥ 95% mục tiêu, vàng khi ≥ 70%, đỏ khi thấp hơn.
- **Menu tray**: ghim/bỏ ghim và **đặt lại vị trí** overlay mà không cần mở cửa sổ chính.
- Nếu ETW không khởi động được (thiếu quyền quản trị, hết phiên), HUD ghi rõ **`ETW LỖI`** thay vì chỉ hiện `--`.
- HUD **scale theo DPI màn hình**, giữ đúng kích thước vật lý trên màn 125% / 150%.

### 5. Auto-Attach

Bạn không cần mở game từ tool. Cứ mở game qua HoYoPlay như bình thường, tool sẽ tự dò tiến trình và gắn vào.

- Dò cài đặt qua registry **Global** (`HKCU\SOFTWARE\Cognosphere\HYP`) và **CN** (`HKCU\SOFTWARE\miHoYo\HYP`), tiến trình đang chạy, và các đường dẫn mặc định.
- Quá trình gắn vẫn đi qua **đầy đủ** cổng kiểm định chữ ký — không có đường tắt.
- **Menu tray**: **dừng mở khóa** khi vẫn muốn giữ game chạy, và **gắn lại** bất cứ lúc nào.

### 6. Tiết kiệm điện nền (Power Save) & ưu tiên CPU

- **Power Save**: khi bạn Alt-Tab ra ngoài, FPS tự hạ về mức nền (`5–60`, mặc định `10`); quay lại game thì tự khôi phục mục tiêu.
- **CPU Priority**: đặt mức ưu tiên tiến trình game từ `Idle` đến `Realtime` (mặc định `Normal`).

### 7. Tùy chọn khởi chạy & hiển thị

- **Borderless window** (`-popupwindow`), **Fullscreen** (`-screen-fullscreen`).
- **Chọn màn hình** (`-monitor`).
- **Độ phân giải cửa sổ tùy chỉnh** (`640–7680`), tự resize cửa sổ game sau khi khởi chạy.
- **Tham số dòng lệnh thêm** — có kiểm tra và từ chối ký tự xuống dòng, ký tự rỗng và dấu ngoặc kép chưa đóng.

### 8. Tự thoát khi tắt game

Bật trong **Cài đặt → Tự thoát tool khi tắt game**. Khi tool xác nhận tiến trình game đã thoát, nó tự đóng theo — không cần dọn tay.

### 9. Lối tắt Desktop

Bấm nút **↗** trên thanh điều hướng (hoặc menu tray) để tạo shortcut ngoài Desktop. Shortcut dùng **đúng icon của `PetitPlanet.exe`** (`IconLocation` trỏ thẳng vào file game) nên hiện y hệt logo Petit Planet, không cần chép lại ảnh.

### 10. Phím tắt toàn cục

Điều khiển overlay ngay khi game đang giữ màn hình — không cần Alt-Tab:

| Hành động | Lựa chọn trong Cài đặt |
| :--- | :--- |
| Bật / tắt Overlay FPS | `F8`, `F9`, `F10`, `Ctrl + Shift + O`, `Alt + O` hoặc **Tắt** |
| Ghim / bỏ ghim Overlay | cùng danh sách trên (mặc định **Tắt**) |

- Đăng ký bằng `RegisterHotKey` kèm cờ **không lặp**, nhả sạch khi đổi cấu hình hoặc thoát tool.
- Chỉ những tổ hợp trong danh sách trên mới được chấp nhận từ `config.ini`; sửa tay file cấu hình cũng không thể đăng ký một phím hệ thống tùy ý.
- Nếu tổ hợp đã bị ứng dụng khác chiếm, tool **không giành** phím đó mà báo ngay trên thanh trạng thái.
- Hai hành động **không được dùng chung một phím** — Cài đặt chặn ngay khi Lưu; nếu `config.ini` bị sửa tay thành trùng, tool giữ phím cho Overlay và báo trên thanh trạng thái.

### 11. Đa ngôn ngữ Việt / English / 中文

- Lần mở đầu tiên hiện màn hình chọn ngôn ngữ, lưu lại và không hỏi lại.
- Đổi bất cứ lúc nào bằng nút `VI/EN/中` trên thanh điều hướng hoặc trong Cài đặt.
- **Toàn bộ** thông điệp trạng thái và lỗi của engine (149 chuỗi) đều đã bản địa hóa.

### 12. Bảo mật

- **Authenticode (`WinVerifyTrust`) chạy trước** khi parse PE hay đọc bất cứ thứ gì: kiểm tra **độc lập** cả `PetitPlanet.exe` và `UnityPlayer.dll`, hai file không bảo chứng cho nhau.
- Chấp nhận chữ ký chính thức của **CN (`miHoYo Co.,Ltd.`)** và **Global (`COGNOSPHERE PTE. LTD.`)**, cộng chữ ký Unity chuẩn cho `UnityPlayer.dll`.
- File bị sửa, digest sai, chứng thư bị thu hồi/hết hạn, chuỗi tin cậy lỗi → **từ chối cứng, không thể bỏ qua bằng xác nhận của người dùng**.
- Đối chiếu `SizeOfImage` lúc chạy với PE trên đĩa, xác minh danh tính tiến trình qua `GetProcessTimes`, kiểm tra biên `.data` và giá trị khởi tạo `-1`, dừng ghi ngay nếu module bị nạp lại hoặc giá trị bất thường.
- **3 mẫu byte** cho `targetFrameRate` (1 chính + 2 dự phòng); mọi mẫu đều yêu cầu **khớp duy nhất**, khớp nhiều chỗ thì từ chối định vị.

### 13. Cấu hình & log chẩn đoán

- **Config**: `<thư mục exe>\config.ini`, tự chuyển sang `%LOCALAPPDATA%\PetitPlanetFpsUnlocker\config.ini` nếu thư mục exe chỉ đọc. Ghi bằng `File.Replace` (atomic), có backup `.bak`.
- **Log**: `%LOCALAPPDATA%\PetitPlanetFpsUnlocker\diagnostics.log`, xoay vòng ở 256 KB, **tự động ẩn** `%USERPROFILE%` và đường dẫn ổ đĩa cá nhân, không ghi tham số khởi chạy, **không kết nối mạng**.

---

## Cài đặt

### Yêu cầu hệ thống

| Mục | Yêu cầu |
| :--- | :--- |
| Hệ điều hành | Windows 10 / Windows 11 (64-bit) |
| Runtime | `.NET Framework 4.8` — có sẵn trên Windows, **không cần cài thêm** |
| Quyền | **Administrator** (UAC) — vì `PetitPlanet.exe` chạy elevated và DXGI ETW cần quyền quản trị |
| Dung lượng | ~790 KB (một file `.exe` duy nhất, đã nhúng font và ảnh) |

### Cách 1 — Tải bản build sẵn (khuyến nghị)

1. Vào mục **Releases** của repo, tải về **2 file**:
   - `PetitPlanetFpsUnlocker_Unified.exe`
   - `PetitPlanetFpsUnlocker_Unified.exe.sha256`
2. Đặt hai file cùng một thư mục, mở **PowerShell** tại đó và kiểm tra tính toàn vẹn:

```powershell
(Get-FileHash .\PetitPlanetFpsUnlocker_Unified.exe -Algorithm SHA256).Hash.ToLowerInvariant()
Get-Content .\PetitPlanetFpsUnlocker_Unified.exe.sha256
```

Hai chuỗi hash phải **giống hệt nhau**. Nếu khác, file đã hỏng hoặc bị can thiệp — tải lại.

3. Chạy `PetitPlanetFpsUnlocker_Unified.exe`, chấp nhận hộp thoại **UAC**.
4. Nếu Windows SmartScreen cảnh báo: chọn **More info → Run anyway** (tool không ký số thương mại, đây là cảnh báo mặc định cho mọi file tải từ Internet).

### Cách 2 — Build từ mã nguồn

Không cần Visual Studio hay .NET SDK. Windows 10/11 đã có sẵn compiler 64-bit.

```powershell
git clone https://github.com/TunAnh0711/PetitPlanet-Fps-Unlocker.git
cd PetitPlanet-Fps-Unlocker

# Chạy toàn bộ 67 bài kiểm thử offline
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1

# Build ra một file .exe duy nhất (font + ảnh nhúng sẵn)
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1 -OutputPath "dist\PetitPlanetFpsUnlocker_Unified.exe"
```

Kết quả nằm ở `dist\PetitPlanetFpsUnlocker_Unified.exe`. Build hiện tại: **0 cảnh báo**, **67/67 test pass**.

---

## Sử dụng

1. Chạy tool (chấp nhận UAC).
2. **Chọn ngôn ngữ** ở màn hình đầu tiên.
3. Tool tự tìm game qua HoYoPlay. Nếu không thấy, bấm **Tự tìm** hoặc **Chọn...** và trỏ tới `PetitPlanet.exe` trong thư mục cài game.
4. Chọn FPS mục tiêu — hoặc bật **Không giới hạn**.
5. Bật **Tắt VSync** nếu muốn vượt tần số quét màn hình.
6. Bấm **Khởi chạy & Mở khóa FPS**.
   *Hoặc* mở game từ HoYoPlay như bình thường và để **Auto-Attach** tự gắn vào.
7. Bật **Overlay FPS** để thấy FPS thực ngay trong game; kéo tới vị trí ưng ý rồi bấm **ghim**.
8. Bấm **↗** để tạo lối tắt ngoài Desktop.
9. Trong **Cài đặt**, gán **phím tắt** cho Overlay / Ghim để điều khiển khi đang chơi.

> Nếu FPS vẫn đứng ở 60 hoặc đúng bằng tần số quét: kiểm tra lại **Tắt VSync** đã bật chưa, và game có đang được điều khiển bởi tool không.

---

## Bảng cấu hình (`config.ini`)

| Khóa | Kiểu | Mặc định | Ý nghĩa |
| :--- | :--- | :--- | :--- |
| `GamePath` | string | tự dò | Đường dẫn `PetitPlanet.exe` |
| `TargetFps` | int | `120` | FPS mục tiêu (`30–360`) |
| `UnlimitedFps` | bool | `False` | Chế độ không giới hạn |
| `DisableVSync` | bool | `False` | Tắt VSync ngoài RAM |
| `AutoAttach` | bool | `True` | Tự gắn khi game mở từ ngoài |
| `PowerSave` | bool | `False` | Hạ FPS khi ở nền |
| `BackgroundFps` | int | `10` | FPS nền (`5–60`) |
| `ShowFpsOverlay` | bool | `False` | Bật overlay |
| `OverlayX` / `OverlayY` | int | `-1` | Vị trí overlay đã lưu |
| `OverlayPinned` | bool | `False` | Overlay đang ghim |
| `HotkeyToggleOverlay` | int | `0` | Phím tắt bật/tắt Overlay (`0` = tắt) |
| `HotkeyTogglePin` | int | `0` | Phím tắt ghim Overlay (`0` = tắt) |
| `ProcessPriority` | int | `3` | `0`=Realtime … `5`=Low |
| `BorderlessWindow` | bool | `False` | `-popupwindow` |
| `FullscreenMode` | bool | `False` | `-screen-fullscreen 1` |
| `MonitorIndex` | int | `0` | `-monitor` |
| `UseCustomResolution` | bool | `False` | Bật độ phân giải tùy chỉnh |
| `CustomWidth` / `CustomHeight` | int | `1920`/`1080` | Kích thước cửa sổ |
| `Language` | string | tự nhận | `vi` / `en` / `zh` |
| `LanguageChosen` | bool | `False` | Đã chọn ngôn ngữ lần đầu |
| `ExitOnGameExit` | bool | `False` | Tự thoát khi game đóng |
| `MinimizeOnLaunch` | bool | `True` | Thu nhỏ khi mở game |
| `MinimizeToTrayOnClose` | bool | `True` | Ẩn xuống tray khi bấm X |
| `LaunchArgs` | string | trống | Tham số thêm cho game |

---

## FAQ

**1. FPS vẫn 60 hoặc bằng tần số quét?**
Bật **Tắt VSync** trong tool, và chắc chắn game đang được tool điều khiển (không phải mở song song).

**2. Tắt VSync có bị xé hình không?**
- Màn hình **G-Sync / FreeSync**: tắt VSync trong game + bật G-Sync/FreeSync ở driver + đặt FPS mục tiêu = `tần số quét − 3` (ví dụ 141 với màn 144 Hz).
- Màn hình thường: bật Fast Sync (NVIDIA) hoặc Enhanced Sync (AMD) riêng cho `PetitPlanet.exe`.

**3. Vì sao cần quyền Administrator?**
`PetitPlanet.exe` chạy elevated, tool phải cùng mức quyền mới mở được tiến trình và đọc/ghi bộ nhớ; DXGI ETW cũng yêu cầu quyền quản trị.

**4. Diệt virus báo?**
Do có `WriteProcessMemory` nên một số AV báo heuristic. Toàn bộ mã nguồn nằm trong `src/`, bạn có thể đọc hoặc tự build bằng `scripts/build.ps1`.

**5. Game cập nhật và báo "không khớp mẫu FPS"?**
Game đã đổi `UnityPlayer.dll`. Tool **từ chối ghi** thay vì đoán bừa — đây là hành vi đúng. Hãy mở Issue kèm đoạn `diagnostics.log` (đã tự ẩn đường dẫn cá nhân).

**6. Vì sao nút Khởi chạy bị xám sau khi giám sát lỗi?**
Tool đã dừng ghi nhưng **không tắt game** của bạn. Nút bị khoá để tránh mở trùng phiên bản thứ hai; nó tự mở lại khi bạn đóng `PetitPlanet.exe`.

---

## Ghi công & Giấy phép

Tác giả: **TunAnh0711** — [github.com/TunAnh0711](https://github.com/TunAnh0711)

Phát hành theo giấy phép [MIT License](LICENSE). Công cụ chỉ ghi vào bộ nhớ, không sửa file game trên đĩa, không bypass cơ chế bảo vệ nào. Việc dùng công cụ bên thứ ba với game online vẫn có rủi ro theo ToS — hãy tự cân nhắc.
