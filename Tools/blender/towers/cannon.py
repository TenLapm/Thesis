"""The cannon: a fat red-lacquered bombard with iron bands on a wheeled timber carriage.

The style test for the whole set (the tower-art skill): no other tower is built until the student
has seen this one's renders and approved the look.

Run in Blender through the Blender MCP:
    exec(open("E:/Thesis/Tools/blender/towers/cannon.py").read(), ns := {"__name__": "__main__"})
It clears the scene, builds the tower, exports Assets/Resources/Towers/Tower_cannon.fbx and writes the
check renders to Tools/blender/renders/. `ns["result"]` holds the triangle count and the paths.

Blender axes: the barrel faces -Y (+Z in Unity after export), Z is up.
"""

import importlib
import math
import sys

if "E:/Thesis/Tools/blender" not in sys.path:
    sys.path.insert(0, "E:/Thesis/Tools/blender")
import common  # noqa: E402

importlib.reload(common)
from common import (PLINTH_H, attach, bevel, box, cylinder_x, export_fbx, hierarchy, join,  # noqa: E402
                    lathe, level_ring, mat_flat, mat_glow, plinth, prism_x, render_checks,
                    set_origin, tower_root, transform_mesh, triangle_count)
from mathutils import Matrix, Vector  # noqa: E402

TOWER = "cannon"

DECK = PLINTH_H + 0.09          # top of the timber turntable
CHEEK_X = 0.36                  # carriage cheeks, centre to centre / 2
CHEEK_T = 0.12
WHEEL_R = 0.34
WHEEL_X = 0.50
WHEEL_Y = -0.05
TRUNNION = Vector((0.0, -0.05, 0.98))   # where the barrel rests on the cheeks
ELEVATION = 14.0                         # degrees the barrel points up
MUZZLE = 0.64                            # the muzzle face, along the barrel from the trunnion


def barrel_matrix():
    """Barrel-local space (axis +Z, origin at the trunnion) to the tower's space."""
    return Matrix.Translation(TRUNNION) @ Matrix.Rotation(math.radians(90.0 - ELEVATION), 4, "X")


def body_radius(z):
    """The barrel's outer radius along its axis, for the bands (it tapers to the front)."""
    if z <= -0.30:
        return 0.31
    return 0.31 + (0.28 - 0.31) * (z + 0.30) / 0.60


def ring(name, mats, r_in, r_out, z0, z1, segments=12):
    """A band round the barrel. Open on the inside: that face would sit in the barrel unseen,
    and leaving it out saves a quarter of the band's triangles."""
    return lathe(name, [(r_in, z0), (r_out, z0), (r_out, z1), (r_in, z1)], mats,
                 segments=segments)


def build():
    common.clear_scene()

    shared = common.materials()
    red = mat_flat("cannon_lacquer", "cannon", roughness=0.45)
    iron, gold = shared["iron"], shared["gold"]
    bore = mat_flat("bore", "#0E0F13", roughness=0.9)
    timber_l, timber_d = shared["timber_l"], shared["timber_d"]
    ember = mat_glow("cannon_ember", "lava", strength=6.0)
    runes = mat_glow("cannon_runes", "lava", strength=3.0)

    # ------------------------------------------------ Base: plinth and the timber turntable
    stone = plinth()
    table = lathe("Turntable", [
        (0.0, PLINTH_H - 0.01), (0.68, PLINTH_H - 0.01), (0.68, DECK - 0.03),
        (0.64, DECK), (0.0, DECK),
    ], [timber_d, iron], seg_mats=[0, 1, 1, 0], segments=12, start_deg=15.0)
    bevel(table, width=0.012, angle_deg=40.0)
    base = join("Base", [stone, table])
    set_origin(base, (0.0, 0.0, 0.0))
    root = tower_root(TOWER)
    attach(base, root)

    ring_obj = level_ring()
    attach(ring_obj, root)

    # ------------------------------------------------ Turret: carriage, wheels and barrel
    parts = []
    cheek_profile = [(-0.40, DECK), (0.60, DECK), (0.60, DECK + 0.16), (0.22, DECK + 0.34),
                     (0.12, 0.96), (-0.24, 0.96), (-0.40, 0.80)]
    for side in (-1, 1):
        cheek = prism_x("Cheek", timber_l, cheek_profile, side * CHEEK_X, CHEEK_T)
        parts.append(bevel(cheek, width=0.02))
    parts.append(bevel(box("Transom", timber_d, (2 * CHEEK_X, 0.16, 0.16),
                           (0.0, 0.42, DECK + 0.08)), width=0.015))
    # (a front beam and the axle were here; both sat hidden under the barrel, so they went
    # to keep the tower inside its triangle budget)
    wheel_z = DECK + WHEEL_R
    for side in (-1, 1):
        wheel = cylinder_x("Wheel", [timber_l, iron], WHEEL_R, 0.10,
                           (side * WHEEL_X, WHEEL_Y, wheel_z), segments=8, seg_mats=[0, 1, 0])
        parts.append(bevel(wheel, width=0.02, angle_deg=50.0))
        parts.append(cylinder_x("Hub", [iron], 0.09, 0.16, (side * (WHEEL_X + 0.03), WHEEL_Y, wheel_z),
                                segments=6))

    # the bombard: one lathe from the cascabel knob at the back to the bore at the front
    barrel = lathe("Barrel", [
        (0.0, -0.74), (0.07, -0.72), (0.09, -0.66), (0.06, -0.61),   # cascabel knob
        (0.22, -0.59), (0.30, -0.51), (0.31, -0.30),                  # breech
        (0.28, 0.30), (0.27, 0.44),                                   # chase
        (0.33, 0.49), (0.34, 0.58), (0.30, MUZZLE),                   # muzzle swell
        (0.19, MUZZLE), (0.19, 0.40), (0.0, 0.40),                    # the bore
    ], [red, iron, bore], seg_mats=[1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 1, 1, 2, 2], segments=12)
    # no bevel on the barrel: its profile already has the soft steps, and a bevel doubled it
    # two bands, not three: three made the barrel read as striped
    bands = [ring("Band", [iron], body_radius(z) - 0.02, body_radius(z) + 0.025, z - 0.035, z + 0.035)
             for z in (-0.40, 0.16)]
    for piece in [barrel] + bands:
        transform_mesh(piece, barrel_matrix())
    parts.extend([barrel] + bands)

    turret = join("Turret", parts)
    muzzle = barrel_matrix() @ Vector((0.0, 0.0, MUZZLE))
    set_origin(turret, (0.0, 0.0, muzzle.z))   # on the turning axis, at the height shots leave
    turret.parent = root

    # the slow match glowing at the touch hole: the dusk accent
    fuse = lathe("Glow_Fuse", [(0.0, -0.05), (0.05, -0.015), (0.04, 0.04), (0.0, 0.07)],
                 [ember], segments=6)
    transform_mesh(fuse, barrel_matrix() @ Matrix.Translation((0.0, 0.31, -0.44)))
    attach(fuse, turret)

    # ------------------------------------------------ level 2: a banner and iron trim
    pole_x, pole_y = -CHEEK_X, 0.52
    pole = lathe("Pole", [(0.0, DECK + 0.10), (0.03, DECK + 0.10), (0.03, 1.72), (0.0, 1.72)],
                 [iron], segments=6)
    pole.data.transform(Matrix.Translation((pole_x, pole_y, 0.0)))
    bar = box("Crossbar", iron, (0.40, 0.04, 0.04), (pole_x + 0.19, pole_y, 1.66))
    cloth = prism_x("Cloth", red, [(0.0, 1.64), (0.36, 1.64), (0.36, 1.18), (0.18, 1.28), (0.0, 1.18)],
                    0.0, 0.025)
    # the cloth was drawn in Y; turn it to hang across X, facing the way the barrel faces
    cloth.data.transform(Matrix.Translation((pole_x + 0.02, pole_y, 0.0))
                         @ Matrix.Rotation(math.radians(-90), 4, "Z"))
    bevel(cloth, width=0.008)
    banner = join("L2_Banner", [pole, bar, cloth])
    attach(banner, turret)

    trims = []
    for side in (-1, 1):
        x = side * CHEEK_X
        trims.append(box("TrimTop", iron, (CHEEK_T + 0.03, 0.38, 0.035), (x, -0.06, 0.97)))
        trims.append(box("TrimFront", iron, (CHEEK_T + 0.03, 0.035, 0.30), (x, -0.41, DECK + 0.30)))
    trim = join("L2_Trim", trims)
    attach(trim, turret)

    # ------------------------------------------------ level 3: a gilded crown and a brighter glow
    crown = [ring("CrownRing", [gold], 0.30, 0.37, 0.52, 0.62)]
    for k in range(6):
        a = 2.0 * math.pi * (k + 0.5) / 6.0
        spike = lathe("Spike", [(0.0, 0.0), (0.05, 0.0), (0.0, 0.17)], [gold], segments=4)
        spike.data.transform(Matrix.Translation((0.345 * math.cos(a), 0.345 * math.sin(a), 0.58))
                             @ Matrix.Rotation(math.radians(18), 4, Vector((-math.sin(a), math.cos(a), 0.0))))
        crown.append(spike)
    for piece in crown:
        transform_mesh(piece, barrel_matrix())
    finial = lathe("Finial", [(0.0, 1.70), (0.06, 1.74), (0.07, 1.80), (0.0, 1.88)], [gold], segments=6)
    finial.data.transform(Matrix.Translation((pole_x, pole_y, 0.0)))
    crown.append(finial)
    crown_obj = join("L3_Crown", crown)
    attach(crown_obj, turret)

    glow = ring("L3_GlowRunes", [runes], body_radius(-0.12) - 0.02, body_radius(-0.12) + 0.02,
                -0.16, -0.08)
    transform_mesh(glow, barrel_matrix())
    attach(glow, turret)

    return root


def main():
    root = build()
    objs = hierarchy(root)
    tris = triangle_count(objs)
    fbx = export_fbx(TOWER, root)
    renders = render_checks(TOWER, root, turret_yaw_deg=-130.0, height=1.9)
    return {
        "triangles": tris,
        "objects": {o.name: (o.parent.name if o.parent else None) for o in objs},
        "turret_origin": list(next(o for o in objs if o.name == "Turret").matrix_world.translation),
        "fbx": fbx,
        "renders": renders,
    }


if __name__ == "__main__":
    result = main()
