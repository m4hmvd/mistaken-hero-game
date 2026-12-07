#!/usr/bin/env python3
"""Report cameras, AudioListeners and their GameObjects in a Unity scene."""
import re
import sys

path = sys.argv[1]
text = open(path, encoding="utf-8", errors="replace").read()
blocks = re.split(r"(?m)^--- !u!(\d+) &(\d+)\s*$", text)

docs = []
for i in range(1, len(blocks), 3):
    docs.append((blocks[i], blocks[i + 1], blocks[i + 2]))

go_name = {}
for cid, fid, body in docs:
    if cid == "1":
        m = re.search(r"m_Name: (.*)", body)
        go_name[fid] = m.group(1).strip() if m else "?"

for cid, fid, body in docs:
    if cid not in ("20", "81"):
        continue
    go = re.search(r"m_GameObject: \{fileID: (\d+)\}", body)
    goto = go.group(1) if go else "?"
    label = "Camera" if cid == "20" else "AudioListener"
    extra = ""
    if cid == "20":
        d = re.search(r"m_Depth: (\S+)", body)
        en = re.search(r"m_Enabled: (\d)", body)
        extra = f" depth={d.group(1) if d else '?'} enabled={en.group(1) if en else '?'}"
    print(f"{label} &{fid} on GO &{goto} '{go_name.get(goto, '?')}'{extra}")
