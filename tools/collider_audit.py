import re, glob, collections
for f in sorted(glob.glob("Assets/Scenes/*.unity")):
    t = open(f, encoding="utf-8", errors="replace").read()
    types = collections.Counter(re.findall(r"(?m)^--- !u!(\d+) &\d+\s*\n(\w+):", t))
    colliders = {name: cid for (cid, name) in set(re.findall(r"(?m)^--- !u!(\d+) &\d+\s*\n(\w+):", t))}
    interesting = {n: c for c, n in set(re.findall(r"(?m)^--- !u!(\d+) &\d+\s*\n(\w+):", t)) if "Collider" in n or "Tilemap" in n or n in ("Grid",)}
    print(f.split("\\")[-1].split("/")[-1], dict(sorted(interesting.items())))
