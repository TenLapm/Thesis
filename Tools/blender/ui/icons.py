"""The HUD's icons (2026-12-11): small models in the kit's light, rendered straight down at 128 px
(1.28 units across, the icon about 1 unit). Same materials as the kit (kit.kit_materials), so the
icons and the frames are one set. Each builder returns its objects; render_ui.py renders them."""

import math
import sys

for p in ("E:/Thesis/Tools/blender", "E:/Thesis/Tools/blender/ui"):
    if p not in sys.path:
        sys.path.insert(0, p)
import kit  # noqa: E402
from common import box, crystal, frustum, lathe, mat_glow  # noqa: E402
from kit import poly, slab  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

SIZE = 128


def _m():
    return kit.kit_materials()


def _arrow(name, mat, length, width, head, z1=0.12, at=(0.0, 0.0), angle=0.0):
    """An arrow pointing +Y, its middle at `at`, turned `angle` radians."""
    hw, hl = width / 2.0, head
    pts = [(-hw, -length / 2), (hw, -length / 2), (hw, length / 2 - hl), (head * 0.9, length / 2 - hl),
           (0.0, length / 2), (-head * 0.9, length / 2 - hl), (-hw, length / 2 - hl)]
    o = poly(name, mat, pts, 0.0, z1)
    o.data.transform(Matrix.Translation((at[0], at[1], 0.0)) @ Matrix.Rotation(angle, 4, "Z"))
    return o


def _chevron(name, mat, at_y, size=0.42, thick=0.13):
    """A ">" pointing +X (the speed buttons)."""
    s = size
    pts = [(-s / 2, s / 2), (-s / 2 + thick, s / 2), (s / 2, 0.0), (-s / 2 + thick, -s / 2), (-s / 2, -s / 2), (s / 2 - thick, 0.0)]
    o = poly(name, mat, pts, 0.0, 0.12)
    o.data.transform(Matrix.Translation((at_y, 0.0, 0.0)))
    return o


def ore():
    m = _m()
    parts = []
    for (x, y, r, h) in ((0.0, 0.05, 0.16, 0.6), (-0.24, -0.12, 0.12, 0.4), (0.24, -0.1, 0.12, 0.45), (0.05, -0.28, 0.1, 0.3)):
        c = crystal("Cr", [m["gold"]], r, h, sides=5, start_deg=18)
        # laid toward the viewer so the straight-down camera sees its facets, not just a point
        c.data.transform(Matrix.Translation((x, y - h * 0.25, 0.0)) @ Matrix.Rotation(math.radians(-62), 4, "X"))
        parts.append(c)
    return parts


def power():
    m = _m()
    pts = [(0.08, 0.5), (-0.26, -0.02), (-0.02, -0.02), (-0.12, -0.5), (0.26, 0.06), (0.02, 0.06)]
    return [poly("Bolt", m["lime"], pts, 0.0, 0.14, bev=0.02)]


def research(tier):
    """A book with one, two or three gold gems on its cover."""
    m = _m()
    parts = [slab("Cover", m["blue"], 0.78, 0.92, 0.0, 0.12, bev=0.03),
             slab("Pages", m["parchment"], 0.7, 0.86, 0.0, 0.1, x=0.04, bev=0.01),
             slab("Spine", m["wood_dark"], 0.1, 0.92, 0.0, 0.14, x=-0.36, bev=0.02)]
    for k in range(tier):
        y = (k - (tier - 1) / 2.0) * 0.26
        g = lathe("Gem", [(0.0, 0.12), (0.09, 0.12), (0.07, 0.17), (0.0, 0.19)], [m["gold"]], segments=6)
        g.data.transform(Matrix.Translation((0.04, y, 0.0)))
        parts.append(g)
    return parts


def heart():
    m = _m()
    pts = []
    for k in range(40):
        t = 2 * math.pi * k / 40
        x = 16 * math.sin(t) ** 3
        y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append((x / 34.0, y / 34.0 + 0.04))
    return [poly("Heart", m["red"], pts, 0.0, 0.16, bev=0.04)]


def pause():
    m = _m()
    return [slab("Bar", m["stone"], 0.2, 0.7, 0.0, 0.14, x=sx * 0.18, bev=0.03) for sx in (-1, 1)]


def speed(n):
    m = _m()
    offs = {1: [0.0], 3: [-0.14, 0.14], 6: [-0.26, 0.0, 0.26]}[n]
    return [_chevron("Chev", m["gold"], x) for x in offs]


def sell():
    """A stack of gold coins."""
    m = _m()
    parts = []
    for k, (x, y) in enumerate(((-0.12, -0.12), (0.14, -0.06), (0.0, 0.14))):
        c = lathe("Coin", [(0.0, 0.0), (0.24, 0.0), (0.24, 0.07), (0.2, 0.09), (0.0, 0.09)], [m["gold"]], segments=16)
        c.data.transform(Matrix.Translation((x, y, k * 0.09)))
        parts.append(c)
        mark = box("Mark", m["gold_dark"], (0.18, 0.04, 0.01), (x, y, k * 0.09 + 0.09))
        parts.append(mark)
    return parts


def move():
    m = _m()
    return [_arrow("Arrow", m["stone"], 0.5, 0.12, 0.18, at=(0.24 * math.sin(a), 0.24 * math.cos(a)), angle=-a)
            for a in (0.0, math.pi / 2, math.pi, 3 * math.pi / 2)]


def upgrade():
    m = _m()
    return [_arrow("Up", m["lime"], 0.86, 0.26, 0.4, z1=0.15),
            slab("Base", m["gold"], 0.6, 0.1, 0.0, 0.1, y=-0.46, bev=0.02)]


def target():
    m = _m()
    ring = lathe("Ring", [(0.3, 0.0), (0.42, 0.0), (0.42, 0.1), (0.3, 0.1)], [m["red"]], segments=32)
    dot = lathe("Dot", [(0.0, 0.0), (0.1, 0.0), (0.1, 0.12), (0.0, 0.13)], [m["red"]], segments=16)
    ticks = [slab("Tick", m["white"], 0.06, 0.2, 0.0, 0.11, x=0.0, y=sy * 0.36, bev=0.01) for sy in (-1, 1)]
    ticks += [slab("Tick", m["white"], 0.2, 0.06, 0.0, 0.11, x=sx * 0.36, y=0.0, bev=0.01) for sx in (-1, 1)]
    return [ring, dot] + ticks


def repair():
    """A hammer, laid at a slant."""
    m = _m()
    handle = slab("Handle", m["wood_light"], 0.12, 0.8, 0.0, 0.1, bev=0.02)
    head = slab("Head", m["iron"], 0.5, 0.2, 0.0, 0.16, y=0.36, bev=0.03)
    for o in (handle, head):
        o.data.transform(Matrix.Rotation(math.radians(-38), 4, "Z"))
    return [handle, head]


def legend():
    """A rolled map: a parchment sheet between two wooden rods."""
    m = _m()
    parts = [slab("Sheet", m["parchment"], 0.66, 0.7, 0.0, 0.04, bev=0.0)]
    for sy in (-1, 1):
        rod = lathe("Rod", [(0.0, -0.38), (0.07, -0.38), (0.07, 0.38), (0.0, 0.38)], [m["wood"]], segments=10)
        rod.data.transform(Matrix.Translation((0.0, sy * 0.36, 0.07)) @ Matrix.Rotation(math.pi / 2, 4, "Y"))
        parts.append(rod)
    for k in range(3):
        parts.append(box("Line", m["wood_dark"], (0.4 - 0.08 * k, 0.03, 0.01), (-0.04 * k, 0.16 - 0.16 * k, 0.045)))
    return parts


ICONS = {
    "Icon_Ore": ore, "Icon_Power": power,
    "Icon_Research1": lambda: research(1), "Icon_Research2": lambda: research(2), "Icon_Research3": lambda: research(3),
    "Icon_Heart": heart, "Icon_Pause": pause,
    "Icon_Speed1": lambda: speed(1), "Icon_Speed3": lambda: speed(3), "Icon_Speed6": lambda: speed(6),
    "Icon_Sell": sell, "Icon_Move": move, "Icon_Upgrade": upgrade, "Icon_Target": target,
    "Icon_Repair": repair, "Icon_Legend": legend,
}
