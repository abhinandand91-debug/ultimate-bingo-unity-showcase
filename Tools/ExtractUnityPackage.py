#!/usr/bin/env python3
"""Extract a chosen subset of a .unitypackage (plus everything those assets reference) into a project folder.

usage: ExtractUnityPackage.py <extracted_package_dir> <dest_project_root> <src_prefix> <dest_prefix> <list_file>

<extracted_package_dir>  the .unitypackage after `tar -xzf` (one folder per GUID with pathname/asset/asset.meta)
<list_file>              one asset path (as in the package, e.g. Assets/Epic Toon FX/Prefabs/...prefab) per line
GUIDs are preserved, so the extracted assets keep working references.
"""
import os, re, shutil, sys

pkg, dest_root, src_prefix, dest_prefix, list_file = sys.argv[1:6]
GUID = re.compile(r"guid: ([0-9a-f]{32})")

by_path, by_guid = {}, {}
for guid in os.listdir(pkg):
    p = os.path.join(pkg, guid, "pathname")
    if os.path.isfile(p):
        path = open(p, encoding="utf-8").readline().strip()
        by_path[path] = guid
        by_guid[guid] = path

wanted = [l.strip() for l in open(list_file, encoding="utf-8") if l.strip() and not l.startswith("#")]
missing = [w for w in wanted if w not in by_path]
if missing:
    sys.exit("not in package:\n  " + "\n  ".join(missing))

seen, queue = set(), [by_path[w] for w in wanted]
while queue:
    g = queue.pop()
    if g in seen or g not in by_guid:
        continue
    seen.add(g)
    asset = os.path.join(pkg, g, "asset")
    if not os.path.isfile(asset):
        continue
    if by_guid[g].endswith((".prefab", ".mat", ".controller", ".anim", ".asset", ".unity", ".physicMaterial")):
        text = open(asset, encoding="utf-8", errors="ignore").read()
        queue.extend(m for m in GUID.findall(text) if m not in seen)

copied = 0
for g in sorted(seen):
    src_path = by_guid[g]
    if not src_path.startswith(src_prefix):
        print("skip (outside prefix):", src_path)
        continue
    dst = os.path.join(dest_root, dest_prefix + src_path[len(src_prefix):])
    asset = os.path.join(pkg, g, "asset")
    if not os.path.isfile(asset):
        continue                                            # folder entry
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    shutil.copyfile(asset, dst)
    meta = os.path.join(pkg, g, "asset.meta")
    if os.path.isfile(meta):
        shutil.copyfile(meta, dst + ".meta")
    copied += 1
print(f"copied {copied} assets ({sum(os.path.getsize(os.path.join(dest_root, dest_prefix + by_guid[g][len(src_prefix):])) for g in seen if os.path.isfile(os.path.join(pkg, g, 'asset')) and by_guid[g].startswith(src_prefix)) / 1e6:.1f} MB)")
