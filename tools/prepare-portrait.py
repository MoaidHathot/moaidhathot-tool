"""Prepare the embedded portrait. Pillow is a development-only dependency.

Usage: python tools/prepare-portrait.py path/to/profile-photo.jpg
The crop is a square close-up suited to a terminal's small image area.
"""

import argparse
import gzip
from pathlib import Path
import struct

from PIL import Image, ImageEnhance, ImageOps


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("--size", type=int, default=384)
    parser.add_argument("--crop", nargs=4, type=float, default=[0.11, 0.04, 0.89, 0.82],
                        metavar=("LEFT", "TOP", "RIGHT", "BOTTOM"))
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[1]
    with Image.open(args.source) as original:
        image = ImageOps.exif_transpose(original).convert("RGB")
        box = tuple(round(v * (image.width if i % 2 == 0 else image.height))
                    for i, v in enumerate(args.crop))
        if not 64 <= args.size <= 1024:
            parser.error("--size must be between 64 and 1024")
        image = ImageOps.fit(image.crop(box), (args.size, args.size), method=Image.Resampling.LANCZOS)
        image = ImageEnhance.Contrast(image).enhance(1.035)
        destination = root / "src" / "MoaidHathot" / "Assets"
        destination.mkdir(parents=True, exist_ok=True)
        image.save(destination / "portrait.jpg", quality=94, optimize=True)
        payload = struct.pack("<II", image.width, image.height) + image.tobytes()
        (destination / "portrait.rgb.gz").write_bytes(gzip.compress(payload, mtime=0))
        print(f"Prepared {image.width}x{image.height} portrait in {destination}")


if __name__ == "__main__":
    main()
