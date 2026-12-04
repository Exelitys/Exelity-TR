# Third-Party Notices & License Compliance

EXELITY v0.1.0 Beta is distributed under the **GNU General Public License v3.0 or later (`GPL-3.0-or-later`)**. See `LICENSE` for the full license text and `CREDITS.md` for upstream contributors.

## 1. Upstream Runtime Provenance

- **Darner** (`GPL-3.0-or-later`)  
  Upstream revision: `v2026.12.03.01` (`bd0de0cec2441a97928e420abf99076cea15d9ab`)  
  Repository: <https://codefloe.com/TrustNo1/Darner> (mirror: <https://git.gtahub.st/TrustNo1/Darner>)  
  Corresponding source archive: `source/darner-bd0de0c.zip`  
  EXELITY Performance-03 modifications: `source/exelity-performance-03.patch`

- **foxhound** (`GPL-3.0-or-later`)  
  Repository: <https://github.com/readmet3xt-lab/foxhound>  
  Darner builds upon foxhound (since 2026-11-26), and EXELITY's earlier v0.1.0 Alpha research was also benchmarked against foxhound. EXELITY v0.1.0 Beta contains no separate foxhound binary; all runtime code descends cleanly through Darner (`GPL-3.0-or-later`).

- **VIctory & Community Forks**  
  VIctory (Marvisak and contributors) and community forks credited in Darner's `README.md` (`fxceless/victory-fork`, `avatarmanz/VIctory-7900XTX`, `codec-d/cool_fox`, `DexNom/VIctory`, `Belobug/VIctory-Belobug-AMD`).

## 2. Third-Party Code Inside Darner Source

### FFmpeg (`LGPL-2.1-or-later`)
The XMA frame decoder in `crates/darner-formats/src/xma.rs` and `xma/tables.rs` follows FFmpeg's `wmaprodec.c` and `wmaprodata.h`.

### Mesa & AMD addrlib (`MIT`)
GFX10 opcode names (Copyright (c) 2018 Valve Corporation) and texture address layout helpers adapted under the MIT License.

### Xbox2Windows (`MIT`)
BC2 constants and reconstruction in `crates/darner-formats/src/bcpack_bc2_tables.rs` adapted from Xbox2Windows (`d049001ab9a906588f47868277b77e9a00e27053`):

```text
MIT License
Copyright (c) 2026 Xbox2Windows contributors
Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
```

### Microsoft silicon-rans (`MIT`)
Per-lane rANS scheduling algorithm originating from `mdu_minirans.v` (<https://github.com/microsoft/silicon-rans>, revision `2f6827d`):

```text
MIT License
Copyright (c) Microsoft Corporation.
Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
```

### BCPack Format Tables Scope Notice
Per upstream Darner `docs/asset-policy.md`, constant format lookup tables referenced by BCPack decoding are noted as outside the repository's GPL grant; `source/darner-bd0de0c.zip` ships pure Rust source files (`bcpack*.rs`) with no game binaries or extracted game assets.

## 3. Rust Crate Dependencies (`source/Cargo.lock`)
The compiled `runtime/exelity-runtime.exe` statically links open-source Rust crates pinned in `source/Cargo.lock` (106 packages, licensed under GPL-3.0-compatible permissive licenses including MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, Zlib, ISC, and Unicode-3.0).

## 4. Excluded External / Proprietary Components (Not Redistributed)
The following third-party components are **NOT** included in EXELITY v0.1.0 Beta and remain subject to their respective owners' licenses:
- **NVIDIA Streamline / DLSS / DLSS Frame Generation / Reflex DLLs** (`sl.*.dll`, `nvngx_dlss*.dll`) — NVIDIA Proprietary / Streamline SDK License
- **AMD FidelityFX SDK DLLs** (`amd_fidelityfx_*.dll`) — MIT / AMD SDK distribution
- **Microsoft DirectX 12 Agility SDK** (`D3D12Core.dll`, optional on Windows 10) — Microsoft DirectX SDK License
- **Game executables, assets, saves, and encryption keys** — strictly excluded.
