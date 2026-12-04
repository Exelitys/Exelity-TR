# Optional NVIDIA Streamline / DLSS Folder

NVIDIA Streamline, DLSS Super Resolution, DLSS Frame Generation, and Reflex DLLs are proprietary NVIDIA components and are NOT redistributed with EXELITY.

## How to Obtain Official NVIDIA Streamline DLLs

1. Download the official NVIDIA Streamline SDK from NVIDIA's repository:
   https://github.com/NVIDIA-RTX/Streamline/releases
   (Verified with Streamline 2.14.16 / NGX 310.9.16)
   OR run the built-in upstream fetcher once from the EXELITY root folder:
   .\runtime\exelity-runtime.exe get-dlss

2. Place the x64 DLL files into this .\streamline\ folder (or select another folder inside the EXELITY launcher):

   Required for DLSS Super Resolution (Quality / Balanced / Performance / Ultra Performance):
   - sl.interposer.dll
   - sl.common.dll
   - sl.dlss.dll
   - nvngx_dlss.dll

   Additionally required for 2x DLSS Frame Generation + Reflex (RTX 40 / 50 series):
   - sl.dlss_g.dll
   - sl.reflex.dll
   - nvngx_dlssg.dll

You can run EXELITY without any of these DLLs by setting DLSS Super Resolution = Off (built-in FidelityFX).
