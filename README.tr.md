<p align="center">
  <img src="docs/assets/banner.png" alt="EXELITY Performance Runtime v0.1.0 Beta" width="100%"/>
</p>

<p align="center">
  <strong>🌐 Dil / Language:</strong> &nbsp;
  <a href="README.md"><strong>🇬🇧 English</strong></a> &nbsp;|&nbsp;
  <strong>🇹🇷 Türkçe</strong>
</p>

<p align="center">
  <a href="https://github.com/Exelitys/Exelity-TR/releases/tag/v0.1.0-beta"><img src="https://img.shields.io/github/v/release/Exelitys/Exelity-TR?include_prereleases&style=for-the-badge&color=FF7B1C&label=S%C3%BCr%C3%BCm" alt="Sürüm"/></a>
  <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-1F2430?style=for-the-badge" alt="Windows 10/11 x64"/>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/Exelitys/Exelity-TR?style=for-the-badge&color=28CC71&label=Lisans" alt="GPL-3.0-or-later"/></a>
  <a href="https://github.com/Exelitys/Exelity-TR/releases"><img src="https://img.shields.io/github/downloads/Exelitys/Exelity-TR/total?style=for-the-badge&color=FF7B1C&label=%C4%B0ndirme" alt="İndirme"/></a>
</p>

<p align="center">
  <a href="https://github.com/Exelitys/Exelity-TR/releases/download/v0.1.0-beta/EXELITY-v0.1.0-beta-win64.zip">
    <img src="https://img.shields.io/badge/%E2%AC%87%EF%B8%8F%20EXELITY%20v0.1.0%20BETA%20%C4%B0ND%C4%B0R%20(Win64%20Ta%C5%9F%C4%B1nabilir%20ZIP)-FF7B1C?style=for-the-badge" alt="EXELITY v0.1.0 Beta İndir"/>
  </a>
</p>

<p align="center">
  <a href="https://github.com/Exelitys/Exelity-TR/releases/tag/v0.1.0-beta">Sürüm Notları &amp; SHA256</a> ·
  <a href="docs/INSTALL.tr.md">Kurulum Rehberi</a> ·
  <a href="docs/INSTALL.md">Installation Guide (EN)</a> ·
  <a href="https://github.com/Exelitys/Exelity-TR/issues">Hata Bildir / Öneri</a>
</p>

---

**EXELITY**, [Darner](https://codefloe.com/darner/darner) (`v2026.12.03.01`, commit `bd0de0c`) ve Foxhound uyumluluk katmanı üzerine geliştirilmiş; doğrulanmış **Performance-03** motorunu ve 8 GB VRAM / 16 GB RAM sistemlere odaklanan modern yerel **WPF** başlatıcıyı bir araya getiren açık kaynak, taşınabilir Windows performans dağıtımıdır.

---

## Ölçülmüş Performans Farkları — Performance-03 vs Orijinal Darner

<p align="center">
  <img src="docs/assets/benchmark-chart.svg" alt="EXELITY Performance-03 ve Orijinal Darner Performans Karşılaştırma Grafiği" width="100%"/>
</p>

Görünür masaüstü oturumunda (**Intel Core i5-14400F, 16 GB DDR4-3200, NVIDIA RTX 4060 8 GB, Windows 11 Pro 26200, NVMe SSD**) aynı sahnede (`1920×1080` çıkış, Yarı Doku, `DARNER_HW_RT=0`) ölçülmüştür. **Gerçek FPS** ve **Frame Generation dahil ekrana sunulan FPS** ayrı gösterilmektedir; sonuçlar donanım, sürücü ve sahneye göre değişir, sabit FPS garanti edilmez.

| Sürüm ve Mod | İç → Çıkış Çözünürlüğü | Gerçek FPS | Ekrana Sunulan FPS (FG Dahil) | %1 Low (Gerçek / Sunulan) | P99 Frametime | Doku VRAM | Shared GPU |
|---|---|---:|---:|---:|---:|---:|---:|
| Orijinal Darner (`bd0de0c`, FG Kapalı) | `960×540 → 1080p` | `18,65` | `18,65` | `10,57` | `85,13 ms` | `2.752 MB` | `2.648 MB` |
| **EXELITY Performance-03 (FG Kapalı)** | `960×540 → 1080p` | **`23,15` (+%24,2)** | `23,15` | `11,36` | `78,58 ms` | **`832 MB`** | **`1.534 MB`** |
| **EXELITY Performance-03 + DLSS FG 2× (Perf)** | `960×540 → 1080p` | `18,15` | **`36,31`** | `16,24 / 32,48` | **`58,06 ms`** | VRAM güvenli | `0` adet >100 ms |
| **EXELITY Performance-03 + DLSS FG 2× (Kalite)** | `1280×720 → 1080p` | `17,97` | **`35,94`** | `16,02 / 32,04` | **`59,37 ms`** | VRAM güvenli | `0` adet >100 ms |

---

## Başlatıcı Ekran Görüntüleri (Yerel WPF · Kişisel Yol İçermez)

<p align="center">
  <img src="docs/assets/screenshot-home-tr.png" alt="EXELITY Başlatıcı Ana Sayfa" width="96%"/>
</p>

<details>
<summary><strong>Diğer Ekran Görüntüleri (Performans Telemetrisi ve Ayarlar / Preload Sekmeleri)</strong></summary>

<p align="center">
  <img src="docs/assets/screenshot-performance.png" alt="EXELITY Performans Telemetri Sekmesi" width="96%"/>
</p>
<p align="center">
  <img src="docs/assets/screenshot-settings.png" alt="EXELITY Ayarlar, Preload ve Eski Sürüm İçe Aktarma Sekmesi" width="96%"/>
</p>

</details>

---

## v0.1.0 Beta Öne Çıkan Özellikler

- **Yerel Windows WPF Başlatıcı (`EXELITY.exe`, ~226 KB, .NET Framework 4.8):** Harici runtime kurulumu gerektirmez, Per-Monitor V2 DPI ölçekleme destekler, 5 tam sekme (**Ana Sayfa**, **Ayarlar**, **Performans**, **Günlükler**, **Hakkında**) ve anlık **Türkçe / English** dil geçişi sunar.
- **Canlı Donanım Algılama ve Akıllı Profiller:** WMI CPU, DXGI 4 GB+ doğru VRAM, RAM + DDR + MHz ve `RtlGetVersion` gerçek Windows yapı numarasını okur; `Düşük`, `Dengeli`, `Yüksek`, `Ultra` profillerini otomatik önerir ve desteklenmeyen donanımlarda ilgili ayarları gerekçesiyle kilitler.
- **Otomatik Uyumlu Önbellek Yeniden Kullanımı & İlk Kurulum Preload:** Mevcut uyumlu Darner / P03 pipeline önbelleklerini (`>= 300 MB`) kopyalamadan/silmeden otomatik bağlar; temiz ilk kurulumda gerçek `%` ilerleme çubuklu **Önbelleği Hazırla (Preload)** penceresiyle 3D siyah ekranı ve derleme donmalarını önler.
- **Kayıt Korumalı Save Aktarımı & Hızlı İşlemler:** Önceki EXELITY / Darner kayıtlarını ve ayarlarını kaynak dosyaları silmeden kopyalar, her oturum öncesi otomatik kayıt yedeği alır ve önbellek temizliğinde kayıtları asla silmez.
- **Canlı Telemetri & Oyun İçi `F4` Overlay:** `DARNER_BENCH_CSV` tabanlı gerçek frametime grafiği, Win32 CPU/RAM, NVIDIA NVML GPU % / Sıcaklık / VRAM (desteklenmeyen sensörlerde sahte değer yerine `Kullanılamıyor`) ve tıklama geçirgen **`F4`** katmanı (`Kapalı`, `Basit`, `Detaylı`).
- **Doğrulanmış Performance-03 Motor İyileştirmeleri:** Dinamik VRAM bütçesi (`-1,92 GB` doku VRAM), Shared GPU belleğinde `-1,11 GB` düşüş, D3D12 komut listesi beklemesinin giderilmesi (`waitC` `14,39 ms → 0,00 ms`), hibrit P-Core/E-Core PSO zamanlaması ve Zero-Copy HUDless 2× DLSS Frame Generation.

---

## Sistem Gereksinimleri

- **İşletim Sistemi:** 64-bit Windows 11 (önerilen) veya Windows 10 2004+ (Shader Model 6.6+ için Microsoft D3D12 Agility SDK `runtime\D3D12\D3D12Core.dll` gerekir).
- **İşlemci:** 6+ çekirdekli x86-64 (Intel 12.–14. Nesil P-Core/E-Core ve modern AMD Ryzen için optimize edildi).
- **RAM:** En az 16 GB (Yüksek/Ultra profiller için 32 GB önerilir); yeterli Windows pagefile bulunan SSD.
- **Ekran Kartı:** Direct3D 12 Shader Model 6.6+ destekli en az 8 GB VRAM.
  - **DLSS Süper Çözünürlük:** NVIDIA GeForce RTX 20/30/40/50 + kullanıcı tarafından sağlanan resmi NVIDIA Streamline DLL'leri.
  - **DLSS Frame Generation 2× + Reflex:** NVIDIA GeForce RTX 40/50 + resmi Streamline FG DLL'leri.
  - **NVIDIA Dışı Kartlar:** Yerleşik FidelityFX ölçekleme kullanılır; DLSS/FG/Reflex seçenekleri açıklamasıyla devre dışı bırakılır.

---

## Hızlı Kurulum

Ayrıntılı kurulum ve kaynak kodundan derleme rehberi: [docs/INSTALL.tr.md](docs/INSTALL.tr.md)

1. [**`EXELITY-v0.1.0-beta-win64.zip`**](https://github.com/Exelitys/Exelity-TR/releases/download/v0.1.0-beta/EXELITY-v0.1.0-beta-win64.zip) arşivini indirip yazılabilir bir klasöre çıkarın (ör. `C:\Games\EXELITY\`) ve `SHA256SUMS.txt` ile doğrulayın.
2. *(İsteğe bağlı — NVIDIA DLSS & 2× Frame Generation için)* Resmi NVIDIA Streamline DLL'lerini [NVIDIA Streamline Releases](https://github.com/NVIDIA-RTX/Streamline/releases) üzerinden veya `.\runtime\exelity-runtime.exe get-dlss` ile edinip `.\streamline\` klasörüne yerleştirin (`streamline\README.txt` içine bakın).
3. **`EXELITY.exe`** başlatıcısını açın, yasal olarak sahip olduğunuz oyun `.exe` dosyasını seçin; ilk kurulumda **Önbelleği Hazırla (Preload)** adımını çalıştırın (veya **Ayarlar → Eski Sürüm Verilerini İçe Aktar** ile mevcut kayıtlarınızı aktarın).
4. **`OYUNU BAŞLAT`** düğmesine tıklayın; oyun içinde **`F4`** tuşuyla performans katmanını açıp kapatabilirsiniz.

---

## Bilinen Sorunlar ve Beta Sınırlamaları

- Gerçek oyun deneyiminde genel akıcılık başarılı olmakla birlikte, önbelleğe alınmamış bölgelere geçerken **zaman zaman anlık takılmalar (drop)** yaşanabilir.
- 16 GB RAM sistemlerde ilk kurulumda **Preload** yapılmadan soğuk önbellekle başlatılırsa `memguard` derleme ertelemesi nedeniyle 3D dünya geç yüklenebilir veya siyah görünebilir.
- Windows 10'da yerleşik `d3d12.dll` Shader Model 6.5 ile sınırlı olduğundan Microsoft D3D12 Agility SDK (`runtime\D3D12\D3D12Core.dll`) gerekir.
- 8 GB VRAM kartlarda `Tam` doku kalitesi veya `1440p`/`4K` çıkış Shared GPU bellek taşmasına neden olabilir; `Dengeli` (`1080p` + `Yarı Doku`) profili önerilir.
- Donanımsal Ray Tracing (`DARNER_HW_RT`) 8 GB VRAM kararlılığı için varsayılan olarak kapalıdır.
- **Paket; oyun dosyaları, telifli oyun görselleri/logoları veya özel mülkiyetli NVIDIA/AMD/Microsoft SDK DLL'leri içermez.**

---

## Lisans ve Kaynak Kodu

EXELITY, **GNU General Public License v3.0 veya sonrası (`GPL-3.0-or-later`)** ile lisanslanmıştır.
Eksiksiz derlenebilir kaynak kodları `source/` klasöründe bulunur (`source/launcher/`, `source/darner-bd0de0c.zip`, `source/exelity-performance-03.patch`, `source/Cargo.lock`).

Orijinal lisans ve atıf belgeleri: [LICENSE](LICENSE) · [CREDITS.md](CREDITS.md) · [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)
