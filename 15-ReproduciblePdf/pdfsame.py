"""Compare two PDFs byte for byte, ignoring the trailer /ID.

usage: python pdfsame.py a.pdf b.pdf [--loose]
  --loose  also ignore /CreationDate, /ModDate, XMP dates and font subset tags
exit code: 0 = same, 1 = different
"""
import re
import sys

MASKS = [rb"/ID\s*\[\s*<[0-9A-Fa-f]*>\s*<[0-9A-Fa-f]*>\s*\]"]
LOOSE = [
    rb"/(?:CreationDate|ModDate)\s*\(D:[^)]*\)",                 # Info dates
    rb"<(?:xmp:CreateDate|xmp:ModifyDate|xmp:MetadataDate|dc:date)>[^<]*",  # XMP
    rb"/[A-Z]{6}\+",                                              # subset tags
]


def masked(path, loose):
    data = open(path, "rb").read()
    for pattern in MASKS + (LOOSE if loose else []):
        # same-length placeholder: offsets after the mask stay comparable
        data = re.sub(pattern, lambda m: b"#" * len(m.group()), data)
    return data


def main():
    a_path, b_path = sys.argv[1], sys.argv[2]
    loose = "--loose" in sys.argv[3:]
    a, b = masked(a_path, loose), masked(b_path, loose)
    if a == b:
        print("same" + (" (loose)" if loose else "") + f", {len(a)} bytes")
        return 0
    i = next((k for k in range(min(len(a), len(b))) if a[k] != b[k]), min(len(a), len(b)))
    print(f"differ: sizes {len(a)} / {len(b)}, first difference at byte {i}")
    print("  a:", a[max(0, i - 30):i + 30])
    print("  b:", b[max(0, i - 30):i + 30])
    return 1


if __name__ == "__main__":
    sys.exit(main())
