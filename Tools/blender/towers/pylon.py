"""The pylon: a standing rune stone with lime runes that glow while it carries power. No weapon.

The Base is the plinth, a low step and the stone; the runes are Glow_Runes, so the game can dim
them when the pylon carries no power. The Turret is an empty at the top of the stone and never
turns (TowerView still looks it up). The lime is the runes. The pylon has upgrades (it powers
more towers), so it has level pieces like the towers.
Run like the cannon (see towers/cannon.py). Blender axes: front -Y, Z is up.
"""

import importlib
import math
import sys

if "E:/Thesis/Tools/blender" not in sys.path:
    sys.path.insert(0, "E:/Thesis/Tools/blender")
import common  # noqa: E402

importlib.reload(common)
from common import (PLINTH_H, attach, banner, beam, bevel, crown, crystal, empty, finish,  # noqa: E402
                    frustum, join, level_ring, mat_flat, mat_glow, plinth, set_origin, tower_root)

TOWER = "pylon"

STEP = PLINTH_H + 0.10
SHOULDER = 1.85        # where the stone's sides turn into its bevelled top
TOP = 2.05
DEPTH = 0.55           # the stone is a slab: this much as deep as it is wide


def half_depth(z):
    r = 0.48 + (0.34 - 0.48) * (z - STEP) / (SHOULDER - STEP)
    return r * 0.7071 * DEPTH


def rune(mat, x, z, y_sign, glyph):
    """One rune: strokes on the stone's face (+Y or -Y), drawn in (x, z) and laid on the face."""
    out = []
    for (x0, z0, x1, z1) in glyph:
        y0 = y_sign * (half_depth(z + z0) + 0.006)
        y1 = y_sign * (half_depth(z + z1) + 0.006)
        out.append(beam("Stroke", mat, (x + x0, y0, z + z0), (x + x1, y1, z + z1), 0.04, 0.02))
    return out


# three made-up runes, strokes as (x0, z0, x1, z1) round the rune's centre
GLYPHS = [
    [(0.0, -0.15, 0.0, 0.15), (0.0, 0.08, 0.10, 0.15), (0.0, 0.0, 0.10, -0.08)],
    [(-0.06, -0.15, -0.06, 0.15), (0.06, -0.15, 0.06, 0.15), (-0.06, 0.05, 0.06, -0.05)],
    [(0.0, -0.15, 0.0, 0.15), (-0.09, 0.15, 0.0, 0.04), (0.09, 0.15, 0.0, 0.04)],
]


def build():
    common.clear_scene()
    m = common.materials()
    lime = mat_glow("pylon_runes", "pylon", strength=1.2)
    orb = mat_glow("pylon_orb", "pylon", strength=1.4)

    root = tower_root(TOWER)

    # ------------------------------------------------ Base: plinth, step, the standing stone
    parts = [plinth()]
    parts.append(bevel(frustum("Step", [m["stone_top"], m["stone_face"]], 0.62, 0.58, PLINTH_H, STEP,
                               sides=4, start_deg=45.0, seg_mats=[1, 1, 0]), width=0.015, angle_deg=30.0))
    stone = frustum("Stone", [m["rock_face"]], 0.48, 0.34, STEP, SHOULDER, sides=4, start_deg=45.0, top=False)
    cap = frustum("Top", [m["rock_top"]], 0.34, 0.16, SHOULDER, TOP, sides=4, start_deg=45.0)
    for piece in (stone, cap):
        common.place(piece, scale=(1.0, DEPTH, 1.0))
    parts.append(bevel(join("Stone", [stone, cap]), width=0.02, angle_deg=25.0))
    base = join("Base", parts)
    set_origin(base, (0.0, 0.0, 0.0))
    attach(base, root)
    attach(level_ring(), root)

    strokes = []
    for i, z in enumerate((0.70, 1.12, 1.54)):
        for y_sign in (1, -1):
            strokes += rune(lime, 0.0, z, y_sign, GLYPHS[i])
    attach(join("Glow_Runes", strokes), base)

    # ------------------------------------------------ Turret: a pivot at the top of the stone; it never turns
    turret = empty("Turret", (0.0, 0.0, TOP), parent=root)

    # ------------------------------------------------ level 2: a banner, an iron band round the stone
    attach(banner("L2_Banner", mat_flat("pylon_cloth", "pylon", roughness=0.85), m["iron"],
                  -0.62, 0.48, PLINTH_H, 1.45, width=0.30, drop=0.40, side=-1), base)
    band = frustum("L2_Trim", [m["iron"]], 0.47, 0.465, 0.42, 0.50, sides=4, start_deg=45.0)
    common.place(band, scale=(1.06, DEPTH * 1.12, 1.0))
    attach(band, base)

    # ------------------------------------------------ level 3: a gilded crown on the stone, a floating orb
    gold = crown("L3_Crown", m["gold"], 0.30, SHOULDER - 0.10, spikes=4, ring_h=0.08, spike_h=0.13, closed=True)
    common.place(gold, scale=(1.0, 0.75, 1.0))
    attach(gold, base)
    ball = crystal("L3_GlowOrb", [orb], 0.10, 0.20, h_bottom=0.20, sides=6)
    common.place(ball, (0.0, 0.0, TOP + 0.30))
    attach(ball, turret)
    return root


def main():
    return finish(TOWER, build(), height=2.5, turret_yaw_deg=0.0)


if __name__ == "__main__":
    result = main()
