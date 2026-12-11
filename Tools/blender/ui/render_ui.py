"""Renders the interface kit to Assets/Resources/UI (2026-12-11): the frames (kit.py), the icons
(icons.py) and the portraits (the towers and board pieces at the game's angle), each onto a
transparent PNG, and writes slices.json with the frames' nine-slice borders for UiSpriteImport.

Run in Blender through the Blender MCP, a group at a time (a long call drops the MCP's socket):
    import runpy; g = runpy.run_path("E:/Thesis/Tools/blender/ui/render_ui.py", run_name="ui")
    g["frames"](names)  g["render_icons"](names)  g["portraits"](ids)  g["write_slices"]()
"""

import importlib
import json
import math
import os
import sys

for p in ("E:/Thesis/Tools/blender", "E:/Thesis/Tools/blender/ui", "E:/Thesis/Tools/blender/env"):
    if p not in sys.path:
        sys.path.insert(0, p)
import common  # noqa: E402
import icons  # noqa: E402
import kit  # noqa: E402
import pieces  # noqa: E402

for mod in (common, kit, icons, pieces):
    importlib.reload(mod)
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

OUT = common.ROOT + "/Assets/Resources/UI"
TOWERS = ["archer", "ballista", "cannon", "brazier", "frost", "sniper", "shard", "flak", "pylon"]
BOARD = {"wall": pieces.wall_palisade, "stone": pieces.wall_stone, "fort": pieces.wall_fort, "collector": pieces.collector}


def _light_flat():
    """The kit's light: a warm sun from the upper left of the screen (the way UI is lit), a cool
    fill, and the day sky round it."""
    common._world()
    key = bpy.data.lights.new("UiKey", "SUN")
    key.energy = 3.2
    key.color = common.hex_to_linear("#FFF1D6")[:3]
    key.angle = math.radians(10)
    ko = bpy.data.objects.new("UiKey", key)
    ko.rotation_euler = Vector((0.7, -0.7, -0.75)).normalized().to_track_quat("-Z", "Y").to_euler()
    fill = bpy.data.lights.new("UiFill", "SUN")
    fill.energy = 0.7
    fill.color = common.hex_to_linear("#C9D8F0")[:3]
    fo = bpy.data.objects.new("UiFill", fill)
    fo.rotation_euler = Vector((-0.5, 0.5, -1.0)).normalized().to_track_quat("-Z", "Y").to_euler()
    for o in (ko, fo):
        bpy.context.scene.collection.objects.link(o)


def _top_camera(w_units, h_units):
    cam = bpy.data.cameras.new("UiCam")
    cam.type = "ORTHO"
    cam.ortho_scale = max(w_units, h_units)
    co = bpy.data.objects.new("UiCam", cam)
    bpy.context.scene.collection.objects.link(co)
    co.location = (0.0, 0.0, 20.0)
    co.rotation_euler = (0.0, 0.0, 0.0)
    bpy.context.scene.camera = co


def _render(path, w, h):
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.look = "None"
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def frames(names=None):
    os.makedirs(OUT, exist_ok=True)
    done = []
    for name in names or list(kit.FRAMES):
        common.clear_scene()
        kit.FRAMES[name]()
        w, h = kit.SIZES[name]
        _light_flat()
        _top_camera(kit.u(w), kit.u(h))
        _render("%s/%s.png" % (OUT, name), w, h)
        done.append(name)
    return done


def render_icons(names=None):
    os.makedirs(OUT, exist_ok=True)
    done = []
    for name in names or list(icons.ICONS):
        common.clear_scene()
        icons.ICONS[name]()
        _light_flat()
        _top_camera(1.28, 1.28)
        _render("%s/%s.png" % (OUT, name), icons.SIZE, icons.SIZE)
        done.append(name)
    return done


def portraits(ids):
    """Each tower (its level-1 look) or board piece at the game's angle, filling a 256 px square."""
    os.makedirs(OUT, exist_ok=True)
    done = []
    # A tower script is run with clear_scene switched off (as render_lineup does), and its common
    # is this one: without putting it back, every later portrait kept the towers before it.
    clear = common.clear_scene
    for pid in ids:
        common.clear_scene = clear
        common.clear_scene()
        if pid in BOARD:
            root = BOARD[pid]()
            target, scale = (0.0, 0.0, 0.45), 2.5
        else:
            ns = {"__name__": "portrait"}
            exec(open("%s/Tools/blender/towers/%s.py" % (common.ROOT, pid)).read(), ns)
            ns["common"].clear_scene = lambda: None
            root = ns["build"]()
            for o in common.hierarchy(root):
                if o.name.startswith(("L2_", "L3_")):
                    o.hide_render = True
                if o.name.startswith("Turret"):
                    o.rotation_euler.z = math.radians(-130.0)
            # the sniper's spire is the tallest tower: framed wider so its roof is not cut
            target, scale = ((0.0, 0.0, 1.35), 3.6) if pid == "sniper" else ((0.0, 0.0, 1.0), 3.0)
            common.clear_scene = clear
        common._world()
        common._lights()
        common._camera(target, scale)
        _render("%s/Portrait_%s.png" % (OUT, pid), 256, 256)
        done.append(pid)
    return done


def write_slices():
    with open(OUT + "/slices.json", "w", encoding="utf-8") as f:
        json.dump(kit.SLICES, f, indent=2, sort_keys=True)
    return OUT + "/slices.json"

