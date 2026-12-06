#!/usr/bin/env python3
"""Compare two screenshots: report changed pixels and their bounding box.

Usage: uv run --with pillow --no-project python tools/imgdiff.py A.png B.png [x0 y0 x1 y1]
Exit code 0 = identical inside the region, 1 = differences.
"""
import sys

from PIL import Image, ImageChops

a = Image.open(sys.argv[1]).convert("RGB")
b = Image.open(sys.argv[2]).convert("RGB")
if a.size != b.size:
    raise SystemExit(f"size mismatch: {a.size} vs {b.size}")

if len(sys.argv) > 5:
    box = tuple(int(v) for v in sys.argv[3:7])
    a = a.crop(box)
    b = b.crop(box)

diff = ImageChops.difference(a, b)
bbox = diff.getbbox()
changed = sum(1 for px in diff.getdata() if px != (0, 0, 0))
total = a.size[0] * a.size[1]
print(f"size={a.size} changed={changed}/{total} ({changed * 100.0 / total:.3f}%) bbox={bbox}")
sys.exit(0 if changed == 0 else 1)
