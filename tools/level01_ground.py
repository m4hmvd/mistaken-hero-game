import re
t = open("Assets/Scenes/Level01.unity", encoding="utf-8", errors="replace").read()
docs = re.split(r"(?m)^--- !u!(\d+) &(\d+)\s*$", t)
blocks = [(docs[i], docs[i+1], docs[i+2]) for i in range(1, len(docs), 3)]
names = {}
for cid, fid, body in blocks:
    if cid == "1":
        m = re.search(r"(?m)^  m_Name: (.*)$", body)
        names[fid] = m.group(1).strip() if m else "?"
for cid, fid, body in blocks:
    if cid in ("19719996", "66", "50"):
        go = re.search(r"m_GameObject: \{fileID: (\d+)\}", body)
        print("=" * 60)
        print("GO:", names.get(go.group(1) if go else "", "?"))
        print(body.strip())
