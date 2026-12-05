# Petit Planet FPS Unlocker

**Tiếng Việt** | [English](README.en.md) | [中文](README.zh.md)

Mở khóa FPS cho **Petit Planet (星布谷地)** trên Windows — bản Global lẫn CN. **100% ngoài RAM, không inject DLL**. Giao diện theo đúng phong cách hộp thoại trong game.

> [!WARNING]
> Công cụ bên thứ ba, không liên kết với miHoYo / HoYoverse / Cognosphere. Can thiệp bộ nhớ game online luôn có rủi ro theo ToS — tự cân nhắc.

| Menu chính | Overlay FPS |
| :---: | :---: |
| ![Menu chính](docs/menu_main.png) | ![Overlay](docs/overlay_fps.png) |

## Làm được gì

| Tính năng | Chi tiết |
| :--- | :--- |
| **Mở khóa FPS** | 30–360, chỉnh ngay khi game đang chạy; nút nhanh 60/90/120/144/165/240 |
| **Không giới hạn** | Ghi `-1` (giá trị gốc Unity) + tự tắt VSync |
| **Tắt VSync ngoài RAM** | Ép `QualitySettings.vSyncCount = 0`, lưu gốc từng quality level và tự khôi phục |
| **Overlay FPS thật** | Đo qua DXGI ETW (như PresentMon) — nền trong suốt, kéo thả tự do, ghim xuyên chuột, scale theo DPI |
| **Auto-Attach** | Mở game qua HoYoPlay, tool tự gắn vào |
| **Power Save** | Alt-Tab là tự hạ FPS nền (5–60), quay lại tự khôi phục |
| **Phím tắt toàn cục** | Bật/tắt + ghim Overlay khi game đang giữ màn hình (`F8/F9/F10/Ctrl+Shift+O/Alt+O`) |
| **Khác** | Lối tắt Desktop, đa ngôn ngữ VI/EN/中文, tự thoát khi tắt game, cấu hình hiển thị |

## Bảo mật

- **Authenticode kiểm tra trước** cả `PetitPlanet.exe` lẫn `UnityPlayer.dll`; chỉ chấp nhận chữ ký miHoYo / COGNOSPHERE / Unity.
- File bất thường → **từ chối cứng**, không thể bỏ qua bằng xác nhận của người dùng.
- 3 mẫu byte đều phải khớp duy nhất; sai biên bộ nhớ thì dừng ghi ngay.

## Cài đặt

- **Windows 10/11 64-bit**, quyền Administrator, .NET Framework 4.8 (có sẵn) — một file `.exe` duy nhất.
- Tải `PetitPlanetFpsUnlocker_Unified.exe` + `.sha256` từ **Releases**, đối chiếu hash rồi chạy:

```powershell
(Get-FileHash .\PetitPlanetFpsUnlocker_Unified.exe -Algorithm SHA256).Hash.ToLowerInvariant()
Get-Content .\PetitPlanetFpsUnlocker_Unified.exe.sha256
```

- Tự build: `powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1` — không cần Visual Studio. 67/67 test offline: `.\scripts\test.ps1`.

## Sử dụng

1. Chạy tool → chọn ngôn ngữ → tool tự tìm game (không thấy thì bấm **Tự tìm**).
2. Chọn FPS mục tiêu, bật **Tắt VSync** nếu cần.
3. Bấm **Khởi chạy & Mở khóa** — hoặc để Auto-Attach bắt game mở từ HoYoPlay.
4. Bật **Overlay FPS**, kéo tới vị trí ưng ý rồi ghim.

## FAQ

- **FPS vẫn 60?** Bật Tắt VSync và chắc chắn game đang được tool điều khiển.
- **Cần Administrator?** Game chạy elevated — tool phải cùng quyền mới đọc/ghi được bộ nhớ; ETW cũng yêu cầu.
- **Diệt virus báo?** Heuristic với `WriteProcessMemory`. Mã nguồn trong `src/`, tự build được.
- **Game cập nhật xong báo sai mẫu?** Tool từ chối ghi thay vì đoán — hành vi đúng. Mở Issue kèm `diagnostics.log`.

Cấu hình đầy đủ nằm trong `config.ini` cạnh exe (tự chuyển sang `%LOCALAPPDATA%` nếu thư mục chỉ đọc); log tại `%LOCALAPPDATA%\PetitPlanetFpsUnlocker\diagnostics.log`.

## Ghi công

Tác giả **TunAnh0711** — giấy phép [MIT](LICENSE).
