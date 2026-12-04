<p align="center">
  <img src="docs/assets/banner.png" alt="EXELITY Performance Runtime v0.1.0 Beta" width="100%"/>
</p>

<p align="center">
  <strong>🌐 Language / Dil:</strong> &nbsp;
  <strong>🇬🇧 English</strong> &nbsp;|&nbsp;
  <a href="README.tr.md"><strong>🇹🇷 Türkçe</strong></a>
</p>

<p align="center">
  <a href="https://github.com/Exelitys/Exelity-TR/releases/tag/v0.1.0-beta"><img src="https://img.shields.io/github/v/release/Exelitys/Exelity-TR?include_prereleases&style=for-the-badge&color=FF7B1C&label=Release" alt="Release"/></a>
  <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-1F2430?style=for-the-badge" alt="Windows 10/11 x64"/>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/Exelitys/Exelity-TR?style=for-the-badge&color=28CC71&label=License" alt="GPL-3.0-or-later"/></a>
  <a href="https://github.com/Exelitys/Exelity-TR/releases"><img src="https://img.shields.io/github/downloads/Exelitys/Exelity-TR/total?style=for-the-badge&color=FF7B1C&label=Downloads" alt="Downloads"/></a>
</p>

<p align="center">
  <a href="https://github.com/Exelitys/Exelity-TR/releases/download/v0.1.0-beta/EXELITY-v0.1.0-beta-win64.zip">
    <img src="https://img.shields.io/badge/%E2%AC%87%EF%B8%8F%20DOWNLOAD%20EXELITY%20v0.1.0%20BETA%20(Win64%20Portable%20ZIP)-FF7B1C?style=for-the-badge" alt="Download EXELITY v0.1.0 Beta"/>
  </a>
</p>

<p align="center">
  <a href="https://github.com/Exelitys/Exelity-TR/releases/tag/v0.1.0-beta">Release Notes &amp; SHA256</a> ·
  <a href="docs/INSTALL.md">Installation Guide</a> ·
  <a href="docs/INSTALL.tr.md">Kurulum Rehberi (TR)</a> ·
  <a href="https://github.com/Exelitys/Exelity-TR/issues">Report an Issue</a>
</p>

---

**EXELITY** is an open-source, portable Windows performance distribution built on [Darner](https://codefloe.com/darner/darner) (`v2026.12.03.01`, commit `bd0de0c`) and the Foxhound compatibility layer. It combines the verified **Performance-03** runtime engine with a lightweight native **WPF** dark launcher designed for 8 GB VRAM / 16 GB RAM PCs.

---

## Measured Performance — Performance-03 vs Upstream Darner

<p align="center">
  <img src="docs/assets/benchmark-chart.svg" alt="EXELITY Performance-03 vs Upstream Darner Benchmark Chart" width="100%"/>
</p>

Measured on a visible desktop session (**Intel Core i5-14400F, 16 GB DDR4-3200, NVIDIA RTX 4060 8 GB, Windows 11 Pro 26200, NVMe SSD**) in the same scene (`1920×1080` output, Half Textures, `DARNER_HW_RT=0`). **Real rendered FPS** and **Frame Generation displayed FPS** are reported separately. Results vary by hardware, drivers, and scene; no fixed FPS is guaranteed.

| Build & Mode | Internal → Output | Real FPS | Displayed FPS (incl. FG) | 1% Low (Real / Disp.) | P99 Frametime | Texture VRAM | Shared GPU |
|---|---|---:|---:|---:|---:|---:|---:|
| Upstream Darner (`bd0de0c`, FG Off) | `960×540 → 1080p` | `18.65` | `18.65` | `10.57` | `85.13 ms` | `2,752 MB` | `2,648 MB` |
| **EXELITY Performance-03 (FG Off)** | `960×540 → 1080p` | **`23.15` (+24.2%)** | `23.15` | `11.36` | `78.58 ms` | **`832 MB`** | **`1,534 MB`** |
| **EXELITY Performance-03 + DLSS FG 2× (Perf)** | `960×540 → 1080p` | `18.15` | **`36.31`** | `16.24 / 32.48` | **`58.06 ms`** | VRAM-safe | `0` frames >100 ms |
| **EXELITY Performance-03 + DLSS FG 2× (Quality)** | `1280×720 → 1080p` | `17.97` | **`35.94`** | `16.02 / 32.04` | **`59.37 ms`** | VRAM-safe | `0` frames >100 ms |

---

## Launcher Screenshots (Native WPF · Zero Personal Paths)

<p align="center">
  <img src="docs/assets/screenshot-home-en.png" alt="EXELITY Launcher Home Tab" width="96%"/>
</p>

<details>
<summary><strong>More Screenshots (Performance Telemetry &amp; Settings / Preload Tabs)</strong></summary>

<p align="center">
  <img src="docs/assets/screenshot-performance.png" alt="EXELITY Performance Telemetry Tab" width="96%"/>
</p>
<p align="center">
  <img src="docs/assets/screenshot-settings.png" alt="EXELITY Settings, Preload & Legacy Import Tab" width="96%"/>
</p>

</details>

---

## Key Features of v0.1.0 Beta

- **Native Windows WPF Launcher (`EXELITY.exe`, ~226 KB, .NET Framework 4.8):** Zero external runtime downloads, Per-Monitor V2 DPI scaling, 5 full tabs (**Home**, **Settings**, **Performance**, **Logs**, **About**), and instant **Turkish / English** switching.
- **Live Hardware Detection & Smart Profiles:** Detects real CPU (WMI), GPU & exact >4 GB VRAM (DXGI), RAM + DDR + MHz, and true Windows build (`RtlGetVersion`). Automatically recommends `Low`, `Balanced`, `High`, or `Ultra` profiles wired to real runtime parameters and disables unsupported GPU features with clear explanations.
- **Compatible Cache Auto-Reuse & First-Time Preload:** Automatically reuses compatible warm Darner / P03 pipeline caches (`>= 300 MB`) without copying or deleting files. On clean first-time installs, offers a real-progress **Prepare Cache (Preload)** window to prevent cold-cache 3D black screens and compilation freezes.
- **Save-Safe Migration & Quick Actions:** Safely copies saves and settings from previous EXELITY / Darner installs without modifying source files, creates automatic pre-session save backups, and never deletes saves when clearing cache.
- **Live Telemetry & In-Game `F4` Overlay:** Real `DARNER_BENCH_CSV` frametime chart, Win32 CPU/RAM, real NVIDIA NVML GPU % / Temperature / VRAM (`N/A` when unsupported — never fabricated), and click-through **`F4`** overlay (`Off`, `Simple`, `Detailed`).
- **Verified Performance-03 Engine Optimizations:** Dynamic VRAM budgeting (`-1.92 GB` texture VRAM), shared memory relief (`-1.11 GB`), D3D12 command-list sync elimination (`waitC` `14.39 ms → 0.00 ms`), hybrid P-Core/E-Core PSO scheduling, and Zero-Copy HUDless 2× DLSS Frame Generation.

---

## System Requirements

- **OS:** 64-bit Windows 11 (recommended) or Windows 10 2004+ (requires Microsoft D3D12 Agility SDK `runtime\D3D12\D3D12Core.dll` for Shader Model 6.6+).
- **CPU:** 6-core+ x86-64 (hybrid P-Core/E-Core scheduling tuned for Intel 12th–14th Gen and modern AMD Ryzen).
- **RAM:** 16 GB minimum (32 GB recommended for High/Ultra profiles); SSD with adequate Windows pagefile.
- **GPU:** Direct3D 12 Shader Model 6.6+ GPU with 8 GB+ VRAM.
  - **DLSS Super Resolution:** NVIDIA GeForce RTX 20/30/40/50 + user-supplied official NVIDIA Streamline DLLs.
  - **DLSS Frame Generation 2× + Reflex:** NVIDIA GeForce RTX 40/50 + official Streamline FG DLLs.
  - **Non-NVIDIA GPUs:** Uses built-in FidelityFX upscaling; DLSS/FG/Reflex options are cleanly disabled with explanations.

---

## Quick Installation

Full setup & build instructions: [docs/INSTALL.md](docs/INSTALL.md)

1. Download [**`EXELITY-v0.1.0-beta-win64.zip`**](https://github.com/Exelitys/Exelity-TR/releases/download/v0.1.0-beta/EXELITY-v0.1.0-beta-win64.zip), extract to any writable folder (e.g. `C:\Games\EXELITY\`), and verify `SHA256SUMS.txt`.
2. *(Optional — NVIDIA DLSS & 2× Frame Generation)* Obtain official NVIDIA Streamline DLLs from [NVIDIA Streamline Releases](https://github.com/NVIDIA-RTX/Streamline/releases) or run `.\runtime\exelity-runtime.exe get-dlss` once, then place the DLLs into `.\streamline\` (see `streamline\README.txt`).
3. Launch **`EXELITY.exe`**, select your legally obtained game `.exe`, and run **Prepare Cache (Preload)** on a clean PC (or import legacy saves under **Settings → Import Legacy Data**).
4. Click **`LAUNCH GAME`** and press **`F4`** anytime in-game to toggle the overlay.

---

## Known Issues & Beta Limitations

- Overall real-world gameplay is smooth, but **occasional frame drops / traversal hitches** can still occur in uncached areas.
- Launching cold without running **Preload** on 16 GB RAM PCs can trigger `memguard` pipeline deferrals, resulting in delayed or black 3D rendering behind the HUD.
- Windows 10 requires user-supplied Microsoft D3D12 Agility SDK (`runtime\D3D12\D3D12Core.dll`).
- On 8 GB VRAM GPUs, `Full` texture quality or `1440p`/`4K` output may cause shared-memory spillover; `Balanced` (`1080p` + `Half Textures`) is recommended.
- Hardware Ray Tracing (`DARNER_HW_RT`) stays disabled by default for 8 GB VRAM stability.
- **No game files, copyrighted game artwork/logos, or proprietary NVIDIA/AMD/Microsoft SDK DLLs are included.**

---

## License & Corresponding Source

EXELITY is licensed under the **GNU General Public License v3.0 or later (`GPL-3.0-or-later`)**.
Complete buildable corresponding source code is included under `source/` (`source/launcher/`, `source/darner-bd0de0c.zip`, `source/exelity-performance-03.patch`, `source/Cargo.lock`).

Original legal notices: [LICENSE](LICENSE) · [CREDITS.md](CREDITS.md) · [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)
