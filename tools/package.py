"""Validate both mods and build a fixed-layout, reproducible installation ZIP."""
import json
import re
import struct
import xml.etree.ElementTree as ET
from pathlib import Path
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED

def read(path):
    return json.loads(Path(path).read_text(encoding="utf8"))

def require(ok, name):
    if not ok:
        raise ValueError(name)

version = ET.parse("Directory.Build.props").findtext(".//Version")
mod = read("src/Mod/manifest.json")
pack = read("content/manifest.json")
require(mod["Version"] == pack["Version"] == version, "manifest version")
require(pack["UniqueID"] in [d["UniqueID"] for d in mod["Dependencies"]], "CP dependency")
change = read("content/content.json")["Changes"][0]
require(change["Target"] == "Mods/" + mod["UniqueID"] + "/Tiger", "asset key")
art = Path("content", change["FromFile"])
data = art.read_bytes()
require(data[:8] == b"\x89PNG\r\n\x1a\n" and struct.unpack(">II",data[16:24]) == (240,32), "atlas")
def tokens(locale):
    return {k:sorted(re.findall(r"\{\{.*?\}\}",v)) for k,v in read(f"src/Mod/i18n/{locale}.json").items()}
require(tokens("default") == tokens("zh"), "localization parity")

files = {}
for name in [mod["EntryDll"], "Wildlands.Core.dll"]:
    files["StardewWildlands/"+name] = Path("src/Mod/bin/Release/net6.0", name)
for name in ["manifest.json","i18n/default.json","i18n/zh.json"]:
    files["StardewWildlands/"+name] = Path("src/Mod",name)
for name in ["manifest.json","content.json",change["FromFile"]]:
    files["[CP] Stardew Wildlands/"+name] = Path("content",name)

dest = Path("dist",f"StardewWildlands-{version}.zip")
dest.parent.mkdir(exist_ok=True)
temp = dest.with_suffix(".tmp")
with ZipFile(temp,"w") as z:
    for name,path in sorted(files.items()):
        info = ZipInfo(name)
        info.external_attr = 0o100644 << 16
        z.writestr(info,path.read_bytes(),compress_type=ZIP_DEFLATED)
with ZipFile(temp) as z:
    require(z.testzip() is None and set(z.namelist()) == set(files), "ZIP layout/CRC")
    for name, path in files.items():
        require(z.read(name) == path.read_bytes(),name)
temp.replace(dest)
print("Validated", dest)
