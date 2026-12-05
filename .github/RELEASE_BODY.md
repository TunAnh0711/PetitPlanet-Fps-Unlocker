Petit Planet FPS Unlocker v1.3.2
星布谷地帧率解锁工具 v1.3.2

Mở khóa FPS cho **Petit Planet (星布谷地)** trên Windows — bản **Global (Cognosphere)** lẫn **CN (miHoYo)**. **100% external memory, không inject DLL.**

> [!WARNING]
> Công cụ bên thứ ba, không liên kết với miHoYo / HoYoverse / Cognosphere. Can thiệp bộ nhớ game online có rủi ro theo ToS — tự cân nhắc.

---

## Có gì mới trong v1.3.2

- **Phiên bản 1.3.2**: đồng bộ giao diện, logo header mới, DPI cao, mở rộng kiểm thử UI/Win32, dọn cấu hình và gói phát hành một file `.exe` duy nhất.
- **Logo header mới**: thay bằng wordmark `PETIT PLANET` kèm mầm xanh trong khung pill kem đồng bộ cạnh tiêu đề `Petit Planet FPS`.
- **Ô nhập FPS bo tròn (`CozyField`)**: ô số mục tiêu FPS ở màn hình chính dùng khung bo tròn liền mạch với thẻ pastel xanh bạc hà.
- **Tỉ lệ DPI cao (100% / 125% / 150%)**: toàn bộ trang trí vẽ tay trên màn hình chính và `CozyToggleCard` scale đồng bộ theo DPI màn hình.
- **Dọn `OverlayCorner` & một `.exe` duy nhất**: không còn ghi key cũ `OverlayCorner` vào `config.ini` (vẫn âm thầm bỏ qua khi đọc file cũ không báo cảnh báo); chỉ phát hành duy nhất `PetitPlanetFpsUnlocker.exe` + `.sha256`.
- **73/73 bài kiểm thử offline**: bổ sung 6 bộ test tự động cho `SettingsForm`, `CozyDropdown`, vòng đời `RegisterHotKey`/`WM_HOTKEY`, dọn `OverlayCorner`, bố cục DPI 100%/125%/150% và HUD theo DPI.

---

## Tải về

- `PetitPlanetFpsUnlocker.exe` — một file duy nhất, font + ảnh nhúng sẵn (~792 KB).
- `PetitPlanetFpsUnlocker.exe.sha256` — đối chiếu trước khi chạy:

```powershell
(Get-FileHash .\PetitPlanetFpsUnlocker.exe -Algorithm SHA256).Hash.ToLowerInvariant()
Get-Content .\PetitPlanetFpsUnlocker.exe.sha256
```

**Yêu cầu:** Windows 10/11 64-bit, quyền Administrator, .NET Framework 4.8 (có sẵn trên Windows).

SmartScreen cảnh báo? **More info → Run anyway** — tool không ký số thương mại.

---

## Dùng nhanh

1. Chạy tool → chọn ngôn ngữ → tool tự tìm game qua HoYoPlay.
2. Chọn FPS mục tiêu, bật **Tắt VSync** nếu cần.
3. Bấm **Khởi chạy & Mở khóa** — hoặc để Auto-Attach bắt game mở từ ngoài.
4. Bật **Overlay FPS** để xem FPS thật ngay trong game; kéo tới vị trí ưng ý rồi ghim.

Chi tiết đầy đủ: [README](../README.md).
