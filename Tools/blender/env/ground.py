"""The board's ground: one slab per tile, a few variants per zone, scattered details, and the world
beyond the board (Docs/superpowers/specs/2026-12-11-daylight-ground-ui-design.md §3).

A slab is a little under a tile wide (SLAB), so a thin seam shows between neighbours: that seam is
the grid, so the board needs no lines drawn on it. Origin at the centre of the slab's top, which
is the ground height the walls, towers and rocks already stand on. The game (GroundView) merges
the slabs into a few meshes, so the count of tiles costs nothing; keep each slab cheap.

Each builder returns an empty (Env_<name>, not exported) with the slab's objects under it. Shapes
are seeded from the piece's name, so a re-run makes the same files.
"""

import importlib
import math
import random
import sys
import zlib

if "E:/Thesis/Tools/blender" not in sys.path:
    sys.path.insert(0, "E:/Thesis/Tools/blender")
import common  # noqa: E402

importlib.reload(common)
from common import bevel, box, crystal, frustum, join, lathe, mat_flat, mat_glow  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

SLAB = 1.94     # a slab's width: a 0.06 seam to the next tile
THICK = 0.15    # deep enough that a tilted slab never shows a gap under its edge
HALF = SLAB / 2

# Ground colours (day, 2026-12-11). Two shades of each field kind so variants differ a little.
COLOURS = {
    "meadow": ("#7FA05A", "#789955", "#5E7F42"),      # top, top (second shade), tufts
    "dry_grass": ("#A8A25E", "#A19B58", "#C2B66E"),
    "dirt": ("#8A6A48", "#836444", "#6F6A62"),
    "road": ("#B59E7A", "#AE9773", "#9C9488"),        # packed earth, cobbles
    "quarry": ("#7A6656", "#735F50", "#5E4E42"),      # dug earth, its dark pits
    "scree": ("#8E8A84", "#88847E", "#736F69"),
    "yard": ("#9C8A6C", "#958467", "#B3ADA2"),        # trodden earth, flagstones
    "scorch": ("#4A3A32", "#45362F", "#2E2420"),
    "beyond": ("#5F7F45", "#5A7A41", "#4F7A3A"),       # darker grass, leaves
    "edge_side": ("#5E4E3E",),                         # the slab's sides: earth under the turf
}


def _rng(name):
    return random.Random(zlib.crc32(name.encode()))


def _mats():
    m = {}
    for key, cols in COLOURS.items():
        for i, c in enumerate(cols):
            m["%s_%d" % (key, i)] = mat_flat("g_%s_%d" % (key, i), c, roughness=0.95)
    m["gold"] = mat_flat("g_gold", "gold", roughness=0.5, metallic=0.3)
    m["glow_gold"] = mat_glow("g_vein", "gold", strength=0.8)
    m["ember"] = mat_glow("g_ember", "lava_outer", strength=2.0)
    m["stone"] = mat_flat("g_stone", "stone_face")
    m["trunk"] = mat_flat("g_trunk", "timber_dark")
    m["rock"] = mat_flat("g_rock", "rock_face")
    m["flower_a"] = mat_flat("g_flower_a", "#F2E6A0")
    m["flower_b"] = mat_flat("g_flower_b", "#E89AB8")
    return m


def _root(name):
    root = bpy.data.objects.new("Env_" + name, None)
    bpy.context.scene.collection.objects.link(root)
    return root


def _under(root, *objs):
    for o in objs:
        o.parent = root
        o.matrix_parent_inverse = Matrix.Identity(4)
    return root


def _slab(name, top, side, rng, tilt_max=1.5, step_max=0.025, size=SLAB):
    """The slab: a bevelled box whose top is at z = 0, tilted and stepped a little by the rng."""
    s = box(name, side, (size, size, THICK), (0.0, 0.0, -THICK / 2))
    bevel(s, width=0.03, segments=1)
    for p in s.data.polygons:                   # the top face wears the top colour
        if p.normal.z > 0.6:
            p.material_index = 1
    s.data.materials.append(top)
    tilt = math.radians(rng.uniform(-tilt_max, tilt_max))
    axis = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0.0))
    if axis.length < 1e-3:
        axis = Vector((1.0, 0.0, 0.0))
    s.data.transform(Matrix.Translation((0.0, 0.0, rng.uniform(-step_max, step_max * 0.4)))
                     @ Matrix.Rotation(tilt, 4, axis.normalized()))
    s.data.update()
    return s


def _spot(rng, margin=0.18):
    lim = HALF - margin
    return rng.uniform(-lim, lim), rng.uniform(-lim, lim)


def _tuft(name, mat, rng, at, h=None):
    """A clump of three blades: thin pyramids leaning out."""
    blades = []
    h = h or rng.uniform(0.14, 0.24)
    for k in range(3):
        b = frustum("Blade", [mat], 0.035, 0.0, 0.0, h * rng.uniform(0.8, 1.1), sides=3,
                    start_deg=rng.uniform(0, 120))
        lean = Matrix.Rotation(math.radians(rng.uniform(10, 28)), 4, Vector((math.cos(k * 2.1), math.sin(k * 2.1), 0)))
        b.data.transform(Matrix.Translation((at[0] + rng.uniform(-0.04, 0.04), at[1] + rng.uniform(-0.04, 0.04), -0.01)) @ lean)
        blades.append(b)
    return join(name, blades)


def _pebble(name, mat, rng, at, r=None):
    r = r or rng.uniform(0.05, 0.1)
    p = lathe(name, [(0.0, 0.0), (r, 0.0), (r * 0.7, r * 0.6), (0.0, r * 0.75)], [mat],
              segments=rng.choice((4, 5)), start_deg=rng.uniform(0, 90))
    p.data.transform(Matrix.Translation((at[0], at[1], -0.02)))
    return p


# ---------------------------------------------------------------- the zones

def field(kind, variant):
    """Meadow, dry grass or dirt: grass gets tufts, dirt gets pebbles."""
    name = "Ground_%s_%d" % ({"meadow": "Meadow", "dry_grass": "DryGrass", "dirt": "Dirt"}[kind], variant)
    m = _mats()
    rng = _rng(name)
    root = _root(name)
    parts = [_slab("Slab", m["%s_%d" % (kind, variant % 2)], m["edge_side_0"], rng)]
    if kind == "dirt":
        for _ in range(rng.randint(1, 3)):
            parts.append(_pebble("Pebble", m["dirt_2"], rng, _spot(rng)))
    else:
        for _ in range(rng.randint(1, 3)):
            parts.append(_tuft("Tuft", m["%s_2" % kind], rng, _spot(rng)))
    return _under(root, join(name, parts))


def road(variant):
    """The edge ring nothing is built on: packed earth with a few sunken cobbles."""
    name = "Ground_Road_%d" % variant
    m = _mats()
    rng = _rng(name)
    root = _root(name)
    parts = [_slab("Slab", m["road_%d" % (variant % 2)], m["edge_side_0"], rng, tilt_max=0.6, step_max=0.01)]
    for _ in range(rng.randint(3, 5)):
        x, y = _spot(rng, 0.25)
        w = rng.uniform(0.22, 0.34)
        c = box("Cobble", m["road_2"], (w, w * rng.uniform(0.7, 1.0), 0.04), (x, y, 0.0))
        c.data.transform(Matrix.Rotation(math.radians(rng.uniform(-20, 20)), 4, "Z"))
        bevel(c, width=0.012)
        parts.append(c)
    return _under(root, join(name, parts))


def quarry(yield_, variant):
    """Dug earth round a deposit, with dark pits and gold veins: more gold the richer the ore
    (yield 2 to 4), so the rich ore shows from across the board. At yield 4 the veins glow."""
    name = "Ground_Quarry%d_%d" % (yield_, variant)
    m = _mats()
    rng = _rng(name)
    root = _root(name)
    parts = [_slab("Slab", m["quarry_%d" % (variant % 2)], m["edge_side_0"], rng, tilt_max=1.0)]
    for _ in range(2):
        x, y = _spot(rng, 0.35)
        pit = lathe("Pit", [(0.0, 0.0), (0.22, 0.0), (0.18, 0.012), (0.0, 0.012)], [m["quarry_2"]],
                    segments=6, start_deg=rng.uniform(0, 60))
        pit.data.transform(Matrix.Translation((x, y, 0.0)))
        parts.append(pit)
    veins = []
    for _ in range(yield_ - 1):              # 1, 2 or 3 veins
        x, y = _spot(rng, 0.3)
        length = rng.uniform(0.4, 0.75)
        v = box("Vein", m["glow_gold"] if yield_ >= 4 else m["gold"], (length, 0.05, 0.03), (0.0, 0.0, 0.0))
        v.data.transform(Matrix.Translation((x, y, 0.005)) @ Matrix.Rotation(rng.uniform(0, math.pi), 4, "Z"))
        veins.append(v)
        nug = crystal("Nugget", [m["gold"]], 0.05, rng.uniform(0.06, 0.1), sides=4, start_deg=rng.uniform(0, 90))
        nug.data.transform(Matrix.Translation((x + rng.uniform(-0.1, 0.1), y + rng.uniform(-0.1, 0.1), -0.01)))
        veins.append(nug)
    objs = [join(name, parts)]
    if veins:
        objs.append(join("Glow_Vein" if yield_ >= 4 else "Veins", veins))
    return _under(root, *objs)


def scree(variant):
    """Rubble at a ridge's foot, so a mountain rises out of the ground instead of sitting on it."""
    name = "Ground_Scree_%d" % variant
    m = _mats()
    rng = _rng(name)
    root = _root(name)
    parts = [_slab("Slab", m["scree_%d" % (variant % 2)], m["edge_side_0"], rng)]
    for _ in range(rng.randint(5, 8)):
        parts.append(_pebble("Gravel", m["scree_2"] if rng.random() < 0.6 else m["rock"], rng, _spot(rng, 0.1),
                             rng.uniform(0.07, 0.15)))
    return _under(root, join(name, parts))


def yard(variant):
    """Round the keep: trodden earth with flagstones."""
    name = "Ground_Yard_%d" % variant
    m = _mats()
    rng = _rng(name)
    root = _root(name)
    parts = [_slab("Slab", m["yard_%d" % (variant % 2)], m["edge_side_0"], rng, tilt_max=0.5, step_max=0.01)]
    q = SLAB / 2 - 0.08
    for sx in (-1, 1):
        for sy in (-1, 1):
            if rng.random() < 0.2:
                continue                    # a missing flag here and there
            w = rng.uniform(0.7, 0.82)
            f = box("Flag", m["yard_2"], (w, w * rng.uniform(0.85, 1.0), 0.05),
                    (sx * q / 2 + rng.uniform(-0.03, 0.03), sy * q / 2 + rng.uniform(-0.03, 0.03), 0.0))
            bevel(f, width=0.015)
            parts.append(f)
    return _under(root, join(name, parts))


def scorch(variant):
    """This wave's entries: scorched, cracked ground with embers in the cracks (Glow_Ember)."""
    name = "Ground_Scorch_%d" % variant
    m = _mats()
    rng = _rng(name)
    root = _root(name)
    parts = [_slab("Slab", m["scorch_%d" % (variant % 2)], m["scorch_2"], rng)]
    cracks = []
    for _ in range(rng.randint(3, 5)):
        x, y = _spot(rng, 0.25)
        c = box("Crack", m["ember"], (rng.uniform(0.3, 0.6), 0.035, 0.02), (0.0, 0.0, 0.0))
        c.data.transform(Matrix.Translation((x, y, 0.004)) @ Matrix.Rotation(rng.uniform(0, math.pi), 4, "Z"))
        cracks.append(c)
    for _ in range(3):
        parts.append(_pebble("Cinder", m["scorch_2"], rng, _spot(rng)))
    return _under(root, join(name, parts), join("Glow_Ember", cracks))


# ---------------------------------------------------------------- details, scattered on the field

def detail(kind):
    name = "Ground_Detail_" + kind
    m = _mats()
    rng = _rng(name)
    root = _root(name)
    if kind == "Tuft":
        obj = join(name, [_tuft("T", m["meadow_2"], rng, (dx, dy), 0.26) for dx, dy in ((0, 0), (0.12, 0.05), (-0.08, 0.1))])
    elif kind == "Pebbles":
        obj = join(name, [_pebble("P", m["scree_2"], rng, (rng.uniform(-0.15, 0.15), rng.uniform(-0.15, 0.15))) for _ in range(3)])
    else:   # Flowers
        parts = []
        for k in range(4):
            x, y = rng.uniform(-0.18, 0.18), rng.uniform(-0.18, 0.18)
            parts.append(frustum("Stem", [m["meadow_2"]], 0.012, 0.012, 0.0, 0.14, sides=3))
            parts[-1].data.transform(Matrix.Translation((x, y, 0.0)))
            head = crystal("Head", [m["flower_a"] if k % 2 else m["flower_b"]], 0.04, 0.04, h_bottom=0.02, sides=5)
            head.data.transform(Matrix.Translation((x, y, 0.15)))
            parts.append(head)
        obj = join(name, parts)
    return _under(root, obj)


# ---------------------------------------------------------------- the world beyond the board

def beyond_grass():
    name = "Beyond_Grass"
    m = _mats()
    root = _root(name)
    s = box("Slab", m["edge_side_0"], (2.0, 2.0, THICK), (0.0, 0.0, -THICK / 2))
    for p in s.data.polygons:
        if p.normal.z > 0.6:
            p.material_index = 1
    s.data.materials.append(m["beyond_0"])
    return _under(root, join(name, [s]))


def beyond_tree(variant):
    """A low-poly tree: a trunk and two or three stacked cones."""
    name = "Beyond_Tree_%d" % variant
    m = _mats()
    rng = _rng(name)
    root = _root(name)
    h = rng.uniform(2.0, 3.2)
    parts = [frustum("Trunk", [m["trunk"]], 0.14, 0.1, 0.0, h * 0.35, sides=5)]
    tiers = 2 + variant % 2
    for k in range(tiers):
        r = 0.9 - k * 0.22
        z0 = h * (0.25 + k * 0.22)
        parts.append(frustum("Leaves", [m["beyond_2"]], r, 0.0, z0, z0 + h * 0.45, sides=6, start_deg=rng.uniform(0, 60)))
    return _under(root, join(name, parts))


def beyond_rock(variant):
    name = "Beyond_Rock_%d" % variant
    m = _mats()
    rng = _rng(name)
    root = _root(name)
    parts = []
    for k in range(2 + variant):
        r = rng.uniform(0.35, 0.7)
        h = rng.uniform(0.4, 0.9)
        b = lathe("Boulder", [(0.0, 0.0), (r, 0.0), (r * 0.8, h * 0.6), (r * 0.4, h), (0.0, h)], [m["rock"]],
                  segments=rng.choice((5, 6)), start_deg=rng.uniform(0, 60))
        b.data.transform(Matrix.Translation((rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5), -0.05)))
        parts.append(b)
    return _under(root, join(name, parts))


# ---------------------------------------------------------------- the set the game loads

def all_pieces():
    """Every ground piece by its file name, as GroundView expects them."""
    out = {}
    for kind in ("meadow", "dry_grass", "dirt"):
        for v in range(4):
            out["Ground_%s_%d" % ({"meadow": "Meadow", "dry_grass": "DryGrass", "dirt": "Dirt"}[kind], v)] = (lambda k=kind, v=v: field(k, v))
    for v in range(3):
        out["Ground_Road_%d" % v] = (lambda v=v: road(v))
        for y in (2, 3, 4):
            out["Ground_Quarry%d_%d" % (y, v)] = (lambda y=y, v=v: quarry(y, v))
        out["Ground_Scree_%d" % v] = (lambda v=v: scree(v))
        out["Ground_Yard_%d" % v] = (lambda v=v: yard(v))
        out["Ground_Scorch_%d" % v] = (lambda v=v: scorch(v))
        out["Beyond_Tree_%d" % v] = (lambda v=v: beyond_tree(v))
    for kind in ("Tuft", "Pebbles", "Flowers"):
        out["Ground_Detail_" + kind] = (lambda k=kind: detail(k))
    out["Beyond_Grass"] = beyond_grass
    for v in range(2):
        out["Beyond_Rock_%d" % v] = (lambda v=v: beyond_rock(v))
    return out
