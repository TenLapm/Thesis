"""The flak tower: a squat volley tower with a rack of bolts aimed at the sky, magenta fletching.

The Base is the plinth and a round crenellated drum; the Turret is the rack of nine bolts on its
yoke, tilted up, which turns to aim. The pink is the fletching. One of the two lowest towers.
Run like the cannon (see towers/cannon.py). Blender axes: the rack faces -Y, Z is up.
"""

import importlib
import math
import sys

if "E:/Thesis/Tools/blender" not in sys.path:
    sys.path.insert(0, "E:/Thesis/Tools/blender")
import common  # noqa: E402

importlib.reload(common)
from mathutils import Vector  # noqa: E402

from common import (PLINTH_H, attach, banner, beam, bevel, box, finish, frustum, join, lathe,  # noqa: E402
                    level_ring, mat_flat, mat_glow, plinth, set_origin, tower_root)

TOWER = "flak"

DRUM_TOP = 0.70
PIVOT = Vector((0.0, 0.0, 1.00))
ELEVATION = 55.0
RACK_LEN = 0.84
MERLONS = 8


def build():
    common.clear_scene()
    m = common.materials()
    pink = mat_flat("flak_fletching", "flak", roughness=0.8)
    tips = mat_glow("flak_tips", "flak", strength=1.2)

    root = tower_root(TOWER)
    e = math.radians(ELEVATION)
    fwd = Vector((0.0, -math.cos(e), math.sin(e)))   # where the rack points
    up = Vector((0.0, math.sin(e), math.cos(e)))     # across the rack, in its own "up"

    # ------------------------------------------------ Base: plinth and the crenellated drum
    parts = [plinth()]
    parts.append(bevel(lathe("Drum", [(0.0, PLINTH_H), (0.70, PLINTH_H), (0.66, DRUM_TOP), (0.52, DRUM_TOP),
                                      (0.52, DRUM_TOP - 0.05), (0.0, DRUM_TOP - 0.05)],
                             [m["stone_top"], m["stone_face"]], seg_mats=[1, 1, 0, 0, 0], segments=10, start_deg=18.0),
                       width=0.015, angle_deg=40.0))
    for k in range(MERLONS):
        a = 2.0 * math.pi * (k + 0.5) / MERLONS
        mer = bevel(box("Merlon", m["stone_top"], (0.20, 0.13, 0.17), (0.0, 0.0, 0.0)), width=0.012)
        common.place(mer, (0.59 * math.cos(a), 0.59 * math.sin(a), DRUM_TOP + 0.085), (0.0, 0.0, math.degrees(a) + 90.0))
        parts.append(mer)
    base = join("Base", parts)
    set_origin(base, (0.0, 0.0, 0.0))
    attach(base, root)
    attach(level_ring(), root)

    # ------------------------------------------------ Turret: the yoke and the rack of bolts
    t = [frustum("Swivel", [m["iron"]], 0.16, 0.14, DRUM_TOP - 0.05, DRUM_TOP + 0.04, sides=8)]
    for sx in (-1, 1):
        t.append(beam("Yoke", m["timber_d"], (sx * 0.36, 0.0, DRUM_TOP), (sx * 0.36, 0.0, PIVOT.z + 0.06), 0.08))
        side = PIVOT + Vector((sx * 0.32, 0.0, 0.0))
        # thin rails, not boards: deep boards hid the bolts and their pink fletching from the camera
        t.append(beam("Cheek", m["timber_l"], side - fwd * (RACK_LEN / 2), side + fwd * (RACK_LEN / 2), 0.06, 0.08))
    t.append(beam("Axle", m["iron"], PIVOT + Vector((-0.40, 0, 0)), PIVOT + Vector((0.40, 0, 0)), 0.05))
    for s in (-1, 1):
        mid = PIVOT + fwd * (s * RACK_LEN * 0.42)
        t.append(beam("Board", m["timber_l"], mid + Vector((-0.32, 0, 0)), mid + Vector((0.32, 0, 0)), 0.06, 0.06))
        t.append(beam("Board", m["timber_l"], mid + Vector((-0.32, 0, 0)) - up * 0.15, mid + Vector((0.32, 0, 0)) - up * 0.15, 0.06, 0.06))
    heads, bolts = [], []
    for ix in (-1, 0, 1):
        for iu in (-1, 0, 1):
            c = PIVOT + Vector((0.19 * ix, 0.0, 0.0)) + up * (0.11 * iu)
            rear, front = c - fwd * (RACK_LEN / 2 + 0.06), c + fwd * (RACK_LEN / 2 + 0.04)
            bolts.append(beam("Shaft", m["timber_d"], rear, front, 0.035))
            head = frustum("Head", [m["iron"]], 0.045, 0.0, 0.0, 0.10, sides=4)
            common.transform_mesh(head, common.Matrix.Translation(front) @ fwd.to_track_quat("Z", "Y").to_matrix().to_4x4())
            heads.append((front, head))
            bolts.append(head)
            bolts.append(beam("Fin", pink, rear - fwd * 0.04, rear + fwd * 0.20, 0.17, 0.016))
            bolts.append(beam("Fin", pink, rear - fwd * 0.04, rear + fwd * 0.20, 0.016, 0.17))
    turret = join("Turret", t + bolts)
    shot = PIVOT + fwd * (RACK_LEN / 2 + 0.10)
    set_origin(turret, (0.0, 0.0, shot.z))
    turret.parent = root

    # ------------------------------------------------ level 2: a banner, an iron band round the drum
    attach(banner("L2_Banner", pink, m["iron"], -0.56, 0.42, DRUM_TOP, 1.55, width=0.30, drop=0.38, side=-1), base)
    attach(frustum("L2_Trim", [m["iron"]], 0.705, 0.70, 0.42, 0.50, sides=10, start_deg=18.0), base)

    # ------------------------------------------------ level 3: gilded caps on the merlons, glowing bolt heads
    caps = []
    for k in range(MERLONS):
        a = 2.0 * math.pi * (k + 0.5) / MERLONS
        cap = frustum("Cap", [m["gold"]], 0.12, 0.0, 0.0, 0.10, sides=4, start_deg=45.0)
        common.place(cap, (0.59 * math.cos(a), 0.59 * math.sin(a), DRUM_TOP + 0.17), (0.0, 0.0, math.degrees(a)))
        caps.append(cap)
    attach(join("L3_Crown", caps), base)
    glow = []
    for front, _ in heads:
        g = frustum("Tip", [tips], 0.055, 0.0, 0.0, 0.12, sides=4)
        common.transform_mesh(g, common.Matrix.Translation(front + fwd * 0.01) @ fwd.to_track_quat("Z", "Y").to_matrix().to_4x4())
        glow.append(g)
    attach(join("L3_GlowTips", glow), turret)
    return root


def main():
    return finish(TOWER, build(), height=1.7, turret_yaw_deg=-130.0)


if __name__ == "__main__":
    result = main()
