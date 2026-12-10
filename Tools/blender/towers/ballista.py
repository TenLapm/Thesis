"""The ballista: a big wooden crossbow on a turning post. The brown is the crossbow's timber.

The Base is the plinth and the post with its struts; the Turret is the whole crossbow.
Run like the cannon (see towers/cannon.py). Blender axes: the bolt faces -Y, Z is up.
"""

import importlib
import sys

if "E:/Thesis/Tools/blender" not in sys.path:
    sys.path.insert(0, "E:/Thesis/Tools/blender")
import common  # noqa: E402

importlib.reload(common)
from common import (PLINTH_H, attach, banner, beam, bevel, box, crown, cylinder_x, finish,  # noqa: E402
                    frustum, join, level_ring, mat_flat, mat_glow, plinth, set_origin, tower_root)

TOWER = "ballista"

POST_TOP = 0.88
AIM_Z = 1.08


def build():
    common.clear_scene()
    m = common.materials()
    brown = mat_flat("ballista_timber", "ballista", roughness=0.75)
    string = mat_flat("ballista_string", "#D9D2C3", roughness=0.9)
    bolt_glow = mat_glow("ballista_bolt", "lava_core", strength=4.0)

    root = tower_root(TOWER)

    # ------------------------------------------------ Base: plinth, turning post, struts
    parts = [plinth()]
    parts.append(bevel(frustum("Post", [m["timber_d"]], 0.24, 0.19, PLINTH_H, POST_TOP, sides=8, start_deg=22.5),
                       width=0.015, angle_deg=50.0))
    for k in range(4):
        import math
        a = math.radians(45 + 90 * k)
        parts.append(beam("Strut", m["timber_d"], (0.62 * math.cos(a), 0.62 * math.sin(a), PLINTH_H),
                          (0.20 * math.cos(a), 0.20 * math.sin(a), 0.66), 0.08))
        parts.append(box("Foot", m["iron"], (0.14, 0.14, 0.05), (0.62 * math.cos(a), 0.62 * math.sin(a), PLINTH_H + 0.02)))
    base = join("Base", parts)
    set_origin(base, (0.0, 0.0, 0.0))
    attach(base, root)
    attach(level_ring(), root)

    # ------------------------------------------------ Turret: the crossbow
    z = AIM_Z - 0.08
    t = [frustum("Cap", [m["iron"]], 0.27, 0.27, POST_TOP, POST_TOP + 0.07, sides=8, start_deg=22.5)]
    t.append(bevel(box("Stock", brown, (0.20, 1.25, 0.14), (0.0, -0.05, z)), width=0.025))
    t.append(bevel(box("Housing", m["timber_d"], (0.36, 0.20, 0.26), (0.0, -0.58, z + 0.02)), width=0.02))
    # the arms: two bent limbs each side, thick at the housing, swept back to the tips
    for sx in (-1, 1):
        a0 = (sx * 0.14, -0.60, z + 0.04)
        a1 = (sx * 0.50, -0.55, z + 0.06)
        a2 = (sx * 0.86, -0.30, z + 0.06)
        t.append(beam("Arm", brown, a0, a1, 0.13, 0.11))
        t.append(beam("Arm", brown, a1, a2, 0.10, 0.09))
        t.append(beam("String", string, a2, (0.0, 0.26, z + 0.10), 0.025))
    t.append(cylinder_x("Windlass", [m["iron"]], 0.08, 0.40, (0.0, 0.48, z), segments=8))
    for sx in (-1, 1):
        t.append(beam("Handle", m["timber_d"], (sx * 0.22, 0.48, z), (sx * 0.22, 0.48, z + 0.20), 0.04))
    t.append(beam("Bolt", m["timber_l"], (0.0, 0.26, AIM_Z), (0.0, -0.98, AIM_Z), 0.055))
    head = frustum("Head", [m["iron"]], 0.08, 0.0, 0.0, 0.20, sides=4)
    common.place(head, (0.0, -0.98, AIM_Z), (90.0, 0.0, 0.0))
    t.append(head)
    for sx in (-1, 1):
        t.append(box("Fletch", brown, (0.14, 0.16, 0.015), (sx * 0.07, 0.20, AIM_Z)))
    turret = join("Turret", t)
    set_origin(turret, (0.0, 0.0, AIM_Z))
    turret.parent = root

    # ------------------------------------------------ level 2: a banner at the back, iron caps and bands
    attach(banner("L2_Banner", brown, m["iron"], 0.14, 0.60, z, z + 0.80, width=0.32, drop=0.38), turret)
    trims = []
    for sx in (-1, 1):
        trims.append(box("TipCap", m["iron"], (0.14, 0.14, 0.13), (sx * 0.84, -0.31, z + 0.06)))
    for y in (-0.25, 0.15):
        trims.append(box("Band", m["iron"], (0.24, 0.06, 0.18), (0.0, y, z)))
    attach(join("L2_Trim", trims), turret)

    # ------------------------------------------------ level 3: a gilded crown round the post, a burning bolt
    attach(crown("L3_Crown", m["gold"], 0.27, 0.58, spikes=6, ring_h=0.08, spike_h=0.13, closed=True), base)
    glow = frustum("L3_GlowBolt", [bolt_glow], 0.10, 0.0, 0.0, 0.24, sides=4)
    common.place(glow, (0.0, -1.00, AIM_Z), (90.0, 0.0, 0.0))
    attach(glow, turret)
    return root


def main():
    return finish(TOWER, build(), height=1.8, turret_yaw_deg=-130.0)


if __name__ == "__main__":
    result = main()
