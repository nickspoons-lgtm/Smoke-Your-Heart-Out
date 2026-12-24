"""Verify generated maps, sky and streaming music in Unity 6000.3 Windows builds."""
from pathlib import Path
import os
import shutil
import struct
import subprocess
from tempfile import TemporaryDirectory
from collections import Counter

root = Path(__file__).resolve().parents[2]
player = root / "Builds/Windows/SmokeYourHeartOut_Data"

def read_assets():
    bundle = player / "data.unity3d"
    if not bundle.exists():
        return (player / "resources.assets").read_bytes()
    version = (root/"ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    default = Path(os.environ["ProgramFiles"])/"Unity/Hub/Editor"/version/"Editor/Data/Tools/WebExtract.exe"
    extractor = os.environ.get("UNITY_WEBEXTRACT", str(default))
    with TemporaryDirectory() as folder:
        shutil.copyfile(bundle, Path(folder)/bundle.name)
        subprocess.run([extractor,bundle.name],cwd=folder,check=True)
        return (Path(folder)/"data.unity3d_data/resources.assets").read_bytes()

assets = read_assets()
generated = root / "Assets/Resources/Textures/Generated"
summary = Counter()
errors = []

for folder in sorted(generated.iterdir()):
    if not folder.is_dir() or not (folder / f"{folder.name}_basecolor.png").exists():
        continue
    for suffix in ("basecolor", "normal", "height", "roughness", "ao"):
        name = f"{folder.name}_{suffix}"
        with (folder / (name + ".png")).open("rb") as png:
            png.seek(16)
            expected = struct.unpack(">II", png.read(8))
        # Unity 6000.3 Texture2D starts with a padded name, then four flag
        # bytes, width, height, byte count, stripped mips, format and mip count.
        record = struct.pack("<I", len(name)) + name.encode("ascii")
        if assets.count(record) != 1:
            errors.append(f"{name}: missing or ambiguous Texture2D record")
            continue
        offset = (assets.index(record) + len(record) + 3) & ~3
        w, h, size, stripped, fmt, levels = struct.unpack_from("<6I", assets, offset + 4)
        if (w, h) != expected or min(w, h) < 1024 or stripped or levels != max(w, h).bit_length():
            errors.append(f"{name}: source {expected}, player {w}x{h}, {levels} mips, {stripped} stripped")
        summary[(w, h, levels)] += 1

def record_offset(name):
    record = struct.pack("<I",len(name)) + name.encode("ascii")
    if assets.count(record) != 1:
        raise SystemExit(f"{name}: missing or ambiguous record")
    return (assets.index(record)+len(record)+3)&~3

for name in ("ApricotValley","SunsetBillows","FlowerFrost","Calyx","BaledStraw","CedarGrain","WorkDenim","LedgerPaper","AmberResin","SaddleLeather","RollerBrass","Mill_relief","Die_relief","OrchardSteel","Feathers","HammerScale","Cinder","PoolLight","SageEnamel"):
    base = generated if name in ("FlowerFrost","Calyx","BaledStraw","CedarGrain","WorkDenim","LedgerPaper","AmberResin","SaddleLeather","RollerBrass","Mill_relief","Die_relief","OrchardSteel","Feathers","HammerScale","Cinder","PoolLight","SageEnamel") else generated.parent
    with (base/(name+".png")).open("rb") as png:
        png.seek(16)
        expected = struct.unpack(">II",png.read(8))
    w,h,_,stripped,_,levels = struct.unpack_from("<6I",assets,record_offset(name)+4)
    if (w,h)!=expected or stripped or levels!=max(w,h).bit_length():
        errors.append(f"{name}: source {expected}, player {w}x{h}, {levels} mips, {stripped} stripped")
    print(name,w,h,levels)

offset = record_offset("Porchlight")
music = struct.unpack_from("<4If",assets,offset)
if music != (2,2,44100,16,160.0):
    errors.append(f"Porchlight: unexpected clip format {music}")
stream = player/"resources.resource"
if not stream.exists() or stream.stat().st_size < 1024 or b"resources.resource" not in assets[offset:offset+96]:
    errors.append("Missing Porchlight audio stream")
print("Porchlight",music)

if errors or not summary:
    raise SystemExit("\n".join(errors) or "No PBR maps found")
for (width, height, levels), count in summary.items():
    print(f"{count} maps verified at {width}x{height}, {levels} mip levels, none stripped")
