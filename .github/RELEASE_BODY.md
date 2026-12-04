Petit Planet FPS Unlocker v1.1.0 — Unified Cozy Edition
星布谷地帧率解锁工具 v1.1.0

Công cụ mở khóa giới hạn khung hình cho **Petit Planet (星布谷地)** trên Windows — hỗ trợ cả bản **Global (Cognosphere)** và **CN (miHoYo)**, chạy **100% external memory, không inject DLL**.

> [!WARNING]
> Công cụ bên thứ ba không chính thức, không liên kết với miHoYo / HoYoverse / Cognosphere. Mọi can thiệp bộ nhớ vào game trực tuyến đều có rủi ro theo ToS — hãy tự cân nhắc và tự chịu trách nhiệm.

---

## Có gì mới trong v1.1.0

Đây là bản hợp nhất: giữ toàn bộ nền bảo mật của `1.0.1`, bổ sung bộ tính năng mở khóa đầy đủ và một lớp giao diện mới.

### Tính năng

- **Tắt VSync ngoài RAM** — quét `QualitySettings.vSyncCount` trong `UnityPlayer.dll`, ép `vSyncCount = 0` qua `Read/WriteProcessMemory`, **lưu và tự khôi phục** giá trị gốc theo từng quality level khi bỏ chọn hoặc thoát.
- **Không giới hạn FPS** — ghi `-1` (giá trị gốc của Unity) thay vì ép trần, tự động kèm tắt VSync.
- **Overlay đo FPS thật** — lắng nghe `Present` từ `Microsoft-Windows-DXGI` qua **Windows ETW** (cùng cơ chế PresentMon / FrameView). HUD **nền trong suốt hoàn toàn**, chỉ hiển thị **FPS thực + FPS mục tiêu**, **kéo thả tự do** và có **nút ghim** để khoá + xuyên chuột. **Không hook, không inject.**
- **Màn hình chọn ngôn ngữ** — hiện trước menu chính ở lần mở đầu tiên (Việt / English / 简体中文), lưu lại và không hỏi lại.
- **Giao diện theo hộp thoại trong game** — nền gỗ nâu, card kem, nút pill nâu có badge icon; toàn bộ chữ Việt/Anh dùng font **iCiel Pony** nhúng sẵn trong `.exe`.
- **Tự thoát khi tắt game** — tuỳ chọn trong Cài đặt.
- **Lối tắt Desktop** — nút ↗ tạo shortcut dùng **đúng icon `PetitPlanet.exe`**.
- **Auto-Attach** — cứ mở game từ HoYoPlay, tool tự gắn vào (vẫn đi qua đầy đủ cổng kiểm định chữ ký).
- **Power Save & CPU Priority** — tự hạ FPS nền khi Alt-Tab, đặt priority tiến trình.
- **Tùy chọn hiển thị** — borderless (`-popupwindow`), fullscreen, chọn monitor, độ phân giải cửa sổ tùy chỉnh.
- **Việt hoá toàn bộ thông điệp** — 149 chuỗi trạng thái/lỗi của engine nay theo ngôn ngữ đã chọn, không còn tiếng Trung lọt ra thanh trạng thái.

### Kỹ thuật

- **Multi-pattern scanner**: `PrimaryPattern` (49 bytes) + 2 pattern dự phòng, cả 3 yêu cầu khớp **duy nhất** và trỏ cùng một RVA.
- **Hỗ trợ 2 vùng**: allowlist chữ ký nay gồm `miHoYo Co.,Ltd.` (CN) và `COGNOSPHERE PTE. LTD.` (Global), cộng chữ ký Unity chuẩn cho `UnityPlayer.dll`.
- **Đồng bộ 250 ms**, đánh thức tức thì khi kéo slider.
- **65 bài kiểm thử offline** (từ 56), build **0 cảnh báo**, `.exe` đơn ~780 KB, zero-dependency trên .NET Framework 4.8.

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

---

## Lưu ý

- Tool **chỉ ghi vào bộ nhớ**, không sửa file game trên đĩa, không bypass cơ chế bảo vệ nào. Việc dùng công cụ bên thứ ba với game online vẫn có rủi ro theo ToS.
- Nếu game cập nhật `UnityPlayer.dll` và pattern không còn khớp, tool sẽ **từ chối ghi** và báo lỗi thay vì đoán bừa — hãy mở Issue kèm `diagnostics.log` (đã tự động ẩn đường dẫn cá nhân).
- Kiểm tra thu hồi chứng thư dùng cache cục bộ của Windows; khi cache không có bản ghi, `WinVerifyTrust` có thể trả về thành công mà không sinh trạng thái `RevocationUnknown`.

Cảm ơn bạn đã sử dụng Petit Planet FPS Unlocker.
