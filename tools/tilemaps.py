import re
t = open("Assets/Scenes/Level04.unity", encoding="utf-8", errors="replace").read()
docs = re.split(r"(?m)^--- !u!(\d+) &(\d+)\s*$", t)
blocks = [(docs[i], docs[i+1], docs[i+2]) for i in range(1, len(docs), 3)]
names = {}
go_comps = {}
for cid, fid, body in blocks:
    if cid == "1":
        m = re.search(r"(?m)^  m_Name: (.*)$", body)
        names[fid] = m.group(1).strip() if m else "?"
        go_comps[fid] = re.findall(r"component: \{fileID: (\d+)\}", body)
comp_type = {fid: cid for cid, fid, _ in blocks}
for go, comps in go_comps.items():
    types = [comp_type.get(c, "?") for c in comps]
    if "1839735485" in types or "156049354" in types:
        print(f"{names[go]:35s} &{go}  comps={types}")
