Petit Planet FPS Unlocker v1.1.1 — Unified Cozy Edition
星布谷地帧率解锁工具 v1.1.1

Công cụ mở khóa giới hạn khung hình cho **Petit Planet (星布谷地)** trên Windows — hỗ trợ cả bản **Global (Cognosphere)** và **CN (miHoYo)**, chạy **100% external memory, không inject DLL**.

> [!WARNING]
> Công cụ bên thứ ba không chính thức, không liên kết với miHoYo / HoYoverse / Cognosphere. Mọi can thiệp bộ nhớ vào game trực tuyến đều có rủi ro theo ToS — hãy tự cân nhắc và tự chịu trách nhiệm.

---

## Có gì mới trong v1.1.1

Bản vá hoàn thiện phần giao diện còn dang dở của `1.1.0`.

### Phím tắt toàn cục

- Bật/tắt **Overlay FPS** và **ghim/bỏ ghim** ngay khi game đang giữ màn hình — không cần Alt-Tab.
- Năm lựa chọn: `F8`, `F9`, `F10`, `Ctrl + Shift + O`, `Alt + O`, hoặc **Tắt** (mặc định).
- Chỉ những tổ hợp này được chấp nhận từ `config.ini`; file cấu hình bị sửa tay **không thể** đăng ký một phím hệ thống tùy ý.
- Đăng ký kèm cờ **không lặp**, tự nhả khi đổi cấu hình hoặc thoát. Nếu tổ hợp đã bị ứng dụng khác chiếm, tool **không giành** phím mà báo trên thanh trạng thái.

### Menu tray đầy đủ hơn

- **Ghim / bỏ ghim Overlay** và **đặt lại vị trí** Overlay từ menu tray.
- **Dừng mở khóa** khi vẫn muốn giữ game chạy, và **gắn lại** vào tiến trình đang chạy — không cần khởi động lại tool.

### Giao diện

- **Ô chọn bo tròn (`CozyDropdown`)**: `ComboBox` gốc luôn tự vẽ khung vuông và bỏ qua `BackColor` khi bật visual styles, nên được thay bằng control vẽ hoàn toàn theo bảng màu trong game; danh sách xổ ra dùng tông kem – mật ong.
- **Ô nhập bo tròn (`CozyField`)**: ô số và ô văn bản nằm trong khung kem bo tròn thay vì hộp vuông Win32.
- **Icon thanh điều hướng** vẽ bằng vector (bánh răng, mũi tên) thay vì glyph phụ thuộc font hệ thống.
- **DPI**: `AutoScaleMode.Dpi` cho cửa sổ chính / Cài đặt / chọn ngôn ngữ; bo góc cửa sổ áp lại theo DPI thực.

### Sửa lỗi

- **Overlay**: toạ độ âm (màn hình phụ bên trái/trên màn hình chính) không còn bị coi là "chưa lưu vị trí".
- **Overlay**: khi ETW không khởi động được, HUD ghi `ETW LỖI` thay vì chỉ hiện `--`.
- **ETW**: dọn handle phiên cũ khi vòng `ProcessTrace` tự kết thúc — không rò rỉ, không ghi đè handle khi bật lại overlay.
- **Thanh trạng thái**: `VSync: đã tắt` chỉ hiện khi thực sự ghi được, `VSync: KHÔNG khả dụng` khi không định vị được ô nhớ.
- **Độ phân giải tùy chỉnh**: áp dụng lại tối đa 5 lần sau khi vào game (một số bản build đọc lại cấu hình hiển thị từ registry sau màn hình tiêu đề).
- **Đổi ngôn ngữ**: không còn giải phóng font khi control vẫn tham chiếu.
- **Ghim Overlay trong Cài đặt** không có tác dụng khi HUD đang mở — đã sửa.
- **Hai hành động dùng chung một phím tắt** để hành động thứ hai im lặng không chạy, kèm thông báo đổ lỗi sai — Cài đặt chặn ngay khi Lưu.
- **HUD không scale theo DPI** nên nhỏ trên màn 125% / 150% — nay dựng theo DPI màn hình.

### Kỹ thuật

- **67 bài kiểm thử offline** (thêm `Unified 10–11`: phím tắt, allowlist cấu hình, toạ độ overlay âm, câu chữ trạng thái VSync), build **0 cảnh báo**, `.exe` đơn file, zero-dependency trên .NET Framework 4.8.
- `build.ps1 -ScreenshotBuild` để render ảnh tài liệu mà không bị chặn elevation; `--shot` chỉ ghi log thay vì hiện hộp thoại lỗi.

### Đã xác minh trên bản cài Global (`2022.3.43f1`)

| Mục | Giá trị |
| :--- | :--- |
| `Application.targetFrameRate` | `UnityPlayer.dll + 0x1E01E60`, giá trị đĩa `-1` |
| Cả 3 pattern | khớp duy nhất, cùng trỏ `0x1E01E60` |
| `QualitySettings*` | `UnityPlayer.dll + 0x1EBF6A8` (BSS trong `.data`) |
| Layout VSync | `currentLevel +0x6C`, `levels +0x28`, `stride 0x150`, `vSyncCount +0x8C` |
| ETW | `Microsoft-Windows-DXGI`, Keyword `0x02` (`Events`), Event ID `42`/`54`, QPC |

---

## Cài đặt & kiểm tra

1. Tải `PetitPlanetFpsUnlocker_Unified.exe` và `PetitPlanetFpsUnlocker_Unified.exe.sha256` trong mục Assets.
2. Nên kiểm tra SHA256 trước khi chạy:

```powershell
(Get-FileHash .\PetitPlanetFpsUnlocker_Unified.exe -Algorithm SHA256).Hash.ToLowerInvariant()
Get-Content .\PetitPlanetFpsUnlocker_Unified.exe.sha256
```

3. Chạy file `.exe`, chấp nhận UAC, chọn FPS mục tiêu (hoặc bật **Không giới hạn**), bật **Tắt VSync** nếu muốn vượt tần số quét.
4. Bấm **Khởi chạy & Mở khóa FPS** — hoặc mở game từ HoYoPlay để tool tự gắn.
5. Trong **Cài đặt**, gán **phím tắt** cho Overlay / Ghim để điều khiển khi đang chơi.

---

## Lưu ý

- Tool **chỉ ghi vào bộ nhớ**, không sửa file game trên đĩa, không bypass cơ chế bảo vệ nào. Việc dùng công cụ bên thứ ba với game online vẫn có rủi ro theo ToS.
- Nếu game cập nhật `UnityPlayer.dll` và pattern không còn khớp, tool sẽ **từ chối ghi** và báo lỗi thay vì đoán bừa — hãy mở Issue kèm `diagnostics.log` (đã tự động ẩn đường dẫn cá nhân).
- Kiểm tra thu hồi chứng thư dùng cache cục bộ của Windows; khi cache không có bản ghi, `WinVerifyTrust` có thể trả về thành công mà không sinh trạng thái `RevocationUnknown`.

Cảm ơn bạn đã sử dụng Petit Planet FPS Unlocker.
