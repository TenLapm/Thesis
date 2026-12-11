"""The interface kit (2026-12-11; Docs/superpowers/specs/2026-12-11-daylight-ground-ui-design.md §5):
the HUD's frames, buttons and bars as small models of wood, parchment, stone and gold, rendered
straight down onto transparent PNGs that Unity nine-slices. The student: the old interface "looks
more like a program"; this one is meant to look like a war table.

Sizes are in pixels at 100 px a Blender unit, twice what the layout draws, so they stay sharp on a
large screen. A sliced sprite's border (SLICES) must hold everything that is not the same all along
an edge: corner caps, rivets and nails stay inside it, and grain runs along the bars, so stretching
the middle never shows.

Each builder makes its objects in an empty scene; render_ui.py renders them.
"""

import importlib
import math
import sys

if "E:/Thesis/Tools/blender" not in sys.path:
    sys.path.insert(0, "E:/Thesis/Tools/blender")
import common  # noqa: E402

importlib.reload(common)
from common import bevel, box, crystal, frustum, join, lathe, mat_flat, mat_glow  # noqa: E402
import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

PX = 100.0  # pixels a unit


def u(px):
    return px / PX


# The kit's colours. Wood and stone are the board's (common.PALETTE), parchment is new.
def kit_materials():
    return {
        "wood": mat_flat("ui_wood", "#6E4D33", roughness=0.85),
        "wood_dark": mat_flat("ui_wood_dark", "#5A3F2A", roughness=0.85),
        "wood_light": mat_flat("ui_wood_light", "#8A6442", roughness=0.85),
        "parchment": mat_flat("ui_parchment", "#E9DCC0", roughness=0.95),
        "parchment_dark": mat_flat("ui_parchment_dark", "#D6C49E", roughness=0.95),
        "stone": mat_flat("ui_stone", "#B9B4AA"),
        "stone_face": mat_flat("ui_stone_face", "#9A958C"),
        "stone_dark": mat_flat("ui_stone_dark", "#6E6962"),
        "stone_hover": mat_flat("ui_stone_hover", "#CBC6BC"),
        "stone_pressed": mat_flat("ui_stone_pressed", "#8E8980"),
        "gold": mat_flat("ui_gold", "#F5C842", roughness=0.45, metallic=0.4),
        "gold_dark": mat_flat("ui_gold_dark", "#C29A2C", roughness=0.5, metallic=0.4),
        "gold_hover": mat_flat("ui_gold_hover", "#FFD966", roughness=0.45, metallic=0.4),
        "gold_pressed": mat_flat("ui_gold_pressed", "#D9A930", roughness=0.5, metallic=0.4),
        "grey": mat_flat("ui_grey", "#8C8A86"),
        "grey_dark": mat_flat("ui_grey_dark", "#6A6864"),
        "iron": mat_flat("ui_iron", "iron", roughness=0.6, metallic=0.5),
        "well": mat_flat("ui_well", "#3A332C"),
        "red": mat_flat("ui_red", "#D2382E", roughness=0.6),
        "amber": mat_flat("ui_amber", "#F0A030", roughness=0.6),
        "lime": mat_glow("ui_lime", "#8CFF40", strength=0.6),
        "blue": mat_flat("ui_blue", "#4C8BD6"),
        "white": mat_flat("ui_white", "#F4F1EA"),
    }


# Pixel borders of every sliced sprite: [left, bottom, right, top], as Unity's Sprite.border.
SLICES = {
    "Panel": [44, 44, 44, 44],
    "Plaque": [40, 40, 40, 40],
    "Tab": [24, 20, 24, 20],
    "TabActive": [24, 20, 24, 20],
    "Card": [26, 26, 26, 26],
    "CardActive": [26, 26, 26, 26],
    "Slot": [22, 22, 22, 22],
    "Badge": [28, 18, 28, 18],
    "BarFrame": [26, 22, 26, 22],
    "BarFill_Core": [8, 8, 8, 8],
    "BarFill_Wave": [8, 8, 8, 8],
    "Tooltip": [30, 30, 30, 30],
}
for _kind in ("Stone", "Gold"):
    for _state in ("Normal", "Hover", "Pressed", "Disabled"):
        SLICES["Button_%s_%s" % (_kind, _state)] = [34, 30, 34, 30]

# The canvas of each sprite in pixels (width, height).
SIZES = {
    "Panel": (256, 256), "Plaque": (384, 128), "Tab": (192, 80), "TabActive": (192, 80),
    "Card": (192, 240), "CardActive": (192, 240), "Slot": (128, 128), "Badge": (192, 72),
    "BarFrame": (512, 64), "BarFill_Core": (64, 32), "BarFill_Wave": (64, 32), "Tooltip": (256, 128),
}
for _kind in ("Stone", "Gold"):
    for _state in ("Normal", "Hover", "Pressed", "Disabled"):
        SIZES["Button_%s_%s" % (_kind, _state)] = (256, 96)


# ---------------------------------------------------------------- building blocks

def slab(name, mat, w, h, z0, z1, x=0.0, y=0.0, bev=0.03, segs=2):
    """A bevelled box from z0 to z1, w by h, centred at (x, y)."""
    b = box(name, mat, (w, h, z1 - z0), (x, y, (z0 + z1) / 2.0))
    if bev > 0:
        bevel(b, width=min(bev, (z1 - z0) * 0.45, w * 0.3, h * 0.3), segments=segs, angle_deg=30.0)
    return b


def frame(name, mat, w, h, t, z0, z1, grain=None):
    """A rectangular frame of four bars, t wide, its outside w by h. Grain: thin strips running
    along each bar, so the bars read as wood and stay the same all along (nine-slicing)."""
    parts = [
        slab(name + "_B", mat, w, t, z0, z1, 0.0, -(h - t) / 2.0),
        slab(name + "_T", mat, w, t, z0, z1, 0.0, (h - t) / 2.0),
        slab(name + "_L", mat, t, h - 2 * t + 0.002, z0, z1, -(w - t) / 2.0, 0.0),
        slab(name + "_R", mat, t, h - 2 * t + 0.002, z0, z1, (w - t) / 2.0, 0.0),
    ]
    if grain is not None:
        g = 0.012
        for k in (-0.22, 0.2):
            parts.append(box("Grain", grain, (w - 2 * t * 0.6, g, 0.006), (0.0, -(h - t) / 2.0 + k * t, z1)))
            parts.append(box("Grain", grain, (w - 2 * t * 0.6, g, 0.006), (0.0, (h - t) / 2.0 + k * t, z1)))
            parts.append(box("Grain", grain, (g, h - 2 * t * 1.1, 0.006), (-(w - t) / 2.0 + k * t, 0.0, z1)))
            parts.append(box("Grain", grain, (g, h - 2 * t * 1.1, 0.006), ((w - t) / 2.0 + k * t, 0.0, z1)))
    return parts


def corners(name, mat, w, h, inset, size, z0, z1, round_=False):
    """Four caps (gold or iron) at a rectangle's corners, inset from its outside edge."""
    out = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (w / 2.0 - inset), sy * (h / 2.0 - inset)
            if round_:
                c = lathe(name, [(0.0, z0), (size / 2, z0), (size / 2 * 0.8, z1), (0.0, z1 + 0.01)], [mat], segments=10)
                c.data.transform(Matrix.Translation((x, y, 0.0)))
            else:
                # a bevelled plate with a domed stud: flat squares looked like a placeholder
                c = slab(name, mat, size * 0.86, size * 0.86, z0, z1, x, y, bev=0.03, segs=2)
                out.append(c)
                c = lathe(name + "Stud", [(0.0, z1), (size * 0.2, z1), (size * 0.15, z1 + 0.03), (0.0, z1 + 0.04)],
                          [mat], segments=12)
                c.data.transform(Matrix.Translation((x, y, 0.0)))
            out.append(c)
    return out


def poly(name, mat, pts, z0, z1, bev=0.012):
    """A flat 2-D outline (pixels-free units, in XY) pushed up from z0 to z1."""
    bm = bmesh.new()
    verts = [bm.verts.new((x, y, z0)) for x, y in pts]
    face = bm.faces.new(verts)
    if face.normal.z < 0:
        face.normal_flip()
    ext = bmesh.ops.extrude_face_region(bm, geom=[face])
    top = [v for v in ext["geom"] if isinstance(v, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, vec=(0.0, 0.0, z1 - z0), verts=top)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    me.materials.append(mat)
    if bev > 0:
        bevel(obj, width=bev, segments=2, angle_deg=30.0)
    return obj


# ---------------------------------------------------------------- the frames

def panel():
    """A wooden frame round a parchment sheet, gold caps at its corners."""
    m = kit_materials()
    w, h = u(256), u(256)
    t = u(30)
    parts = [slab("Sheet", m["parchment"], w - 2 * t + 0.04, h - 2 * t + 0.04, 0.0, 0.04, bev=0.0)]
    parts += frame("Frame", m["wood"], w, h, t, 0.0, 0.14, grain=m["wood_dark"])
    parts += corners("Cap", m["gold"], w, h, t / 2.0, t * 1.05, 0.12, 0.18)
    return parts


def plaque():
    """A stone plaque with a gold rim set into it and a rivet at each corner: the keep's sign."""
    m = kit_materials()
    w, h = u(384), u(128)
    parts = [slab("Stone", m["stone"], w, h, 0.0, 0.16, bev=0.05, segs=3)]
    rim = u(22)
    parts += frame("Rim", m["gold"], w - 2 * rim + u(12), h - 2 * rim + u(12), u(6), 0.15, 0.19)
    parts += corners("Rivet", m["iron"], w, h, u(12), u(11), 0.15, 0.21, round_=True)
    return parts


def tab(active):
    m = kit_materials()
    w, h = u(192), u(80)
    face = m["parchment"] if active else m["wood_light"]
    parts = [slab("Face", face, w, h, 0.0, 0.08, bev=0.03)]
    parts += frame("Edge", m["gold"] if active else m["wood_dark"], w, h, u(8), 0.0, 0.1)
    return parts


def card(active):
    """A parchment card in a thin wooden edge; the chosen one edged in gold."""
    m = kit_materials()
    w, h = u(192), u(240)
    t = u(14)
    parts = [slab("Sheet", m["parchment"], w - t, h - t, 0.0, 0.05, bev=0.0)]
    parts += frame("Edge", m["gold"] if active else m["wood"], w, h, t, 0.0, 0.1)
    parts += corners("Cap", m["gold_dark"] if active else m["wood_dark"], w, h, t / 2.0, t * 1.2, 0.08, 0.13)
    return parts


def slot():
    """A square well cut into stone: where a portrait or an icon sits."""
    m = kit_materials()
    w, h = u(128), u(128)
    t = u(16)
    parts = [slab("Well", m["well"], w - t, h - t, 0.0, 0.03, bev=0.0)]
    parts += frame("Rim", m["stone"], w, h, t, 0.0, 0.12)
    return parts


def badge():
    """A small wooden plank nailed on at both ends: a count (ore, power, research)."""
    m = kit_materials()
    w, h = u(192), u(72)
    parts = [slab("Plank", m["wood_light"], w, h, 0.0, 0.1, bev=0.03)]
    for k in (-0.3, 0.3):
        parts.append(box("Grain", m["wood"], (w - u(56), 0.01, 0.006), (0.0, k * h, 0.1)))
    for sx in (-1, 1):
        n = lathe("Nail", [(0.0, 0.1), (u(6), 0.1), (u(5), 0.13), (0.0, 0.135)], [m["iron"]], segments=8)
        n.data.transform(Matrix.Translation((sx * (w / 2 - u(14)), 0.0, 0.0)))
        parts.append(n)
    return parts


def button(kind, state):
    """A chunky block on a darker base. Hover is lighter, Pressed lower and darker, Disabled grey."""
    m = kit_materials()
    w, h = u(256), u(96)
    if state == "Disabled":
        top, base = m["grey"], m["grey_dark"]
    elif kind == "Gold":
        top = {"Normal": m["gold"], "Hover": m["gold_hover"], "Pressed": m["gold_pressed"]}[state]
        base = m["gold_dark"]
    else:
        top = {"Normal": m["stone"], "Hover": m["stone_hover"], "Pressed": m["stone_pressed"]}[state]
        base = m["stone_dark"]
    lift = 0.12 if state == "Pressed" else 0.2
    inset = u(4) if state == "Pressed" else u(8)
    parts = [slab("Base", base, w, h, 0.0, 0.1, bev=0.05, segs=3),
             slab("Top", top, w - 2 * inset, h - 2 * inset, 0.0, lift, x=0.0, y=u(2) if state != "Pressed" else 0.0,
                  bev=0.07, segs=3)]
    return parts


def bar_frame():
    """The frame of a bar (the keep's health, the wave): iron-capped wood, its middle open."""
    m = kit_materials()
    w, h = u(512), u(64)
    parts = frame("Frame", m["wood"], w, h, u(18), 0.0, 0.12, grain=m["wood_dark"])
    for sx in (-1, 1):
        parts.append(slab("Cap", m["iron"], u(22), h, 0.0, 0.15, sx * (w / 2 - u(11)), 0.0, bev=0.02))
    return parts


def bar_fill(colour):
    m = kit_materials()
    w, h = u(64), u(32)
    return [slab("Fill", m[colour], w, h, 0.0, 0.06, bev=0.02),
            box("Shine", mat_flat("ui_shine_" + colour, "#FFFFFF" if colour == "amber" else "#FF8A80"),
                (w - u(16), u(4), 0.004), (0.0, h / 2 - u(9), 0.06))]


def tooltip():
    """A note: parchment with a darker edge in a thin wooden frame."""
    m = kit_materials()
    w, h = u(256), u(128)
    t = u(10)
    parts = [slab("Sheet", m["parchment"], w - 2 * u(18), h - 2 * u(18), 0.0, 0.05, bev=0.0),
             slab("Edge", m["parchment_dark"], w - t, h - t, 0.0, 0.04, bev=0.0)]
    parts += frame("Frame", m["wood_dark"], w, h, t, 0.0, 0.08)
    return parts


FRAMES = {
    "Panel": panel, "Plaque": plaque,
    "Tab": lambda: tab(False), "TabActive": lambda: tab(True),
    "Card": lambda: card(False), "CardActive": lambda: card(True),
    "Slot": slot, "Badge": badge, "BarFrame": bar_frame,
    "BarFill_Core": lambda: bar_fill("red"), "BarFill_Wave": lambda: bar_fill("amber"),
    "Tooltip": tooltip,
}
for _kind in ("Stone", "Gold"):
    for _state in ("Normal", "Hover", "Pressed", "Disabled"):
        FRAMES["Button_%s_%s" % (_kind, _state)] = (lambda k=_kind, s=_state: button(k, s))
