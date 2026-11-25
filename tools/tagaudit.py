import re, glob
for f in ["Assets/Scenes/Level01.unity", "Assets/Prefabs/EinabMan.prefab"]:
    t = open(f, encoding="utf-8", errors="replace").read()
    docs = re.split(r"(?m)^--- !u!(\d+) &(\d+)\s*$", t)
    for i in range(1, len(docs), 3):
        cid, fid, body = docs[i], docs[i+1], docs[i+2]
        if cid != "1":
            continue
        tag = re.search(r"(?m)^  m_TagString: (.*)$", body)
        if tag and tag.group(1).strip() in ("Player", "MainCamera"):
            name = re.search(r"(?m)^  m_Name: (.*)$", body)
            layer = re.search(r"(?m)^  m_Layer: (\d+)$", body)
            print(f"{f}: {name.group(1).strip()} layer={layer.group(1)} tag={tag.group(1).strip()}")
print("--- CompareTag usage ---")
for f in glob.glob("Assets/Scripts/**/*.cs", recursive=True):
    s = open(f, encoding="utf-8", errors="replace").read()
    for m in re.finditer(r'CompareTag\("([^"]+)"\)', s):
        print(f"{f}: {m.group(1)}")
