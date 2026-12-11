"""The board's pieces: walls in three tiers, rocks, an ore deposit, a collector and the keep (the
core). The design is Docs/superpowers/specs/2026-12-10-environment-art-design.md; the look and
the rules are the tower-art skill's (.claude/skills/tower-art/SKILL.md).

Every piece is one tile's model, because enemies chew walls and rocks one tile at a time: a piece
must look right with any neighbour missing. Origin at the centre of the tile, on the ground.
Heights follow the game today: a wall is 0.6 units (PlayerBuilder.wallHeight 0.3 of a 2-unit
tile), a rock 0.9 (RockLayout.heightShare 0.45). A tower stands on top of either, so the middle
of a wall's or a rock's top stays flat up to the plinth's radius (0.95).

Each builder returns an empty (Env_<name>, not exported) with the piece's objects under it; a
mesh wearing an emissive material is named Glow* so the game can dim it.
"""

import importlib
import math
import random
import sys

if "E:/Thesis/Tools/blender" not in sys.path:
    sys.path.insert(0, "E:/Thesis/Tools/blender")
import common  # noqa: E402

importlib.reload(common)
from common import (TILE, bevel, box, crystal, cylinder_x, frustum, join, lathe, mat_flat,  # noqa: E402
                    mat_glow, materials, place, prism_x)
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

WALL_H = 0.6
ROCK_H = 0.9
HALF = 0.97          # half a piece's footprint: a hair under the tile, so neighbours read apart


# ---------------------------------------------------------------- helpers

def piece_root(name):
    root = bpy.data.objects.new("Env_" + name, None)
    root.empty_display_size = 0.5
    bpy.context.scene.collection.objects.link(root)
    return root


def under(root, *objs):
    for o in objs:
        o.parent = root
        o.matrix_parent_inverse = Matrix.Identity(4)
    return root


def env_materials():
    m = materials()
    m.update({
        "fort_top": mat_flat("fort_top", "#8F887C"),
        "fort_face": mat_flat("fort_face", "#746E64"),
        "fort_mortar": mat_flat("fort_mortar", "#55504A"),
        "mortar": mat_flat("mortar", "#6E6962"),
        "earth": mat_flat("earth", "#7A5E44"),
        "shaft": mat_flat("shaft", "#1E1813"),
        "keep_banner": mat_flat("keep_banner", "#2E4B8C"),
        "glow_ore": mat_glow("ore", "gold", strength=1.2),
        "glow_heart": mat_glow("heart", "#FFD86A", strength=2.2),
    })
    return m


def masonry(name, half, z0, z1, courses, face, mortar, blocks=(3, 2), proud=0.05, gap=0.022):
    """A block of dressed stone: a mortar core with courses of stones on its four faces, the
    joints staggered from course to course and the corners bonded (each course's corner stones
    belong to the other pair of faces)."""
    parts = [box(name + "_core", mortar, (2 * (half - proud) + 0.002, 2 * (half - proud) + 0.002, z1 - z0),
                 (0.0, 0.0, (z0 + z1) / 2.0))]
    h = (z1 - z0) / courses
    for c in range(courses):
        za, zb = z0 + c * h + gap / 2.0, z0 + (c + 1) * h - gap / 2.0
        nb = blocks[c % 2]
        for along_x in (True, False):
            full = along_x == (c % 2 == 0)
            e = half if full else half - proud
            cuts = [-e + 2.0 * e * k / nb for k in range(nb + 1)]
            for sgn in (-1.0, 1.0):
                for k in range(nb):
                    a, b = cuts[k] + gap / 2.0, cuts[k + 1] - gap / 2.0
                    mid, length = (a + b) / 2.0, b - a
                    off = sgn * (half - proud / 2.0)
                    if along_x:
                        blk = box("Blk", face, (length, proud, zb - za), (mid, off, (za + zb) / 2.0))
                    else:
                        blk = box("Blk", face, (proud, length, zb - za), (off, mid, (za + zb) / 2.0))
                    parts.append(bevel(blk, width=0.012))
    return join(name, parts)


def faces_by_normal(obj, top_index, side_index, shadow_index=None, up=0.55):
    """Colour a rough mesh by which way each face looks: tops light, sides darker."""
    for p in obj.data.polygons:
        n = p.normal
        if n.z > up:
            p.material_index = top_index
        elif shadow_index is not None and n.z < -0.2:
            p.material_index = shadow_index
        else:
            p.material_index = side_index


# ---------------------------------------------------------------- walls

def wall_palisade():
    """Tier 1 (wall, 1 ore): sharpened logs round a timber deck, an iron band round them."""
    m = env_materials()
    root = piece_root("Wall_palisade")
    parts = [box("Deck", m["timber_d"], (1.62, 1.62, WALL_H - 0.04), (0.0, 0.0, (WALL_H - 0.04) / 2.0))]
    for k in range(5):     # planks on top
        x = -0.68 + k * 0.34
        parts.append(bevel(box("Plank", m["timber_l"], (0.31, 1.6, 0.05), (x, 0.0, WALL_H - 0.025)), width=0.01))
    r, n, c = 0.115, 7, HALF - 0.115
    seen = set()
    for along_x in (True, False):
        for sgn in (-1.0, 1.0):
            for k in range(n):
                t = -c + 2.0 * c * k / (n - 1)
                x, y = (t, sgn * c) if along_x else (sgn * c, t)
                key = (round(x, 3), round(y, 3))
                if key in seen:
                    continue
                seen.add(key)
                rng = random.Random(hash(key) & 0xFFFF)
                top = WALL_H + 0.03 + rng.uniform(0.0, 0.06)
                log = lathe("Log", [(0.0, 0.0), (r, 0.0), (r, top - 0.11), (0.0, top)],
                            [m["timber_l"]], segments=6, start_deg=rng.uniform(0, 60))
                log.data.transform(Matrix.Translation((x, y, 0.0)))
                parts.append(log)
    for along_x in (True, False):      # the iron band, just proud of the logs
        for sgn in (-1.0, 1.0):
            size = (2 * HALF + 0.02, 0.05, 0.07) if along_x else (0.05, 2 * HALF + 0.02, 0.07)
            ctr = (0.0, sgn * (HALF + 0.005), 0.3) if along_x else (sgn * (HALF + 0.005), 0.0, 0.3)
            parts.append(box("Band", m["iron"], size, ctr))
    return under(root, join("Wall_palisade", parts))


def wall_stone():
    """Tier 2 (stone, 3 ore): a block of grey dressed stone in two courses under a cap."""
    m = env_materials()
    root = piece_root("Wall_stone")
    body = masonry("Body", HALF - 0.02, 0.0, WALL_H - 0.08, 2, m["stone_face"], m["mortar"], blocks=(3, 2))
    # the top, seen most from the tilted camera, is paved with four slabs: the fort's is one cap
    parts = [body, box("Bed", m["mortar"], (2 * HALF - 0.04, 2 * HALF - 0.04, 0.05), (0.0, 0.0, WALL_H - 0.055))]
    s = HALF - 0.012
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            parts.append(bevel(box("Slab", m["stone_top"], (s, s, 0.08), (sx * s / 2.0 + sx * 0.006, sy * s / 2.0 + sy * 0.006, WALL_H - 0.04)), width=0.025))
    return under(root, join("Wall_stone", parts))


def wall_fort():
    """Tier 3 (fort, 5 ore): darker, heavier stone with iron at the corners and a merlon on each
    corner. The merlons stand outside the plinth's reach (0.95), so a tower still fits on top."""
    m = env_materials()
    root = piece_root("Wall_fort")
    parts = [masonry("Body", HALF, 0.0, WALL_H - 0.08, 2, m["fort_face"], m["fort_mortar"], blocks=(2, 2), proud=0.06),
             bevel(box("Cap", m["fort_top"], (2 * HALF + 0.02, 2 * HALF + 0.02, 0.08), (0.0, 0.0, WALL_H - 0.04)), width=0.02)]
    s = 0.30
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            cx, cy = sx * (HALF - s / 2.0 + 0.01), sy * (HALF - s / 2.0 + 0.01)
            parts.append(bevel(box("Merlon", m["fort_top"], (s, s, 0.2), (cx, cy, WALL_H + 0.1)), width=0.02))
            for dz in (0.12, 0.38):    # iron straps round the corner
                parts.append(box("Strap", m["iron"], (0.2, 0.2, 0.06),
                                 (sx * (HALF - 0.08), sy * (HALF - 0.08), dz)))
            parts.append(box("Corner", m["iron"], (0.07, 0.07, WALL_H - 0.08),
                             (sx * (HALF + 0.01), sy * (HALF + 0.01), (WALL_H - 0.08) / 2.0)))
    return under(root, join("Wall_fort", parts))


# ---------------------------------------------------------------- rocks

def rock(variant=0):
    """A rough rock for one tile: a main stone whose top is near-flat at ROCK_H (a tower may stand
    on it) and angular chunks round it, lower and tilted, filling the tile's corners and edges so
    that a ridge of rock tiles reads as one broken mass. The variant seeds the shapes."""
    m = env_materials()
    root = piece_root("Rock_%d" % variant)
    rng = random.Random(1009 * (variant + 1))
    mats = [m["rock_top"], m["rock_face"], m["rock_shadow"]]

    def chunk(name, r, z_top, sides, tilt_deg, at, squash=1.0):
        prof = [(0.0, 0.0), (r, 0.0), (r * rng.uniform(0.8, 0.95), z_top * 0.55), (r * rng.uniform(0.5, 0.7), z_top), (0.0, z_top)]
        obj = lathe(name, prof, mats, segments=sides, start_deg=rng.uniform(0, 360.0 / sides))
        for v in obj.data.vertices:            # break up the regular outline
            if v.co.xy.length > 1e-4:
                k = rng.uniform(0.82, 1.12)
                v.co.x *= k * squash
                v.co.y *= k
        axis = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0.0))
        if axis.length < 1e-3:
            axis = Vector((1.0, 0.0, 0.0))
        obj.data.transform(Matrix.Translation(at) @ Matrix.Rotation(math.radians(tilt_deg), 4, axis.normalized()))
        obj.data.update()
        faces_by_normal(obj, 0, 1, 2)
        return obj

    parts = [chunk("Main", 0.86, ROCK_H, 7, rng.uniform(0, 3), Vector((0.0, 0.0, 0.0)))]
    # chunks on the corners, and some on the edges, so the tile is filled to its border
    spots = [(sx * 0.66, sy * 0.66) for sx in (-1, 1) for sy in (-1, 1)]
    spots += [(0.0, 0.7), (0.0, -0.7), (0.7, 0.0), (-0.7, 0.0)]
    rng.shuffle(spots)
    for i, (x, y) in enumerate(spots[:5 + variant % 3]):
        r = rng.uniform(0.3, 0.42)
        h = rng.uniform(0.42, 0.78)
        parts.append(chunk("Chunk", r, h, rng.choice((5, 6)), rng.uniform(8, 22), Vector((x, y, -0.05))))
    return under(root, join("Rock", parts))


# ---------------------------------------------------------------- ore

def deposit():
    """An ore deposit: a dark patch of broken ground with gold crystals breaking through it. The
    crystals (Glow_Ore) glow; the game dims them when the deposit runs dry."""
    m = env_materials()
    root = piece_root("Deposit")
    rng = random.Random(77)
    patch = lathe("Patch", [(0.0, 0.0), (0.78, 0.0), (0.72, 0.03), (0.0, 0.04)],
                  [m["earth"]], segments=9, start_deg=10)
    for v in patch.data.vertices:            # an uneven outline
        if v.co.length > 0.1:
            v.co.x *= rng.uniform(0.85, 1.05)
            v.co.y *= rng.uniform(0.85, 1.05)
    glows = []
    for k in range(9):
        a = 2 * math.pi * k / 9 + rng.uniform(-0.2, 0.2)
        rad = rng.uniform(0.55, 0.74)
        h = rng.uniform(0.22, 0.42)
        cr = crystal("Cr", [m["glow_ore"]], rng.uniform(0.06, 0.1), h, sides=5, start_deg=rng.uniform(0, 72))
        tilt = Matrix.Rotation(math.radians(rng.uniform(15, 35)), 4, Vector((-math.sin(a), math.cos(a), 0.0)))
        cr.data.transform(Matrix.Translation((rad * math.cos(a), rad * math.sin(a), 0.02)) @ tilt)
        glows.append(cr)
    return under(root, join("Patch", [patch]), join("Glow_Ore", glows))


def collector():
    """A collector: a timber mine headframe over a shaft, on a stone footing. Two A-frames, one in
    front of the other, carry a big sheave wheel turned towards the camera, the shape that says
    "mine"; a rope runs down to a bucket of gold at the shaft. Stands on a deposit, whose
    crystals show round the footing."""
    m = env_materials()
    root = piece_root("Collector")
    from common import beam
    parts = []
    foot = lathe("Footing", [(0.0, 0.0), (0.5, 0.0), (0.5, 0.12), (0.45, 0.17), (0.0, 0.17)],
                 [m["stone_top"], m["stone_face"]], seg_mats=[1, 1, 1, 0], segments=8, start_deg=22.5)
    parts.append(bevel(foot, width=0.012))
    parts.append(lathe("Shaft", [(0.0, 0.171), (0.24, 0.171), (0.24, 0.176), (0.0, 0.176)],
                       [m["shaft"]], segments=8, start_deg=22.5))
    top = 1.32
    for y in (-0.26, 0.26):                  # two A-frames, legs spread across X
        parts.append(bevel(beam("Leg", m["timber_l"], (-0.46, y, 0.17), (-0.06, y, top), 0.1), width=0.01))
        parts.append(bevel(beam("Leg", m["timber_l"], (0.46, y, 0.17), (0.06, y, top), 0.1), width=0.01))
        parts.append(beam("Brace", m["timber_d"], (-0.3, y, 0.62), (0.3, y, 0.62), 0.06))
    parts.append(beam("Axle", m["iron"], (0.0, -0.32, top - 0.06), (0.0, 0.32, top - 0.06), 0.05))
    # the sheave wheel between the frames: a rim, a hub and four spokes, axis along Y
    wheel = []
    wheel.append(lathe("Rim", [(0.3, -0.035), (0.37, -0.035), (0.37, 0.035), (0.3, 0.035)],
                       [m["iron"]], segments=12, closed=True))
    for k in range(4):
        a = k * math.pi / 4
        wheel.append(beam("Spoke", m["timber_d"], (-0.32 * math.cos(a), -0.32 * math.sin(a), 0.0),
                          (0.32 * math.cos(a), 0.32 * math.sin(a), 0.0), 0.04))
    w = join("Wheel", wheel)
    w.data.transform(Matrix.Translation((0.0, 0.0, top - 0.06)) @ Matrix.Rotation(math.radians(90), 4, "X"))
    parts.append(w)
    parts.append(beam("Rope", m["iron"], (0.35, 0.0, top - 0.06), (0.35, 0.0, 0.5), 0.022))
    bucket = lathe("Bucket", [(0.0, 0.3), (0.12, 0.3), (0.15, 0.5), (0.13, 0.5), (0.0, 0.47)],
                   [m["timber_l"]], segments=8)
    bucket.data.transform(Matrix.Translation((0.35, 0.0, 0.0)))
    parts.append(bucket)
    hoop = lathe("Hoop", [(0.13, 0.42), (0.15, 0.42), (0.155, 0.46), (0.135, 0.46)],
                 [m["iron"]], segments=8, closed=True)
    hoop.data.transform(Matrix.Translation((0.35, 0.0, 0.0)))
    parts.append(hoop)
    body = join("Collector", parts)
    ore = []
    rng = random.Random(5)
    for k in range(4):                       # gold heaped in the bucket
        c = crystal("Nug", [m["glow_ore"]], 0.055, 0.12, h_bottom=0.04, sides=4, start_deg=rng.uniform(0, 90))
        c.data.transform(Matrix.Translation((0.35 + rng.uniform(-0.06, 0.06), rng.uniform(-0.06, 0.06), 0.52)))
        ore.append(c)
    return under(root, body, join("Glow_Ore", ore))


def beam_(mat, p0, p1, w):
    from common import beam
    return beam("Beam", mat, p0, p1, w)


# ---------------------------------------------------------------- the keep

def keep():
    """The core: a square stone keep, a door facing the camera, crenellations, a banner, and the
    gold heart floating over the roof (Glow_Heart), the brightest thing on the board."""
    m = env_materials()
    root = piece_root("Keep")
    parts = [bevel(box("Footing", m["stone_top"], (1.9, 1.9, 0.14), (0.0, 0.0, 0.07)), width=0.02)]
    parts.append(masonry("Body", 0.78, 0.14, 1.74, 5, m["stone_face"], m["mortar"], blocks=(3, 2)))
    parts.append(bevel(box("Walk", m["stone_top"], (1.72, 1.72, 0.08), (0.0, 0.0, 1.78)), width=0.02))
    for k in range(4):                       # merlons, three a side
        for t in (-0.62, 0.0, 0.62):
            x, y = [(t, 0.78), (t, -0.78), (0.78, t), (-0.78, t)][k]
            parts.append(bevel(box("Merlon", m["stone_top"], (0.26, 0.26, 0.2), (x * 1.0, y * 1.0, 1.92)), width=0.02))
    # the door and two window slits on the face the camera sees (+Y)
    parts.append(box("Door", m["timber_d"], (0.38, 0.04, 0.5), (0.0, 0.8, 0.39)))
    parts.append(box("DoorArch", m["stone_top"], (0.5, 0.05, 0.08), (0.0, 0.805, 0.67)))
    parts.append(box("Hinge", m["iron"], (0.4, 0.05, 0.03), (0.0, 0.815, 0.3)))
    parts.append(box("Hinge", m["iron"], (0.4, 0.05, 0.03), (0.0, 0.815, 0.5)))
    for x in (-0.45, 0.45):
        parts.append(box("Slit", m["shaft"], (0.08, 0.04, 0.28), (x, 0.8, 1.2)))
    # the heart's cradle: a short stone drum with four gold prongs
    parts.append(bevel(lathe("Cradle", [(0.0, 1.82), (0.3, 1.82), (0.24, 2.02), (0.0, 2.02)],
                             [m["stone_top"]], segments=8, start_deg=22.5), width=0.015))
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2
        from common import beam
        parts.append(beam("Prong", m["gold"], (0.2 * math.cos(a), 0.2 * math.sin(a), 2.0),
                          (0.15 * math.cos(a), 0.15 * math.sin(a), 2.4), 0.04))
    # the banner: a pole on the front-left corner, the cloth across X so the camera sees it
    from common import banner
    parts.append(banner("Banner", m["keep_banner"], m["iron"], 0.62, 0.62, 1.82, 2.75, width=0.46, drop=0.6, side=-1))
    body = join("Keep", parts)
    heart = crystal("Glow_Heart", [m["glow_heart"]], 0.27, 0.4, h_bottom=0.34, sides=6)
    heart.data.transform(Matrix.Translation((0.0, 0.0, 2.48)))
    return under(root, body, heart)


# ---------------------------------------------------------------- the entry gate

def gate():
    """This wave's entry (2026-12-11): two stone posts, one each side of the way in, each with an
    iron fire bowl (Glow_Fire) on top. The posts stand at +-X, so the way through runs along Y; the
    game turns it to face across the board's edge. Kept low (1.25) so it never hides the route."""
    m = env_materials()
    root = piece_root("Gate")
    fire = mat_glow("gate_fire", "lava", strength=2.4)
    parts, flames = [], []
    for sx in (-1, 1):
        x = sx * 0.82
        parts.append(bevel(box("Foot", m["stone_top"], (0.4, 0.4, 0.12), (x, 0.0, 0.06)), width=0.02))
        parts.append(bevel(frustum("Post", [m["stone_face"]], 0.16, 0.12, 0.12, 0.98, sides=4, start_deg=45), width=0.015))
        parts[-1].data.transform(Matrix.Translation((x, 0.0, 0.0)))
        parts.append(lathe("Bowl", [(0.0, 0.98), (0.1, 0.98), (0.2, 1.1), (0.18, 1.12), (0.0, 1.06)],
                           [m["iron"]], segments=8))
        parts[-1].data.transform(Matrix.Translation((x, 0.0, 0.0)))
        for k, h in enumerate((0.22, 0.15, 0.13)):
            f = crystal("Flame", [fire], 0.09 - k * 0.015, h, sides=4, start_deg=45 * k)
            a = k * 2.1
            f.data.transform(Matrix.Translation((x + 0.05 * math.cos(a) * min(k, 1), 0.05 * math.sin(a) * min(k, 1), 1.06)))
            flames.append(f)
    return under(root, join("Gate", parts), join("Glow_Fire", flames))
