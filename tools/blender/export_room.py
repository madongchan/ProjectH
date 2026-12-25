"""Exports the room of make_room.py as one FBX per piece, plus the 32x3 palette picture, into the Unity project.

blender.exe -b --python tools/blender/export_room.py
Read by PixelLit.shader: vertex colour R never dark, G never bright, B plank seam (1) or always dark (.5), A glow;
UV2 = (outline order, the light this colour of this piece usually gets: steps are judged against it, as in make_room).
"""
import bpy, os, sys
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.dont_write_bytecode = True
import make_room as mr

# outline order, make_room's rank * 100 + index: the higher of two touching pieces gets the line
RANK = {"floor": 2, "walls": 1, "wall_trim": 2, "window": 3, "picture": 3, "rug": 3}
PIECES = ("floor", "walls", "wall_trim", "window", "bed", "lamp", "plant", "tv_table", "picture", "rug",
          "coins", "mailbox", "seed_bowl")
ORDER = {n: i + 1 for i, n in enumerate(sorted(PIECES, key=lambda n: (RANK.get(n, 5), PIECES.index(n))))}
OUT = os.path.normpath(os.path.join(HERE, "..", "..", "game", "Assets", "Art", "Room"))
SLAB_TOP = 0.0


def uv_of(name):
    return ((mr.NAMES.index(name) + .5) / 32, .5)


def write_palette():
    base = mr.RGB
    dark = base * np.array((.87, .80, .79), np.float32)
    bright = base + (1 - base) * .22
    mr.save_png(os.path.join(OUT, "palette.png"), np.stack([dark, base, bright]))


def walls():
    p = mr.walls()
    half = len(p.c) // 2
    p.c[half:] = ["cream_lo"] * (len(p.c) - half)          # the picture wall is one step darker
    return p


def floor():
    """make_room's floor with flat planks: the seams are drawn by the shader, one pixel wide."""
    mr.floor()                                             # fills PLANKS
    p = mr.Piece("floor")
    mr.box(p, "wood_lo", -.22, -.22, -.5, 6.04, 6.04, -.13, r=.07)
    for y0, y1, _ in mr.PLANKS:
        mr.box(p, "wood_hi", 0, y0, -.14, 6.04, y1 + .022, SLAB_TOP, r=0)
    return p


def face_light(n):
    """PixelLit.shader's light on an unshadowed face, in Blender axes."""
    key, fill = Vector((.82, .42, .95)).normalized(), Vector((.45, .9, .5)).normalized()
    return 1.75 * max(0, n.dot(key)) + .5 * max(0, n.dot(fill)) + .35


def usual_light(o, me, colors_of):
    """per colour: the median light over what the camera sees of it."""
    seen = {}
    for poly, color in zip(me.polygons, colors_of):
        w = poly.area * max(0, poly.normal.dot(mr.VIEW))
        if w and o.ray_cast(poly.center + poly.normal * .002, mr.VIEW)[0]:
            w = 0                                          # hidden behind another part of the piece
        seen.setdefault(color, []).append((face_light(poly.normal), w))
    out = {}
    for color, faces in seen.items():
        faces.sort()
        half, run = sum(w for _, w in faces) / 2, 0
        for light, w in faces:
            run += w
            out[color] = light
            if run >= half:
                break
    return out


def paint_flags(o, piece):
    me = o.data
    glow = [d.value for d in me.attributes["glow"].data]
    seams = me.uv_layers.new(name="Seam")
    colors = me.color_attributes.new("flags", "FLOAT_COLOR", "CORNER")
    uv = me.uv_layers["UVMap"]
    lo = uv_of("wood_lo")
    extra = me.uv_layers.new(name="Outline")
    colors_of = [int(uv.data[p.loop_start].uv.x * 32) for p in me.polygons]
    usual = usual_light(o, me, colors_of)
    for poly in me.polygons:
        n = poly.normal
        never_dark = piece == "walls"
        never_bright = piece in ("walls", "floor", "window", "rug")
        blue, seam = 0.0, (0.0, 0.0)
        if piece == "floor":
            top = n.z > .9 and poly.center.z > -.01
            if top:
                y = poly.center.y + o.location.y
                y0, y1, cut = min(mr.PLANKS, key=lambda row: abs((row[0] + row[1]) / 2 - y))
                blue, seam = 1.0, (y1 + .011, cut)
            elif n.x > .7:
                blue = .5                                  # front edge on screen left: one dark band
            else:
                never_dark = True
        if piece == "wall_trim" and n.z > .2:
            never_dark = never_bright = True               # where the two top boards meet stays one tone
        for li in poly.loop_indices:
            if piece == "floor" and not blue == 1.0:
                uv.data[li].uv = lo
            colors.data[li].color = (float(never_dark), float(never_bright), blue, glow[poly.index])
            seams.data[li].uv = seam
            extra.data[li].uv = (ORDER[piece], usual[colors_of[poly.index]])


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    os.makedirs(OUT, exist_ok=True)
    mr.uv_of = uv_of
    write_palette()
    mat = bpy.data.materials.new("palette")                # no texture node: an image would put its path in the FBX
    makers = (floor, walls, mr.wall_trim, mr.window, mr.bed, mr.lamp, mr.plant, mr.tv_table, mr.picture, mr.rug,
              mr.coins, mr.mailbox, mr.bowl)
    objs = []
    for make in makers:
        o = make().build(mat)
        paint_flags(o, o.name)
        objs.append(o)

    failed = []
    dg = bpy.context.evaluated_depsgraph_get()
    total = 0
    for o in objs:
        me = o.evaluated_get(dg).data
        me.calc_loop_triangles()
        tris = len(me.loop_triangles)
        total += tris
        ok = tris <= mr.MAX_PIECE and len(o.material_slots) == 1 and abs(o.location.z) < 1e-6
        print("%s %s %d" % ("OK" if ok else "FAIL", o.name, tris))
        if not ok:
            failed.append(o.name)
    print("TOTAL %d" % total)
    if failed or total > mr.MAX_SCENE:
        print("FAILED %s" % " ".join(failed))
        sys.exit(1)

    private = [s.encode() for s in (os.environ.get("USERNAME", ""), HERE, HERE.replace("\\", "/"), ".blend") if s]
    for o in objs:
        for other in objs:
            other.select_set(other == o)
        path = os.path.join(OUT, o.name + ".fbx")
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, axis_forward="-Z",
                                 axis_up="Y", apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type="OFF", colors_type="LINEAR",
                                 add_leaf_bones=False, bake_anim=False, path_mode="STRIP", embed_textures=False)
        with open(path, "rb") as f:
            data = f.read().lower()
        if any(s.lower() in data for s in private):
            print("FAIL %s private path in file" % o.name)
            sys.exit(1)


main()
