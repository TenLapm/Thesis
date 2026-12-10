"""The archer: a wooden watchtower on stilts with a white canvas roof and a bow at the rail.

The white is the canvas roof, the bow's string and the arrow's fletching. The Turret is the big
mounted bow on its swivel in the middle of the platform; the roof stays put.
Run like the cannon (see towers/cannon.py). Blender axes: the bow faces -Y, Z is up.
"""

import importlib
import sys

if "E:/Thesis/Tools/blender" not in sys.path:
    sys.path.insert(0, "E:/Thesis/Tools/blender")
import common  # noqa: E402

importlib.reload(common)
from common import (attach, beam, bevel, box, banner, crown, finish, frustum, join, lathe,  # noqa: E402
                    level_ring, mat_flat, mat_glow, plinth, set_origin, tower_root)

TOWER = "archer"

LEG = 0.52          # the stilts' corners, from the centre
DECK_Z = 1.25       # top of the platform
ROOF_Z = 2.20       # the roof's eaves
POST = 0.40         # the roof's posts, from the centre
ROOF_R = 0.66       # the roof, centre to corner: kept small so the deck and bow show under it
AIM_Z = DECK_Z + 0.30


def build():
    common.clear_scene()
    m = common.materials()
    canvas = mat_flat("archer_canvas", "archer", roughness=0.9)
    lantern = mat_glow("archer_lantern", "lava_core", strength=4.0)
    arrow_glow = mat_glow("archer_arrow", "#FFF4D6", strength=5.0)

    root = tower_root(TOWER)

    # ------------------------------------------------ Base: plinth, stilts, platform, roof
    parts = [plinth()]
    for sx in (-1, 1):
        for sy in (-1, 1):
            foot = (sx * (LEG + 0.10), sy * (LEG + 0.10), common.PLINTH_H)
            head = (sx * LEG, sy * LEG, DECK_Z - 0.12)
            parts.append(beam("Stilt", m["timber_l"], foot, head, 0.13))
            # the roof's corner posts
            parts.append(beam("Post", m["timber_d"], (sx * POST, sy * POST, DECK_Z), (sx * POST, sy * POST, ROOF_Z), 0.07))
    # a ring of braces halfway up, and the cross braces on the two sides the camera sees most
    zb = 0.78
    for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
        r = LEG + 0.05
        parts.append(beam("Brace", m["timber_d"], (a[0] * r, a[1] * r, zb), (b[0] * r, b[1] * r, zb), 0.07))
    parts.append(beam("Cross", m["timber_d"], (-LEG - 0.06, -LEG - 0.06, 0.35), (LEG, -LEG, DECK_Z - 0.15), 0.06))
    parts.append(beam("Cross", m["timber_d"], (LEG + 0.06, -LEG - 0.06, 0.35), (-LEG, -LEG, DECK_Z - 0.15), 0.06))
    deck = bevel(box("Deck", m["timber_l"], (1.30, 1.30, 0.12), (0.0, 0.0, DECK_Z - 0.06)), width=0.02)
    parts.append(deck)
    for (cx, cy, sx, sy) in ((0.0, -0.62, 1.30, 0.06), (0.0, 0.62, 1.30, 0.06),
                             (-0.62, 0.0, 0.06, 1.30), (0.62, 0.0, 0.06, 1.30)):
        parts.append(box("Rail", m["timber_d"], (sx, sy, 0.07), (cx, cy, DECK_Z + 0.24)))
    roof = frustum("Roof", [canvas], ROOF_R, 0.0, ROOF_Z - 0.04, ROOF_Z + 0.52, sides=4, start_deg=45.0)
    parts.append(bevel(roof, width=0.02, angle_deg=30.0))
    parts.append(frustum("Eave", [canvas], ROOF_R, ROOF_R, ROOF_Z - 0.12, ROOF_Z - 0.04, sides=4, start_deg=45.0))
    parts.append(frustum("Swivel", [m["iron"]], 0.06, 0.05, DECK_Z, AIM_Z - 0.05, sides=6))
    parts.append(beam("LanternHook", m["iron"], (0.66, -0.66, DECK_Z - 0.26), (0.66, -0.66, DECK_Z - 0.12), 0.02))
    base = join("Base", parts)
    set_origin(base, (0.0, 0.0, 0.0))
    attach(base, root)
    attach(level_ring(), root)

    lamp = lathe("Glow_Lantern", [(0.0, -0.08), (0.06, -0.05), (0.06, 0.05), (0.0, 0.08)], [lantern], segments=6)
    common.place(lamp, (0.66, -0.66, DECK_Z - 0.32))
    attach(lamp, base)

    # ------------------------------------------------ Turret: the mounted bow
    tparts = [beam("Stock", m["timber_d"], (0.0, 0.10, AIM_Z - 0.05), (0.0, -0.56, AIM_Z - 0.05), 0.09)]
    # the limbs: an arc bending back from the grip at the front to the tips
    import math
    pts = []
    for k in range(-3, 4):
        t = k / 3.0
        x = 0.70 * t
        y = -0.52 + 0.26 * t * t
        pts.append((x, y, AIM_Z + 0.02 * (1 - t * t)))
    for p0, p1 in zip(pts[:-1], pts[1:]):
        tparts.append(beam("Limb", m["timber_l"], p0, p1, 0.07, 0.06))
    nock = (0.0, -0.04, AIM_Z)
    string = mat_flat("archer_string", "archer", roughness=0.8)
    tparts.append(beam("String", string, pts[0], nock, 0.018))
    tparts.append(beam("String", string, pts[-1], nock, 0.018))
    tparts.append(beam("Arrow", m["timber_l"], (0.0, 0.0, AIM_Z + 0.03), (0.0, -0.74, AIM_Z + 0.03), 0.035))
    tparts.append(frustum("Head", [m["iron"]], 0.05, 0.0, 0.0, 0.14, sides=4))
    common.place(tparts[-1], (0.0, -0.74, AIM_Z + 0.03), (90.0, 0.0, 0.0))
    for sx in (-1, 1):
        tparts.append(box("Fletch", string, (0.10, 0.12, 0.012), (sx * 0.05, -0.04, AIM_Z + 0.03)))
    turret = join("Turret", tparts)
    set_origin(turret, (0.0, 0.0, AIM_Z))
    turret.parent = root

    # ------------------------------------------------ level 2: a pennant on the roof, iron brackets
    flag = banner("L2_Banner", canvas, m["iron"], 0.0, 0.0, ROOF_Z + 0.45, ROOF_Z + 0.92, width=0.30, drop=0.30)
    attach(flag, base)
    trims = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            trims.append(box("Bracket", m["iron"], (0.17, 0.17, 0.05), (sx * LEG, sy * LEG, DECK_Z - 0.16)))
            trims.append(box("Band", m["iron"], (0.16, 0.16, 0.05), (sx * (LEG + 0.07), sy * (LEG + 0.07), 0.62)))
    attach(join("L2_Trim", trims), base)

    # ------------------------------------------------ level 3: a gilded crown at the roof's peak, a shining arrow
    attach(crown("L3_Crown", m["gold"], 0.20, ROOF_Z + 0.30, spikes=4, ring_h=0.08, spike_h=0.14, closed=True), base)
    glow = frustum("L3_GlowArrow", [arrow_glow], 0.065, 0.0, 0.0, 0.18, sides=4)
    common.place(glow, (0.0, -0.76, AIM_Z + 0.03), (90.0, 0.0, 0.0))
    attach(glow, turret)
    return root


def main():
    root = build()
    return finish(TOWER, root, height=2.7, turret_yaw_deg=-130.0)


if __name__ == "__main__":
    result = main()
