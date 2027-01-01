"""Check imported assets, identifiers and references without launching the client."""
import collections
import csv
import json
import re
from pathlib import Path
import struct
import zlib

import yaml

root = Path("Resources/Textures/_DreamFall")
protos = Path("Resources/Prototypes/_DreamFall")
errors = []
assets = {}
licenses = collections.Counter()
for f in root.rglob("*.rsic"):
    raw = f.read_bytes()
    offset = 8
    while offset+12 <= len(raw):
        size = int.from_bytes(raw[offset:offset+4],'big')
        kind = raw[offset+4:offset+8]
        chunk = raw[offset+8:offset+8+size]
        offset += size+12
        if not chunk.startswith(b'robusttoolbox_rsic_meta\0'):
            continue
        data = chunk.split(b'\0',1)[1]
        if kind==b'zTXt':
            data = zlib.decompress(data[1:])
        if kind==b'iTXt':
            compressed = data[0]
            data = data[2:].split(b'\0',2)[2]
            if compressed:
                data = zlib.decompress(data)
        info = json.loads(data)
        break
    else:
        raise ValueError(f'Missing metadata in {f}')
    assets[f.relative_to(root.parent).with_suffix(".rsi").as_posix()] = {s["name"] for s in info["states"]}
    licenses[info.get("license", "unknown")] += 1

definitions = {}
for f in protos.rglob("*.yml"):
    for doc in yaml.load_all(f.read_text(encoding="utf-8-sig"), Loader=yaml.CBaseLoader):
        for ent in doc or []:
            key = (ent["type"], ent.get("id"))
            if key in definitions:
                errors.append(f"duplicate {key}")
            definitions[key] = ent

def locale_keys(language):
    folder = Path("Resources/Locale") / language / "_DreamFall"
    return {key for f in folder.rglob("*.ftl")
            for key in re.findall(r"^([-\w]+)\s*=", f.read_text(encoding="utf-8-sig"), re.M)}

required = locale_keys("en-US")
for (kind, ident), ent in definitions.items():
    if kind == "tile" and ent.get("name"):
        required.add(ent["name"])
    if kind == "entity" and ent.get("abstract") != "true" and not ident.startswith(("AppearanceDreamFall", "OrganDreamFall")):
        required.add("ent-" + ident)
for key in sorted(required - locale_keys("ru-RU")):
    errors.append(f"missing Russian translation {key}")

def inherited(t, key):
    while key not in t and "parent" in t:
        t = definitions.get(("tile", t["parent"]), {})
    return t.get(key)

for (kind, ident), ent in definitions.items():
    p = ent.get("parent")
    if isinstance(p, str) and p.startswith("DreamFall") and (kind,p) not in definitions:
        errors.append(f"{ident} missing parent {p}")
    if kind == "tile":
        sprite = Path("Resources"+ent["sprite"])
        size = struct.unpack(">II",sprite.read_bytes()[16:24])
        variants = int(inherited(ent,"variants") or 1)
        if size != (variants*32,32):
            errors.append(f"{ident} {size} vs {variants} variants")
        weights = inherited(ent,"placementVariants")
        if weights and len(weights) != variants:
            errors.append(f"{ident} bad weights")
        for edge in (inherited(ent,"edgeSprites") or {}).values():
            if not Path("Resources"+edge).exists():
                errors.append(f"{ident} missing edge {edge}")
    if kind == "species":
        for ref in ("prototype", "dollPrototype"):
            if ("entity", ent[ref]) not in definitions:
                errors.append(f"{ident} missing {ref}")
        doll = definitions.get(("entity", ent["dollPrototype"]), {})
        initial = next((c for c in doll.get("components", []) if c["type"] == "InitialBody"), {})
        for part in "Head Torso ArmLeft ArmRight HandLeft HandRight LegLeft LegRight FootLeft FootRight Eyes".split():
            organ = initial.get("organs", {}).get(part)
            if ident == "DreamFallSkeleton" and part == "Eyes" and organ == "OrganHumanEyes":
                continue
            if organ != "Organ"+ident+part or ("entity", organ) not in definitions:
                errors.append(f"{ident} invalid {part}: {organ}")
    if kind == "marking":
        for layer in ent["sprites"]:
            if layer["state"] not in assets.get(layer["sprite"], set()):
                errors.append(f"{ident} missing marking layer {layer}")
    if kind == "markingsGroup":
        for layer, limits in ent.get("limits", {}).items():
            for code in limits.get("default", []):
                marking = definitions.get(("marking", code), {})
                if ident not in marking.get("groupWhitelist", []) or marking.get("bodyPart") != layer.split(".")[-1]:
                    errors.append(f"{ident} invalid marking {code} on {layer}")
    for c in ent.get("components",[]):
        if c["type"] == "VisualOrgan" and ident.startswith("OrganDreamFall"):
            sprite = c["data"]["sprite"]
            for sex in ("Male", "Female"):
                state = c.get("sexStateOverrides", {}).get(sex)
                if state not in assets.get(sprite, set()):
                    errors.append(f"{ident} missing {sex} {sprite} {state}")
        sprite = c.get("sprite","")
        if not sprite.startswith("_DreamFall/"):
            continue
        if sprite not in assets:
            errors.append(f"{ident} missing {sprite}")
            continue
        for layer in [c]+c.get("layers",[]):
            if "state" in layer and layer["state"] not in assets[sprite]:
                errors.append(f"{ident} missing {sprite} {layer['state']}")
        if c.get("equippedState") and c["equippedState"] not in assets[sprite]:
            errors.append(f"{ident} missing equipped state")
        if c["type"] == "Sprite":
            for comp in ent.get("components",[]):
                if comp["type"]=="IconSmooth":
                    for group in comp.get("states",[]):
                        for n in range(8):
                            state=group["base"]+str(n)
                            if state not in assets[sprite]:
                                errors.append(f"{ident} smoothing state {state}")
                if comp["type"]=="EntityStorageVisuals":
                    for name in ["stateBaseClosed","stateBaseOpen"]:
                        if comp.get(name) not in assets[sprite]:
                            errors.append(f"{ident} missing {name}")
            for door in ent["components"]:
                if door["type"]=="Door":
                    for k,state in door.items():
                        if k.endswith("SpriteState") and state not in assets[sprite]:
                            errors.append(f"{ident} door state {state}")
rows = list(csv.DictReader(Path("Tools/DreamFall/world.csv").open(encoding="utf8")))
for row in rows:
    if not row["target"]:
        errors.append(f"unmapped {row['source']}")
    kind = "tile" if row["group"]=="Tiles" else "entity"
    if row["target"] and (kind,row["target"]) not in definitions:
        errors.append(f"missing target {row['target']}")
print("RSIC",licenses)
print("PNG",len(list(root.rglob("*.png"))))
for name,items in [("tiles",[r for r in rows if r["group"]=="Tiles"]),("structures",[r for r in rows if r["group"]!="Tiles"])]:
    print(name,sum(bool(r["target"]) for r in items),"/",len(items))
for err in errors[:30]:
    print(err)
print(len(errors),"errors")
raise SystemExit(bool(errors))
