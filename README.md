# EXELITY v0.1.0 Beta

**EXELITY** is an open-source, portable Windows performance distribution built on [Darner](https://codefloe.com/darner/darner) (`v2026.12.03.01`, commit `bd0de0c`) and the Foxhound compatibility layer, featuring the verified **Performance-03** engine and a modern native **WPF** dark interface.

> Türkçe belge için bkz: [README.tr.md](README.tr.md) · Kurulum rehberi: [docs/INSTALL.tr.md](docs/INSTALL.tr.md) · GitHub: https://github.com/Exelitys/Exelity-TR

---

## Highlights of v0.1.0 Beta

- **Modern Native WPF Launcher (`EXELITY.exe`, ~198 KB, .NET Framework 4.8)**:
  - Zero external runtime downloads (runs natively on Windows 10/11), Per-Monitor V2 DPI scaling, minimal idle footprint.
  - Five dedicated tabs: **Home**, **Settings**, **Performance**, **Logs**, and **About** with instant **Türkçe / English** switching.
  - **Live Hardware Auto-Detection**: Reads real CPU, DXGI GPU & dedicated VRAM (>4 GB accurate), RAM + DDR + MHz, and true Windows build (`RtlGetVersion`) with automatic compatibility check.
  - **Smart Performance Profiles** (`Low`, `Balanced`, `High`, `Ultra`): Hardware-recommended default wired directly to real runtime parameters, with automatic gating and explanations on unsupported hardware.
  - **Live & Session Performance Telemetry + F4 Overlay**: Real frametime graph from `DARNER_BENCH_CSV`, live CPU/RAM, real NVIDIA NVML GPU utilization/temperature/VRAM (displays `N/A` if unavailable — never fabricated), and an ultra-lightweight click-through **`F4`** overlay (`Off`, `Simple`, `Detailed`).
  - **Quick Actions with Save Protection**: Reset settings, clear shader/pipeline cache (with confirmation — **never** deletes game saves), one-click manual save backup, and open data folder.
- **Unmodified Performance-03 Runtime Optimizations**:
  - Dynamic VRAM budgeting, texture pool residency reduction (`-1.92 GB` texture VRAM on RTX 4060 8 GB), shared GPU memory relief (`-1.11 GB`), D3D12 command list sync elimination (`waitC` `14.39 ms → 0.00 ms`), hybrid P-Core/E-Core PSO scheduling fix, and Zero-Copy HUDless 2× DLSS Frame Generation.
- **100% Portable & Clean**:
  - Zero hardcoded paths. Stores saves, shader cache, settings, backups, and logs in `.\data\` (or `%LOCALAPPDATA%\EXELITY` if placed in a read-only folder).
  - Pre-session automatic save backup and single-instance session lock.
  - Contains **no** game files, **no** copyrighted game logos/backgrounds, and **no** proprietary NVIDIA/AMD/Microsoft SDK DLLs.

---

## Verified Benchmark Results (Reference Hardware)

Measured on a visible desktop session (**Intel Core i5-14400F, 16 GB DDR4-3200, NVIDIA RTX 4060 8 GB, Windows 11 Pro 26200, NVMe SSD**) in the same scene (`1920×1080` output, half textures, `DARNER_HW_RT=0`). Results vary by hardware, drivers, and scene; no universal FPS is guaranteed.

| Build & Mode | Internal → Output | Real FPS | Displayed FPS | 1% Low (Real / Disp.) | P99 Frametime | Texture VRAM | Shared GPU |
|---|---|---:|---:|---:|---:|---:|---:|
| Upstream Darner (`bd0de0c`, FG Off) | `960×540 → 1080p` | `18.65` | `18.65` | `10.57` | `85.13 ms` | `2,752 MB` | `2,648 MB` |
| **EXELITY Performance-03 (FG Off)** | `960×540 → 1080p` | **`23.15` (+24.2%)** | `23.15` | `11.36` | `78.58 ms` | **`832 MB`** | **`1,534 MB`** |
| **EXELITY Performance-03 + DLSS FG 2× (Perf)** | `960×540 → 1080p` | `18.15` | **`36.31`** | `16.24 / 32.48` | **`58.06 ms`** | VRAM-safe | `0` frames >100 ms |
| **EXELITY Performance-03 + DLSS FG 2× (Quality)** | `1280×720 → 1080p` | `17.97` | **`35.94`** | `16.02 / 32.04` | **`59.37 ms`** | VRAM-safe | `0` frames >100 ms |

---

## System Requirements

- **OS**: 64-bit Windows 11 (recommended) or Windows 10 2004+ (requires Microsoft D3D12 Agility SDK `D3D12Core.dll` in `runtime\D3D12\` for Shader Model 6.6+).
- **CPU**: 6-core+ x86-64 (hybrid P-Core/E-Core scheduling tuned for Intel 12th–14th Gen and modern AMD Ryzen).
- **RAM**: 16 GB minimum (32 GB recommended for High/Ultra profiles); SSD with adequate Windows pagefile.
- **GPU**: Direct3D 12 Shader Model 6.6+ GPU with 8 GB+ VRAM.
  - **DLSS**: NVIDIA GeForce RTX 20/30/40/50 + user-supplied NVIDIA Streamline DLLs.
  - **DLSS Frame Generation 2×**: NVIDIA GeForce RTX 40/50 + user-supplied NVIDIA Streamline FG DLLs.
  - **Non-NVIDIA GPUs**: Automatically uses built-in FidelityFX upscaling (DLSS/FG/Reflex options are gracefully disabled with explanations).

---

## Quick Start

See [docs/INSTALL.md](docs/INSTALL.md) for detailed instructions.

1. Extract `EXELITY-v0.1.0-beta` to any writable folder (e.g. `C:\Games\EXELITY\`).
2. *(Optional, for NVIDIA DLSS / Frame Generation 2×)* Place your NVIDIA Streamline DLLs into `.\streamline\` (see `streamline\README.txt`) or select your existing folder inside the launcher.
3. Run **`EXELITY.exe`**, select your legally obtained game `.exe`, pick a performance profile, and click **`LAUNCH GAME`**.
4. Press **`F4`** anytime to toggle the lightweight performance overlay.

### CLI Options

```powershell
EXELITY.exe --check                  # Verify OS, D3D12, SHA256 engine integrity & runtime config
EXELITY.exe --check --strict         # Fail if game executable or required Streamline DLLs are missing
EXELITY.exe --launch                 # Headless launch using saved configuration
EXELITY.exe --portable | --appdata   # Override storage location
```

---

## Known Issues (Beta)

- Occasional traversal or shader-compilation hitches can still occur in uncached areas.
- Windows 10 users must provide D3D12 Agility SDK (`runtime\D3D12\D3D12Core.dll`) because inbox Windows 10 `d3d12.dll` stops at Shader Model 6.5.
- On 8 GB VRAM GPUs, `Full` texture quality or `1440p`/`4K` resolutions can increase VRAM pressure and cause shared-memory spillover; `Half` textures + `1080p` (`Balanced` profile) is recommended.
- Hardware Ray Tracing (`DARNER_HW_RT`) remains disabled by default for 8 GB VRAM stability.

---

## License & Source Code

EXELITY is licensed under the **GNU General Public License v3.0 or later (`GPL-3.0-or-later`)**.
Complete corresponding source code is included under `source/`:
- `source/launcher/` — Full C# / WPF launcher source & `build.ps1`
- `source/darner-bd0de0c.zip` — Upstream Darner base snapshot
- `source/exelity-performance-03.patch` — Full EXELITY Performance-03 source patch
- `source/Cargo.lock` — Exact Rust dependency lockfile

See [LICENSE](LICENSE), [CREDITS.md](CREDITS.md), and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
Issues & feedback: https://github.com/Exelitys/Exelity-TR/issues
