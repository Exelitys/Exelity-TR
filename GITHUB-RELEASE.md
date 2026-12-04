# EXELITY v0.1.0 Beta (Pre-release)

**Repository:** https://github.com/Exelitys/Exelity-TR  
**Tag:** `v0.1.0-beta`  
**Engine Base:** EXELITY Performance-03 (Darner `v2026.12.03.01` / `bd0de0c`, `GPL-3.0-or-later`)  
**Engine Binary SHA256:** `C3C36A1B274B7206F945ED61061F791A9BC2F532A13B36D21388B622BC1B5B8E`

---

## Türkçe Sürüm Notları

### Öne Çıkan Özellikler
- **Yeni Yerel WPF Başlatıcı (`EXELITY.exe`):** `.NET Framework 4.8` üzerinde harici kurulum gerektirmeden çalışan, siyah/antrasit/turuncu temalı 5 sekmeli modern arayüz (**Ana Sayfa**, **Ayarlar**, **Performans**, **Günlükler**, **Hakkında**) ve anlık **Türkçe / English** dil geçişi.
- **Canlı Donanım Algılama ve Akıllı Profiller:** WMI + DXGI + `RtlGetVersion` ile gerçek CPU, GPU, 4 GB+ doğru VRAM, RAM+DDR+MHz ve Windows yapı numarası algılama; `Düşük`, `Dengeli`, `Yüksek`, `Ultra` profilleri ve desteklenmeyen donanımlarda açıklamalı özellik kilitleme.
- **Otomatik Uyumlu Önbellek Yeniden Kullanımı & İlk Kurulum Preload Sistemi:** Mevcut uyumlu Darner/P03 pipeline önbelleklerini (`>= 300 MB`) silmeden/kopyalamadan otomatik bağlar; ilk kurulumda gerçek ilerleme çubuklu `Preload` penceresi ile soğuk önbellek kaynaklı siyah 3D ekran ve derleme donmalarını önler.
- **Kayıt Korumalı Eski Sürüm İçe Aktarma & Hızlı İşlemler:** Eski P03/Darner save ve ayarlarını kaynak dosyaları silmeden kopyalar; önbellek temizleme işlemi kayıtları asla silmez.
- **Canlı Telemetri & `F4` Overlay:** `DARNER_BENCH_CSV` tabanlı gerçek frametime grafiği, Win32 CPU/RAM, NVIDIA NVML GPU kullanım/sıcaklık/VRAM okuması ve oyun içi `F4` kısayollu tıklama geçirgen HUD.

### Doğrulanmış Performans Sonuçları (i5-14400F · 16 GB DDR4-3200 · RTX 4060 8 GB · Win 11 Pro)
Gerçek FPS ve Frame Generation dahil ekrana sunulan FPS değerleri ayrı ölçülmüştür (`1920×1080` çıkış, Yarı Doku, `DARNER_HW_RT=0`; donanıma ve sahneye göre değişir, sabit FPS garanti edilmez):

| Mod | İç → Çıkış | Gerçek FPS | Ekrana Sunulan FPS (FG Dahil) | %1 Low (Gerçek / Sunulan) | P99 Frametime | Doku VRAM | Shared GPU |
|---|---|---:|---:|---:|---:|---:|---:|
| Orijinal Darner (`bd0de0c`, FG Kapalı) | `960×540 → 1080p` | `18,65` | `18,65` | `10,57` | `85,13 ms` | `2.752 MB` | `2.648 MB` |
| **EXELITY Performance-03 (FG Kapalı)** | `960×540 → 1080p` | **`23,15` (+%24,2)** | `23,15` | `11,36` | `78,58 ms` | **`832 MB`** | **`1.534 MB`** |
| **EXELITY Performance-03 + DLSS FG 2× (Perf)** | `960×540 → 1080p` | `18,15` | **`36,31`** | `16,24 / 32,48` | **`58,06 ms`** | VRAM güvenli | `0` adet >100 ms |
| **EXELITY Performance-03 + DLSS FG 2× (Kalite)** | `1280×720 → 1080p` | `17,97` | **`35,94`** | `16,02 / 32,04` | **`59,37 ms`** | VRAM güvenli | `0` adet >100 ms |

### Bilinen Beta Sınırlamaları
- Gerçek oyun testlerinde genel deneyim akıcı olmakla birlikte, yeni/önbelleksiz alanlara geçerken zaman zaman anlık takılmalar (drop) yaşanabilir.
- İlk defa kuran kullanıcıların ilk açılıştan önce **Preload** ile shader/pipeline önbelleğini hazırlaması gerekir.
- NVIDIA Streamline/DLSS/Reflex DLL'leri, Microsoft D3D12 Agility SDK (Win10) ve oyun dosyaları bu pakete dahil edilmez; resmi kurulum adımları [docs/INSTALL.tr.md](docs/INSTALL.tr.md) içindedir.

---

## English Release Notes

### Highlights
- **New Native WPF Launcher (`EXELITY.exe`):** Lightweight `.NET Framework 4.8` native dark UI with 5 full tabs (**Home**, **Settings**, **Performance**, **Logs**, **About**) and instant **English / Türkçe** switching.
- **Live Hardware Detection & Smart Profiles:** Real DXGI VRAM (>4 GB accurate), WMI CPU/RAM+MHz, and `RtlGetVersion` OS detection with auto-recommended `Low / Balanced / High / Ultra` profiles and hardware gating.
- **Compatible Cache Auto-Reuse & First-Time Preload:** Automatically reuses compatible existing Darner/P03 pipeline caches (`>= 300 MB`) without copying/deleting; offers a real-progress `Preload` dialog on clean installs to prevent cold-cache black 3D world rendering and stalls.
- **Non-Destructive Legacy Import & Save-Safe Quick Actions:** Copies legacy saves/settings without touching source files; cache clearing never deletes saves.
- **Live Telemetry & `F4` Overlay:** Real `DARNER_BENCH_CSV` frametime chart, Win32 CPU/RAM, NVIDIA NVML GPU %/Temp/VRAM (`N/A` if unsupported), and click-through `F4` in-game overlay.

### Verified Benchmarks (i5-14400F · 16 GB DDR4-3200 · RTX 4060 8 GB · Win 11 Pro)
Real rendered FPS and Frame Generation displayed FPS are reported separately (`1920×1080` output, Half Textures, `DARNER_HW_RT=0`; results vary by system and scene — no fixed FPS is guaranteed):

| Mode | Internal → Output | Real FPS | Displayed FPS (incl. FG) | 1% Low (Real / Disp.) | P99 Frametime | Texture VRAM | Shared GPU |
|---|---|---:|---:|---:|---:|---:|---:|
| Upstream Darner (`bd0de0c`, FG Off) | `960×540 → 1080p` | `18.65` | `18.65` | `10.57` | `85.13 ms` | `2,752 MB` | `2,648 MB` |
| **EXELITY Performance-03 (FG Off)** | `960×540 → 1080p` | **`23.15` (+24.2%)** | `23.15` | `11.36` | `78.58 ms` | **`832 MB`** | **`1,534 MB`** |
| **EXELITY Performance-03 + DLSS FG 2× (Perf)** | `960×540 → 1080p` | `18.15` | **`36.31`** | `16.24 / 32.48` | **`58.06 ms`** | VRAM-safe | `0` frames >100 ms |
| **EXELITY Performance-03 + DLSS FG 2× (Quality)** | `1280×720 → 1080p` | `17.97` | **`35.94`** | `16.02 / 32.04` | **`59.37 ms`** | VRAM-safe | `0` frames >100 ms |

### Known Beta Limitations
- Occasional traversal or uncached-area frame drops can still occur during gameplay.
- First-time users on a clean PC should run the built-in **Preload** before first gameplay to avoid cold-cache compilation stalls.
- NVIDIA Streamline/DLSS/Reflex DLLs, Microsoft D3D12 Agility SDK (Windows 10), and game files are **not** bundled. Official acquisition steps are documented in [docs/INSTALL.md](docs/INSTALL.md).

---

## License, Source & Verification

Licensed under **GPL-3.0-or-later**. Complete buildable corresponding source (`source/launcher/`, `source/darner-bd0de0c.zip`, `source/exelity-performance-03.patch`, `source/Cargo.lock`), `LICENSE`, `CREDITS.md`, `THIRD-PARTY-NOTICES.md`, and `SHA256SUMS.txt` are included in `EXELITY-v0.1.0-beta-win64.zip`.

Issues & hardware feedback: https://github.com/Exelitys/Exelity-TR/issues
