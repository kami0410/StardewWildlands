"""Validate both mods and build a fixed-layout, reproducible installation ZIP."""
import json
import re
import struct
import wave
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
require(change["Target"] == "Mods/" + mod["UniqueID"] + "/Cats", "asset key")
art = Path("content", change["FromFile"])
data = art.read_bytes()
require(data[:8] == b"\x89PNG\r\n\x1a\n" and struct.unpack(">II",data[16:24]) == (3840,6464), "atlas")
def tokens(locale):
    return {k:sorted(re.findall(r"\{\{.*?\}\}",v)) for k,v in read(f"src/Mod/i18n/{locale}.json").items()}
require(tokens("default") == tokens("zh"), "localization parity")

labels = tokens("default")
for key in "tiger leopard snow lion jaguar cheetah cougar wolf bear fox lynx manul".split():
    require("meet."+key in labels and "home."+key in labels, "missing encounter or habit "+key)
require(len({k.casefold() for k in labels}) == len(labels), "ambiguous translation key")
for group,prefix in [("Mood","mood."),("Badge","badge."),("Activity","ai."),("MineRole","job."),("Meal",""),("Coat",""),("PairResult",""),("Temperament","trait.")]:
    domain = "\n".join(path.read_text() for path in Path("src/Core").glob("*.cs"))
    names = re.search(r"enum "+group+r"\s*\{([^}]+)\}",domain).group(1)
    for key in names.split(","):
        require(prefix+key.strip() in labels, group+" translation "+key)
for path in Path("src/Mod").glob("*.cs"):
    for key in re.findall(r'(?:Say|Tr)\("([^"]+)"\)',path.read_text()):
        require(key in labels, "missing "+key)

for key in ("roster","atlasTab","outing","play.Returned","play.Bonus","play.Practice","play.Expired"):
    require(key in labels, "missing guide label "+key)
mod_sources = "\n".join(path.read_text() for path in Path("src/Mod").glob("*.cs"))
require(not re.search(r"SButton\.[A-Z]\b|Keys\.[A-Z]\b",mod_sources), "letter shortcut in Wildlands")
require(all(not any("Key" in token for token in values) for values in labels.values()), "shortcut placeholder")

species=("tiger","leopard","snow","lion","jaguar","cheetah","cougar","wolf","bear","fox","lynx","manul")
for key in species:
    for prefix in ("species.","skill.","special.","habit."):
        require(prefix+key in labels, "missing species label "+prefix+key)
for key in ("Lodge","Tower","Pool"):
    require("cost"+key in labels and "build"+key in labels,"missing facility "+key)

files = {}
samples=set()
for key in species:
    path=Path("src/Mod/assets/calls",key+".wav")
    with wave.open(str(path),"rb") as cue:
        require((cue.getnchannels(),cue.getframerate(),cue.getsampwidth())==(1,24000,2),"call format "+key)
        count=cue.getnframes()
        require(4800<=count<=48000,"call duration "+key)
        raw=cue.readframes(count)
        require(len(raw)==2*count and raw not in samples,"missing samples or repeated call "+key)
        require(500<max(abs(v) for v, in struct.iter_unpack("<h",raw))<32000,"silent or clipped call "+key)
        samples.add(raw)
    files["StardewWildlands/assets/calls/"+key+".wav"]=path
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
