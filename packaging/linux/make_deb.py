"""
Builds a standards-compliant Debian/Ubuntu .deb installer package purely in Python
(valid GNU ar archive containing debian-binary, control.tar.gz, and data.tar.gz)
so Windows CI/dev machines can build ready-to-install Linux .deb packages directly.
"""
import io
import os
import sys
import tarfile
import time


def add_ar_member(out: io.BytesIO, name: str, data: bytes) -> None:
    mtime = int(time.time())
    header = (
        f"{name:<16}"
        f"{mtime:<12}"
        f"{0:<6}"
        f"{0:<6}"
        f"{'100644':<8}"
        f"{len(data):<10}"
        f"`\n"
    ).encode("ascii")
    assert len(header) == 60
    out.write(header)
    out.write(data)
    if len(data) % 2 == 1:
        out.write(b"\n")


def build_deb(publish_dir: str, out_deb: str, version: str = "1.0.0") -> None:
    install_prefix = "opt/syubadubin/tarung-derajat"
    now = int(time.time())

    # 1. Build data.tar.gz
    data_buf = io.BytesIO()
    total_size_kb = 0
    with tarfile.open(fileobj=data_buf, mode="w:gz", format=tarfile.GNU_FORMAT) as tar:
        for root, _, files in os.walk(publish_dir):
            for fname in sorted(files):
                full_path = os.path.join(root, fname)
                rel = os.path.relpath(full_path, publish_dir).replace("\\", "/")
                arcname = f"./{install_prefix}/{rel}"
                st = os.stat(full_path)
                total_size_kb += max(1, st.st_size // 1024)
                ti = tarfile.TarInfo(name=arcname)
                ti.size = st.st_size
                ti.mtime = now
                ti.uid = 0
                ti.gid = 0
                ti.uname = "root"
                ti.gname = "root"
                ti.mode = 0o755 if fname == "TarungDerajat.App" else 0o644
                with open(full_path, "rb") as f:
                    tar.addfile(ti, f)

        # Launcher wrapper in /usr/local/bin/tarung-derajat
        launcher_script = (
            "#!/usr/bin/env bash\n"
            "set -e\n"
            'cd "/opt/syubadubin/tarung-derajat"\n'
            'exec "/opt/syubadubin/tarung-derajat/TarungDerajat.App" "$@"\n'
        ).encode("utf-8")
        ti_bin = tarfile.TarInfo(name="./usr/local/bin/tarung-derajat")
        ti_bin.size = len(launcher_script)
        ti_bin.mtime = now
        ti_bin.mode = 0o755
        tar.addfile(ti_bin, io.BytesIO(launcher_script))

        # Desktop entry in /usr/share/applications/tarung-derajat.desktop
        desktop_entry = (
            "[Desktop Entry]\n"
            "Type=Application\n"
            "Name=Tarung Derajat: Legenda Jagoan Nusantara\n"
            "Comment=2D HD Pixel-Art Beat 'Em Up Nusantara — Syubadubin Studios\n"
            "Exec=/usr/local/bin/tarung-derajat\n"
            "Categories=Game;ActionGame;\n"
            "Terminal=false\n"
        ).encode("utf-8")
        ti_desk = tarfile.TarInfo(name="./usr/share/applications/tarung-derajat.desktop")
        ti_desk.size = len(desktop_entry)
        ti_desk.mtime = now
        ti_desk.mode = 0o644
        tar.addfile(ti_desk, io.BytesIO(desktop_entry))

    data_bytes = data_buf.getvalue()

    # 2. Build control.tar.gz
    control_text = (
        "Package: tarung-derajat\n"
        f"Version: {version}\n"
        "Section: games\n"
        "Priority: optional\n"
        "Architecture: amd64\n"
        f"Installed-Size: {total_size_kb}\n"
        "Maintainer: Ariana Mischa Fadhila <syubadubin@studios.local>\n"
        "Homepage: https://github.com/SyubadubinStudios/Tarung.Derajat\n"
        "Description: Tarung Derajat - Legenda Jagoan Nusantara (2D)\n"
        " 2D HD pixel-art side-scrolling beat 'em up & fighting RPG across 12 regions\n"
        " of Indonesia, built with .NET 10, Avalonia UI, and Blitz.Net.\n"
        " Created by Ariana Mischa Fadhila of Syubadubin Studios.\n"
    ).encode("utf-8")

    control_buf = io.BytesIO()
    with tarfile.open(fileobj=control_buf, mode="w:gz", format=tarfile.GNU_FORMAT) as ctar:
        ti_ctl = tarfile.TarInfo(name="./control")
        ti_ctl.size = len(control_text)
        ti_ctl.mtime = now
        ti_ctl.mode = 0o644
        ctar.addfile(ti_ctl, io.BytesIO(control_text))
    control_bytes = control_buf.getvalue()

    # 3. Assemble GNU ar .deb container
    deb_buf = io.BytesIO()
    deb_buf.write(b"!<arch>\n")
    add_ar_member(deb_buf, "debian-binary", b"2.0\n")
    add_ar_member(deb_buf, "control.tar.gz", control_bytes)
    add_ar_member(deb_buf, "data.tar.gz", data_bytes)

    os.makedirs(os.path.dirname(os.path.abspath(out_deb)), exist_ok=True)
    with open(out_deb, "wb") as out:
        out.write(deb_buf.getvalue())
    print(f"Created Debian installer: {out_deb} ({os.path.getsize(out_deb):,} bytes)")


if __name__ == "__main__":
    if len(sys.argv) < 3:
        print("Usage: python make_deb.py <linux-x64-publish-dir> <output.deb> [version]")
        sys.exit(1)
    build_deb(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else "1.0.0")
