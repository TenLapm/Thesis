"""Shared helpers for the tower models (the tower-art skill, .claude/skills/tower-art/SKILL.md).

Every tower script imports this module. A tower script never defines its own colour or its own
plinth: the palette and the plinth live here, so the nine towers stay one set and a change of
style is one edit here and a re-run of each tower.

Conventions (see the skill for why):
- 1 Blender unit = 1 Unity unit; one tile is 2 units.
- Meshes are built in world coordinates with the object at the origin and no rotation, then
  moved onto their pivot with set_origin / attach, so every object ends with scale 1 and
  rotation 0 and needs no "apply transforms".
- The tower faces -Y in Blender (its front view). export_fbx turns it half round so that it
  faces +Z in Unity, and Assets/Scripts/Editor/TowerModelImport.cs folds the exporter's node
  rotations into the meshes. Checked against Unity with the first export (the cannon).
- Flat shading and flat colours, no image textures.
"""

import math
import os

import bpy
import bmesh
from mathutils import Matrix, Vector

ROOT = "E:/Thesis"
EXPORT_DIR = ROOT + "/Assets/Resources/Towers"   # Resources: TowerView loads them by name
RENDER_DIR = ROOT + "/Tools/blender/renders"

TILE = 2.0          # one tile in Unity units
PLINTH_R = 0.95     # the plinth's octagon, centre to corner at the foot: 1.76 across the flats
PLINTH_TOP_R = 0.86 # the same at the top edge, where the level ring sits
PLINTH_H = 0.25

# The palette: the tower colours are TowerView.ColorOfTower and belong to the student.
PALETTE = {
    # towers
    "archer": "#F5F5F5",
    "ballista": "#9E6B3D",
    "cannon": "#FF382E",
    "brazier": "#FF8C0D",
    "frost": "#59BFFF",
    "sniper": "#9E4DFF",
    "shard": "#1AE6CC",
    "flak": "#FF59B3",
    "pylon": "#8CFF40",
    # shared materials of the daytime world (day since 2026-12-11; the dusk values are in git)
    "stone_top": "#B9B4AA",
    "stone_face": "#9A958C",
    "stone_shadow": "#7D7870",
    "rock_top": "#8C8378",
    "rock_face": "#736B62",
    "rock_shadow": "#5C554E",
    "timber_light": "#6E4D33",
    "timber_dark": "#5A3F2A",
    "iron": "#2D3038",
    "obsidian": "#1E1A20",
    "obsidian_dark": "#141117",
    "gold": "#F5C842",
    "lava_outer": "#FF6A10",
    "lava": "#FF8C1A",
    "lava_core": "#FFD27A",
    "level1": "#CCD1DB",
    "level2": "#66B3FF",
    "level3": "#D980FF",
    "ring": "#FFFFFF",      # the level ring is white in Blender; the game tints it
    "ground": "#7FA05A",    # the board the models are seen on (meadow, day)
}


# ---------------------------------------------------------------- colours and materials

def hex_to_linear(h):
    """'#RRGGBB' (sRGB) to a linear RGBA tuple, which is what Blender's colour sockets take."""
    h = PALETTE.get(h, h).lstrip("#")
    out = []
    for i in (0, 2, 4):
        c = int(h[i:i + 2], 16) / 255.0
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return (out[0], out[1], out[2], 1.0)


def _material(name):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    return mat, mat.node_tree.nodes["Principled BSDF"]


def mat_flat(name, colour, roughness=0.8, metallic=0.0):
    """A flat colour. `colour` is a palette key or a hex string."""
    mat, bsdf = _material("M_" + name)
    rgba = hex_to_linear(colour)
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Emission Strength"].default_value = 0.0
    mat.diffuse_color = rgba
    return mat


def mat_glow(name, colour, strength=1.0):
    """An emissive colour: the magic and the fire carry their own light at dusk.
    Any mesh wearing one is named Glow* (or L3_Glow*) so the game can find it.

    Keep a glow in a tower's own colour at a strength of about 1: above that the colour clips
    toward yellow, cyan or white (the brazier's orange fire rendered yellow at 4, 2026-12-10),
    and the colour is what names the tower. Only hot cores and embers go brighter; in the game
    bloom can add the shine."""
    mat, bsdf = _material("M_Glow_" + name)
    rgba = hex_to_linear(colour)
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Emission Color"].default_value = rgba
    bsdf.inputs["Emission Strength"].default_value = strength
    bsdf.inputs["Roughness"].default_value = 0.6
    mat.diffuse_color = rgba
    return mat


def materials():
    """The shared materials of the set, the same in every tower.

    Gold is barely metallic: with nothing round it to reflect, a metallic gold rendered olive
    (the cannon's first renders, 2026-12-10)."""
    return {
        "iron": mat_flat("iron", "iron", roughness=0.55, metallic=0.3),
        "gold": mat_flat("gold", "gold", roughness=0.4, metallic=0.15),
        "timber_l": mat_flat("timber_light", "timber_light"),
        "timber_d": mat_flat("timber_dark", "timber_dark"),
        "stone_top": mat_flat("stone_top", "stone_top"),
        "stone_face": mat_flat("stone_face", "stone_face"),
        "stone_shadow": mat_flat("stone_shadow", "stone_shadow"),
        "rock_top": mat_flat("rock_top", "rock_top"),
        "rock_face": mat_flat("rock_face", "rock_face"),
        "rock_shadow": mat_flat("rock_shadow", "rock_shadow"),
        "obsidian": mat_flat("obsidian", "obsidian", roughness=0.35),
        "obsidian_dark": mat_flat("obsidian_dark", "obsidian_dark", roughness=0.35),
        "dark": mat_flat("dark", "#0E0F13", roughness=0.9),
    }


# ---------------------------------------------------------------- the scene

def clear_scene():
    """Empty the file so a tower script can be run again and again."""
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights,
                 bpy.data.curves, bpy.data.images):
        for block in list(coll):
            if block.users == 0:
                coll.remove(block)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0
    # the view layer keeps stale entries for the removed objects until it is updated (seen when
    # several pieces were built one after another in one run, Tools/blender/env/export.py)
    bpy.context.view_layer.update()


def _new_object(name, bm, mats):
    me = bpy.data.meshes.new(name)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = False
    for m in mats:
        me.materials.append(m)
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    return obj


# ---------------------------------------------------------------- shapes

def lathe(name, profile, mats, seg_mats=None, segments=12, start_deg=0.0, closed=False):
    """Turn a profile [(r, z), ...] round the Z axis.

    A point with r == 0 becomes a single pole vertex. seg_mats[i] is the material index of the
    band between profile[i] and profile[i + 1] (default 0). closed=True joins the last point to
    the first, for a ring with a cross-section."""
    bm = bmesh.new()
    rings = []
    for r, z in profile:
        if r < 1e-6:
            rings.append([bm.verts.new((0.0, 0.0, z))])
        else:
            ring = []
            for k in range(segments):
                a = math.radians(start_deg) + 2.0 * math.pi * k / segments
                ring.append(bm.verts.new((r * math.cos(a), r * math.sin(a), z)))
            rings.append(ring)
    pairs = list(range(len(rings) - 1))
    if closed:
        pairs.append(len(rings) - 1)
    for i in pairs:
        a, b = rings[i], rings[(i + 1) % len(rings)]
        mi = seg_mats[i] if seg_mats else 0
        for k in range(segments):
            k2 = (k + 1) % segments
            if len(a) == 1 and len(b) == 1:
                continue
            if len(a) == 1:
                f = bm.faces.new((a[0], b[k], b[k2]))
            elif len(b) == 1:
                f = bm.faces.new((a[k], a[k2], b[0]))
            else:
                f = bm.faces.new((a[k], a[k2], b[k2], b[k]))
            f.material_index = mi
    return _new_object(name, bm, mats)


def box(name, mat, size, centre):
    """An axis-aligned box: size (x, y, z), centre (x, y, z)."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(centre), verts=bm.verts)
    return _new_object(name, bm, [mat])


def prism_x(name, mat, profile_yz, x_centre, thickness):
    """A flat plate: the polygon profile_yz [(y, z), ...] extruded along X."""
    bm = bmesh.new()
    x0, x1 = x_centre - thickness / 2.0, x_centre + thickness / 2.0
    left = [bm.verts.new((x0, y, z)) for y, z in profile_yz]
    right = [bm.verts.new((x1, y, z)) for y, z in profile_yz]
    bm.faces.new(left)
    bm.faces.new(list(reversed(right)))
    n = len(profile_yz)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((left[i], left[j], right[j], right[i]))
    return _new_object(name, bm, [mat])


def cylinder_x(name, mats, radius, length, centre, segments=10, seg_mats=None):
    """A short cylinder whose axis runs along X (wheels, axles)."""
    h = length / 2.0
    obj = lathe(name, [(0.0, -h), (radius, -h), (radius, h), (0.0, h)], mats,
                seg_mats=seg_mats, segments=segments)
    obj.data.transform(Matrix.Rotation(math.radians(90), 4, "Y"))
    obj.data.transform(Matrix.Translation(Vector(centre)))
    return obj


def transform_mesh(obj, matrix):
    obj.data.transform(matrix)
    obj.data.update()


def place(obj, loc=(0.0, 0.0, 0.0), rot_deg=(0.0, 0.0, 0.0), scale=None):
    """Move a piece's mesh: scale, then turn (XYZ Euler, degrees), then move to `loc`."""
    from mathutils import Euler
    m = Matrix.Translation(Vector(loc)) @ Euler([math.radians(a) for a in rot_deg], "XYZ").to_matrix().to_4x4()
    if scale is not None:
        s = Matrix.Diagonal((scale[0], scale[1], scale[2], 1.0))
        m = m @ s
    transform_mesh(obj, m)
    return obj


def beam(name, mat, p0, p1, w, d=None):
    """A square-sectioned stick from p0 to p1 (w across, d deep): posts, braces, bow limbs."""
    p0, p1 = Vector(p0), Vector(p1)
    axis = p1 - p0
    obj = box(name, mat, (w, d if d is not None else w, axis.length), (0.0, 0.0, 0.0))
    up = "Y" if abs(axis.normalized().z) < 0.99 else "X"
    rot = axis.to_track_quat("Z", up).to_matrix().to_4x4()
    transform_mesh(obj, Matrix.Translation((p0 + p1) / 2.0) @ rot)
    return obj


def frustum(name, mats, r0, r1, z0, z1, sides=8, start_deg=0.0, seg_mats=None, top=True):
    """A tapered column (r0 at z0, r1 at z1) with closed ends; r1 = 0 makes a cone or pyramid."""
    prof = [(0.0, z0), (r0, z0), (r1, z1)]
    if top and r1 > 0.0:
        prof.append((0.0, z1))
    return lathe(name, prof, mats, seg_mats=seg_mats, segments=sides, start_deg=start_deg)


def crystal(name, mats, r, h_top, h_bottom=0.0, sides=6, start_deg=0.0, shoulder=0.6):
    """A crystal along +Z: a prism of radius r with a point of h_top above its shoulder, and a
    point of h_bottom below z = 0 (0 for a crystal standing on something)."""
    prof = [(0.0, -h_bottom)] if h_bottom > 0.0 else [(0.0, 0.0)]
    prof += [(r, 0.0), (r * 0.9, h_top * shoulder), (0.0, h_top)]
    return lathe(name, prof, mats, segments=sides, start_deg=start_deg)


def banner(name, cloth_mat, iron, x, y, z0, z1, width=0.36, drop=0.46, side=1):
    """The level-2 banner: an iron pole from z0 to z1, a crossbar, and a swallow-tailed cloth
    hanging across X (so the tilted camera sees its face). side = +1 or -1: which way it flies."""
    pole = lathe("Pole", [(0.0, z0), (0.03, z0), (0.03, z1), (0.0, z1)], [iron], segments=6)
    pole.data.transform(Matrix.Translation((x, y, 0.0)))
    bar = box("Crossbar", iron, (width + 0.04, 0.04, 0.04), (x + side * (width / 2.0 + 0.01), y, z1 - 0.06))
    top = z1 - 0.08
    cloth = prism_x("Cloth", cloth_mat, [(0.0, top), (width, top), (width, top - drop),
                                         (width / 2.0, top - drop + 0.10), (0.0, top - drop)], 0.0, 0.025)
    cloth.data.transform(Matrix.Translation((x + side * 0.02, y, 0.0))
                         @ Matrix.Rotation(math.radians(-90 * side), 4, "Z"))
    bevel(cloth, width=0.008)
    return join(name, [pole, bar, cloth])


def crown(name, gold, r, z, spikes=6, ring_h=0.09, spike_h=0.16, thick=0.06, closed=False, spike_r=0.045):
    """The level-3 gilded crown: a ring round the Z axis at height z with spikes pointing up."""
    parts = [lathe("CrownRing", [(r - thick, z), (r, z), (r, z + ring_h), (r - thick, z + ring_h)],
                   [gold], segments=12, closed=closed)]
    for k in range(spikes):
        a = 2.0 * math.pi * (k + 0.5) / spikes
        sp = frustum("Spike", [gold], spike_r, 0.0, 0.0, spike_h, sides=4)
        sp.data.transform(Matrix.Translation(((r - thick / 2.0) * math.cos(a), (r - thick / 2.0) * math.sin(a),
                                              z + ring_h - 0.01)))
        parts.append(sp)
    return join(name, parts)


def bevel(obj, width=0.02, segments=1, angle_deg=35.0):
    """The miniature's soft edge, applied at once so pieces can be joined afterwards.
    The angle limit keeps a 12-sided barrel's sides sharp and bevels only real corners."""
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(angle_deg)
    mod.harden_normals = False
    apply_modifiers(obj)
    return obj


def apply_modifiers(obj):
    dg = bpy.context.evaluated_depsgraph_get()
    new_me = bpy.data.meshes.new_from_object(obj.evaluated_get(dg))
    old = obj.data
    obj.modifiers.clear()
    obj.data = new_me
    for p in new_me.polygons:
        p.use_smooth = False
    if old.users == 0:
        bpy.data.meshes.remove(old)


def join(name, objs):
    """Join meshes into one object called `name` (the first object's pivot is kept)."""
    target = objs[0]
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = target
    with bpy.context.temp_override(active_object=target, object=target,
                                   selected_objects=objs, selected_editable_objects=objs):
        bpy.ops.object.join()
    target.name = name
    target.data.name = name
    return target


def set_origin(obj, point):
    """Move the object's pivot to `point` without moving its geometry (object has no rotation)."""
    p = Vector(point)
    offset = p - obj.location
    obj.data.transform(Matrix.Translation(-offset))
    obj.location = p


def attach(child, parent):
    """Parent `child` to `parent` with the child's pivot on the parent's: local transform zero."""
    # matrix_world is stale right after set_origin moved the parent; refresh it first
    # (without this the cannon's fuse ended up a turret's height above the barrel)
    bpy.context.view_layer.update()
    set_origin(child, parent.matrix_world.translation)
    child.parent = parent
    child.matrix_parent_inverse = Matrix.Identity(4)
    child.location = (0.0, 0.0, 0.0)
    return child


# ---------------------------------------------------------------- the shared pieces

def plinth():
    """The stone plinth every tower stands on: an octagon with a chamfered top edge, its flats
    facing the four directions. Origin at the centre of its underside."""
    m_top = mat_flat("stone_top", "stone_top")
    m_face = mat_flat("stone_face", "stone_face")
    obj = lathe("Plinth", [
        (0.0, 0.0),
        (PLINTH_R, 0.0),
        (PLINTH_R, PLINTH_H - 0.07),
        (PLINTH_TOP_R, PLINTH_H),
        (0.0, PLINTH_H),
    ], [m_top, m_face], seg_mats=[1, 1, 1, 0], segments=8, start_deg=22.5)
    return bevel(obj, width=0.015, angle_deg=30.0)


def level_ring():
    """The thin ring round the plinth's top edge that shows the level (the game tints it)."""
    m = mat_flat("ring", "ring", roughness=0.5)
    r0, r1 = PLINTH_TOP_R - 0.03, PLINTH_TOP_R + 0.045
    z0, z1 = PLINTH_H - 0.035, PLINTH_H + 0.025
    return lathe("LevelRing", [(r0, z0), (r1, z0), (r1, z1), (r0, z1)], [m],
                 segments=8, start_deg=22.5, closed=True)


def triangle_count(objs):
    dg = bpy.context.evaluated_depsgraph_get()
    total = 0
    for o in objs:
        if o.type != "MESH":
            continue
        me = o.evaluated_get(dg).to_mesh()
        me.calc_loop_triangles()
        total += len(me.loop_triangles)
        o.evaluated_get(dg).to_mesh_clear()
    return total


def tower_root(tower_id):
    """The empty every tower hangs from in Blender (for moving and copying it in the renders).
    It is not exported: Unity would fold a file's single root into the model's own root object
    and lose its name (Base was lost that way before this empty existed), so the FBX holds Base,
    LevelRing and Turret side by side and Unity gives them a root of its own, Tower_<id>."""
    root = bpy.data.objects.new("Tower_" + tower_id, None)
    root.empty_display_size = 0.5
    bpy.context.scene.collection.objects.link(root)
    return root


def hierarchy(root):
    out = [root]
    for c in root.children:
        out.extend(hierarchy(c))
    return out


def finish(tower_id, root, height, turret_yaw_deg=-130.0):
    """The end of every tower script: count, export, render, report."""
    objs = hierarchy(root)
    tris = triangle_count(objs)
    fbx = export_fbx(tower_id, root)
    renders = render_checks(tower_id, root, turret_yaw_deg=turret_yaw_deg, height=height)
    return {
        "triangles": tris,
        "objects": {o.name: (o.parent.name if o.parent else None) for o in objs},
        "turret_origin": [round(c, 3) for c in next(o for o in objs if o.name == "Turret").matrix_world.translation],
        "fbx": fbx,
        "renders": renders,
    }


def empty(name, loc, parent=None):
    """An empty, for a Turret that is a pivot only (the pylon's, or a glow that hangs from it)."""
    obj = bpy.data.objects.new(name, None)
    obj.empty_display_size = 0.2
    bpy.context.scene.collection.objects.link(obj)
    obj.location = Vector(loc)
    if parent is not None:
        bpy.context.view_layer.update()
        obj.parent = parent
        obj.matrix_parent_inverse = Matrix.Identity(4)
        obj.location = Vector(loc) - parent.matrix_world.translation
    return obj


# ---------------------------------------------------------------- export

def export_fbx(tower_id, root, path=None):
    """One FBX per tower: Base and everything under it, with the axes Unity expects. `path` is
    for a model that is not a tower (the board's pieces, Tools/blender/env)."""
    path = path or "%s/Tower_%s.fbx" % (EXPORT_DIR, tower_id)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    # The root empty stays out of the file: Base, LevelRing and Turret go in as top-level nodes
    # and Unity makes the model's root itself, unrotated. Exported, the empty was folded into
    # the model's root and kept the axis conversion as a 90-degree turn, which tipped Turret over.
    objs = hierarchy(root)[1:]
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    for o in objs:
        o.hide_set(False)
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    # A tower is modelled facing -Y (Blender's front view). Unity maps Blender's +Y to its +Z
    # whatever forward axis the exporter is given (it reads the file's axis system and undoes
    # the choice), so the tower is turned half round for the export and turned back after.
    # The turn goes into the mesh data and the pivots' positions, not into a node rotation:
    # turning the root empty instead came out right for the cannon and backwards for the
    # ballista, archer and flak (2026-12-10), so the only node rotation the file carries is
    # the exporter's own axis conversion, which the import script folds away.
    _half_turn(objs)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"MESH", "EMPTY"},
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        # Not Blender's own "bake space transform": it put every child of Turret in the wrong
        # place (rotated and offset by the turret's height). The exporter's node rotations are
        # folded into the meshes on import instead (Assets/Scripts/Editor/TowerModelImport.cs).
        bake_space_transform=False,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        bake_anim=False,
    )
    _half_turn(objs)   # and back
    for o in objs:
        o.select_set(False)
    return path


def _half_turn(objs):
    """Turn a whole tower half round the vertical axis: every mesh about its own pivot and every
    pivot's position about its parent's. The objects have no rotation of their own, so this is
    the same as turning the whole tower. Doing it twice undoes it."""
    half = Matrix.Rotation(math.pi, 4, "Z")
    for o in objs:
        if o.type == "MESH":
            o.data.transform(half)
            o.data.update()
        o.location = half @ o.location
    bpy.context.view_layer.update()


# ---------------------------------------------------------------- render checks

def _world():
    """Day: the camera sees the ground colour, the models get a soft sky-blue ambient light."""
    world = bpy.data.worlds.get("Day") or bpy.data.worlds.new("Day")
    world.use_nodes = True
    nt = world.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputWorld")
    path = nt.nodes.new("ShaderNodeLightPath")
    mix = nt.nodes.new("ShaderNodeMixShader")
    amb = nt.nodes.new("ShaderNodeBackground")
    amb.inputs["Color"].default_value = hex_to_linear("#A9C8E8")
    amb.inputs["Strength"].default_value = 0.6
    bg = nt.nodes.new("ShaderNodeBackground")
    bg.inputs["Color"].default_value = hex_to_linear("ground")
    bg.inputs["Strength"].default_value = 1.0
    nt.links.new(path.outputs["Is Camera Ray"], mix.inputs[0])
    nt.links.new(amb.outputs[0], mix.inputs[1])
    nt.links.new(bg.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs["Surface"])
    bpy.context.scene.world = world


def _lights():
    key = bpy.data.lights.new("Key", "SUN")
    key.energy = 3.6
    key.color = hex_to_linear("#FFF1D6")[:3]
    key.angle = math.radians(8)
    ko = bpy.data.objects.new("RC_Key", key)
    # from the upper left as the camera sees it: the camera looks toward -Y, so its left is +X.
    # The light comes from the camera's side: from the far side (as first tried) it left every
    # face the camera sees in shadow.
    ko.rotation_euler = (math.radians(45), 0.0, math.radians(135))
    fill = bpy.data.lights.new("Fill", "SUN")
    fill.energy = 0.6
    fill.color = hex_to_linear("#C9D8F0")[:3]
    fo = bpy.data.objects.new("RC_Fill", fill)
    fo.rotation_euler = (math.radians(60), 0.0, math.radians(-45))
    for o in (ko, fo):
        bpy.context.scene.collection.objects.link(o)
    return [ko, fo]


def _camera(target, ortho_scale, tilt_deg=52.0):
    """TiltCamera: orthographic, tilt_deg down from the horizon, looking north (-Y here)."""
    cam = bpy.data.cameras.new("RC_Cam")
    cam.type = "ORTHO"
    cam.ortho_scale = ortho_scale
    cam.clip_start = 0.1
    cam.clip_end = 200.0
    co = bpy.data.objects.new("RC_Cam", cam)
    bpy.context.scene.collection.objects.link(co)
    a = math.radians(90.0 - tilt_deg)
    co.rotation_euler = (a, 0.0, math.radians(180.0))
    view_dir = Vector((0.0, -math.sin(a), -math.cos(a)))
    co.location = Vector(target) - view_dir * 40.0
    bpy.context.scene.camera = co
    return co


def _render(path, res_x, res_y):
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x = res_x
    sc.render.resolution_y = res_y
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = False
    sc.render.image_settings.file_format = "PNG"
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.look = "None"
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path


def _set_levels(objs, level):
    for o in objs:
        if o.name.startswith("L2_"):
            o.hide_render = level < 2
        elif o.name.startswith("L3_"):
            o.hide_render = level < 3


def _copy_tree(root, dx):
    """A linked copy of a tower (shares the meshes), moved dx along X."""
    mapping = {}
    for o in hierarchy(root):
        c = o.copy()
        bpy.context.scene.collection.objects.link(c)
        mapping[o] = c
    for o, c in mapping.items():
        if o.parent in mapping:
            c.parent = mapping[o.parent]
    mapping[root].location.x += dx
    return mapping


def render_lineup(tower_ids, path_name="set_lineup", yaw=None):
    """All the towers side by side on wall tiles, one tile apart, at about game size: does the
    set read as one set, and can each tower still be told apart? Each tower's build() runs in
    the same scene (its clear_scene is skipped)."""
    clear_scene()
    yaw = yaw or {}
    n = len(tower_ids)
    for i, tid in enumerate(tower_ids):
        ns = {"__name__": "lineup"}
        exec(open("%s/Tools/blender/towers/%s.py" % (ROOT, tid)).read(), ns)
        ns["common"].clear_scene = lambda: None
        root = ns["build"]()
        bpy.context.view_layer.update()
        x = (n - 1 - 2 * i) * TILE / 2.0      # left to right in the picture (+X is its left)
        root.location = (x, 0.0, 0.4)
        for o in root.children:
            if o.name.startswith("Turret"):
                o.rotation_euler.z = math.radians(yaw.get(tid, -130.0))
    _world()
    _lights()
    m_wall = mat_flat("rc_wall", "rock_face")
    m_tile = mat_flat("rc_tile", "ground")
    for i in range(n):
        x = (n - 1 - 2 * i) * TILE / 2.0
        box("RC_Wall", m_wall, (TILE * 0.96, TILE * 0.96, 0.4), (x, 0, 0.2 - 0.001))
        for iy in (-1, 1):
            box("RC_Tile", m_tile, (TILE * 0.96, TILE * 0.96, 0.02), (x, iy * TILE, -0.01))
    for o in bpy.data.objects:
        if o.name.startswith(("L2_", "L3_")):
            o.hide_render = True
    _camera((0.0, 0.0, 1.2), n * TILE + 1.0)
    return _render("%s/%s.png" % (RENDER_DIR, path_name), 100 * n + 50, 420)


def render_checks(tower_id, root, turret_yaw_deg=-35.0, height=2.0):
    """The two check renders (game view and close-up), plus the three levels side by side when
    level pieces exist. Helpers are named RC_* and removed afterwards; the model is left as
    it was."""
    os.makedirs(RENDER_DIR, exist_ok=True)
    _world()
    helpers = _lights()
    objs = hierarchy(root)
    turret = next((o for o in objs if o.name == "Turret"), None)
    old_yaw = turret.rotation_euler.z if turret else 0.0
    if turret:
        turret.rotation_euler.z = math.radians(turret_yaw_deg)
    paths = []

    # 1. game view: a 5 x 5-tile patch, about 96 px a tile, the tower on a wall tile
    wall_h = 0.4
    m_wall = mat_flat("rc_wall", "rock_face")
    m_tile = mat_flat("rc_tile", "ground")
    wall = box("RC_Wall", m_wall, (TILE * 0.96, TILE * 0.96, wall_h), (0, 0, wall_h / 2 - 0.001))
    helpers.append(wall)
    for ix in range(-2, 3):
        for iy in range(-2, 3):
            if ix == 0 and iy == 0:
                continue
            t = box("RC_Tile", m_tile, (TILE * 0.96, TILE * 0.96, 0.02), (ix * TILE, iy * TILE, -0.01))
            helpers.append(t)
    root.location.z = wall_h
    _set_levels(objs, 1)
    cam = _camera((0, 0, wall_h + 0.6), 5 * TILE)
    helpers.append(cam)
    paths.append(_render("%s/%s_game.png" % (RENDER_DIR, tower_id), 480, 400))

    # 2. close-up, the tower filling the frame
    for h in helpers[2:]:
        h.hide_render = True
    root.location.z = 0.0
    cam.data.ortho_scale = max(2.6, height * 1.25)
    cam.location = Vector((0, 0, height * 0.45)) - Vector((0.0, -math.sin(math.radians(38)), -math.cos(math.radians(38)))) * 40.0
    paths.append(_render("%s/%s_close.png" % (RENDER_DIR, tower_id), 1024, 1024))

    # 3. the three levels side by side
    if any(o.name.startswith(("L2_", "L3_")) for o in objs):
        copies = []
        # the camera looks toward -Y, so +X is the left of the picture: level 1 goes there
        for level, dx in ((1, 2.4), (2, 0.0), (3, -2.4)):
            m = _copy_tree(root, dx)
            _set_levels(list(m.values()), level)
            copies.extend(m.values())
        for o in objs:
            o.hide_render = True
        cam.data.ortho_scale = 7.6
        paths.append(_render("%s/%s_levels.png" % (RENDER_DIR, tower_id), 1536, 768))
        for c in copies:
            bpy.data.objects.remove(c, do_unlink=True)
        for o in objs:
            o.hide_render = False

    # put the model back as it was
    _set_levels(objs, 3)
    for o in objs:
        o.hide_render = False
    if turret:
        turret.rotation_euler.z = old_yaw
    for h in helpers:
        bpy.data.objects.remove(h, do_unlink=True)
    return paths
