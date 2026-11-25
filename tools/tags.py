import re
tm = open("ProjectSettings/TagManager.asset", encoding="utf-8", errors="replace").read()
print("--- TagManager ---")
print(tm)
print("--- Level01 player (EinabMan) ---")
t = open("Assets/Scenes/Level01.unity", encoding="utf-8", errors="replace").read()
docs = re.split(r"(?m)^--- !u!(\d+) &(\d+)\s*$", t)
for i in range(1, len(docs), 3):
    cid, fid, body = docs[i], docs[i+1], docs[i+2]
    if cid != "1":
        continue
    name = re.search(r"(?m)^  m_Name: (.*)$", body)
    if not name:
        continue
    n = name.group(1).strip()
    if "inab" in n.lower() or "player" in n.lower() or "ground" in n.lower() or "tilemap" in n.lower():
        layer = re.search(r"(?m)^  m_Layer: (\d+)$", body)
        tag = re.search(r"(?m)^  m_TagString: (.*)$", body)
        print(f"{fid:>12} layer={layer.group(1) if layer else '?'} tag={tag.group(1) if tag else '?'} name={n}")
