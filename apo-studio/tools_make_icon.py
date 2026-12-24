# -*- coding: utf-8 -*-
"""Build the APO Studio app icon assets from the chosen V2 'Quad Faders' master.

The 1024 px master is kept at Assets/AppIcon-1024.png.  AppIcon.png is the
512 px export used in docs; AppIcon.ico contains Windows-friendly sizes.
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent
ASSETS = ROOT / "Assets"
MASTER = ASSETS / "AppIcon-1024.png"
ICO_SIZES = [(16, 16), (20, 20), (24, 24), (32, 32), (40, 40), (48, 48),
             (64, 64), (128, 128), (256, 256)]


def main():
    source = Image.open(ASSETS / "icon-source" / "V2-quad-faders-1024.png").convert("RGBA")
    source.save(MASTER)
    source.resize((512, 512), Image.Resampling.LANCZOS).save(ASSETS / "AppIcon.png")
    source.save(ASSETS / "AppIcon.ico", format="ICO", sizes=ICO_SIZES)
    print("AppIcon.png / AppIcon.ico generated from V2 Quad Faders")


if __name__ == "__main__":
    main()
