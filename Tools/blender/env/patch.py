"""The sample patch: every environment piece on a 7 x 5-tile piece of board, seen from the game's
camera, for the student to approve before the pieces are exported and wired in (as the cannon was
for the towers). A cannon stands on a fort to check that a tower still fits on a wall.

Run in Blender through the Blender MCP:
    exec(open("E:/Thesis/Tools/blender/env/patch.py").read(), ns := {"__name__": "__main__"})
Writes Tools/blender/renders/env_patch.png and env_patch_close.png.
"""

import importlib
import sys

for p in ("E:/Thesis/Tools/blender", "E:/Thesis/Tools/blender/env"):
    if p not in sys.path:
        sys.path.insert(0, p)
import common  # noqa: E402
import pieces  # noqa: E402

importlib.reload(common)
importlib.reload(pieces)
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

T = common.TILE
COLS, ROWS = 7, 5

# Row 0 is nearest the camera (the bottom of the picture) and is the ring nothing is built on.
LAYOUT = {
    1: ["palisade", "stone", "fort+cannon", None, "deposit+collector", "deposit", None],
    2: ["palisade", "palisade", "stone", "stone", "fort", "fort", None],
    3: ["rock0", "rock1", "rock2", "rock0", None, "keep", None],
    4: ["rock1", "rock2", None, None, None, None, None],
}


def at(col, row):
    """Picture column (left to right) and row (front to back) to Blender coordinates: the camera
    looks toward -Y, so its right is -X and the far rows are at -Y."""
    return Vector((-(col - (COLS - 1) / 2.0) * T, -(row - (ROWS - 1) / 2.0) * T, 0.0))


def tower(tower_id):
    ns = {"__name__": "patch"}
    exec(open("E:/Thesis/Tools/blender/towers/%s.py" % tower_id).read(), ns)
    ns["common"].clear_scene = lambda: None
    root = ns["build"]()
    for o in common.hierarchy(root):
        if o.name.startswith(("L2_", "L3_")):
            o.hide_render = True
    return root


def build():
    common.clear_scene()
    m_tile = common.mat_flat("ground_tile", "#232B3E")
    m_edge = common.mat_flat("ground_edge", "#171C29")
    m = pieces.env_materials()
    for row in range(ROWS):
        for col in range(COLS):
            c = at(col, row)
            common.box("Tile", m_edge if row == 0 else m_tile, (T * 0.97, T * 0.97, 0.02), (c.x, c.y, -0.01))
    # the curb along the inner edge of the ring: one low stone per tile
    for col in range(COLS):
        c = at(col, 0) + Vector((0.0, -T / 2.0, 0.0))
        common.bevel(common.box("Curb", m["stone_face"], (T * 0.94, 0.24, 0.12), (c.x, c.y, 0.06)), width=0.02)

    makers = {
        "palisade": pieces.wall_palisade, "stone": pieces.wall_stone, "fort": pieces.wall_fort,
        "rock0": lambda: pieces.rock(0), "rock1": lambda: pieces.rock(1), "rock2": lambda: pieces.rock(2),
        "deposit": pieces.deposit, "keep": pieces.keep,
    }
    for row, names in LAYOUT.items():
        for col, name in enumerate(names):
            if name is None:
                continue
            for part in name.split("+"):
                if part == "collector":
                    root = pieces.collector()
                elif part == "cannon":
                    root = tower("cannon")
                    root.location = at(col, row) + Vector((0.0, 0.0, pieces.WALL_H))
                    for o in root.children:
                        if o.name == "Turret":
                            o.rotation_euler.z = 2.3
                    continue
                else:
                    root = makers[part]()
                root.location = at(col, row)


def render():
    common._world()
    common._lights()
    cam = common._camera((0.0, -0.4, 0.4), COLS * T + 0.6)
    a = common._render("%s/env_patch.png" % common.RENDER_DIR, 1400, 1000)
    cam.data.ortho_scale = 6.4
    cam.location += Vector((-1.0 * T, 0.6 * T, 0.0))   # the walls, the deposit and the collector
    b = common._render("%s/env_patch_close.png" % common.RENDER_DIR, 1400, 1000)
    return [a, b]


def main():
    build()
    bpy.context.view_layer.update()
    tris = {}
    for o in bpy.data.objects:
        if o.name.startswith("Env_"):
            tris[o.name] = common.triangle_count(common.hierarchy(o))
    return {"triangles": tris, "renders": render()}


if __name__ == "__main__":
    result = main()
