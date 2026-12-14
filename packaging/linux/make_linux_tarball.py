"""
Packages a self-contained Linux x64 publish folder with a ready-to-run install.sh
and .desktop launcher into a clean .tar.gz with proper POSIX 0755 permissions.
"""
import io
import os
import sys
import tarfile
import time


def build_linux_tarball(publish_dir: str, out_targz: str, version: str = "1.0.0") -> None:
    prefix = f"TarungDerajat-{version}-linux-x64"
    now = int(time.time())

    install_sh = (
        "#!/usr/bin/env bash\n"
        "set -e\n"
        'SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"\n'
        'INSTALL_DIR="$HOME/.local/share/syubadubin/tarung-derajat"\n'
        'BIN_DIR="$HOME/.local/bin"\n'
        'APP_DIR="$HOME/.local/share/applications"\n'
        'mkdir -p "$INSTALL_DIR" "$BIN_DIR" "$APP_DIR"\n'
        'cp -a "$SCRIPT_DIR/app/." "$INSTALL_DIR/"\n'
        'chmod +x "$INSTALL_DIR/TarungDerajat.App"\n'
        'cat > "$BIN_DIR/tarung-derajat" <<EOF\n'
        "#!/usr/bin/env bash\n"
        'cd "$INSTALL_DIR"\n'
        'exec "$INSTALL_DIR/TarungDerajat.App" "$@"\n'
        "EOF\n"
        'chmod +x "$BIN_DIR/tarung-derajat"\n'
        'cat > "$APP_DIR/tarung-derajat.desktop" <<EOF\n'
        "[Desktop Entry]\n"
        "Type=Application\n"
        "Name=Tarung Derajat: Legenda Jagoan Nusantara\n"
        "Comment=2D HD Pixel-Art Beat 'Em Up Nusantara — Syubadubin Studios\n"
        'Exec=$BIN_DIR/tarung-derajat\n'
        "Categories=Game;ActionGame;\n"
        "Terminal=false\n"
        "EOF\n"
        'echo "Terpasang! Jalankan dengan perintah: tarung-derajat"\n'
    ).encode("utf-8")

    os.makedirs(os.path.dirname(os.path.abspath(out_targz)), exist_ok=True)
    with tarfile.open(out_targz, mode="w:gz", format=tarfile.GNU_FORMAT) as tar:
        ti_sh = tarfile.TarInfo(name=f"{prefix}/install.sh")
        ti_sh.size = len(install_sh)
        ti_sh.mtime = now
        ti_sh.mode = 0o755
        tar.addfile(ti_sh, io.BytesIO(install_sh))

        for root, _, files in os.walk(publish_dir):
            for fname in sorted(files):
                full_path = os.path.join(root, fname)
                rel = os.path.relpath(full_path, publish_dir).replace("\\", "/")
                arcname = f"{prefix}/app/{rel}"
                st = os.stat(full_path)
                ti = tarfile.TarInfo(name=arcname)
                ti.size = st.st_size
                ti.mtime = now
                ti.mode = 0o755 if fname == "TarungDerajat.App" else 0o644
                with open(full_path, "rb") as f:
                    tar.addfile(ti, f)

    print(f"Created Linux tarball installer: {out_targz} ({os.path.getsize(out_targz):,} bytes)")


if __name__ == "__main__":
    build_linux_tarball(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else "1.0.0")
