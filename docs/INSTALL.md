# EXELITY v0.1.0 Beta — Installation & Setup Guide

> Türkçe kurulum rehberi için: [INSTALL.tr.md](INSTALL.tr.md) · Repository: https://github.com/Exelitys/Exelity-TR

---

## 1. Extract & Verify Integrity

1. Extract `EXELITY-v0.1.0-beta-win64.zip` to any writable folder (e.g. `C:\Games\EXELITY\`).
2. *(Recommended)* Verify file integrity with PowerShell:
   ```powershell
   Get-Content SHA256SUMS.txt | ForEach-Object {
       $expected, $rel = $_ -split '  ', 2
       $actual = (Get-FileHash $rel -Algorithm SHA256).Hash
       if ($actual -ne $expected) { Write-Error "MISMATCH: $rel" } else { Write-Host "OK: $rel" }
   }
   ```
3. Run a preflight check:
   ```powershell
   .\EXELITY.exe --check
   ```

---

## 2. Select Your Game Executable

1. Open **`EXELITY.exe`**.
2. Under **Game Executable (.exe)**, click **Browse...** and select your legally obtained Xbox Series game executable.
3. EXELITY never modifies your game folder. All saves, settings, shader/pipeline caches, logs, and pre-session save backups stay in `.\data\` (Portable mode) or `%LOCALAPPDATA%\EXELITY\` (User mode).

---

## 3. Optional: Official NVIDIA Streamline (DLSS & 2× Frame Generation)

NVIDIA Streamline, DLSS, and Reflex DLLs are proprietary NVIDIA software and are **not** bundled with EXELITY.

### How to obtain official NVIDIA Streamline DLLs

- **Option A — Official NVIDIA Streamline SDK (GitHub / NVIDIA Developer):**
  Download the official NVIDIA Streamline SDK release from NVIDIA's repository (`https://github.com/NVIDIA-RTX/Streamline/releases`, tested with Streamline `2.14.16` / NGX `310.9.16`) and extract the required x64 DLLs from `bin\x64\`.
- **Option B — Built-in Upstream Fetcher:**
  Run `.\runtime\exelity-runtime.exe get-dlss` once from PowerShell to download NVIDIA's official redistributable Streamline components directly from NVIDIA's servers.

### Where to place the DLLs

Copy the DLLs into `.\streamline\` inside your EXELITY folder (or keep them in any folder and click **Change...** under **Streamline** in the launcher):
- **Required for DLSS Super Resolution:**
  - `sl.interposer.dll`
  - `sl.common.dll`
  - `sl.dlss.dll`
  - `nvngx_dlss.dll`
- **Additionally required for 2× DLSS Frame Generation + Reflex (RTX 40 / 50 series):**
  - `sl.dlss_g.dll`
  - `sl.reflex.dll`
  - `nvngx_dlssg.dll`

Once detected, the launcher displays a green **`Found`** badge. If you do not use an NVIDIA RTX GPU or prefer no external DLLs, set **DLSS Super Resolution** to **Off (FidelityFX)**.

---

## 4. First-Time Pipeline Cache Preparation (Preload) & Legacy Import

- **First-Time Users (Clean Install):**
  On first launch with an empty cache, EXELITY automatically warns you and offers **Prepare Cache (Preload)** with a real progress bar (`exelity-runtime.exe preload`). Preparing shaders and pipelines before playing prevents black 3D world rendering behind the HUD and severe mid-game compilation freezes on 16 GB RAM PCs. You can stop and resume Preload anytime.
- **Upgrading from Previous EXELITY / Darner Versions:**
  - EXELITY automatically detects and reuses compatible warm pipeline caches (`>= 300 MB`) from sibling `..\Shared\Cache\Darner`, sibling portable folders, or `%LOCALAPPDATA%\darner\cache` without duplicating or deleting any files.
  - Under **Settings → Cache, Pipeline Preload & Legacy Import**, click **Import Legacy Data (P03 / Darner)** to safely copy old saves and import settings (source files are never deleted).

---

## 5. Windows 10 Users (D3D12 Agility SDK)

- **Windows 11** includes Direct3D 12 Shader Model 6.8 natively (no extra files needed).
- **Windows 10** inbox `d3d12.dll` stops at Shader Model 6.5. Place Microsoft's official **D3D12 Agility SDK** `D3D12Core.dll` (Shader Model 6.6+) in `runtime\D3D12\D3D12Core.dll` or run `.\runtime\exelity-runtime.exe get-d3d12`.

---

## 6. Recommended Profiles & In-Game F4 Overlay

- **Balanced (Recommended for 8 GB VRAM / 16 GB RAM, e.g. RTX 4060):** `1920×1080`, `DLSS Performance`, `Half Textures`, `DLSS Frame Generation 2×` (on RTX 40/50) + `NVIDIA Reflex`.
- **Low (Constrained VRAM/RAM):** `1920×1080`, `DLSS Ultra Performance`, `Half Textures`, `FG Off`.
- **High (10–12 GB VRAM):** `1920×1080`, `DLSS Quality`, `Full Textures`.
- **Ultra (16+ GB VRAM / 32 GB RAM):** `2560×1440`, `DLSS Quality`, `Full Textures`.
- **F4 Performance Overlay:** Select `Off`, `Simple (FPS, ms)`, or `Detailed (CPU, GPU, RAM, VRAM, FPS, ms)` on the Home tab and press **`F4`** anytime in-game to toggle it.

---

## 7. Building From Source (GPL-3.0-or-later)

Complete corresponding source code is included in `source/`:

1. **WPF Launcher (`EXELITY.exe`):**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\source\launcher\build.ps1
   ```
   Requires only Windows `.NET Framework 4.8` (`csc.exe`, pre-installed on Windows 10/11).
2. **Performance-03 Engine (`runtime\exelity-runtime.exe`):**
   Extract `source\darner-bd0de0c.zip`, apply `source\exelity-performance-03.patch`, and build with Rust (`cargo build --release`):
   ```powershell
   Expand-Archive .\source\darner-bd0de0c.zip -DestinationPath .\build-src
   cd .\build-src\darner-bd0de0c
   git init
   git apply ..\..\source\exelity-performance-03.patch
   cargo build --release --bin darner
   ```
