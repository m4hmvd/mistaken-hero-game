#!/usr/bin/env python3
"""Validate Unity YAML documents: class ID must match the body type.

A mismatch (e.g. writing `--- !u!59` for a BoxCollider2D) makes Unity build
the wrong native object and can hard-crash the editor with SIGSEGV.

Usage: python3 tools/validate-unity-yaml.py [root]
Exit code 0 = clean, 1 = problems found.
"""
import glob
import os
import re
import sys

# Unity class IDs -> the type name that must follow in the body.
CLASS_IDS = {
    "1": "GameObject",
    "4": "Transform",
    "20": "Camera",
    "23": "MeshRenderer",
    "29": "OcclusionCullingSettings",
    "33": "MeshFilter",
    "50": "Rigidbody2D",
    "54": "Rigidbody",
    "58": "CircleCollider2D",
    "59": "HingeJoint2D",
    "60": "PolygonCollider2D",
    "61": "BoxCollider2D",
    "64": "MeshCollider",
    "65": "BoxCollider",
    "81": "AudioListener",
    "82": "AudioSource",
    "95": "Animator",
    "104": "RenderSettings",
    "108": "Light",
    "114": "MonoBehaviour",
    "135": "SphereCollider",
    "136": "CapsuleCollider",
    "157": "LightmapSettings",
    "196": "NavMeshSettings",
    "198": "ParticleSystem",
    "199": "ParticleSystemRenderer",
    "212": "SpriteRenderer",
    "222": "CanvasRenderer",
    "223": "Canvas",
    "224": "RectTransform",
    "225": "CanvasGroup",
    "1001": ("PrefabInstance", "Prefab"),
}

# Tilemap and other package scripts use large generated class IDs.
SKIP_ABOVE = 156049354

DOC = re.compile(r"(?m)^--- !u!(\d+) &(\d+)\s*\n(\w+):")


def check(path):
    problems = []
    with open(path, encoding="utf-8", errors="replace") as handle:
        text = handle.read()
    for match in DOC.finditer(text):
        class_id, file_id, body = match.group(1), match.group(2), match.group(3)
        expected = CLASS_IDS.get(class_id)
        if expected is None:
            continue
        allowed = expected if isinstance(expected, tuple) else (expected,)
        if body not in allowed:
            line = text.count("\n", 0, match.start()) + 1
            problems.append(
                f"{path}:{line}: !u!{class_id} &{file_id} declares '{body}', "
                f"expected '{' or '.join(allowed)}'"
            )
    return problems


def main():
    root = sys.argv[1] if len(sys.argv) > 1 else "Assets"
    patterns = ("**/*.unity", "**/*.prefab", "**/*.asset")
    files = sorted({f for p in patterns for f in glob.glob(os.path.join(root, p), recursive=True)})
    problems = [msg for path in files for msg in check(path)]
    for msg in problems:
        print(msg)
    print(f"checked {len(files)} files, {len(problems)} problem(s)")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
