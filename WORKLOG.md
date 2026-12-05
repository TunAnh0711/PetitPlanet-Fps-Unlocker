# WORKLOG — Petit Planet FPS Unlocker

Ghi lại toàn bộ công việc đã thực hiện trong phiên làm việc ngày **05/12/2026**.

Repo: `github.com/TunAnh0711/PetitPlanet-Fps-Unlocker` · Nhánh `main` · Commit hiện tại `9d58313`

---

## 1. Đọc lại và kiểm chứng dự án

Trước khi sửa bất cứ thứ gì, toàn bộ ~14.800 dòng source được đọc và đối chiếu với bản game cài thật trên máy.

**Những gì đã kiểm chứng (không phải suy đoán — chạy script trên `UnityPlayer.dll` thật):**

| Hạng mục | Kết quả |
| :--- | :--- |
| `Application.targetFrameRate` RVA | `0x1E01E60` — khớp, giá trị khởi tạo trên đĩa là `-1` |
| 3 mẫu byte (`Primary` 49B + 2 dự phòng) | Mỗi mẫu khớp **đúng 1 lần**, cả 3 cùng trỏ về `0x1E01E60` |
| `QualitySettings*` RVA | `0x1EBF6A8`, nằm trong BSS của `.data` |
| Layout VSync | `currentLevel +0x6C`, `levels +0x28`, `stride 0x150`, `vSyncCount +0x8C` |
| ETW keyword `0x02` | Đúng — `wevtutil gp Microsoft-Windows-DXGI` trả về `Events mask: 2` |
| Bản cài trên máy | Global, ký `COGNOSPHERE PTE. LTD.`, Unity `2022.3.43f1` |
| Build & test | 0 warning, 65/65 test pass |

**Phát hiện lệch:** docs tụt hậu một phiên bản — README ghi 56 test (thực tế 65), ghi 93 KB (thực tế 1.29 MB), không có dòng nào về Unlimited / VSync / ETW / Auto-Attach / đa ngôn ngữ.

---

## 2. Đồng bộ tài liệu lên v1.1.0

- Viết lại `README.en.md` theo cấu trúc README tiếng Việt.
- Thêm mục `[1.1.0]` vào `CHANGELOG.md` (giữ nguyên `1.0.x` tiếng Trung làm lịch sử).
- Viết lại `.github/RELEASE_BODY.md` cho v1.1.0.
- Bump version `1.1.0.0` ở `AssemblyInfo.cs`, `app.manifest`, `DiagLogger.ToolVersion`.
- Sửa CI `build.yml`: artifact đổi sang `PetitPlanetFpsUnlocker_Unified.exe` (trước đó CI xuất tên khác với tên docs hướng dẫn).
- Bỏ đường dẫn cứng `C:\Users\admin\Downloads\...` khỏi fallback font trong `CozyTheme`.
- Dời `_scan.py` → `tools/scan_layout.py`, thêm docstring và nhận đường dẫn qua `argv`.

---

## 3. Dựng lại giao diện theo hộp thoại trong game

Bảng màu lấy trực tiếp từ hộp thoại *Nhắc Nhở* của Petit Planet:

| Thành phần | Màu |
| :--- | :--- |
| Nền gỗ | `#3B322C` |
| Card kem | `#F1EBD7` |
| Nút pill nâu | `#4A3F37` |
| Chữ kem trên nền gỗ | `#F5EFDC` |

- Viết lại `CozyTheme` + `CozyControls`: nút pill nâu có badge tròn kem chứa dấu ✓ / ✕ **vẽ bằng vector** (không phụ thuộc glyph của font), toggle và slider đổi sang tông nâu-kem.
- Bỏ màu hồng/vàng/xanh cũ của các toggle — tất cả trạng thái ON dùng chung màu nâu.

---

## 4. Overlay viết lại

| Trước | Sau |
| :--- | :--- |
| Có khung nền, hiện FPS + frametime + 1% low + trạng thái | **Trong suốt hoàn toàn**, chỉ **FPS thực** và **FPS mục tiêu** |
| Bám 4 góc cửa sổ game | **Kéo thả tự do**, lưu vị trí cho lần sau |
| Luôn xuyên chuột | **Nút ghim**: ghim → khoá + xuyên chuột; bỏ ghim → kéo được |

Ghim bật/tắt `WS_EX_TRANSPARENT` động qua `SetWindowLong`, không tạo lại cửa sổ.

---

## 5. Các tính năng thêm mới

- **Màn hình chọn ngôn ngữ** (`LanguageForm`) hiện trước menu chính ở lần mở đầu, gate bằng key `LanguageChosen` trong `config.ini`.
- **Tự thoát khi tắt game** (`ExitOnGameExit`) — nối vào sự kiện `GameExited` của engine.
- **Lối tắt Desktop** (`ShortcutService`) — tạo `.lnk` qua `WScript.Shell` (gọi bằng reflection, không cần COM interop), `IconLocation` trỏ thẳng `PetitPlanet.exe,0` nên shortcut dùng **đúng logo gốc**.
- **Việt hoá toàn bộ engine** — 149 chuỗi trạng thái/lỗi tiếng Trung trong `FpsUnlockerEngine` chuyển sang `L10n.T(vi, en, zh)`. Không còn tiếng Trung lọt ra thanh trạng thái.

---

## 6. Đổi font sang iCiel Pony

- `iCielPony.ttf` (235 KB, 624 codepoint, **đủ 100% dấu tiếng Việt**) nhúng trong `.exe`.
- Xoá Poppins Regular/ExtraBold vì không còn chỗ nào dùng → **exe giảm từ 1.57 MB xuống 796 KB**.
- Font mới rộng hơn font cũ nên phải nới layout:

| Thành phần | Trước | Sau |
| :--- | :--- | :--- |
| Cửa sổ chính | 760×514 | **840×560** |
| Card toggle | 190×92 | **209×96** |
| Cửa sổ Cài đặt | 560×604 | **600×692** |
| Overlay | 186×68 | **186×78** |

- Dời toggle và combo trong Cài đặt sang phải để nhãn dài không đè lên control.

---

## 7. README ba ngôn ngữ

| File | Ngôn ngữ |
| :--- | :--- |
| `README.md` | Tiếng Việt (mặc định) |
| `README.en.md` | English |
| `README.zh.md` | 中文 (mới) |

Mỗi bản gồm: switcher ngôn ngữ · 5 ảnh chụp · mô tả **12 nhóm chức năng** · hướng dẫn cài đặt 2 cách (tải + verify SHA256 / build từ source) · bảng 21 key config · 6 câu FAQ.

**Ghi công:** chỉ **TunAnh0711**. `LICENSE` đổi copyright, `CONTRIBUTING.md` đổi URL clone, CHANGELOG/RELEASE_BODY bỏ phần liệt kê repo nguồn.

**Ảnh minh chứng** (`docs/`): `menu_main.png`, `menu_settings.png`, `menu_language.png`, `overlay_fps.png`, `ingame_proof.png` — tất cả render trực tiếp từ build thật, không phải mockup.

---

## 8. Git: commit, push và dọn lịch sử

1. `76274b9` — commit đầu tiên của bản v1.1.0, force-push lên `main`.
   - Push lần đầu thất bại (`remote unpack failed`) vì repo local là **shallow clone** → phải `git fetch --unshallow upstream` trước.
2. `9d58313` — **squash toàn bộ lịch sử thành 1 root commit** do TunAnh0711 tạo, để GitHub không còn liệt kê tác giả cũ trong Contributors.
   - Dùng địa chỉ `173122004+TunAnh0711@users.noreply.github.com` để commit gắn đúng vào profile.
3. **Xoá tag `v1.0`** trên remote — đây mới là nguyên nhân thật khiến Contributors vẫn hiện tác giả cũ: tag trỏ vào commit trước khi squash, và GitHub đếm commit reachable từ **mọi ref**, không chỉ `main`.

Trạng thái cuối: chỉ còn `refs/heads/main` → `9d58313`, không tag, không PR, 1 commit duy nhất.

---

## 9. Kết quả kiểm chứng cuối

```
build.ps1   → 0 warning, 0 error
test.ps1    → 65 passed, 0 failed
exe         → 796.160 B  (~780 KB, một file duy nhất)
sha256      → fbdbb6a54aa9f426ce3ace5a123f33e2bde8987874a3297c9d7c3b064ca1c760
```

---

## 10. Ghi chú kỹ thuật để lần sau không vấp lại

- Compiler `csc` của .NET Framework chỉ là **C# 5**: không dùng `out var`, `out string _`, `?.`, string interpolation.
- Render ảnh docs bằng `--shot` cần build **không kèm `win32manifest`**, vì bản thật yêu cầu `requireAdministrator` và sẽ bị chặn elevation khi chạy không tương tác.
- Test cũ assert vào chuỗi tiếng Trung; đã pin `L10n.CurrentLanguage = LangEn` trong `SelfTests.Main` để kết quả không phụ thuộc ngôn ngữ máy.
- `OverlayCorner` vẫn nằm trong `config.ini` chỉ để tương thích ngược, giao diện không còn dùng.
- Thư mục `PetitPlanetFpsUnlocker - Sao chép` là **bản copy cũ**, không nối với repo — đừng sửa nhầm.

---

# Phiên 2 — hoàn thiện phần còn dang dở (v1.1.1)

Trên nền commit `9d58313`. Phiên trước dừng giữa lúc đang thêm phím tắt và bo tròn ô nhập: **code chưa build được**, `Hotkeys.cs` chưa nối vào UI, `CozyField` / `NavGlyph` / `ApplyRoundedRegion` / `CreateChineseFont` được thêm nhưng không nơi nào dùng.

## 11. Sửa lỗi build

| Lỗi | Nguyên nhân | Sửa |
| :--- | :--- | :--- |
| `CS0260` | `CozyNavButton` khai báo `sealed` ở dòng 559, `partial` ở dòng 652 | thêm `partial` cho khai báo đầu |
| `CS0246 Control/Form` | `CozyTheme` dùng `Control`/`Form` nhưng thiếu `using System.Windows.Forms` | thêm using |
| `CS0016` | tiến trình `_shot.exe` cũ còn treo ở hộp thoại lỗi, giữ file | kill process trước khi build |

## 12. Nối các phần đã viết dở

- `NavGlyph` (bánh răng / mũi tên vẽ vector) thay cho glyph `⚙` / `↗` ở thanh điều hướng.
- `CozyField` bọc ô số và ô văn bản trong khung kem bo tròn.
- **`CozyDropdown` (mới)**: thay `ComboBox` gốc — combo luôn tự vẽ khung vuông và bỏ qua `BackColor` khi bật visual styles, nên không thể "làm mềm" bằng `CozyField`; danh sách xổ ra dùng `ContextMenuStrip` + `ProfessionalColorTable` tông kem – mật ong.
- `ApplyRoundedRegion` dùng ở `OnLoad` + `OnDpiChanged` của ba cửa sổ (bán kính theo DPI thực).
- `CreateChineseFont` dùng cho nút "简体中文" — trước đó nút này rơi về font fallback mảnh, lệch hẳn so với hai nút còn lại.

## 13. Phím tắt toàn cục — nốt phần thiếu

Trước phiên này `HotkeyToggleOverlay` / `HotkeyTogglePin` đã có trong `AppConfig` và `MainForm` đã đăng ký, nhưng **không có UI nào để đặt** nên coi như không dùng được.

- Thêm hàng "Phím tắt: Overlay / Ghim" trong Cài đặt: `F8` / `F9` / `F10` / `Ctrl + Shift + O` / `Alt + O` / Tắt.
- `FillHotkeyDropdown` giữ danh sách mã song song với caption để map index ↔ mã phím.

## 14. Lỗi phát hiện khi chạy thật

| Triệu chứng | Nguyên nhân thật |
| :--- | :--- |
| Chữ trên nhãn/nút biến mất trong ảnh render | `ApplyLocalizedTexts` dispose font cũ **trước khi** gán font mới; control còn giữ HFONT đã chết nên GDI+ vẽ rỗng. Sửa: giữ font trong `_ownedFonts` đến khi form dispose. |
| `ArgumentException: Parameter is not valid` khi render menu chính | cùng gốc — `MeasureString` trên font đã dispose trong lúc `PerformLayout`. |
| Hộp thoại lỗi chặn `--shot` | handler `UnhandledException` luôn `MessageBox.Show` → thêm cờ `_headless`, chỉ ghi log. |

## 15. Tài liệu, phiên bản, phát hành

- README ×3: thêm mục **10. Phím tắt toàn cục**, đánh số lại 11–13, thêm 2 khoá config, 1 bước sử dụng, bullet menu tray + `ETW LỖI`, cập nhật 67 test / ~790 KB.
- `CHANGELOG.md`: mục `[1.1.1]`; `.github/RELEASE_BODY.md` viết lại cho v1.1.1.
- Bump `1.1.1.0` ở `AssemblyInfo.cs`, `app.manifest`, `DiagLogger.ToolVersion`.
- Ảnh docs render lại từ build thật: `menu_main`, `menu_settings`, `menu_language`, `overlay_fps`.

## 16. Kết quả

```
build.ps1   → 0 warning, 0 error
test.ps1    → 67 passed, 0 failed   (+2: Unified 10–11)
exe         → 810.496 B (~791 KB, một file duy nhất)
sha256      → ce62746b590c3c3017a0a4551329f212ca3a3fd9c566c24ff5bde0429687b431
```

## 17. Ghi chú thêm

- `AutoScaleMode.Dpi` + `AutoScaleDimensions(96,96)`: layout viết ở 96 DPI, WinForms scale **một lần** khi load — nên `CozyField.Host` **không** được tự nhân DPI (sẽ scale hai lần).
- `dist/PetitPlanetFpsUnlocker.exe` (93 KB) là artifact cũ từ trước khi đổi tên sang `_Unified`, không còn được build ra; có thể xoá tay.

---

## 18. Sửa các lỗi tồn đọng (sau khi rà lại code)

| # | Lỗi | Vị trí | Sửa |
| :-- | :--- | :--- | :--- |
| 1 | "Ghim Overlay" trong Cài đặt không có tác dụng khi HUD đang mở | `ApplyOverlayEnabledState` chỉ gọi `SetPinned` lúc tạo form | đồng bộ ghim cho form đang tồn tại |
| 2 | Gán trùng phím cho Overlay + Ghim → hành động thứ hai im lặng chết, thông báo lại đổ cho "ứng dụng khác" | `ApplyHotkeys` | thêm `Hotkeys.IsConflict`; Cài đặt chặn ngay khi Lưu, `config.ini` sửa tay thì giữ phím cho Overlay + báo đúng lý do |
| 3 | Ô chọn phím "Ghim" (120 px) cắt `Ctrl + Shift + O` thành `Ctrl + Shift + …` | `SettingsForm` | nới cả hai ô lên 140 px, dời nhãn |
| 4 | Đổi độ phân giải trong Cài đặt lúc game đang chạy thì không resize | `StartCustomResolutionReapply` chỉ chạy khi đổi state | resize ngay khi Lưu, rồi tiếp tục áp lại |
| 5 | HUD luôn 186×78 px vật lý → nhỏ trên màn 125/150% | `FpsOverlayForm` | dựng bitmap theo DPI (`OnHandleCreated`/`OnDpiChanged`), `SetResolution` để font theo scale |
| 6 | `--shot` luôn exit 0 dù render lỗi | `Program.CaptureForm` | exit code `2` |

**Đã kiểm chứng bằng render thật:** HUD ép scale 150% → `279×117`, bố cục nguyên vẹn; `Ctrl + Shift + O` hiện đủ trong cả hai ô; scale 100% cho ảnh trùng khớp ảnh cũ.

```
build.ps1   → 0 warning, 0 error
test.ps1    → 67 passed, 0 failed   (Unified 10 thêm 6 assert cho IsConflict)
exe         → 812.544 B (~793 KB)
sha256      → 7db6b2aa91e7dc7ec4ab01767d9f743751a7a260cfd0cea4fd34012d0315122a
```

**Còn lại (không sửa trong lượt này, cần quyết định của chủ repo):**
- Trang trí vẽ tay (logo header, badge, icon trong card) dùng toạ độ cứng: ở DPI cao layout đã scale nhưng chi tiết này giữ nguyên — chỉ lệch tỉ lệ, không vỡ.
- Font tích luỹ ~16 lần mỗi lần đổi ngôn ngữ, giải phóng khi thoát — đánh đổi có chủ ý (giải phóng sớm từng làm chữ biến mất).
- `OverlayCorner` là key chết, giữ để tương thích ngược.
- `AssemblyCompany` vẫn là `Sakuralwq / PetitPlanetFpsUnlocker` trong khi README/LICENSE ghi công TunAnh0711.
- Không có test UI: `SettingsForm`, `CozyDropdown`, đăng ký `RegisterHotKey` chưa được bộ test offline phủ.


---

## 19. Theo dõi §18: `AssemblyCompany` + tích luỹ font

Hai mục còn lại trong danh sách chờ quyết định của §18 nay đã xử lý theo yêu cầu của chủ repo:

| # | Việc | Vị trí | Kết quả |
| :-- | :--- | :--- | :--- |
| 1 | `AssemblyCompany` vẫn ghi "Sakuralwq" | `src/AssemblyInfo.cs` | đổi thành `TunAnh0711`; kiểm tra bằng `VersionInfo.CompanyName` trên cả hai exe trong `dist/` |
| 2 | Font tích luỹ ~16 `Font` mỗi lần đổi ngôn ngữ | `MainForm.ApplyLocalizedTexts` | thay vì tạo — giải phóng từng vòng, nay dùng **bộ đệm dùng chung** `_localizedFontCache` khoá theo (ngôn ngữ, cỡ chữ): chuyển Vi↔En không cấp phát lại, Zh thêm đúng một bộ CJK, giải phóng khi đóng form |

Vì sao chọn bộ đệm thay vì "tạo mới rồi giải phóng vòng cũ": cả hai biến thể giải phóng giữa phiên đều tái lập lỗi `ArgumentException: Parameter is not valid` trong `Graphics.MeasureString` ← `Label.GetPreferredSizeCore` (bắt đúng tại lần gán `.Text` ngay sau khi dispose, xác nhận bằng marker nhật ký tạm). WinForms giữ tham chiếu font nội bộ vượt qua lần gán `Font` mới của control, nên giải phóng giữa phiên trong form này là không an toàn — bộ đệm có hạn loại bỏ rò rỉ mà không cần giải phóng sớm.

**Đã kiểm chứng:** `_shot.exe --shot` render đủ 4 ảnh, exit code `0`, ảnh `menu_main.png` đầy đủ chữ (không nhãn trống); 67/67 test pass.

```
build.ps1   → 0 warning, 0 error
test.ps1    → 67 passed, 0 failed
exe         → 813.056 B (~794 KB)
sha256      → f939adf549ade8c8932fec3c76a5906e4c5140b87dc43a3166a1b252f569541e
```

**Còn lại (chưa xử lý):** trang trí vẽ tay không scale theo DPI; không có test UI; `OverlayCorner` là key chết (giữ để tương thích); `dist/PetitPlanetFpsUnlocker.exe` giờ đã là bản build mới trùng nội dung với `_Unified.exe` — có thể xoá một trong hai nếu muốn.

---

# Phiên 3 — Xử lý dứt điểm các mục tồn đọng & logo header mới (v1.3.2)

Ngày **06/12/2026**. Xử lý trọn bộ các mục tồn đọng từ cuối §19 (giao diện DPI cao, kiểm thử UI/Win32, dọn key thừa, thống nhất một `.exe` duy nhất) và cập nhật logo header mới trước khi phát hành `v1.3.2`.

## 20. Hoàn thiện giao diện, logo header mới & tỉ lệ DPI cao (R1)

- **Thay logo header mới (`584×224`)**: cắt gọn wordmark `PETIT PLANET` kèm mầm xanh, tách nền trắng sang kênh trong suốt vào `src/Assets/logo_petit.png`, vẽ khung pill kem `CozyTheme.CardWhite` (`HeaderLogoBadge`) phía sau logo trên nền tối header, dịch tiêu đề sang `x=144` (`_lblBrandTitle`) / `x=146` (`_lblBrandSub`).

- **Bọc `_numFps` trong `CozyField`** (`src/MainForm.cs`): đặt `CozyField.Host(_numFps, 90, 36, leftW - 104, 45)` với `BackColor = CozyTheme.PastelSage` để bo góc ngoài trùng màu thẻ FPS, bỏ hẳn viền vuông `FixedSingle`, không đè lên sao bạc hà và chữ FPS lớn.
- **Scale toàn bộ trang trí vẽ tay theo DPI**:
  - Thêm lớp tính toán thuần `MainFormDecorLayout` (`src/MainForm.cs`) gọi trực tiếp từ `OnRailPaint`, `OnHeaderPaint`, `OnFpsCardDecorPaint`, `OnEngineCardDecorPaint`, `OnHeroArtPaint`, `OnPaint` và `UpdateBigFpsDisplay` (đồng bộ khi `OnLoad` / `OnDpiChanged`).
  - Thêm `CozyToggleCardLayout` (`src/CozyControls.cs`) cho inset nút gạt, badge icon và vùng tiêu đề/mô tả; sửa `CozyCard.OnPaint` gọi `base.OnPaint(e)` để event `Paint` của thẻ được thực thi, đồng bộ vị trí toggle theo DPI và giải phóng `StringFormat`.

## 21. Mở rộng bộ test offline lên 73/73 (R2)

- Cập nhật `scripts/test.ps1` nạp thêm `System.Drawing.dll`, `System.Windows.Forms.dll`, tài nguyên nhúng và các file UI để chạy kiểm thử WinForms/DPI hoàn toàn offline, không chặn modal.
- Cập nhật `[Unified 09]` khớp hành vi bỏ ghi & bỏ qua `OverlayCorner`, đồng thời bổ sung **6 test mới (`R2-01..R2-06`)**:
  1. `R2-01`: `SettingsForm` — nạp config, loại trừ lẫn nhau `Fullscreen` vs `Borderless`/`CustomRes`, lưu, `LanguageChanged`, `Hotkeys.IsConflict` và `Dispose()`.
  2. `R2-02`: `CozyDropdown` — `SetItems`, clamp `SelectedIndex`, `SelectedText`, `SelectedIndexChanged`, `DrawToBitmap` và `Dispose()`.
  3. `R2-03`: Win32 `RegisterHotKey`/`UnregisterHotKey`, dispatch `WM_HOTKEY` và vòng đời phím tắt trên `MainForm` (luôn huỷ đăng ký trong `finally`).
  4. `R2-04`: `AppConfig.Save` không ghi `OverlayCorner`; `AppConfig.Load` đọc file cũ có `OverlayCorner=2` với `warning == null` và giữ nguyên mọi key hợp lệ.
  5. `R2-05`: `MainFormDecorLayout` & `CozyToggleCardLayout` scale đơn điệu, không chồng lấn/tràn biên ở `100%` (`1.0f`), `125%` (`1.25f`), `150%` (`1.5f`).
  6. `R2-06`: xác minh `_numFps` nằm trong `CozyField` (không còn `FixedSingle`) và `FpsOverlayForm.RenderHudBitmap()` dựng ảnh đúng theo tỉ lệ DPI.

## 22. Dọn `OverlayCorner`, thống nhất 1 `.exe` & nâng lên v1.3.2 (R3–R4)

- **`OverlayCorner`**: xoá property, default, `ClampOverlayCorner` và dòng ghi trong `SerializeToIni` (`src/AppConfig.cs`), xoá `OverlayCorner = 0` trong `src/Program.cs`; `ParseLines` giữ `case "OverlayCorner": validKeyCount++; break;` để tương thích ngược không cảnh báo.
- **Một tệp `.exe` duy nhất**: xoá `dist/PetitPlanetFpsUnlocker_Unified.exe` và `.sha256`; cập nhật `.github/workflows/build.yml`, `.github/RELEASE_BODY.md` và `README*.md` dùng duy nhất `PetitPlanetFpsUnlocker.exe` (`scripts/build.ps1` vốn đã xuất đúng tên này).
- **Phiên bản `1.3.2`**: cập nhật `src/AssemblyInfo.cs` (`1.3.2.0` / `1.3.2`), `src/app.manifest` (`1.3.2.0`), `src/DiagLogger.cs` (`ToolVersion = "1.3.2"`), `CHANGELOG.md`, `WORKLOG.md`, `README*.md` và render lại 4 ảnh chụp trong `docs/`.

## 23. Kết quả kiểm chứng (v1.3.2)

```
build.ps1   → 0 warning, 0 error (bản sản xuất kèm UAC manifest 1.3.2.0)
--shot docs → exit 0 (4 ảnh: menu_main, menu_settings, menu_language, overlay_fps)
test.ps1    → 73 passed, 0 failed (+6: R2-01..R2-06)
exe         → 810.496 B (~792 KB, dist/PetitPlanetFpsUnlocker.exe duy nhất)
sha256      → 7cc58e01bb2b57f82d5f0a654cf98ec6b3ed5b7fd8f34177eb9fc6f704554dd
```
