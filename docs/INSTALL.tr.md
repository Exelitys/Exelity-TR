# EXELITY v0.1.0 Beta — Kurulum ve Kullanım Rehberi

> English installation guide: [INSTALL.md](INSTALL.md) · Depo: https://github.com/Exelitys/Exelity-TR

---

## 1. Paketi Çıkarma ve Bütünlük Doğrulama

1. `EXELITY-v0.1.0-beta-win64.zip` arşivini yazılabilir bir klasöre çıkarın (ör. `C:\Games\EXELITY\`).
2. *(Önerilen)* PowerShell ile SHA256 bütünlüğünü doğrulayın:
   ```powershell
   Get-Content SHA256SUMS.txt | ForEach-Object {
       $expected, $rel = $_ -split '  ', 2
       $actual = (Get-FileHash $rel -Algorithm SHA256).Hash
       if ($actual -ne $expected) { Write-Error "UYUMSUZ: $rel" } else { Write-Host "TAMAM: $rel" }
   }
   ```
3. Ön denetim çalıştırın:
   ```powershell
   .\EXELITY.exe --check
   ```

---

## 2. Oyun Dosyasını (.exe) Seçme

1. **`EXELITY.exe`** başlatıcısını açın.
2. **Oyun Dosyası (.exe)** alanındaki **Seç...** düğmesiyle yasal olarak sahip olduğunuz Xbox Series oyun yürütülebilir dosyasını seçin.
3. EXELITY oyun klasörünüzde hiçbir değişiklik yapmaz. Tüm kayıtlar (`saves`), ayarlar (`settings`), önbellek (`cache`), günlükler (`logs`) ve oturum öncesi otomatik kayıt yedekleri `.\data\` (Taşınabilir mod) veya `%LOCALAPPDATA%\EXELITY\` (Kullanıcı modu) altında saklanır.

---

## 3. İsteğe Bağlı: Resmi NVIDIA Streamline (DLSS ve 2× Frame Generation) Kurulumu

NVIDIA Streamline, DLSS ve Reflex DLL dosyaları özel mülkiyetli NVIDIA yazılımları olduğundan EXELITY paketine **dahil edilmez**.

### Resmi NVIDIA Streamline DLL dosyaları nasıl edinilir?

- **Yöntem A — Resmi NVIDIA Streamline SDK (GitHub / NVIDIA Developer):**
  NVIDIA'nın resmi Streamline SDK deposundan (`https://github.com/NVIDIA-RTX/Streamline/releases`, test edilen sürüm: Streamline `2.14.16` / NGX `310.9.16`) paketi indirin ve `bin\x64\` içindeki gerekli DLL dosyalarını çıkarın.
- **Yöntem B — Yerleşik Resmi İndirici:**
  PowerShell üzerinden bir kez `.\runtime\exelity-runtime.exe get-dlss` komutunu çalıştırarak resmi NVIDIA bileşenlerini doğrudan NVIDIA sunucularından indirebilirsiniz.

### DLL dosyaları nereye yerleştirilir?

Dosyaları EXELITY klasöründeki `.\streamline\` içine kopyalayın (veya başka bir klasörde tutup başlatıcıdaki **Değiştir...** düğmesiyle seçin):
- **DLSS Süper Çözünürlük için gerekli:**
  - `sl.interposer.dll`
  - `sl.common.dll`
  - `sl.dlss.dll`
  - `nvngx_dlss.dll`
- **2× DLSS Frame Generation + Reflex için ek olarak gerekli (RTX 40 / 50 serisi):**
  - `sl.dlss_g.dll`
  - `sl.reflex.dll`
  - `nvngx_dlssg.dll`

Dosyalar doğrulandığında yeşil **`Bulundu`** etiketi görünür. NVIDIA RTX kartınız yoksa veya harici DLL kullanmak istemiyorsanız **DLSS Süper Çözünürlük** seçeneğini **Kapalı (FidelityFX)** olarak bırakabilirsiniz.

---

## 4. İlk Kurulum Pipeline Önbelleği (Preload) ve Eski Sürüm İçe Aktarma

- **İlk Kez Kuran Kullanıcılar (Temiz Kurulum):**
  Boş önbellekle ilk başlatmada EXELITY sizi uyarır ve gerçek ilerleme çubuğuyla **Önbelleği Hazırla (Preload)** penceresini sunar (`exelity-runtime.exe preload`). İlk açılış öncesi shader ve pipeline hazırlığı, 16 GB RAM sistemlerde HUD görünürken 3D dünyanın siyah kalmasını ve oyun içi ağır derleme takılmalarını önler. İşlemi istediğiniz zaman durdurup kaldığınız yerden devam edebilirsiniz.
- **Önceki EXELITY / Darner Sürümlerinden Geçiş:**
  - EXELITY; kardeş `..\Shared\Cache\Darner`, diğer taşınabilir EXELITY klasörleri veya `%LOCALAPPDATA%\darner\cache` içindeki uyumlu sıcak pipeline önbelleğini (`>= 300 MB`) otomatik algılar ve mevcut dosyaları silmeden/kopyalamadan doğrudan yeniden kullanır.
  - **Ayarlar → Önbellek, Pipeline Hazırlama ve İçe Aktarma** bölümündeki **Eski Sürüm Verilerini İçe Aktar** düğmesiyle eski kayıtlarınızı (saves) ve ayarlarınızı kaynak dosyaları silmeden güvenle kopyalayabilirsiniz.

---

## 5. Windows 10 Kullanıcıları (D3D12 Agility SDK)

- **Windows 11**, Direct3D 12 Shader Model 6.8'i yerleşik sunar (ek dosya gerekmez).
- **Windows 10** sistemlerde yerleşik `d3d12.dll` Shader Model 6.5 ile sınırlıdır. Microsoft'un resmi **D3D12 Agility SDK** `D3D12Core.dll` (Shader Model 6.6+) dosyasını `runtime\D3D12\D3D12Core.dll` konumuna yerleştirin veya bir kez `.\runtime\exelity-runtime.exe get-d3d12` çalıştırın.

---

## 6. Önerilen Profiller ve Oyun İçi F4 Overlay

- **Dengeli (8 GB VRAM / 16 GB RAM için önerilen, ör. RTX 4060):** `1920×1080`, `DLSS Performans`, `Yarı Doku`, `DLSS Frame Generation 2×` (RTX 40/50) + `NVIDIA Reflex`.
- **Düşük (Sınırlı VRAM/RAM):** `1920×1080`, `DLSS Ultra Performans`, `Yarı Doku`, `FG Kapalı`.
- **Yüksek (10–12 GB VRAM):** `1920×1080`, `DLSS Kalite`, `Tam Doku`.
- **Ultra (16+ GB VRAM / 32 GB RAM):** `2560×1440`, `DLSS Kalite`, `Tam Doku`.
- **F4 Performans Overlay:** Ana Sayfa altından `Kapalı`, `Basit (FPS, ms)` veya `Detaylı (CPU, GPU, RAM, VRAM, FPS, ms)` seçin; oyun içinde **`F4`** tuşuyla anlık açıp kapatabilirsiniz.

---

## 7. Kaynak Kodundan Derleme (GPL-3.0-or-later)

Eksiksiz derlenebilir kaynak kodları `source/` klasöründe yer alır:

1. **WPF Başlatıcı (`EXELITY.exe`):**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\source\launcher\build.ps1
   ```
   Yalnızca Windows 10/11 üzerinde yerleşik `.NET Framework 4.8` (`csc.exe`) gerektirir.
2. **Performance-03 Motoru (`runtime\exelity-runtime.exe`):**
   `source\darner-bd0de0c.zip` arşivini açın, `source\exelity-performance-03.patch` yamasını uygulayın ve Rust ile derleyin:
   ```powershell
   Expand-Archive .\source\darner-bd0de0c.zip -DestinationPath .\build-src
   cd .\build-src\darner-bd0de0c
   git init
   git apply ..\..\source\exelity-performance-03.patch
   cargo build --release --bin darner
   ```
