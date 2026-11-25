import re
t = open("Assets/Scenes/Level04.unity", encoding="utf-8", errors="replace").read()
docs = re.split(r"(?m)^--- !u!(\d+) &(\d+)\s*$", t)
for i in range(1, len(docs), 3):
    cid, fid, body = docs[i], docs[i+1], docs[i+2]
    if cid != "1":
        continue
    name = re.search(r"(?m)^  m_Name: (.*)$", body)
    layer = re.search(r"(?m)^  m_Layer: (\d+)$", body)
    tag = re.search(r"(?m)^  m_TagString: (.*)$", body)
    print(f"{fid:>12} layer={layer.group(1) if layer else '?':>2} tag={tag.group(1) if tag else '?':12} {name.group(1).strip() if name else '?'}")
