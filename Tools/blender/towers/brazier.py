"""The brazier: a volcanic maw. Jagged black obsidian bursts out of the plinth, lava glows
through the cracks, and fire boils up from the middle (the student chose it over a fire cage
and a fire idol, to look more intimidating).

The Base is the plinth, the obsidian and the lava; the Turret is an empty at the top of the
fire with the fire hanging from it, so turning it to aim only stirs the flames. The orange is
the fire. One of the two lowest towers.
Run like the cannon (see towers/cannon.py). Blender axes: front -Y, Z is up.
"""

import importlib
import math
import sys

if "E:/Thesis/Tools/blender" not in sys.path:
    sys.path.insert(0, "E:/Thesis/Tools/blender")
import common  # noqa: E402

importlib.reload(common)
from common import (PLINTH_H, attach, banner, beam, crystal, empty, finish, frustum, join,  # noqa: E402
                    lathe, level_ring, mat_flat, mat_glow, plinth, set_origin, tower_root)

TOWER = "brazier"

# the shards round the maw: (angle in degrees, distance from the axis, radius, height, lean outward)
# Fixed numbers, not a random roll, so the model is the same on every run.
SHARDS = [
    (10, 0.50, 0.16, 1.05, 22), (60, 0.54, 0.13, 0.70, 30), (105, 0.50, 0.17, 0.95, 18),
    (150, 0.56, 0.12, 0.60, 34), (200, 0.50, 0.16, 1.10, 20), (250, 0.55, 0.13, 0.72, 28),
    (300, 0.50, 0.15, 0.88, 24), (340, 0.57, 0.11, 0.55, 36),
]
FIRE_TOP = 1.40


def shard_matrix(angle, dist, lean):
    from mathutils import Matrix
    a = math.radians(angle)
    # lean outward: turn about the horizontal axis at right angles to the shard's direction
    axis = (-math.sin(a), math.cos(a), 0.0)
    return (Matrix.Translation((dist * math.cos(a), dist * math.sin(a), PLINTH_H - 0.05))
            @ Matrix.Rotation(math.radians(lean), 4, axis)
            @ Matrix.Rotation(a + 0.4, 4, "Z"))


def build():
    common.clear_scene()
    m = common.materials()
    fire = mat_glow("brazier_fire", "brazier", strength=1.0)
    flame = mat_glow("brazier_flame", "lava", strength=1.3)
    core = mat_glow("brazier_core", "lava_core", strength=2.5)
    lava = mat_glow("brazier_lava", "lava_outer", strength=1.0)

    root = tower_root(TOWER)

    # ------------------------------------------------ Base: plinth, the maw's rim and its shards
    parts = [plinth()]
    parts.append(lathe("Rim", [(0.30, PLINTH_H), (0.58, PLINTH_H), (0.50, PLINTH_H + 0.16),
                               (0.40, PLINTH_H + 0.12), (0.30, PLINTH_H + 0.06)],
                       [m["obsidian_dark"]], segments=9, closed=True))
    for i, (ang, dist, r, h, lean) in enumerate(SHARDS):
        s = crystal("Shard", [m["obsidian"] if i % 2 == 0 else m["obsidian_dark"]], r, h, sides=4, shoulder=0.35)
        common.transform_mesh(s, shard_matrix(ang, dist, lean))
        parts.append(s)
    base = join("Base", parts)
    set_origin(base, (0.0, 0.0, 0.0))
    attach(base, root)
    attach(level_ring(), root)

    # the lava: a pool in the maw and cracks running out between the shards
    glow = [frustum("Pool", [lava], 0.40, 0.34, PLINTH_H + 0.02, PLINTH_H + 0.10, sides=9)]
    for ang, dist, r, h, lean in SHARDS:
        a = math.radians(ang + 25)
        glow.append(beam("Crack", lava, (0.32 * math.cos(a), 0.32 * math.sin(a), PLINTH_H + 0.005),
                         (0.80 * math.cos(a), 0.80 * math.sin(a), PLINTH_H + 0.005), 0.05, 0.02))
    attach(join("Glow_Lava", glow), base)

    # ------------------------------------------------ Turret: the fire (an empty, with the flames under it)
    turret = empty("Turret", (0.0, 0.0, FIRE_TOP), parent=root)
    flames = []
    for (r, z0, z1, dx, dy, twist, mat) in ((0.34, 0.30, 1.22, 0.00, 0.00, 0, fire),
                                            (0.16, 0.50, 1.05, 0.22, 0.05, 30, fire),
                                            (0.15, 0.50, 0.98, -0.18, -0.12, 50, fire),
                                            (0.24, 0.34, FIRE_TOP, 0.02, -0.03, 20, flame),
                                            (0.13, 0.34, 1.02, 0.0, 0.02, 40, core)):
        f = frustum("Flame", [mat], r, 0.0, z0, z1, sides=5, start_deg=twist)
        common.place(f, (dx, dy, 0.0))
        flames.append(f)
    attach(join("Glow_Fire", flames), turret)

    # ------------------------------------------------ level 2: a banner, a ring of iron spikes
    attach(banner("L2_Banner", mat_flat("brazier_cloth", "brazier", roughness=0.85), m["iron"],
                  -0.62, 0.50, PLINTH_H, 1.30, width=0.30, drop=0.40, side=-1), base)
    spikes = []
    for k in range(8):
        a = math.radians(22.5 + 45 * k)
        sp = frustum("Spike", [m["iron"]], 0.05, 0.0, 0.0, 0.22, sides=4)
        common.transform_mesh(sp, shard_matrix(math.degrees(a), 0.78, 40))
        spikes.append(sp)
    attach(join("L2_Trim", spikes), base)

    # ------------------------------------------------ level 3: gilded tips on the tallest shards, a hotter core
    caps = []
    for ang, dist, r, h, lean in SHARDS:
        if h < 0.85:
            continue
        cap = crystal("Cap", [m["gold"]], r * 0.62, h * 0.38, sides=4, shoulder=0.35)
        from mathutils import Matrix
        common.transform_mesh(cap, shard_matrix(ang, dist, lean) @ Matrix.Translation((0.0, 0.0, h * 0.40)))
        caps.append(cap)
    attach(join("L3_Crown", caps), base)
    attach(frustum("L3_GlowCore", [core], 0.18, 0.0, 0.40, FIRE_TOP + 0.12, sides=5, start_deg=10), turret)
    return root


def main():
    return finish(TOWER, build(), height=1.7, turret_yaw_deg=0.0)


if __name__ == "__main__":
    result = main()
