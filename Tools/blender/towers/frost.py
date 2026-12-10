"""The frost tower: an ice obelisk with smaller crystals at its foot and frost on the plinth.

The Base is the plinth, the frost, the obelisk and the crystals at its foot; the Turret is an
empty at the obelisk's floating tip, which glows, so turning it to aim does not look wrong.
The sky blue is the ice.
Run like the cannon (see towers/cannon.py). Blender axes: front -Y, Z is up.
"""

import importlib
import math
import sys

if "E:/Thesis/Tools/blender" not in sys.path:
    sys.path.insert(0, "E:/Thesis/Tools/blender")
import common  # noqa: E402

importlib.reload(common)
from common import (PLINTH_H, attach, banner, crown, crystal, empty, finish, frustum, join,  # noqa: E402
                    lathe, level_ring, mat_flat, mat_glow, plinth, set_origin, tower_root)

TOWER = "frost"

OBELISK_TOP = 1.72
TIP_Z = 1.95          # the floating tip's widest point: the Turret

# the crystals at the obelisk's foot: (angle, distance, radius, height, lean)
FOOT = [(20, 0.46, 0.10, 0.42, 22), (95, 0.52, 0.08, 0.30, 30), (160, 0.44, 0.11, 0.50, 18),
        (230, 0.55, 0.07, 0.26, 34), (300, 0.47, 0.09, 0.38, 25)]


def lean_matrix(angle, dist, lean, z):
    from mathutils import Matrix
    a = math.radians(angle)
    return (Matrix.Translation((dist * math.cos(a), dist * math.sin(a), z))
            @ Matrix.Rotation(math.radians(lean), 4, (-math.sin(a), math.cos(a), 0.0)))


def build():
    common.clear_scene()
    m = common.materials()
    ice = mat_flat("frost_ice", "frost", roughness=0.25)
    rime = mat_flat("frost_rime", "#CFE9FF", roughness=0.5)
    glow = mat_glow("frost_glow", "frost", strength=1.2)
    shine = mat_glow("frost_shine", "#A8DEFF", strength=1.0)
    halo = mat_glow("frost_halo", "frost", strength=1.4)

    root = tower_root(TOWER)

    # ------------------------------------------------ Base: plinth, frost, obelisk
    parts = [plinth()]
    parts.append(lathe("Rime", [(0.0, PLINTH_H), (0.80, PLINTH_H), (0.74, PLINTH_H + 0.035), (0.0, PLINTH_H + 0.035)],
                       [rime], segments=10, start_deg=8.0))
    parts.append(common.bevel(frustum("Obelisk", [ice], 0.36, 0.22, PLINTH_H + 0.03, OBELISK_TOP, sides=4, start_deg=45.0),
                              width=0.02, angle_deg=30.0))
    # icicles hanging from the plinth's edge: frost the camera sees on the front face
    for k in range(10):
        a = math.radians(9 + 36 * k)
        ic = frustum("Icicle", [rime], 0.045, 0.0, 0.0, 0.12, sides=3)
        common.place(ic, (0.93 * math.cos(a), 0.93 * math.sin(a), PLINTH_H - 0.07), (180.0, 0.0, 0.0))
        parts.append(ic)
    base = join("Base", parts)
    set_origin(base, (0.0, 0.0, 0.0))
    attach(base, root)
    attach(level_ring(), root)

    crys = []
    for ang, dist, r, h, lean in FOOT:
        c = crystal("Crystal", [shine], r, h, sides=6, shoulder=0.7)
        common.transform_mesh(c, lean_matrix(ang, dist, lean, PLINTH_H))
        crys.append(c)
    attach(join("Glow_Crystals", crys), base)

    # ------------------------------------------------ Turret: the floating tip
    turret = empty("Turret", (0.0, 0.0, TIP_Z), parent=root)
    tip = crystal("Glow_Tip", [glow], 0.24, 0.48, h_bottom=0.14, sides=4, start_deg=45.0, shoulder=0.25)
    common.place(tip, (0.0, 0.0, TIP_Z))
    attach(tip, turret)

    # ------------------------------------------------ level 2: a banner, iron bands round the obelisk
    attach(banner("L2_Banner", ice, m["iron"], -0.60, 0.48, PLINTH_H, 1.45, width=0.30, drop=0.40, side=-1), base)
    bands = []
    for z0 in (0.55, 1.25):
        r = 0.36 + (0.22 - 0.36) * (z0 - PLINTH_H) / (OBELISK_TOP - PLINTH_H) + 0.03
        bands.append(frustum("Band", [m["iron"]], r, r, z0, z0 + 0.07, sides=4, start_deg=45.0))
    attach(join("L2_Trim", bands), base)

    # ------------------------------------------------ level 3: a gilded crown on the obelisk, a halo round the tip
    attach(crown("L3_Crown", m["gold"], 0.30, OBELISK_TOP - 0.16, spikes=4, ring_h=0.08, spike_h=0.15, closed=True), base)
    ring = lathe("L3_GlowHalo", [(0.40, -0.02), (0.46, -0.02), (0.46, 0.02), (0.40, 0.02)], [halo],
                 segments=12, closed=True)
    common.place(ring, (0.0, 0.0, TIP_Z + 0.05), (12.0, 0.0, 0.0))
    attach(ring, turret)
    return root


def main():
    return finish(TOWER, build(), height=2.6, turret_yaw_deg=0.0)


if __name__ == "__main__":
    result = main()
