"""Exercise the Mac launcher's real build/deploy steps without touching a user's game."""
from pathlib import Path
import os
import subprocess
import tempfile
import zipfile

project = Path(__file__).resolve().parents[1]
with tempfile.TemporaryDirectory(prefix="GigaBonk smoke ") as scratch:
    root = Path(scratch)
    game = root / "Windows Game" / "Megabonk"
    data = game / "Megabonk_Data/il2cpp_data/Metadata"
    data.mkdir(parents=True)
    (data / "global-metadata.dat").touch()
    (game / "UnityPlayer.dll").touch()
    (game / "GameAssembly.dll").touch()
    pe = bytearray(128)
    pe[:2] = b"MZ"
    pe[60] = 64
    pe[64:70] = b'PE\x00\x00\x64\x86'
    (game / "Megabonk.exe").write_bytes(pe)
    pack = root / "Test loader.zip"
    with zipfile.ZipFile(pack, "w") as archive:
        for path in ["winhttp.dll", "dotnet/coreclr.dll", "BepInEx/core/BepInEx.Core.dll",
                     "BepInEx/core/0Harmony.dll", "BepInEx/core/Il2CppInterop.HarmonySupport.dll",
                     "BepInEx/core/BepInEx.Unity.IL2CPP.dll"]:
            archive.writestr("BepInExPack/" + path, pe)
        archive.writestr("BepInExPack/doorstop_config.ini",
                         "[General]\ntarget_assembly = BepInEx/core/BepInEx.Unity.IL2CPP.dll\n")
    fake = root / "test wine"
    fake.write_text('''#!/bin/bash
set -eu
unset WINEDLLOVERRIDES
[[ "$1" == "--bottle" && "$2" == "Demo Bottle" ]]
[[ "$3" == "--dll" && "$4" == "winhttp=n,b" && "$5" == "$PWD/Megabonk.exe" ]]
echo "CrossOver arguments OK" > checked
''')
    fake.chmod(0o755)
    env = dict(os.environ, GIGABONK_GAME=str(game), GIGABONK_BOTTLE="Demo Bottle",
               BEPINEX_PACK=str(pack), CROSSOVER_WINE=str(fake), WINEDLLOVERRIDES="")
    subprocess.run([project / "Run GigaBonk.command"], cwd=root, env=env, check=True)
    assert (game / "checked").read_text().strip() == "CrossOver arguments OK"
    installed = game / "BepInEx/plugins/GigaBonk/GigaBonk.dll"
    assert installed.read_bytes() == (project / "dist/GigaBonk.dll").read_bytes()
    pack.unlink()
    del env["BEPINEX_PACK"]
    installed.write_bytes(b"older build")
    subprocess.run([project / "dev.sh", "deploy"], cwd=root, env=env, check=True)
    assert installed.read_bytes() == (project / "dist/GigaBonk.dll").read_bytes()
    print("PASS first deploy, launch arguments, paths with spaces and offline redeploy")
