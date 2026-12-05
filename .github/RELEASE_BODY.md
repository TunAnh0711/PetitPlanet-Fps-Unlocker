Petit Planet FPS Unlocker v1.3.0
星布谷地帧率解锁工具 v1.3.0

Mở khóa FPS cho **Petit Planet (星布谷地)** trên Windows — bản **Global (Cognosphere)** lẫn **CN (miHoYo)**. **100% external memory, không inject DLL.**

> [!WARNING]
> Công cụ bên thứ ba, không liên kết với miHoYo / HoYoverse / Cognosphere. Can thiệp bộ nhớ game online có rủi ro theo ToS — tự cân nhắc.

---

## Có gì mới trong v1.3.0

- **Phiên bản 1.3.0**, thuộc tính file ghi công **TunAnh0711**.
- **README mới gọn hơn ~60%** cho cả ba ngôn ngữ (vi/en/zh).
- **Ảnh chụp giao diện mới** render lại từ bản build thật.
- **Sửa tích luỹ font**: đổi ngôn ngữ nhiều lần không còn tăng dần số font giữ trong bộ nhớ.
- Tổng hợp từ 1.1.1: phím tắt toàn cục (`F8/F9/F10/Ctrl+Shift+O/Alt+O`), ghim overlay từ Cài đặt, chặn trùng phím tắt, HUD scale theo DPI, đổi độ phân giải áp dụng ngay.

---

## Tải về

- `PetitPlanetFpsUnlocker_Unified.exe` — một file duy nhất, font + ảnh nhúng sẵn (~794 KB).
- `PetitPlanetFpsUnlocker_Unified.exe.sha256` — đối chiếu trước khi chạy:

```powershell
(Get-FileHash .\PetitPlanetFpsUnlocker_Unified.exe -Algorithm SHA256).Hash.ToLowerInvariant()
Get-Content .\PetitPlanetFpsUnlocker_Unified.exe.sha256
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
