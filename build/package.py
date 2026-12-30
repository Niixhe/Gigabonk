"""Create local release artifacts from the binaries tested by ./dev.sh release."""
import hashlib
import io
import json
from pathlib import Path
import re
import struct
import xml.etree.ElementTree as ET
import zipfile

ROOT = Path(__file__).resolve().parents[1]
DIST = ROOT / "dist"
STORE = ROOT / "thunderstore"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def package():
    version = ET.parse(ROOT / "Directory.Build.props").findtext(".//Version")
    require(re.fullmatch(r"\d+\.\d+\.\d+", version), "Expected a three-part release version")
    setup_id = ET.parse(ROOT / "src/Setup/app.manifest").find("{urn:schemas-microsoft-com:asm.v1}assemblyIdentity")
    require(setup_id.get("version") == version + ".0", "Setup manifest version mismatch")
    files = {name: (STORE / name).read_bytes() for name in ("manifest.json", "README.md", "icon.png")}
    files["CHANGELOG.md"] = (ROOT / "CHANGELOG.md").read_bytes()
    manifest = json.loads(files["manifest.json"].decode("utf-8"))
    require(manifest["name"] == "GigaBonk" and manifest["version_number"] == version, "Package version/name mismatch")
    require(0 < len(manifest["description"]) <= 250 and "website_url" in manifest, "Invalid package metadata")
    constants = (ROOT / "src/Shared/Release.cs").read_text(encoding="utf-8")
    pack = re.search(r'const string Pack = "([0-9.]+)"', constants).group(1)
    require(manifest["dependencies"] == ["BepInEx-BepInExPack_IL2CPP-" + pack], "Wrong loader dependency")
    require(files["icon.png"].startswith(b"\x89PNG\r\n\x1a\n") and
            struct.unpack_from(">II", files["icon.png"], 16) == (256, 256), "Expected a 256px PNG")
    require("## " + version in files["CHANGELOG.md"].decode("utf-8"), "Missing release notes")
    require(files["README.md"].decode("utf-8").strip(), "Empty listing")

    plugin = (DIST / "GigaBonk.dll").read_bytes()
    setup = (DIST / "GigaBonkSetup.exe").read_bytes()
    require(plugin.startswith(b"MZ") and setup.startswith(b"MZ") and plugin in setup, "Setup has a different DLL")
    files["BepInEx/plugins/GigaBonk/GigaBonk.dll"] = plugin
    for name, content in [*files.items(), ("GigaBonkSetup.exe", setup)]:
        for prefix in ("/Users/", "/home/", "C:\\Users\\", str(ROOT), str(Path.home())):
            for encoding in ("utf-8", "utf-16le"):
                require(prefix.encode(encoding) not in content, f"Local path in {name}")

    # Explicit filenames and fixed timestamps keep private files and host metadata out.
    stream = io.BytesIO()
    with zipfile.ZipFile(stream, "w") as archive:
        for name, content in files.items():
            entry = zipfile.ZipInfo(name)
            entry.create_system = 3
            entry.external_attr = 0o100644 << 16
            archive.writestr(entry, content, compress_type=zipfile.ZIP_DEFLATED)
    with zipfile.ZipFile(stream) as archive:
        require(archive.namelist() == list(files) and all(archive.read(k) == v for k, v in files.items()),
                "ZIP failed content verification")

    out = DIST / "release" / version
    out.mkdir(parents=True, exist_ok=True)
    artifacts = {f"GigaBonk-{version}-Thunderstore.zip": stream.getvalue(), "GigaBonkSetup.exe": setup}
    checksums = []
    for name, data in artifacts.items():
        (out / name).write_bytes(data)
        checksums.append(f"{hashlib.sha256(data).hexdigest()}  {name}\n")
    (out / "SHA256SUMS.txt").write_bytes("".join(checksums).encode("ascii"))
    print("Verified release files in", out.relative_to(ROOT))


if __name__ == "__main__":
    package()
