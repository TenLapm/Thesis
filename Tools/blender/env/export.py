"""Export every board piece to Assets/Resources/Environment/<name>.fbx, where the game loads them
by name (PlayerBuilder, RockLayout). Each piece is built in an empty scene and exported the way the
towers are (common.export_fbx: the piece's root empty stays out, the half turn for Unity's axes).

Run in Blender through the Blender MCP:
    exec(open("E:/Thesis/Tools/blender/env/export.py").read(), ns := {"__name__": "__main__"})
"""

import importlib
import sys

for p in ("E:/Thesis/Tools/blender", "E:/Thesis/Tools/blender/env"):
    if p not in sys.path:
        sys.path.insert(0, p)
import common  # noqa: E402
import pieces  # noqa: E402
import ground  # noqa: E402

importlib.reload(common)
importlib.reload(pieces)
importlib.reload(ground)

OUT = common.ROOT + "/Assets/Resources/Environment"

PIECES = {
    "Wall_palisade": pieces.wall_palisade,
    "Wall_stone": pieces.wall_stone,
    "Wall_fort": pieces.wall_fort,
    "Rock_0": lambda: pieces.rock(0),
    "Rock_1": lambda: pieces.rock(1),
    "Rock_2": lambda: pieces.rock(2),
    "Deposit": pieces.deposit,
    "Collector": pieces.collector,
    "Keep": pieces.keep,
    "Gate": pieces.gate,
}


def main():
    out = {}
    for name, make in PIECES.items():
        common.clear_scene()
        root = make()
        objs = common.hierarchy(root)
        path = common.export_fbx(name, root, path="%s/%s.fbx" % (OUT, name))
        out[name] = {"triangles": common.triangle_count(objs), "objects": [o.name for o in objs[1:]], "fbx": path}
    return out


def main_ground():
    """The ground set (ground.py): every zone's slabs, the details and the world beyond the board."""
    out = {}
    for name, make in ground.all_pieces().items():
        common.clear_scene()
        root = make()
        objs = common.hierarchy(root)
        common.export_fbx(name, root, path="%s/%s.fbx" % (OUT, name))
        out[name] = common.triangle_count(objs)
    return out


if __name__ == "__main__":
    result = main()
