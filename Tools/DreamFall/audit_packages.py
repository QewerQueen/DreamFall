"""Check restored NuGet metadata for explicit AGPL markers. Does not infer licenses."""
import json
import re
import sys
from pathlib import Path
from xml.etree import ElementTree

root = Path(__file__).resolve().parents[2]
assets = list(root.glob("Content.*/obj/project.assets.json"))
assets += list(root.glob("RobustToolbox/*/obj/project.assets.json"))
if not assets:
    sys.exit("Run dotnet restore before auditing packages.")

packages = {}
for manifest in assets:
    data = json.loads(manifest.read_text(encoding="utf-8-sig"))
    for key, info in data["libraries"].items():
        if info["type"] != "package":
            continue
        packages.setdefault(key, set()).update(Path(p) / info["path"] for p in data["packageFolders"])

flagged, unknown = [], []
for key, paths in sorted(packages.items()):
    spec = next((f for path in paths for f in path.glob("*.nuspec")), None)
    if spec is None:
        unknown.append(key)
        continue
    doc = ElementTree.parse(spec)
    license_node = doc.find(".//{*}license")
    metadata = [doc.findtext(".//{*}licenseUrl") or ""]
    if license_node is not None:
        value = license_node.text or ""
        if license_node.get("type") == "file":
            file = (spec.parent / value).resolve()
            if file.is_relative_to(spec.parent.resolve()) and file.is_file():
                value = file.read_text(encoding="utf-8", errors="replace")
            else:
                value = ""
                unknown.append(key)
        metadata.append(value)
    else:
        unknown.append(key)
    if re.search("agpl|affero", " ".join(metadata), re.I):
        flagged.append(key)

print(f"Manifests: {len(assets)}, packages: {len(packages)}, AGPL markers: {len(flagged)}")
print("Flagged:", ", ".join(flagged) or "none")
print(f"Missing local license text or expression ({len(unknown)}):", ", ".join(unknown))
sys.exit(bool(flagged))
