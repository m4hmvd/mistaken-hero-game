import re
t = open("Assets/Scenes/Level04.unity", encoding="utf-8", errors="replace").read()
for m in re.finditer(r"(?ms)^--- !u!114 &\d+\s*\nMonoBehaviour:.*?(?=^--- |\Z)", t):
    b = m.group(0)
    if "693c6cffdd762dc47b287fa938ac48f5" in b:
        print(b)
