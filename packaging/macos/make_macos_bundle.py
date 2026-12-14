"""
Packages a self-contained macOS .NET 10 Avalonia publish directory into a standards-compliant
`Tarung Derajat.app` bundle + interactive installer script inside a clean .tar.gz archive
with proper POSIX 0755 executable permissions preserved even when built on Windows.
"""
import io
import os
import sys
import tarfile
import time


def build_macos_bundle_tar(publish_dir: str, out_targz: str, arch_label: str, version: str = "1.0.0") -> None:
    app_root = "Tarung Derajat.app"
    now = int(time.time())

    info_plist = f"""<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>Tarung Derajat</string>
    <key>CFBundleDisplayName</key>
    <string>Tarung Derajat: Legenda Jagoan Nusantara</string>
    <key>CFBundleIdentifier</key>
    <string>com.syubadubin.tarungderajat</string>
    <key>CFBundleVersion</key>
    <string>{version}</string>
    <key>CFBundleShortVersionString</key>
    <string>{version}</string>
    <key>CFBundleExecutable</key>
    <string>TarungDerajat.App</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>NSHighResolutionCapable</key>
    <true/>
    <key>LSMinimumSystemVersion</key>
    <string>12.0</string>
    <key>NSHumanReadableCopyright</key>
    <string>Copyright © 2026 Syubadubin Studios — Ariana Mischa Fadhila</string>
</dict>
</plist>
""".encode("utf-8")

    install_cmd = (
        "#!/usr/bin/env bash\n"
        "set -e\n"
        'SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"\n'
        'echo "=== Installing Tarung Derajat: Legenda Jagoan Nusantara ==="\n'
        'echo "Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios"\n'
        'TARGET="/Applications/Tarung Derajat.app"\n'
        'rm -rf "$TARGET"\n'
        'cp -R "$SCRIPT_DIR/Tarung Derajat.app" "$TARGET"\n'
        'chmod +x "$TARGET/Contents/MacOS/TarungDerajat.App"\n'
        'xattr -cr "$TARGET" 2>/dev/null || true\n'
        'echo "Terpasang di /Applications/Tarung Derajat.app!"\n'
        'open "$TARGET"\n'
    ).encode("utf-8")

    build_dmg_sh = (
        "#!/usr/bin/env bash\n"
        "set -e\n"
        'SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"\n'
        f'hdiutil create -volname "Tarung Derajat {version}" -srcfolder "$SCRIPT_DIR/Tarung Derajat.app" -ov -format UDZO "TarungDerajat-{version}-macos-{arch_label}.dmg"\n'
    ).encode("utf-8")

    os.makedirs(os.path.dirname(os.path.abspath(out_targz)), exist_ok=True)
    with tarfile.open(out_targz, mode="w:gz", format=tarfile.GNU_FORMAT) as tar:
        def add_bytes(arcname: str, payload: bytes, mode: int) -> None:
            ti = tarfile.TarInfo(name=arcname)
            ti.size = len(payload)
            ti.mtime = now
            ti.mode = mode
            tar.addfile(ti, io.BytesIO(payload))

        add_bytes(f"{app_root}/Contents/Info.plist", info_plist, 0o644)
        add_bytes("install-macos.command", install_cmd, 0o755)
        add_bytes("create-dmg-on-mac.sh", build_dmg_sh, 0o755)

        for root, _, files in os.walk(publish_dir):
            for fname in sorted(files):
                full_path = os.path.join(root, fname)
                rel = os.path.relpath(full_path, publish_dir).replace("\\", "/")
                arcname = f"{app_root}/Contents/MacOS/{rel}"
                st = os.stat(full_path)
                ti = tarfile.TarInfo(name=arcname)
                ti.size = st.st_size
                ti.mtime = now
                ti.mode = 0o755 if fname == "TarungDerajat.App" else 0o644
                with open(full_path, "rb") as f:
                    tar.addfile(ti, f)

    print(f"Created macOS ({arch_label}) installer bundle: {out_targz} ({os.path.getsize(out_targz):,} bytes)")


if __name__ == "__main__":
    if len(sys.argv) < 4:
        print("Usage: python make_macos_bundle.py <publish-dir> <out.tar.gz> <arm64|x64> [version]")
        sys.exit(1)
    build_macos_bundle_tar(sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4] if len(sys.argv) > 4 else "1.0.0")
