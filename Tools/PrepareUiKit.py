#!/usr/bin/env python3
"""
Imports the Figma "Bingo production UI kit" into the Unity project.

The kit's sprites are 2x PNGs with a 40px transparent safety gutter on every side. This tool:
  * crops the gutter off every sprite (backgrounds are copied untouched) so a sprite's size is its visible size;
    sprites whose artwork reaches into the gutter (glows, overhangs) are cropped only as far as is safe
  * rewrites the readme's 9-slice borders (left, top, right, bottom) for the cropped sprites
        -> <out>/uikit_borders.txt   ("folder/name: left,top,right,bottom")
  * writes <name>_white.png copies of the dark single-colour glyph icons, for use on coloured buttons

The input folder is only read, never modified.

Usage:  python3 -I Tools/PrepareUiKit.py <unzipped_kit_dir> [output_dir]
Default output: Assets/_Project/Art/UiKit
"""
import os, re, shutil, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pngutil import read_png, write_png

GUTTER = 40
KEEP_WHOLE = {"backgrounds"}                      # opaque full-screen images: no gutter
WHITE_VARIANTS = [
    "icons/icon_play", "icons/icon_home", "icons/icon_pause", "icons/icon_settings", "icons/icon_sound_on",
    "icons/icon_sound_off", "icons/icon_music", "icons/icon_fast_forward", "icons/icon_timer",
    "powerups/icon_freeze", "powerups/icon_extra_time", "powerups/icon_reveal_next",
]


def crop_gutter(rows):
    """
    Crop the transparent gutter symmetrically, by up to GUTTER px per side, but never into artwork: the crop is the
    smallest margin between the picture and any edge. Returns (rows, pixels_cropped_per_side).
    """
    h, w = len(rows), len(rows[0])

    def first_content(indices_outer, line_has_content):
        for count, i in enumerate(indices_outer):
            if line_has_content(i):
                return count
        return GUTTER

    top = first_content(range(0, min(h, GUTTER + 1)), lambda y: any(px[3] > 8 for px in rows[y]))
    bottom = first_content(range(h - 1, max(-1, h - GUTTER - 2), -1), lambda y: any(px[3] > 8 for px in rows[y]))
    left = first_content(range(0, min(w, GUTTER + 1)), lambda x: any(rows[y][x][3] > 8 for y in range(h)))
    right = first_content(range(w - 1, max(-1, w - GUTTER - 2), -1), lambda x: any(rows[y][x][3] > 8 for y in range(h)))

    m = min(GUTTER, top, bottom, left, right)
    if m <= 0:
        return rows, 0
    return [row[m:w - m] for row in rows[m:h - m]], m


def parse_borders(readme_path):
    borders = {}
    if not os.path.exists(readme_path):
        return borders
    for line in open(readme_path, encoding="utf-8", errors="replace"):
        m = re.match(r"^\s*([\w\-]+/[\w\-]+)\.png:\s*(\d+),(\d+),(\d+),(\d+)\s*$", line)
        if m:
            borders[m.group(1)] = tuple(int(m.group(i)) for i in range(2, 6))
    return borders


def main():
    src = sys.argv[1]
    dst = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project", "Art", "UiKit")
    borders = parse_borders(os.path.join(src, "readme.txt"))
    out_borders = {}

    folders = sorted(d for d in os.listdir(src) if os.path.isdir(os.path.join(src, d)))
    cropped = copied = 0
    for folder in folders:
        os.makedirs(os.path.join(dst, folder), exist_ok=True)
        for name in sorted(os.listdir(os.path.join(src, folder))):
            if not name.lower().endswith(".png"):
                continue
            key = f"{folder}/{name[:-4]}"
            from_path = os.path.join(src, folder, name)
            to_path = os.path.join(dst, folder, name)

            if folder in KEEP_WHOLE:
                shutil.copyfile(from_path, to_path)
                copied += 1
                continue

            _, _, rows = read_png(from_path)
            rows, shift = crop_gutter(rows)
            write_png(to_path, rows)
            cropped += shift > 0
            copied += shift == 0

            if key in borders:
                l, t, r, b = borders[key]
                out_borders[key] = (max(0, l - shift), max(0, t - shift), max(0, r - shift), max(0, b - shift))

            if key in WHITE_VARIANTS:
                white = [[[255, 255, 255, px[3]] for px in row] for row in rows]
                write_png(os.path.join(dst, folder, name[:-4] + "_white.png"), white)

    with open(os.path.join(dst, "uikit_borders.txt"), "w") as f:
        f.write("# folder/name: left,top,right,bottom  (sprite pixels, after the gutter was cropped)\n")
        for key in sorted(out_borders):
            f.write(f"{key}: {','.join(map(str, out_borders[key]))}\n")

    print(f"gutter cropped on {cropped} sprites, {copied} copied as-is, {len(out_borders)} 9-slice borders -> {os.path.normpath(dst)}")


if __name__ == "__main__":
    main()
