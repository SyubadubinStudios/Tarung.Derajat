# Release Installers — Tarung Derajat: Legenda Jagoan Nusantara v1.0.0

> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**  
> *Created by Ariana Mischa Fadhila of Syubadubin Studios*

Seluruh paket rilis pada halaman **[GitHub Release v1.0.0](https://github.com/SyubadubinStudios/Tarung.Derajat/releases/tag/v1.0.0)** bersifat **self-contained (.NET 10 runtime sudah tertanam)** — pengguna tidak perlu menginstal .NET SDK terlebih dahulu!

All release installers on **[GitHub Release v1.0.0](https://github.com/SyubadubinStudios/Tarung.Derajat/releases/tag/v1.0.0)** are **self-contained (.NET 10 runtime bundled)** — no prior .NET installation required.

---

## Unduh Installer per Platform / Download Platform Installers

| Platform | File Installer | Cara Pemasangan / Installation |
|---|---|---|
| **Windows 10 / 11 (64-bit) — Installer** | [`TarungDerajat-1.0.0-win-x64-Setup.msi`](https://github.com/SyubadubinStudios/Tarung.Derajat/releases/download/v1.0.0/TarungDerajat-1.0.0-win-x64-Setup.msi) | Klik ganda `.msi` (memasang ke `Program Files\Syubadubin Studios\Tarung Derajat` + shortcut Start Menu & Desktop). |
| **Windows 10 / 11 (64-bit) — Portable** | [`TarungDerajat-1.0.0-win-x64-portable.zip`](https://github.com/SyubadubinStudios/Tarung.Derajat/releases/download/v1.0.0/TarungDerajat-1.0.0-win-x64-portable.zip) | Ekstrak ke folder mana saja lalu jalankan `TarungDerajat.App.exe`. |
| **Linux Debian / Ubuntu (x64) — DEB** | [`tarung-derajat_1.0.0_amd64.deb`](https://github.com/SyubadubinStudios/Tarung.Derajat/releases/download/v1.0.0/tarung-derajat_1.0.0_amd64.deb) | `sudo apt install ./tarung-derajat_1.0.0_amd64.deb` lalu jalankan `tarung-derajat` atau buka dari menu aplikasi. |
| **Linux Universal (x64) — Tarball** | [`TarungDerajat-1.0.0-linux-x64.tar.gz`](https://github.com/SyubadubinStudios/Tarung.Derajat/releases/download/v1.0.0/TarungDerajat-1.0.0-linux-x64.tar.gz) | `tar -xzf TarungDerajat-1.0.0-linux-x64.tar.gz && cd TarungDerajat-1.0.0-linux-x64 && ./install.sh` |
| **macOS Apple Silicon (M1/M2/M3/M4)** | [`TarungDerajat-1.0.0-macos-arm64.tar.gz`](https://github.com/SyubadubinStudios/Tarung.Derajat/releases/download/v1.0.0/TarungDerajat-1.0.0-macos-arm64.tar.gz) | Ekstrak lalu jalankan `./install-macos.command` (memasang `Tarung Derajat.app` ke `/Applications`). Termasuk `create-dmg-on-mac.sh` untuk membuat `.dmg` di macOS. |
| **macOS Intel (x64)** | [`TarungDerajat-1.0.0-macos-x64.tar.gz`](https://github.com/SyubadubinStudios/Tarung.Derajat/releases/download/v1.0.0/TarungDerajat-1.0.0-macos-x64.tar.gz) | Ekstrak lalu jalankan `./install-macos.command` (memasang `Tarung Derajat.app` ke `/Applications`). |
| **Checksum Verifikasi** | [`SHA256SUMS.txt`](SHA256SUMS.txt) | Verifikasi integritas seluruh berkas installer dengan SHA-256. |

---

## Build Ulang Semua Installer / Rebuild All Installers

```powershell
powershell -ExecutionPolicy Bypass -File packaging\build-releases.ps1 -Version "1.0.0"
```
