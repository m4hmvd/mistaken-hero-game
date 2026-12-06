#!/usr/bin/env python3
"""Give a Unity scene's tilemaps working 2D collision.

Level01 has the working recipe: every paint-bearing Tilemap carries
TilemapCollider2D (used-by-composite) + CompositeCollider2D + a static
Rigidbody2D. Levels 02-07 shipped without any of them, so the player falls
straight through the floor.

Usage: uv run --no-project python tools/add_tilemap_colliders.py <scene.unity>
"""
import re
import sys

DOC = re.compile(r"(?m)^--- !u!(\d+) &(\d+)\s*$")

GROUND_LAYER = "3"
TILEMAP = "1839735485"
TILEMAP_COLLIDER = "19719996"
COMPOSITE = "66"
RIGIDBODY = "50"
GAMEOBJECT = "1"

TILEMAP_COLLIDER_BLOCK = """--- !u!19719996 &{fid}
TilemapCollider2D:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_Density: 1
  m_Material: {{fileID: 0}}
  m_IsTrigger: 0
  m_UsedByEffector: 0
  m_UsedByComposite: 1
  m_Offset: {{x: 0, y: 0}}
  m_MaximumTileChangeCount: 1000
  m_ExtrusionFactor: 0.00001
"""

COMPOSITE_BLOCK = """--- !u!66 &{fid}
CompositeCollider2D:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_Density: 1
  m_Material: {{fileID: 0}}
  m_IsTrigger: 0
  m_UsedByEffector: 0
  m_UsedByComposite: 0
  m_Offset: {{x: 0, y: 0}}
  m_GeometryType: 1
  m_GenerationType: 0
  m_EdgeRadius: 0
  m_VertexDistance: 0.0005
  m_OffsetDistance: 0.00005
"""

RIGIDBODY_BLOCK = """--- !u!50 &{fid}
Rigidbody2D:
  serializedVersion: 4
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_BodyType: 2
  m_Simulated: 1
  m_UseFullKinematicContacts: 0
  m_UseAutoMass: 0
  m_Mass: 1
  m_LinearDrag: 0
  m_AngularDrag: 0.05
  m_GravityScale: 0
  m_Material: {{fileID: 0}}
  m_Interpolate: 0
  m_SleepingMode: 1
  m_CollisionDetection: 0
  m_Constraints: 0
"""


def split_docs(text):
    marks = list(DOC.finditer(text))
    docs = []
    for i, m in enumerate(marks):
        start = m.start()
        end = marks[i + 1].start() if i + 1 < len(marks) else len(text)
        docs.append({"class_id": m.group(1), "fid": m.group(2), "body": text[start:end]})
    return text[: marks[0].start()] if marks else text, docs


def main():
    path = sys.argv[1]
    text = open(path, encoding="utf-8", errors="replace").read()
    prefix, docs = split_docs(text)

    used = {d["fid"] for d in docs}
    next_fid = 1900000000

    def new_fid():
        nonlocal next_fid
        while str(next_fid) in used:
            next_fid += 1
        used.add(str(next_fid))
        fid = str(next_fid)
        next_fid += 1
        return fid

    owner = {}          # component fileID -> owning GameObject fileID
    for d in docs:
        m = re.search(r"m_GameObject: \{fileID: (\d+)\}", d["body"])
        if m:
            owner[d["fid"]] = m.group(1)

    go_names = {}
    for d in docs:
        if d["class_id"] == GAMEOBJECT:
            m = re.search(r"(?m)^  m_Name: (.*)$", d["body"])
            go_names[d["fid"]] = m.group(1).strip() if m else "?"

    added = []
    relayered = []
    appended = []
    for d in docs:
        if d["class_id"] != GAMEOBJECT:
            continue
        components = re.findall(r"component: \{fileID: (\d+)\}", d["body"])
        types = [c["class_id"] for c in docs if c["fid"] in components]

        if TILEMAP not in types:
            continue

        # PlayerController.whatIsGround is the Ground layer (bit 3).
        before = re.search(r"(?m)^  m_Layer: (\d+)$", d["body"]).group(1)
        if before != GROUND_LAYER:
            d["body"] = re.sub(
                r"(?m)^  m_Layer: \d+$", f"  m_Layer: {GROUND_LAYER}", d["body"], count=1
            )
            relayered.append(go_names[d["fid"]])

        if TILEMAP_COLLIDER in types:
            continue

        ids = [new_fid() for _ in range(3)]
        appended.append(TILEMAP_COLLIDER_BLOCK.format(fid=ids[0], go=d["fid"]))
        appended.append(COMPOSITE_BLOCK.format(fid=ids[1], go=d["fid"]))
        appended.append(RIGIDBODY_BLOCK.format(fid=ids[2], go=d["fid"]))

        extra = "".join(f"  - component: {{fileID: {i}}}\n" for i in ids)
        d["body"] = re.sub(
            r"(?m)^  m_Layer: ",
            extra + "  m_Layer: ",
            d["body"],
            count=1,
        )
        added.append(go_names[d["fid"]])

    if not added and not relayered:
        print("nothing to do: every tilemap already has a collider and the Ground layer")
        return

    out = prefix + "".join(d["body"] for d in docs) + "".join(appended)
    open(path, "w", encoding="utf-8", newline="\n").write(out)
    if added:
        print(f"added colliders to {len(added)} tilemap(s): {', '.join(added)}")
    if relayered:
        print(f"moved to the Ground layer: {', '.join(relayered)}")


if __name__ == "__main__":
    main()
