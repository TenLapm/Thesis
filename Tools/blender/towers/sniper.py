"""The sniper: a tall, thin marksman's spire with a violet roof and a heavy crossbow on top.

The tallest tower of the set. The Base is the plinth, the spire, its platform and the roof on
four posts; the Turret is the heavy crossbow on the platform, under the roof. The violet is the
roof and the gem at its peak.
Run like the cannon (see towers/cannon.py). Blender axes: the crossbow faces -Y, Z is up.
"""

import importlib
import sys

if "E:/Thesis/Tools/blender" not in sys.path:
    sys.path.insert(0, "E:/Thesis/Tools/blender")
import common  # noqa: E402

importlib.reload(common)
from common import (PLINTH_H, attach, banner, beam, bevel, box, crown, crystal, finish,  # noqa: E402
                    frustum, join, level_ring, mat_flat, mat_glow, plinth, prism_x, set_origin, tower_root)

TOWER = "sniper"

SPIRE_TOP = 2.00
DECK = 2.12          # the platform's floor
POST = 0.36
EAVES = 2.95         # high, so the camera sees the crossbow under the roof
AIM_Z = DECK + 0.30


def spire_half_width(z):
    """Half the spire's width at height z (a square, 0.39 at the foot to 0.28 at the top)."""
    return 0.39 + (0.28 - 0.39) * (z - PLINTH_H) / (SPIRE_TOP - PLINTH_H)


def build():
    common.clear_scene()
    m = common.materials()
    violet = mat_flat("sniper_roof", "sniper", roughness=0.7)
    gem = mat_glow("sniper_gem", "sniper", strength=1.2)
    sight = mat_glow("sniper_sight", "#D9B8FF", strength=1.4)

    root = tower_root(TOWER)

    # ------------------------------------------------ Base: plinth, spire, platform, roof
    parts = [plinth()]
    spire = frustum("Spire", [m["stone_top"], m["stone_face"]], 0.55, 0.40, PLINTH_H, SPIRE_TOP,
                    sides=4, start_deg=45.0, seg_mats=[1, 1, 0])
    parts.append(bevel(spire, width=0.02, angle_deg=30.0))
    # a stepped corbel under the platform, then the platform overhanging the spire
    parts.append(bevel(frustum("Corbel", [m["stone_shadow"], m["stone_face"]], 0.42, 0.56, SPIRE_TOP - 0.10, SPIRE_TOP,
                               sides=4, start_deg=45.0, seg_mats=[0, 0, 1]), width=0.015, angle_deg=30.0))
    parts.append(bevel(box("Platform", m["stone_top"], (0.86, 0.86, DECK - SPIRE_TOP), (0.0, 0.0, (SPIRE_TOP + DECK) / 2.0)),
                       width=0.02))
    # arrow slits on the four faces
    for z in (0.85, 1.45):
        hw = spire_half_width(z)
        for (sx, sy, w, d) in ((0, 1, 0.07, 0.03), (0, -1, 0.07, 0.03), (1, 0, 0.03, 0.07), (-1, 0, 0.03, 0.07)):
            parts.append(box("Slit", m["dark"], (w, d, 0.22), (sx * (hw - 0.005), sy * (hw - 0.005), z)))
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(beam("Post", m["timber_d"], (sx * POST, sy * POST, DECK), (sx * POST, sy * POST, EAVES), 0.07))
    roof = frustum("Roof", [violet], 0.66, 0.0, EAVES - 0.04, EAVES + 0.50, sides=4, start_deg=45.0)
    parts.append(bevel(roof, width=0.02, angle_deg=30.0))
    base = join("Base", parts)
    set_origin(base, (0.0, 0.0, 0.0))
    attach(base, root)
    attach(level_ring(), root)

    peak = crystal("Glow_Gem", [gem], 0.07, 0.24, h_bottom=0.10, sides=4)
    common.place(peak, (0.0, 0.0, EAVES + 0.54))
    attach(peak, base)

    # ------------------------------------------------ Turret: the heavy crossbow
    z = AIM_Z - 0.05
    t = [frustum("Swivel", [m["iron"]], 0.10, 0.08, DECK, z - 0.04, sides=6)]
    # kept inside 0.48 of the axis: the posts stand 0.51 out, and the crossbow turns between them
    t.append(bevel(box("Stock", m["timber_d"], (0.14, 0.74, 0.12), (0.0, -0.06, z)), width=0.015))
    for sx in (-1, 1):
        t.append(beam("Prod", m["iron"], (sx * 0.06, -0.38, z + 0.02), (sx * 0.42, -0.20, z + 0.02), 0.08, 0.06))
        t.append(beam("String", m["iron"], (sx * 0.42, -0.20, z + 0.03), (0.0, 0.16, z + 0.05), 0.018))
    t.append(beam("Bolt", m["timber_l"], (0.0, 0.16, AIM_Z), (0.0, -0.36, AIM_Z), 0.04))
    head = frustum("Head", [m["iron"]], 0.06, 0.0, 0.0, 0.11, sides=4)
    common.place(head, (0.0, -0.36, AIM_Z), (90.0, 0.0, 0.0))
    t.append(head)
    for sx in (-1, 1):
        t.append(box("Fletch", violet, (0.10, 0.10, 0.014), (sx * 0.05, 0.12, AIM_Z)))
    turret = join("Turret", t)
    set_origin(turret, (0.0, 0.0, AIM_Z))
    turret.parent = root

    # ------------------------------------------------ level 2: a long banner down the spire, iron bands
    hw = spire_half_width(1.85)
    cloth = prism_x("L2_Banner", violet, [(0.0, 1.95), (0.30, 1.95), (0.30, 1.32), (0.15, 1.44), (0.0, 1.32)], 0.0, 0.025)
    import math
    from mathutils import Matrix
    cloth.data.transform(Matrix.Translation((0.15, hw + 0.03, 0.0)) @ Matrix.Rotation(math.radians(-90), 4, "Z"))
    bevel(cloth, width=0.008)
    attach(cloth, base)
    bands = []
    for z0 in (0.55, 1.15):
        r = spire_half_width(z0) * 1.4142 + 0.025
        bands.append(frustum("Band", [m["iron"]], r, r, z0, z0 + 0.06, sides=4, start_deg=45.0))
    attach(join("L2_Trim", bands), base)

    # ------------------------------------------------ level 3: a gilded crown under the gem, a glowing sight
    attach(crown("L3_Crown", m["gold"], 0.17, EAVES + 0.30, spikes=4, ring_h=0.07, spike_h=0.12, closed=True), base)
    eye = crystal("L3_GlowSight", [sight], 0.035, 0.08, h_bottom=0.04, sides=4)
    common.place(eye, (0.0, -0.05, z + 0.12))
    attach(eye, turret)
    return root


def main():
    return finish(TOWER, build(), height=3.4, turret_yaw_deg=-130.0)


if __name__ == "__main__":
    result = main()
