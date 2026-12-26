"""Exports the room of make_room.py as one FBX per piece, plus the 32x5 palette picture, into the Unity project.

blender.exe -b --python tools/blender/export_room.py
Read by PixelLit.shader: vertex colour R never dark, G never bright, B plank seam (1) or slab side (.5), A glow;
UV2 = (outline rank, the light this colour of this piece usually gets over all four turns: steps are judged against it).
"""
import bpy, os, sys
import numpy as np
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.dont_write_bytecode = True
import make_room as mr

# outline rank: of two touching pieces the higher rank gets the line, equal ranks are told apart at run time
RANK = {"walls": 1, "floor": 2, "wall_trim": 3, "window": 4, "picture": 4, "rug": 4}
FURNITURE_RANK = 5
OUT = os.path.normpath(os.path.join(HERE, "..", "..", "game", "Assets", "Models", "Room"))
SLAB_TOP = 0.0


def uv_of(name):
    return ((mr.NAMES.index(name) + .5) / 32, .5)


def write_palette():
    base = mr.RGB
    dark = base * np.array((.87, .80, .79), np.float32)
    bright = base + (1 - base) * .22
    # two hard steps of lamp light: warmer and a little brighter
    warm = np.array((1.0, .84, .50), np.float32)
    lamp = [base + (warm - base) * k for k in (.2, .4)]
    mr.save_png(os.path.join(OUT, "palette.png"), np.stack([dark, base, bright] + lamp))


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
    return 1.75 * max(0, n.dot(key)) + .5 * max(0, n.dot(fill)) + .6


def usual_light(o, me, colors_of):
    """per colour: the mean light over what the camera sees of it in all four turns of the piece,
    so that the answer does not depend on how the piece is turned."""
    total = {}
    for turn in range(4):
        rot = Matrix.Rotation(turn * np.pi / 2, 3, "Z")
        view = rot.inverted() @ mr.VIEW                    # the camera, as the unturned piece sees it
        for poly, color in zip(me.polygons, colors_of):
            w = poly.area * max(0, poly.normal.dot(view))
            if not w or o.ray_cast(poly.center + poly.normal * .002, view)[0]:
                continue                                   # turned away or hidden behind the piece itself
            light, weight = total.get(color, (0.0, 0.0))
            total[color] = (light + w * face_light(rot @ poly.normal), weight + w)
    return {c: light / weight for c, (light, weight) in total.items()}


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
                # seams in the floor's own space, so that they turn with it
                blue = 1.0
                seam = (y1 + .011 - o.location.y if y1 < 5.9 else 99.0, cut - o.location.x)
            else:
                blue = .5                                  # slab side: the shader darkens the one on screen left
        if piece == "wall_trim" and n.z > .2:
            never_dark = never_bright = True               # where the two top boards meet stays one tone
        for li in poly.loop_indices:
            if piece == "floor" and not blue == 1.0:
                uv.data[li].uv = lo
            colors.data[li].color = (float(never_dark), float(never_bright), blue, glow[poly.index])
            seams.data[li].uv = seam
            extra.data[li].uv = (RANK.get(piece, FURNITURE_RANK), usual.get(colors_of[poly.index], 1.5))


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    os.makedirs(OUT, exist_ok=True)
    mr.uv_of = uv_of
    write_palette()
    mat = bpy.data.materials.new("palette")                # no texture node: an image would put its path in the FBX
    makers = (floor, walls, mr.wall_trim, mr.window, mr.bed, mr.lamp, mr.plant, mr.tv_table, mr.picture, mr.rug,
              mr.coins, mr.mailbox, mr.bowl, mr.chair)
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
