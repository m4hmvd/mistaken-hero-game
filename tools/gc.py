import re
t = open("Assets/Scenes/Level04.unity", encoding="utf-8", errors="replace").read()
docs = re.split(r"(?m)^--- !u!(\d+) &(\d+)\s*$", t)
for i in range(1, len(docs), 3):
    cid, fid, body = docs[i], docs[i+1], docs[i+2]
    if cid == "4" and ("2140311660" in body or "2140311655" in body or "2140311652" in body):
        print("=" * 50)
        print(body.strip()[:600])
print("--- EINB transform ---")
for i in range(1, len(docs), 3):
    cid, fid, body = docs[i], docs[i+1], docs[i+2]
    if cid == "4" and "m_GameObject: {fileID: 2140311653}" in body:
        print(body.strip()[:400])
