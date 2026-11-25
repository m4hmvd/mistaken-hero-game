import re
t = open("Assets/Prefabs/EinabMan.prefab", encoding="utf-8", errors="replace").read()
docs = re.split(r"(?m)^--- !u!(\d+) &(\d+)\s*$", t)
gcs = []
for i in range(1, len(docs), 3):
    cid, fid, body = docs[i], docs[i+1], docs[i+2]
    if cid == "1":
        n = re.search(r"(?m)^  m_Name: (.*)$", body)
        if n and "groundcheck" in n.group(1).strip().lower():
            gcs.append(fid)
for i in range(1, len(docs), 3):
    cid, fid, body = docs[i], docs[i+1], docs[i+2]
    if cid == "4" and any(f"m_GameObject: {{fileID: {g}}}" in body for g in gcs):
        pos = re.search(r"m_LocalPosition: \{([^}]*)\}", body)
        print("prefab groundCheck local:", pos.group(1))
# player collider + controller in prefab
for i in range(1, len(docs), 3):
    cid, fid, body = docs[i], docs[i+1], docs[i+2]
    if cid in ("61", "114"):
        if cid == "61":
            print("prefab collider size:", re.search(r"m_Size: \{([^}]*)\}", body).group(1),
                  "offset:", re.search(r"m_Offset: \{([^}]*)\}", body).group(1))
        elif "693c6cffdd762dc47b287fa938ac48f5" in body:
            for key in ("groundCheckRadius", "whatIsGround", "m_Bits", "moveSpeed", "jumpHeight"):
                for m in re.finditer(rf"(?m)^  {key}: (.*)$", body):
                    print("prefab", key, "=", m.group(1))
