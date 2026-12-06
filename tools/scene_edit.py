#!/usr/bin/env python3
"""Small Unity scene editor driven by plain YAML edits.

Usage:
  uv run --no-project python tools/scene_edit.py <scene> list
  uv run --no-project python tools/scene_edit.py <scene> disable "<GameObject>"
  uv run --no-project python tools/scene_edit.py <scene> enable  "<GameObject>"
  uv run --no-project python tools/scene_edit.py <scene> move "<GameObject>" X Y Z
  uv run --no-project python tools/scene_edit.py <scene> remove-component "<GameObject>" TYPE
      TYPE is a Unity YAML class id ("81") or the body name ("AudioListener").
"""
import re
import sys

DOC = re.compile(r"(?m)^--- !u!(\d+) &(\d+)\s*$")


def split_docs(text):
    """Return list of [start, end, class_id, file_id, body] covering the whole file."""
    marks = list(DOC.finditer(text))
    out = []
    for idx, m in enumerate(marks):
        start = m.start()
        end = marks[idx + 1].start() if idx + 1 < len(marks) else len(text)
        out.append([start, end, m.group(1), m.group(2), text[start:end]])
    return out


def find_go(docs, name):
    for d in docs:
        if d[2] == "1":
            nm = re.search(r"(?m)^  m_Name: (.*)$", d[4])
            if nm and nm.group(1).strip() == name:
                return d
    raise SystemExit(f"GameObject not found: {name}")


def main():
    path = sys.argv[1]
    cmd = sys.argv[2]
    text = open(path, encoding="utf-8", errors="replace").read()
    docs = split_docs(text)

    if cmd == "list":
        for d in docs:
            if d[2] == "1":
                nm = re.search(r"(?m)^  m_Name: (.*)$", d[4])
                print(f"&{d[3]} {nm.group(1).strip() if nm else '?'}")
        return

    name = sys.argv[3]
    target = find_go(docs, name)

    if cmd in ("disable", "enable"):
        flag = "0" if cmd == "disable" else "1"
        target[4] = re.sub(r"(?m)^  m_IsActive: \d+$", f"  m_IsActive: {flag}", target[4])

    elif cmd == "move":
        x, y, z = sys.argv[4], sys.argv[5], sys.argv[6]
        moved = False
        for d in docs:
            if d[2] == "4" and f"m_GameObject: {{fileID: {target[3]}}}" in d[4]:
                d[4] = re.sub(
                    r"(?m)^  m_LocalPosition: .*$",
                    f"  m_LocalPosition: {{x: {x}, y: {y}, z: {z}}}",
                    d[4],
                )
                moved = True
        if not moved:
            raise SystemExit(f"no Transform for {name}")

    elif cmd == "collider":
        # collider "<GameObject>" ox oy sx sy  -> 2D box offset + size
        ox, oy, sx, sy = sys.argv[4:8]
        changed = False
        for d in docs:
            if d[2] != "61" or f"m_GameObject: {{fileID: {target[3]}}}" not in d[4]:
                continue
            d[4] = re.sub(
                r"(?m)^  m_Offset: .*$", f"  m_Offset: {{x: {ox}, y: {oy}}}", d[4]
            )
            d[4] = re.sub(
                r"(?m)^  m_Size: .*$", f"  m_Size: {{x: {sx}, y: {sy}}}", d[4]
            )
            changed = True
        if not changed:
            raise SystemExit(f"no BoxCollider2D on {name}")

    elif cmd == "layer":
        value = sys.argv[4]
        target[4] = re.sub(r"(?m)^  m_Layer: \d+$", f"  m_Layer: {value}", target[4])

    elif cmd == "tag":
        value = sys.argv[4]
        target[4] = re.sub(r"(?m)^  m_TagString: .*$", f"  m_TagString: {value}", target[4])

    elif cmd == "remove-component":
        want = sys.argv[4]
        removed = 0
        for d in docs:
            if f"m_GameObject: {{fileID: {target[3]}}}" not in d[4]:
                continue
            if d is target:
                continue
            body_type = re.search(r"(?m)^(\w+):", d[4].lstrip())
            is_match = d[2] == want or (
                body_type is not None and body_type.group(1) == want
            )
            if not is_match:
                continue
            target[4] = target[4].replace(f"  - component: {{fileID: {d[3]}}}\n", "")
            d[4] = ""
            removed += 1
        if not removed:
            raise SystemExit(f"no '{want}' component on {name}")

    else:
        raise SystemExit(f"unknown command: {cmd}")

    # Keep the "%YAML 1.1" / "%TAG" preamble; Unity refuses the file without it.
    prefix = text[: docs[0][0]] if docs else text
    out = prefix + "".join(d[4] for d in docs)
    open(path, "w", encoding="utf-8", newline="\n").write(out)
    print(f"{cmd} ok: {name}" + (f" ({sys.argv[4]})" if cmd == "remove-component" else ""))


if __name__ == "__main__":
    main()
