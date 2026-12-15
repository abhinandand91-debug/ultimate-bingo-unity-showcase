#!/usr/bin/env python3
"""
Makes the blue version of the card's centre FREE cell (the kit's one is green, which blends into the green board).
Reads  Assets/_Project/Art/UiKit/board/cell_free.png  and writes  cell_free_blue.png  next to it.
Only the green parts are recoloured (circle, star and the circle's shadow); the cream tile is left alone.
"""
import colorsys, os, sys
sys.path.insert(0, os.path.dirname(__file__))
from pngutil import read_png, write_png

folder = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Art", "UiKit", "board")
_w, _h, rows = read_png(os.path.join(folder, "cell_free.png"))
out = []
for row in rows:
    new = []
    for px in row:
        r, g, b, a = (px[0], px[1], px[2], px[3] if len(px) > 3 else 255)
        h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        deg = h * 360
        if a > 0 and 70 <= deg <= 170 and s > 0.06:
            deg = 213 + (deg - 90) * 0.5          # lime -> sky blue, dark green -> deep blue
            s = min(1.0, s * 1.05)
            r2, g2, b2 = colorsys.hsv_to_rgb((deg % 360) / 360, s, v)
            r, g, b = int(r2 * 255), int(g2 * 255), int(b2 * 255)
        new.append((r, g, b, a))
    out.append(new)
write_png(os.path.join(folder, "cell_free_blue.png"), out)
print("wrote cell_free_blue.png")
