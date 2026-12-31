from pathlib import Path
import subprocess
import tempfile
import zipfile

root = Path(__file__).resolve().parent
project = root / "src" / "Grt.App" / "Grt.App.csproj"

def output(*args):
    return subprocess.check_output(args, cwd=root, text=True).strip()

version = output("dotnet", "msbuild", str(project), "-getProperty:Version")
build = output("git", "rev-list", "--count", "HEAD")
destination = root / "dist" / "grtmultiplatform" / version
destination.mkdir(parents=True, exist_ok=True)

notes = f"""GRTMultiPlatform {version}, build {build}
Unofficial fork build.

This archive does not include the bundled database or plugins.
The build cannot open GRT's database unless the database passphrase
was available during the build.

These builds are not code-signed. macOS builds are plain programs,
not .app bundles, and have not been tested.

See LICENSE.txt and NOTICE.txt for licensing information.
"""

for rid in ("win-x64", "linux-x64", "osx-arm64", "osx-x64"):
    print(f"\nBuilding {rid}...", flush=True)

    with tempfile.TemporaryDirectory(prefix="gmp-publish-") as temp:
        publish = Path(temp)
        subprocess.run(
            [
                "dotnet", "publish", str(project),
                "-c", "Release",
                "-r", rid,
                "--self-contained",
                "-p:DebugType=none",
                "-o", str(publish),
            ],
            cwd=root,
            check=True,
        )

        archive = destination / (
            f"GRTMultiPlatform-{version}-build{build}-{rid}.zip"
        )

        with zipfile.ZipFile(
            archive, "w", compression=zipfile.ZIP_DEFLATED
        ) as z:
            def add(name, data, executable=False):
                info = zipfile.ZipInfo(f"GRTMultiPlatform/{name}")
                info.create_system = 3
                mode = 0o755 if executable else 0o644
                info.external_attr = (0o100000 | mode) << 16
                info.compress_type = zipfile.ZIP_DEFLATED
                z.writestr(info, data)

            for file in publish.rglob("*"):
                if file.is_file():
                    name = file.relative_to(publish).as_posix()
                    executable = (
                        rid != "win-x64"
                        and name in ("GRTMultiPlatform", "createdump")
                    )
                    add(name, file.read_bytes(), executable)

            add("LICENSE.txt", (root / "LICENSE").read_bytes())
            add("NOTICE.txt", (root / "NOTICE").read_bytes())
            add("README.txt", notes.encode("utf-8"))

        print(f"Created {archive}", flush=True)

print("\nDone.")