# EXELITY v0.1.0 Beta

**EXELITY**, [Darner](https://codefloe.com/darner/darner) (`v2026.12.03.01`, commit `bd0de0c`) ve Foxhound uyumluluk katmanı üzerine geliştirilmiş, doğrulanmış **Performance-03** motorunu ve modern yerel **WPF** koyu arayüzünü içeren açık kaynak, taşınabilir Windows performans dağıtımıdır.

> English documentation: [README.md](README.md) · Installation Guide: [docs/INSTALL.md](docs/INSTALL.md) · GitHub: https://github.com/Exelitys/Exelity-TR

---

## v0.1.0 Beta Öne Çıkan Özellikler

- **Modern Yerel WPF Başlatıcı (`EXELITY.exe`, ~198 KB, .NET Framework 4.8)**:
  - Ek çalışma zamanı kurulumu gerektirmez (Windows 10/11 üzerinde yerel çalışır), Per-Monitor V2 DPI ölçekleme destekler, düşük RAM/CPU tüketir.
  - Beş tam işlevsel sekme: **Ana Sayfa**, **Ayarlar**, **Performans**, **Günlükler** ve **Hakkında** + anlık **Türkçe / English** dil geçişi.
  - **Canlı Donanım Algılama**: Gerçek işlemci, DXGI ekran kartı ve 4 GB üstü doğru VRAM, RAM + DDR + MHz ve gerçek Windows yapı numarasını (`RtlGetVersion`) otomatik okur; sistem uyumluluk durumunu gösterir.
  - **Akıllı Performans Profilleri** (`Düşük`, `Dengeli`, `Yüksek`, `Ultra`): Donanımınıza göre otomatik profil önerir, gerçek runtime parametrelerine bağlanır; desteklenmeyen donanımlarda ilgili seçenekleri gerekçesiyle birlikte devre dışı bırakır.
  - **Performans Sekmesi ve F4 Overlay**: `DARNER_BENCH_CSV` kare verilerinden gerçek frametime grafiği, canlı CPU/RAM, gerçek NVIDIA NVML GPU kullanımı/sıcaklığı/VRAM (desteklenmeyen sensörlerde sahte veri üretmez, `Kullanılamıyor` yazar) ve oyun içi **`F4`** ile açılıp kapanabilen hafif katman (`Kapalı`, `Basit`, `Detaylı`).
  - **Kayıt Korumalı Hızlı İşlemler**: Ayarları sıfırlama, onaylı önbellek temizleme (**oyun kayıtlarını kesinlikle silmez**), tek tıkla kayıt yedekleme ve veri klasörünü açma.
- **Korunan Performance-03 Motor Optimizasyonları**:
  - RTX 4060 8 GB üzerinde doğrulanmış dinamik VRAM bütçesi, doku VRAM'inde `-1,92 GB` düşüş, Shared GPU Memory'de `-1,11 GB` düşüş, D3D12 komut listesi beklemesinin giderilmesi (`waitC` `14,39 ms → 0,00 ms`), hibrit P-Core/E-Core PSO zamanlama düzeltmesi ve Zero-Copy HUDless 2× DLSS Frame Generation.
- **%100 Taşınabilir ve Temiz Paket**:
  - Sabit bilgisayar yolu içermez. Kayıt, önbellek, ayar, yedek ve günlükleri `.\data\` altında (salt okunur klasördeyse `%LOCALAPPDATA%\EXELITY`) saklar.
  - Her oturum öncesi otomatik kayıt yedeği ve tekil oturum kilidi içerir.
  - Oyun dosyası, telifli oyun logosu/arka planı veya dağıtım izni olmayan NVIDIA/AMD/Microsoft SDK DLL'leri **içermez**.

---

## Doğrulanmış Performans Sonuçları (Referans Donanım)

Görünür masaüstü oturumunda (**Intel Core i5-14400F, 16 GB DDR4-3200, NVIDIA RTX 4060 8 GB, Windows 11 Pro 26200, NVMe SSD**) aynı sahnede (`1920×1080` çıkış, Yarı Doku, `DARNER_HW_RT=0`) ölçülmüştür. Sonuçlar donanım, sürücü ve sahneye göre değişir; garanti edilen sabit FPS verilmez.

| Sürüm ve Mod | İç → Çıkış Çözünürlüğü | Gerçek FPS | Ekrana Sunulan FPS | %1 Low (Gerçek / Sunulan) | P99 Frametime | Doku VRAM | Shared GPU |
|---|---|---:|---:|---:|---:|---:|---:|
| Orijinal Darner (`bd0de0c`, FG Kapalı) | `960×540 → 1080p` | `18,65` | `18,65` | `10,57` | `85,13 ms` | `2.752 MB` | `2.648 MB` |
| **EXELITY Performance-03 (FG Kapalı)** | `960×540 → 1080p` | **`23,15` (+%24,2)** | `23,15` | `11,36` | `78,58 ms` | **`832 MB`** | **`1.534 MB`** |
| **EXELITY Performance-03 + DLSS FG 2× (Perf)** | `960×540 → 1080p` | `18,15` | **`36,31`** | `16,24 / 32,48` | **`58,06 ms`** | VRAM güvenli | `0` adet >100 ms kare |
| **EXELITY Performance-03 + DLSS FG 2× (Kalite)** | `1280×720 → 1080p` | `17,97` | **`35,94`** | `16,02 / 32,04` | **`59,37 ms`** | VRAM güvenli | `0` adet >100 ms kare |

---

## Sistem Gereksinimleri

- **İşletim Sistemi**: 64-bit Windows 11 (önerilen) veya Windows 10 2004+ (Shader Model 6.6+ için `runtime\D3D12\D3D12Core.dll` D3D12 Agility SDK gerektirir).
- **İşlemci**: 6+ çekirdekli x86-64 (Intel 12.–14. Nesil P-Core/E-Core ve modern AMD Ryzen için optimize edildi).
- **RAM**: En az 16 GB (Yüksek/Ultra profiller için 32 GB önerilir); yeterli Windows sanal bellek (pagefile) bulunan SSD.
- **Ekran Kartı**: Direct3D 12 Shader Model 6.6+ destekli en az 8 GB VRAM.
  - **DLSS**: NVIDIA GeForce RTX 20/30/40/50 + kullanıcı tarafından sağlanan NVIDIA Streamline DLL'leri.
  - **DLSS Frame Generation 2×**: NVIDIA GeForce RTX 40/50 + kullanıcı tarafından sağlanan Streamline FG DLL'leri.
  - **NVIDIA Dışı Kartlar**: Yerleşik FidelityFX ölçekleme kullanılır; DLSS/FG/Reflex seçenekleri açıklamasıyla devre dışı bırakılır.

---

## Hızlı Kurulum

Ayrıntılı rehber için [docs/INSTALL.tr.md](docs/INSTALL.tr.md) dosyasına bakın.

1. `EXELITY-v0.1.0-beta` klasörünü yazılabilir bir dizine çıkarın (örn. `C:\Games\EXELITY\`).
2. *(İsteğe bağlı — NVIDIA DLSS / Frame Generation 2× için)* NVIDIA Streamline DLL dosyalarını `.\streamline\` klasörüne koyun (`streamline\README.txt` içine bakın) veya başlatıcı içinden klasörü seçin.
3. **`EXELITY.exe`** uygulamasını açın, yasal olarak sahip olduğunuz oyun `.exe` dosyasını seçin, profilinizi belirleyin ve **`OYUNU BAŞLAT`** düğmesine tıklayın.
4. Oyun içinde **`F4`** tuşu ile performans göstergesini açıp kapatabilirsiniz.

---

## Bilinen Sorunlar (Beta)

- Önbelleğe alınmamış yeni bölgelerde zaman zaman kısa süreli takılmalar (drop) görülebilir.
- Windows 10 sistemlerde yerleşik `d3d12.dll` Shader Model 6.5 ile sınırlı olduğundan `runtime\D3D12\D3D12Core.dll` (D3D12 Agility SDK) eklenmelidir.
- 8 GB VRAM ekran kartlarında `Tam` doku kalitesi veya `1440p`/`4K` çözünürlükler VRAM taşmasına yol açabilir; 8 GB için `Dengeli` profil (`1080p` + `Yarı Doku`) önerilir.
- Donanımsal Ray Tracing (`DARNER_HW_RT`) 8 GB VRAM kararlılığı için varsayılan olarak kapalıdır.

---

## Lisans ve Kaynak Kodu

EXELITY, **GNU General Public License v3.0 veya sonrası (`GPL-3.0-or-later`)** ile lisanslanmıştır.
Tam kaynak kodları `source/` klasöründe yer alır:
- `source/launcher/` — Tam C# / WPF başlatıcı kaynak kodu ve `build.ps1`
- `source/darner-bd0de0c.zip` — Upstream Darner temel kaynak paketi
- `source/exelity-performance-03.patch` — EXELITY Performance-03 yama dosyası
- `source/Cargo.lock` — Rust bağımlılık kilidi

Bkz: [LICENSE](LICENSE), [CREDITS.md](CREDITS.md) ve [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
Hata bildirimleri ve geri bildirim: https://github.com/Exelitys/Exelity-TR/issues
