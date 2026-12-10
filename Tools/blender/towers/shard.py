"""The shard tower: a teal crystal hovering over a stone base, smaller shards circling it.

The Base is the plinth and the stone pedestal with its glowing rune ring; the Turret is an
empty at the hovering crystal's middle, with the crystal and its shards hanging from it, so
turning it to aim turns the whole floating cluster. The teal is the crystal's glow.
Run like the cannon (see towers/cannon.py). Blender axes: front -Y, Z is up.
"""

import importlib
import math
import sys

if "E:/Thesis/Tools/blender" not in sys.path:
    sys.path.insert(0, "E:/Thesis/Tools/blender")
import common  # noqa: E402

importlib.reload(common)
from common import (PLINTH_H, attach, banner, box, crown, crystal, empty, finish, frustum, join,  # noqa: E402
                    lathe, level_ring, mat_flat, mat_glow, plinth, set_origin, tower_root)

TOWER = "shard"

PED_TOP = 1.00
CORE_Z = 1.82       # the crystal's widest point: the Turret


def orbit(name, mat, count, radius, z, size, phase=0.0, tilt=0.0):
    """Small double-pointed shards on a ring round the axis, leaning along their orbit."""
    out = []
    for k in range(count):
        a = math.radians(phase + 360.0 * k / count)
        s = crystal(name, [mat], size, size * 2.6, h_bottom=size * 1.6, sides=4)
        common.place(s, (radius * math.cos(a), radius * math.sin(a), z + 0.10 * math.sin(3 * a)),
                     (tilt * math.cos(a), tilt * math.sin(a) + 20.0, math.degrees(a)))
        out.append(s)
    return out


def build():
    common.clear_scene()
    m = common.materials()
    teal = mat_glow("shard_crystal", "shard", strength=1.0)
    shard_small = mat_glow("shard_small", "#8CF5E8", strength=1.0)
    runes = mat_glow("shard_runes", "shard", strength=1.2)

    root = tower_root(TOWER)

    # ------------------------------------------------ Base: plinth and pedestal
    parts = [plinth()]
    parts.append(common.bevel(frustum("Pedestal", [m["stone_top"], m["stone_face"]], 0.42, 0.34, PLINTH_H, PED_TOP - 0.08,
                                      sides=8, start_deg=22.5, seg_mats=[1, 1, 0]), width=0.015, angle_deg=30.0))
    parts.append(common.bevel(lathe("Cap", [(0.0, PED_TOP - 0.08), (0.44, PED_TOP - 0.08), (0.44, PED_TOP),
                                            (0.30, PED_TOP - 0.03), (0.0, PED_TOP - 0.03)],
                                    [m["stone_top"], m["stone_face"]], seg_mats=[1, 1, 0, 0], segments=8, start_deg=22.5),
                              width=0.012, angle_deg=30.0))
    base = join("Base", parts)
    set_origin(base, (0.0, 0.0, 0.0))
    attach(base, root)
    attach(level_ring(), root)

    glow = [lathe("RuneRing", [(0.33, PED_TOP + 0.002), (0.40, PED_TOP + 0.002), (0.40, PED_TOP + 0.02),
                               (0.33, PED_TOP + 0.02)], [runes], segments=8, start_deg=22.5, closed=True)]
    for k in range(4):
        a = math.radians(90 * k + 22.5 + 45)
        r = 0.375
        glow.append(box("Rune", runes, (0.05, 0.05, 0.24), (r * math.cos(a), r * math.sin(a), 0.62)))
    attach(join("Glow_Runes", glow), base)

    # ------------------------------------------------ Turret: the hovering crystal and its shards
    turret = empty("Turret", (0.0, 0.0, CORE_Z), parent=root)
    core = crystal("Glow_Crystal", [teal], 0.28, 0.74, h_bottom=0.50, sides=6, shoulder=0.35)
    common.place(core, (0.0, 0.0, CORE_Z))
    attach(core, turret)
    attach(join("Glow_Shards", orbit("Orbit", shard_small, 4, 0.58, CORE_Z - 0.05, 0.065, phase=20.0, tilt=10.0)), turret)

    # ------------------------------------------------ level 2: a banner, an iron band on the pedestal
    attach(banner("L2_Banner", mat_flat("shard_cloth", "shard", roughness=0.85), m["iron"],
                  -0.62, 0.48, PLINTH_H, 1.35, width=0.30, drop=0.40, side=-1), base)
    attach(frustum("L2_Trim", [m["iron"]], 0.43, 0.42, 0.44, 0.52, sides=8, start_deg=22.5), base)

    # ------------------------------------------------ level 3: a floating gilded crown, three more shards
    gold_ring = crown("L3_Crown", m["gold"], 0.34, CORE_Z - 0.40, spikes=6, ring_h=0.07, spike_h=0.12, closed=True)
    attach(gold_ring, turret)
    attach(join("L3_GlowShards", orbit("Orbit", shard_small, 3, 0.42, CORE_Z + 0.50, 0.05, phase=60.0, tilt=-12.0)), turret)
    return root


def main():
    return finish(TOWER, build(), height=2.7, turret_yaw_deg=0.0)


if __name__ == "__main__":
    result = main()
