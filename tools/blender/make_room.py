"""Builds the hamster's room from code and renders it (test of a 2D pixel hamster in a 3D room).

blender.exe -b --python tools/blender/make_room.py -- [day|all]
Writes palette.png next to this file and the renders into .superpowers/room3d/.
"""
import bpy, bmesh, math, os, sys, time, random
import numpy as np
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "..", ".superpowers", "room3d"))
TMP = os.path.join(OUT, "_passes")
PPU = 60                      # screen pixels per unit at 540x720: one hamster pixel = one screen pixel
W, H = 540, 720
ELEV = math.radians(35.5)
WALL_H = 4.2
MAX_PIECE, MAX_SCENE = 1500, 50000
BOX_AT = (3.4, 3.4)
PLANKS = []                   # (y0, y1, cut) of every plank row, for the pixel seam lines

# ---------------------------------------------------------------- palette (32 shared colours)
PAL = {
    "cream": "fbe9cc", "cream_hi": "fff6e4", "cream_lo": "f1d8b4", "peach": "f4c6a4",
    "wood_hi": "eeb878", "wood": "dc9c5e", "wood_mid": "c9854c", "wood_lo": "a9683c",
    "wood_dk": "7d4a2e", "coral": "ee8270", "coral_hi": "f8a08a", "coral_lo": "cf6459",
    "mint": "a9dcc6", "mint_hi": "cbeeda", "mint_lo": "82bfa9", "leaf_hi": "93c255",
    "leaf": "639f45", "leaf_lo": "3f7a3d", "terra": "cf7650", "terra_lo": "a9573c",
    "gold": "f7b733", "gold_hi": "ffd86a", "gold_lo": "d98a24", "outline": "4a2b28",
    "grey_hi": "d9d2cc", "grey": "9c928f", "grey_dk": "4d4749", "black": "2b262b",
    "sky": "cfeaf2", "red": "d9483f", "pink": "f4a9ae", "night": "2c3359",
}
NAMES = list(PAL)
RGB = np.array([[int(h[i:i + 2], 16) for i in (0, 2, 4)] for h in PAL.values()], np.float32) / 255


def save_png(path, arr):
    """arr: top-down float RGB(A) in 0..1, written byte-exact."""
    h, w = arr.shape[:2]
    if arr.shape[2] == 3:
        arr = np.dstack([arr, np.ones((h, w))])
    im = bpy.data.images.new("out", w, h, alpha=True)
    im.pixels.foreach_set(np.ascontiguousarray(arr[::-1], np.float32).ravel())
    im.filepath_raw, im.file_format = path, "PNG"
    im.save()
    bpy.data.images.remove(im)


def load_png(path):
    im = bpy.data.images.load(path, check_existing=False)
    im.colorspace_settings.name = "Non-Color"
    w, h = im.size
    a = np.empty(w * h * 4, np.float32)
    im.pixels.foreach_get(a)
    bpy.data.images.remove(im)
    return a.reshape(h, w, 4)[::-1].copy()


def write_palette():
    a = np.zeros((64, 128, 3), np.float32)
    for i, c in enumerate(RGB):
        a[(i // 8) * 16:(i // 8) * 16 + 16, (i % 8) * 16:(i % 8) * 16 + 16] = c
    save_png(os.path.join(HERE, "palette.png"), a)


def uv_of(name):
    i = NAMES.index(name)
    return ((i % 8 + .5) / 8, 1 - (i // 8 + .5) / 4)


# ---------------------------------------------------------------- geometry helpers
class Piece:
    def __init__(self, name):
        self.name, self.v, self.f, self.c, self.g = name, [], [], [], []

    def add(self, bm, color, glow=0.0, M=None):
        base = len(self.v)
        bm.verts.index_update()
        for v in bm.verts:
            self.v.append(M @ v.co if M else v.co.copy())
        for f in bm.faces:
            self.f.append([base + v.index for v in f.verts])
            self.c.append(color)
            self.g.append(glow)
        bm.free()

    def build(self, mat):
        xs, ys = [p.x for p in self.v], [p.y for p in self.v]
        pivot = Vector(((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, 0))
        me = bpy.data.meshes.new(self.name)
        me.from_pydata([p - pivot for p in self.v], [], self.f)
        uv = me.uv_layers.new(name="UVMap")
        glow = me.attributes.new("glow", "FLOAT", "FACE")
        for p in me.polygons:
            p.use_smooth = True
            glow.data[p.index].value = self.g[p.index]
            for li in p.loop_indices:
                uv.data[li].uv = uv_of(self.c[p.index])
        me.set_sharp_from_angle(angle=math.radians(50))
        me.materials.append(mat)
        o = bpy.data.objects.new(self.name, me)
        o.location = pivot
        bpy.context.scene.collection.objects.link(o)
        m = o.modifiers.new("wn", "WEIGHTED_NORMAL")
        m.keep_sharp = True
        return o


def box(p, color, x0, y0, z0, x1, y1, z1, r=.05, seg=2, glow=0.0, M=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=(x1 - x0, y1 - y0, z1 - z0), verts=bm.verts)
    bmesh.ops.translate(bm, vec=((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), verts=bm.verts)
    if r:
        r = min(r, .45 * min(x1 - x0, y1 - y0, z1 - z0))
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=r, segments=seg, profile=.5, affect="EDGES")
    p.add(bm, color, glow, M)


def lathe(p, color, cx, cy, profile, n=20, glow=0.0, M=None):
    """profile: list of (radius, z) from bottom to top; radius 0 closes an end."""
    bm = bmesh.new()
    rings = []
    for r, z in profile:
        if r <= 0:
            rings.append([bm.verts.new((cx, cy, z))])
        else:
            rings.append([bm.verts.new((cx + r * math.cos(2 * math.pi * i / n),
                                        cy + r * math.sin(2 * math.pi * i / n), z)) for i in range(n)])
    for a, b in zip(rings, rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            if len(a) == 1:
                bm.faces.new((a[0], b[j], b[i]))
            elif len(b) == 1:
                bm.faces.new((a[i], a[j], b[0]))
            else:
                bm.faces.new((a[i], a[j], b[j], b[i]))
    p.add(bm, color, glow, M)


def pillow_shape(p, color, cx, cy, cz, sx, sy, sz, nu=16, nv=8, e=.55, M=None):
    """superellipsoid: a soft rounded cushion."""
    f = lambda a, k: math.copysign(abs(a) ** k, a)
    prof = []
    bm = bmesh.new()
    rings = []
    for j in range(nv + 1):
        v = -math.pi / 2 + math.pi * j / nv
        if j in (0, nv):
            rings.append([bm.verts.new((cx, cy, cz + sz * (1 if j else -1)))])
            continue
        rings.append([bm.verts.new((cx + sx * f(math.cos(v), .8) * f(math.cos(2 * math.pi * i / nu), e),
                                    cy + sy * f(math.cos(v), .8) * f(math.sin(2 * math.pi * i / nu), e),
                                    cz + sz * f(math.sin(v), .9))) for i in range(nu)])
    for a, b in zip(rings, rings[1:]):
        for i in range(nu):
            j = (i + 1) % nu
            if len(a) == 1:
                bm.faces.new((a[0], b[j], b[i]))
            elif len(b) == 1:
                bm.faces.new((a[i], a[j], b[0]))
            else:
                bm.faces.new((a[i], a[j], b[j], b[i]))
    p.add(bm, color, 0, M)


def leaf(p, color, base, direction, length, width, droop=.3):
    bm = bmesh.new()
    d = Vector(direction).normalized()
    side = d.cross(Vector((0, 0, 1))).normalized()
    normal = side.cross(d).normalized()
    ts, ws = [0, .18, .42, .68, .88, 1], [0, .75, 1, .8, .42, 0]
    rows = []
    for t, w in zip(ts, ws):
        mid = Vector(base) + d * length * t - Vector((0, 0, droop * length * t * t))
        if w == 0:
            rows.append([bm.verts.new(mid)])
        else:
            off, lift = side * width * w / 2, normal * width * w * .16
            rows.append([bm.verts.new(mid - off + lift), bm.verts.new(mid), bm.verts.new(mid + off + lift)])
    for a, b in zip(rows, rows[1:]):
        if len(a) == 1:
            bm.faces.new((a[0], b[1], b[0])); bm.faces.new((a[0], b[2], b[1]))
        elif len(b) == 1:
            bm.faces.new((a[0], a[1], b[0])); bm.faces.new((a[1], a[2], b[0]))
        else:
            bm.faces.new((a[0], a[1], b[1], b[0])); bm.faces.new((a[1], a[2], b[2], b[1]))
    p.add(bm, color)


# ---------------------------------------------------------------- pieces (one function each)
def floor():
    p = Piece("floor")
    box(p, "wood_lo", -.22, -.22, -.5, 6.04, 6.04, -.13, r=.07)
    rnd = random.Random(4)
    n = 8
    wdt = 6.04 / n
    glows = [0, .045, .015, .06, 0, .035, .055, .02]        # same wood, slightly lighter or darker planks
    for i in range(n):
        cut = rnd.uniform(1.4, 4.6)
        y0, y1 = i * wdt, (i + 1) * wdt - .022
        PLANKS.append((y0, y1, cut))
        box(p, "wood_hi", 0, y0, -.14, cut - .006, y1, 0, r=.018, seg=1, glow=glows[i])
        box(p, "wood_hi", cut + .006, y0, -.14, 6.04, y1, 0, r=.018, seg=1, glow=glows[(i + 3) % n])
    return p


def walls():
    p = Piece("walls")
    box(p, "cream", -.24, -.24, -.2, 0, 6.04, WALL_H, r=.05, glow=.03)   # window wall (screen right)
    box(p, "cream", 0, -.24, -.2, 6.04, 0, WALL_H, r=.05, glow=.03)      # picture wall (screen left)
    return p


def wall_trim():
    p = Piece("wall_trim")
    box(p, "cream_hi", -.27, -.27, WALL_H, .02, 6.07, WALL_H + .1, r=.04)
    box(p, "cream_hi", 0, -.27, WALL_H, 6.07, .02, WALL_H + .1, r=.04)
    box(p, "wood_hi", 0, 0, 0, .06, 6.0, .2, r=.025, seg=1)           # skirting boards
    box(p, "wood_hi", .06, 0, 0, 6.0, .06, .2, r=.025, seg=1)
    return p


def _dome(p, color, cy, cz, ry, rz, x, ymin, ymax, full=False):
    """flat half (or whole) ellipse just in front of the window pane."""
    bm = bmesh.new()
    n, top = 14, (2 * math.pi if full else math.pi)
    vs = [bm.verts.new((x, min(ymax, max(ymin, cy + ry * math.cos(top * i / n))), cz + rz * math.sin(top * i / n)))
          for i in range(n if full else n + 1)]
    bm.faces.new(vs)
    p.add(bm, color, .2)


def window(night=False, bare=False):
    p = Piece("window")
    y0, y1, z0, z1 = 2.05, 4.15, 1.75, 3.55
    pane, g = ("night", 0.0) if night else ("sky", .28)
    box(p, pane, .0, y0, z0, .03, y1, z1, r=0, glow=g)
    if night:
        lathe(p, "cream_hi", 0, 0, [(0, 0), (.17, 0), (.17, .02), (0, .02)], n=14, glow=.9,
              M=Matrix.Translation((.035, 2.55, 3.12)) @ Matrix.Rotation(math.pi / 2, 4, "Y"))
        for cy, cz, rr in ((3.5, 3.2, .035), (3.85, 2.45, .028), (2.35, 2.2, .03), (3.3, 2.0, .022), (2.95, 3.3, .022)):
            _dome(p, "cream_hi", cy, cz, rr, rr, .036, y0, y1, full=True)
    else:
        for cy, cz, ry, rz, col in ((2.55, 1.75, .75, .62, "mint"), (3.55, 1.75, .85, .46, "leaf_hi")):   # hills outside
            _dome(p, col, cy, cz, ry, rz, .034 if col == "mint" else .037, y0, y1)
        for cy, cz, r in ((3.45, 3.14, .15), (3.68, 3.1, .11), (3.24, 3.09, .1)):                  # cloud
            _dome(p, "cream_hi", cy, cz, r, r, .035 + r * .02, y0, y1, full=True)
    t = .15
    for a in ((y0 - t, z0 - t, y1 + t, z0), (y0 - t, z1, y1 + t, z1 + t),
              (y0 - t, z0, y0, z1), (y1, z0, y1 + t, z1)):
        box(p, "wood", 0, a[0], a[1], .17, a[2], a[3], r=.04)
    mid = (y0 + y1) / 2
    box(p, "wood_hi", .02, mid - .05, z0, .12, mid + .05, z1, r=.02, seg=1)
    box(p, "wood_hi", .02, y0, 2.62, .11, y1, 2.71, r=.02, seg=1)
    box(p, "wood_hi", 0, y0 - .27, z0 - .26, .36, y1 + .27, z0 - .13, r=.04)     # sill
    if bare:
        return p
    for side, sy in ((-1, y0 - .3), (1, y1 + .3)):                                # curtains
        for k in range(3):
            yy = sy + side * k * .12
            box(p, "coral_hi" if k % 2 == 0 else "coral", .03, yy - .085, z0 + .02 - (k % 2) * .02,
                .15 + (k % 2 == 0) * .04, yy + .085, z1 + .16, r=.065, seg=1)
    box(p, "wood_dk", .08, y0 - .72, z1 + .18, .16, y1 + .72, z1 + .25, r=.03, seg=1)
    # flower pot on the sill
    lathe(p, "terra", .2, 3.72, [(0, z0 - .13), (.09, z0 - .13), (.13, z0 + .08), (.14, z0 + .12), (0, z0 + .12)], n=10)
    for k in range(5):
        a = k * 1.26
        leaf(p, "leaf_hi" if k % 2 else "leaf", (.2, 3.72, z0 + .1), (math.cos(a) * .5, math.sin(a), 1.0), .3, .15, .3)
    return p


def bed():
    p = Piece("bed")
    x0, x1, y0, y1 = .92, 3.0, .08, 3.72
    for x in (x0, x1 - .24):                                                      # posts
        box(p, "wood", x, y0, 0, x + .24, y0 + .24, 1.62, r=.09)
        box(p, "wood", x, y1 - .24, 0, x + .24, y1, .98, r=.09)
    box(p, "wood_hi", x0 + .18, y0 + .05, .45, x1 - .18, y0 + .19, 1.45, r=.06)   # headboard
    box(p, "wood", x0 + .14, y0 + .02, 1.38, x1 - .14, y0 + .23, 1.54, r=.07)
    box(p, "wood_hi", x0 + .18, y1 - .19, .25, x1 - .18, y1 - .05, .82, r=.06)    # footboard
    for x in (x0 + .03, x1 - .17):
        box(p, "wood", x, y0 + .2, .22, x + .14, y1 - .2, .52, r=.05, seg=1)
    box(p, "cream_hi", x0 + .12, y0 + .2, .4, x1 - .12, y1 - .2, .8, r=.13)       # mattress and sheet
    pillow_shape(p, "cream_hi", (x0 + x1) / 2, .75, .93, .7, .4, .17, nu=14, nv=6)
    _blanket(p, x0 - .02, x1 + .02, 1.3, y1 - .22)
    return p


def _blanket(p, x0, x1, y0, y1):
    """puffy quilt that drapes over both sides of the mattress."""
    bm = bmesh.new()
    cx, half = (x0 + x1) / 2, (x1 - x0) / 2
    across = [(-1.0, .42), (-1.035, .6), (-1.01, .76), (-.95, .86), (-.82, .915), (-.55, .94), (-.27, .955),
              (0, .96), (.27, .955), (.55, .94), (.82, .915), (.95, .86), (1.01, .76), (1.035, .6), (1.0, .42)]
    ny = 12
    rows = []
    for j in range(ny + 1):
        t = j / ny
        y = y0 + (y1 - y0) * t
        end = min(1, min(t, 1 - t) * 9)
        row = []
        for i, (u, z) in enumerate(across):
            puff = .085 * abs(math.sin(t * math.pi * 3.0)) ** .6 * (1 - min(1, abs(u)) ** 4)
            hem = .05 * math.sin(t * 17 + u * 2) if i in (0, len(across) - 1) else 0
            zz = z + puff + hem + (.045 if j <= 1 and z > .6 else 0) - (1 - end) * (.07 if z > .7 else 0)
            row.append(bm.verts.new((cx + u * half, y, zz)))
        rows.append(row)
    for a, b in zip(rows, rows[1:]):
        for i in range(len(across) - 1):
            bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    # close the foot end so the mattress does not show through
    last = rows[-1]
    low = [bm.verts.new((v.co.x, v.co.y + .03, .5)) for v in last[2:-2]]
    for i in range(len(low) - 1):
        bm.faces.new((last[i + 2], last[i + 3], low[i + 1], low[i]))
    # two colours: main quilt and stripes
    bm.faces.ensure_lookup_table()
    stripe = bmesh.new()
    main = bmesh.new()
    for f in bm.faces:
        yy = sum(v.co.y for v in f.verts) / len(f.verts)
        t = (yy - y0) / (y1 - y0)
        dst = stripe if t < .17 else main
        dst.faces.new([dst.verts.new(v.co) for v in f.verts])
    bm.free()
    for part, col in ((main, "coral"), (stripe, "cream_hi")):
        bmesh.ops.remove_doubles(part, verts=part.verts, dist=1e-4)
        p.add(part, col)


def lamp():
    p = Piece("lamp")
    x, y = .48, .48
    lathe(p, "wood_dk", x, y, [(0, 0), (.34, 0), (.33, .08), (.22, .13), (0, .13)], n=18)
    lathe(p, "wood", x, y, [(.065, .1), (.06, 2.3)], n=10)
    lathe(p, "cream_hi", x, y, [(0, 2.22), (.47, 2.22), (.49, 2.28), (.35, 2.98), (.31, 3.02), (0, 3.02)], n=22, glow=.2)
    lathe(p, "gold_hi", x, y, [(.496, 2.235), (.502, 2.31), (.47, 2.32)], n=22, glow=.3)
    return p


def plant():
    p = Piece("plant")
    x, y = .72, 5.12
    lathe(p, "terra", x, y, [(0, 0), (.3, 0), (.34, .05), (.45, .62), (0, .62)], n=18)
    lathe(p, "terra", x, y, [(.45, .58), (.52, .62), (.52, .75), (.48, .78), (.41, .76), (.41, .66)], n=18)
    lathe(p, "wood_dk", x, y, [(.42, .68), (.2, .73), (0, .74)], n=18)
    lathe(p, "wood_lo", x, y, [(.07, .7), (.055, 1.5), (.035, 2.2)], n=8)
    rnd = random.Random(11)
    cols = ["leaf_lo", "leaf", "leaf", "leaf_hi"]
    for k in range(22):
        a = k * 2.399
        h = 1.2 + 1.15 * k / 21
        up = .15 + .9 * k / 21
        d = (math.cos(a), math.sin(a), up + rnd.uniform(-.15, .2))
        col = cols[min(3, int(k / 22 * 3 + rnd.random() * 1.3))]
        leaf(p, col, (x, y, h), d, rnd.uniform(.62, .8) * (1 - .25 * (k / 21) ** 3), .37, .28)
    for k in range(3):
        leaf(p, "leaf_hi", (x, y, 2.18), (math.cos(k * 2.1) * .3, math.sin(k * 2.1) * .3, 1), .45, .24, .1)
    return p


def tv_table():
    p = Piece("tv_table")
    x0, x1, y0, y1 = 3.55, 5.35, .1, 1.08
    box(p, "wood_hi", x0, y0, .72, x1, y1, .9, r=.06)
    box(p, "wood", x0 + .1, y0 + .08, .26, x1 - .1, y1 - .08, .36, r=.035)
    for x in (x0 + .06, x1 - .24):
        for y in (y0 + .06, y1 - .24):
            box(p, "wood", x, y, 0, x + .18, y + .18, .76, r=.06, seg=1)
    box(p, "coral_lo", 3.85, .42, .36, 4.3, .92, .6, r=.04, seg=1)     # game box on the shelf
    box(p, "mint_lo", 4.38, .42, .36, 4.56, .92, .65, r=.04, seg=1)
    box(p, "cream_hi", 4.62, .5, .36, 5.0, .92, .47, r=.04, seg=1)
    # chunky television
    box(p, "grey_dk", 4.05, .34, .9, 4.85, .72, .97, r=.03, seg=1)
    box(p, "grey_dk", 3.72, .3, .95, 5.18, .66, 2.0, r=.13)
    box(p, "black", 3.84, .655, 1.07, 5.06, .675, 1.88, r=.0)
    box(p, "night", 3.9, .67, 1.13, 5.0, .682, 1.82, r=.0)
    for dx, w in ((0, .09), (.16, .04)):
        bm = bmesh.new()
        q = [(4.62 + dx, .684, 1.76), (4.62 + dx + w, .684, 1.76), (4.88 + dx + w, .684, 1.42), (4.88 + dx, .684, 1.42)]
        bm.faces.new([bm.verts.new((min(v[0], 4.98), v[1], v[2])) for v in q][::-1])
        p.add(bm, "grey")
    lathe(p, "red", 0, 0, [(0, 0), (.028, 0), (.02, .015), (0, .015)], n=8, glow=.6,
          M=Matrix.Translation((4.98, .665, 1.01)) @ Matrix.Rotation(-math.pi / 2, 4, "X"))
    return p


def chair():
    """the backrest is a hamster's head from behind: a round board with two ears."""
    p = Piece("chair")
    x, y = 4.6, 4.6
    for dx in (-.25, .25):
        for dy in (-.25, .25):
            lathe(p, "wood", x + dx, y + dy, [(0, 0), (.06, 0), (.075, .5), (0, .5)], n=8)
    lathe(p, "wood_hi", x, y, [(0, .46), (.38, .46), (.41, .5), (.41, .55), (.38, .59), (0, .59)], n=20)
    pillow_shape(p, "coral", x, y + .03, .65, .34, .32, .1, nu=14, nv=6, e=.9)
    for dx in (-.2, .2):
        box(p, "wood", x + dx - .05, y - .37, .5, x + dx + .05, y - .27, .95, r=.03, seg=1)
    for dx in (-.27, .27):
        pillow_shape(p, "wood", x + dx, y - .32, 1.42, .15, .06, .15, nu=12, nv=6, e=1)
        pillow_shape(p, "pink", x + dx, y - .275, 1.42, .085, .03, .085, nu=10, nv=4, e=1)
    pillow_shape(p, "wood_hi", x, y - .32, 1.13, .4, .075, .33, nu=18, nv=8, e=1)
    return p


def picture():
    p = Piece("picture")
    x0, x1, z0, z1 = 3.75, 5.15, 2.45, 3.7
    box(p, "cream_hi", x0, 0, z0, x1, .05, z1, r=0)
    for a in ((x0 - .1, z0 - .1, x1 + .1, z0 + .02), (x0 - .1, z1 - .02, x1 + .1, z1 + .1),
              (x0 - .1, z0, x0 + .02, z1), (x1 - .02, z0, x1 + .1, z1)):
        box(p, "wood", a[0], 0, a[1], a[2], .13, a[3], r=.04)
    box(p, "peach", x0 + .14, .04, z0 + .14, x1 - .14, .06, z1 - .14, r=0)
    box(p, "wood_hi", x0 + .14, .05, z0 + .14, x1 - .14, .065, z0 + .42, r=0)
    cx, cz = 4.66, z0 + .55                                  # portrait of the landlord
    disc = lambda col, x, z, rx, rz, y: pillow_shape(p, col, x, y, z, rx, .012, rz, nu=10, nv=4, e=1)
    disc("gold_lo", cx - .2, cz + .34, .11, .11, .06)
    disc("gold_lo", cx + .2, cz + .34, .11, .11, .06)
    disc("pink", cx - .2, cz + .34, .055, .055, .075)
    disc("pink", cx + .2, cz + .34, .055, .055, .075)
    disc("gold", cx, cz + .08, .31, .34, .07)
    disc("cream_hi", cx, cz - .05, .23, .19, .085)
    disc("outline", cx - .12, cz + .15, .033, .04, .098)
    disc("outline", cx + .12, cz + .15, .033, .04, .098)
    disc("coral", cx, cz + .05, .035, .025, .098)
    lathe(p, "gold_hi", 0, 0, [(0, 0), (.14, 0), (.14, .02), (0, .02)], n=12,     # a coin, of course
          M=Matrix.Translation((4.08, .065, z1 - .38)) @ Matrix.Rotation(-math.pi / 2, 4, "X"))
    box(p, "gold_lo", 4.06, .085, z1 - .46, 4.1, .095, z1 - .3, r=0)
    return p


def rug():
    p = Piece("rug")
    x, y = 4.05, 3.95
    lathe(p, "mint_hi", x, y, [(1.5, 0), (1.52, .04), (1.47, .075), (1.34, .08)], n=44)
    lathe(p, "mint", x, y, [(1.34, .08), (1.14, .075)], n=44)
    lathe(p, "mint_hi", x, y, [(1.14, .075), (1.04, .078)], n=44)
    lathe(p, "mint", x, y, [(1.04, .078), (0, .082)], n=44)
    return p


def coin(p, x, y, z, r, tilt=0.0, turn=0.0):
    M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(turn, 4, "Z") @ Matrix.Rotation(tilt, 4, "X")
    lathe(p, "gold_lo", 0, 0, [(0, 0), (r * .92, 0), (r, .015), (r, .055)], n=11, M=M)          # darker rim: stacks stay readable
    lathe(p, "gold", 0, 0, [(r, .055), (r * .92, .07), (0, .07)], n=11, M=M)
    lathe(p, "gold_hi", 0, 0, [(r * .62, .07), (r * .55, .082), (0, .082)], n=8, M=M)


def coins():
    p = Piece("coins")
    rnd = random.Random(3)
    for cx, cy, n in ((1.05, 4.42, 5), (1.45, 4.55, 3), (1.18, 4.78, 2)):
        for k in range(n):
            coin(p, cx + rnd.uniform(-.025, .025), cy + rnd.uniform(-.025, .025), k * .08, .19)
    coin(p, 1.62, 4.95, .0, .18)
    coin(p, 1.56, 4.22, .16, .18, tilt=1.35, turn=-.75)
    return p


def bowl():
    p = Piece("seed_bowl")
    x, y = 2.25, 5.3
    lathe(p, "coral", x, y, [(0, 0), (.3, 0), (.42, .1), (.45, .22), (.41, .24), (.35, .17), (0, .15)], n=16)
    rnd = random.Random(5)
    for k in range(9):
        a, d = k * 2.4, .24 * math.sqrt(k / 9)
        M = Matrix.Translation((x + d * math.cos(a), y + d * math.sin(a), .19 + .09 * (1 - k / 9))) @ Matrix.Rotation(rnd.uniform(0, 3), 4, "Z")
        pillow_shape(p, "grey_dk" if k % 3 else "cream", 0, 0, 0, .1, .058, .045, nu=6, nv=4, e=1, M=M)
    return p


def mailbox():
    p = Piece("mailbox")
    x, y = 5.5, 2.55
    lathe(p, "wood_dk", x, y, [(0, 0), (.24, 0), (.2, .09), (0, .09)], n=12)
    box(p, "wood", x - .08, y - .08, .05, x + .08, y + .08, .72, r=.035, seg=1)
    box(p, "red", x - .3, y - .25, .68, x + .3, y + .25, 1.02, r=.05)
    bm = bmesh.new()                                                   # rounded roof
    n = 10
    ring = [[bm.verts.new((xx, y + .25 * math.cos(math.pi * i / n), 1.0 + .23 * math.sin(math.pi * i / n)))
             for i in range(n + 1)] for xx in (x - .3, x + .3)]
    for i in range(n):
        bm.faces.new((ring[0][i], ring[0][i + 1], ring[1][i + 1], ring[1][i]))
    bm.faces.new(ring[0][::-1]); bm.faces.new(ring[1])
    p.add(bm, "red")
    box(p, "coral_lo", x - .24, y + .245, .76, x + .24, y + .275, 1.1, r=.012, seg=1)   # door faces the room
    box(p, "outline", x - .15, y + .27, 1.0, x + .15, y + .29, 1.045, r=0)
    box(p, "cream_hi", x - .1, y + .27, .84, x + .14, y + .295, .99, r=.008, seg=1)     # letter peeking out
    box(p, "gold_hi", x + .3, y - .02, 1.0, x + .35, y + .03, 1.4, r=.015, seg=1)       # flag
    box(p, "gold_hi", x + .3, y - .2, 1.22, x + .35, y + .02, 1.4, r=.015, seg=1)
    return p


def cardboard():
    p = Piece("cardboard_box")
    cx, cy, a, h, t = BOX_AT[0], BOX_AT[1], .68, .86, .07
    x0, x1, y0, y1 = cx - a, cx + a, cy - a, cy + a
    box(p, "wood_mid", x0, y0, 0, x1, y1, .06, r=.02, seg=1)
    for w in ((x0, y0, x0 + t, y1), (x1 - t, y0, x1, y1), (x0, y0, x1, y0 + t), (x0, y1 - t, x1, y1)):
        box(p, "wood", w[0], w[1], 0, w[2], w[3], h, r=.025, seg=1)
    # flaps folded outwards
    for pivot, axis, ang, ext in (((x1, cy, h), "Y", 2.15, (-.04, -a, 0, .04, a, .46)),
                                  ((x0, cy, h), "Y", -.55, (-.035, -a, 0, .035, a, .46)),
                                  ((cx, y1, h), "X", -2.2, (-a, -.04, 0, a, .04, .42)),
                                  ((cx, y0, h), "X", .55, (-a, -.035, 0, a, .035, .42))):
        M = Matrix.Translation(pivot) @ Matrix.Rotation(ang, 4, axis)
        box(p, "wood_hi", *ext, r=.02, seg=1, M=M)
    box(p, "cream_lo", x1 - .005, cy - .16, .05, x1 + .012, cy + .16, h - .02, r=0)       # tape
    box(p, "wood_lo", cx - .4, y1 - .005, .36, cx + .05, y1 + .012, .42, r=0)             # scribble
    box(p, "wood_lo", cx - .3, y1 - .005, .24, cx + .18, y1 + .012, .29, r=0)
    return p


# ---------------------------------------------------------------- materials, camera, light
def toy_material():
    """the single material of every 3D object: palette picture through UVs; 'glow' face value adds emission."""
    m = bpy.data.materials.new("palette")
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(os.path.join(HERE, "palette.png"))
    tex.image.pack()
    tex.interpolation = "Closest"
    at = nt.nodes.new("ShaderNodeAttribute")
    at.attribute_name = "glow"
    nt.links.new(tex.outputs["Color"], b.inputs["Base Color"])
    nt.links.new(tex.outputs["Color"], b.inputs["Emission Color"])
    nt.links.new(at.outputs["Fac"], b.inputs["Emission Strength"])
    b.inputs["Roughness"].default_value = .85
    b.inputs["Specular IOR Level"].default_value = .15
    return m


def aim(o, direction):
    o.rotation_euler = (-Vector(direction)).to_track_quat("-Z", "Y").to_euler()


FWD_H = Vector((-1, -1, 0)).normalized()
VIEW = Vector((math.cos(ELEV) / math.sqrt(2), math.cos(ELEV) / math.sqrt(2), math.sin(ELEV)))  # towards camera
RIGHT = Vector((-1, 1, 0)).normalized()
UP = VIEW.cross(RIGHT).normalized()
if UP.z < 0:
    UP.negate()
LOOK = Vector((1.27, 1.27, 0))


def setup_scene():
    sc = bpy.context.scene
    cam = bpy.data.cameras.new("cam")
    cam.type, cam.ortho_scale = "ORTHO", H / PPU
    co = bpy.data.objects.new("cam", cam)
    co.location = LOOK + VIEW * 30
    aim(co, VIEW)
    sc.collection.objects.link(co)
    sc.camera = co
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.look = "None"
    e = sc.eevee
    e.use_shadows = True
    e.use_raytracing = True
    e.ray_tracing_method = "SCREEN"
    e.fast_gi_method = "AMBIENT_OCCLUSION_ONLY"
    e.fast_gi_distance = .7
    e.ray_tracing_options.trace_max_roughness = 0     # every surface uses the fast AO path
    e.shadow_ray_count, e.shadow_step_count = 2, 8
    w = bpy.data.worlds.new("w")
    sc.world = w
    w.use_nodes = True

    def light(name, kind, color, energy, **kw):
        l = bpy.data.lights.new(name, kind)
        l.color, l.energy = color, energy
        for k, v in kw.items():
            setattr(l, k, v)
        o = bpy.data.objects.new(name, l)
        sc.collection.objects.link(o)
        return o

    key = light("key", "SUN", (1, .9, .76), 1.0, angle=math.radians(14))
    aim(key, (.82, .42, .95))
    fill = light("fill", "SUN", (.9, .9, 1.0), 1.0, use_shadow=False)
    aim(fill, (.45, .9, .5))
    lampl = light("lamp", "POINT", (1, .66, .32), 1.0, use_shadow=False, shadow_soft_size=.3)
    lampl.location = (.85, .85, 2.62)
    return key, fill, lampl


def mood_unlit(key, fill, lampl):
    """moved in today: no lamp, only dull evening light."""
    bg = bpy.context.scene.world.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = (.55, .55, .78, 1)
    bg.inputs["Strength"].default_value = .42
    key.data.energy, fill.data.energy, lampl.data.energy = .45, .12, 0.0
    key.hide_render = fill.hide_render = False


def mood(night, key, fill, lampl):
    bg = bpy.context.scene.world.node_tree.nodes["Background"]
    if night:
        bg.inputs["Color"].default_value = (.22, .25, .52, 1)
        bg.inputs["Strength"].default_value = .42
        key.data.energy, fill.data.energy, lampl.data.energy = 0.0, 0.0, 130
    else:
        bg.inputs["Color"].default_value = (1.0, .84, .76, 1)
        bg.inputs["Strength"].default_value = .50
        key.data.energy, fill.data.energy, lampl.data.energy = 1.75, .50, 24
    key.hide_render = fill.hide_render = night


# ---------------------------------------------------------------- the 2D hamster
def hamster(path):
    im = bpy.data.images.load(path)
    im.pack()
    w, h = im.size
    a = np.empty(w * h * 4, np.float32)
    im.pixels.foreach_get(a)
    ys, xs = np.nonzero(a.reshape(h, w, 4)[:, :, 3] > .5)       # bottom-up rows
    bx0, bx1, by0, by1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    bw, bh = int(bx1 - bx0), int(by1 - by0)
    m = bpy.data.materials.new("hamster_sprite")
    m.use_nodes = True
    m.surface_render_method = "DITHERED"
    nt = m.node_tree
    nt.nodes.remove(nt.nodes["Principled BSDF"])
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image, tex.interpolation, tex.extension = im, "Closest", "CLIP"
    em, tr, mix, gt = (nt.nodes.new(t) for t in
                       ("ShaderNodeEmission", "ShaderNodeBsdfTransparent", "ShaderNodeMixShader", "ShaderNodeMath"))
    gt.operation = "GREATER_THAN"
    gt.inputs[1].default_value = .5
    L = nt.links.new
    L(tex.outputs["Color"], em.inputs["Color"])
    L(tex.outputs["Alpha"], gt.inputs[0]); L(gt.outputs[0], mix.inputs[0])
    L(tr.outputs[0], mix.inputs[1]); L(em.outputs[0], mix.inputs[2])
    L(mix.outputs[0], nt.nodes["Material Output"].inputs["Surface"])
    # upright plane turned to the camera; height stretched by 1/cos(elev) so that it shows 1:1 on screen
    wu, hu = bw / PPU, bh / PPU / math.cos(ELEV)
    me = bpy.data.meshes.new("hamster")
    vs = [RIGHT * (-wu / 2), RIGHT * (wu / 2), RIGHT * (wu / 2) + Vector((0, 0, hu)), RIGHT * (-wu / 2) + Vector((0, 0, hu))]
    me.from_pydata(vs, [], [(0, 1, 2, 3)])
    uv = me.uv_layers.new()
    for i, c in enumerate(((bx0, by0), (bx1, by0), (bx1, by1), (bx0, by1))):
        uv.data[i].uv = (c[0] / w, c[1] / h)
    me.materials.append(m)
    o = bpy.data.objects.new("hamster", me)
    bpy.context.scene.collection.objects.link(o)
    o.visible_shadow = False
    return o, None, bw, bh


def blob_shadow():
    m = bpy.data.materials.new("blob")
    m.use_nodes = True
    m.surface_render_method = "BLENDED"
    nt = m.node_tree
    nt.nodes.remove(nt.nodes["Principled BSDF"])
    col = nt.nodes.new("ShaderNodeAttribute")
    col.attribute_name = "a"
    em, tr, mix = (nt.nodes.new(t) for t in ("ShaderNodeEmission", "ShaderNodeBsdfTransparent", "ShaderNodeMixShader"))
    em.inputs["Color"].default_value = (.07, .025, .02, 1)
    nt.links.new(col.outputs["Fac"], mix.inputs[0])
    nt.links.new(tr.outputs[0], mix.inputs[1]); nt.links.new(em.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], nt.nodes["Material Output"].inputs["Surface"])
    n, rings = 32, [(0, .55), (.45, .5), (.75, .3), (1.0, 0)]
    vs, al, fs = [Vector((0, 0, 0))], [rings[0][1]], []
    for r, a in rings[1:]:
        for i in range(n):
            t = 2 * math.pi * i / n
            vs.append(RIGHT * (.78 * r * math.cos(t)) + FWD_H * (.55 * r * math.sin(t)))
            al.append(a)
    for i in range(n):
        j = (i + 1) % n
        fs.append((0, 1 + i, 1 + j))
        for k in range(len(rings) - 2):
            a, b = 1 + k * n, 1 + (k + 1) * n
            fs.append((a + i, b + i, b + j, a + j))
    me = bpy.data.meshes.new("blob")
    me.from_pydata(vs, [], fs)
    at = me.attributes.new("a", "FLOAT", "POINT")
    for i, a in enumerate(al):
        at.data[i].value = a
    me.materials.append(m)
    o = bpy.data.objects.new("blob_shadow", me)
    bpy.context.scene.collection.objects.link(o)
    o.visible_shadow = False
    return o


def place(ham, blob, x, y, z):
    """feet at (x,y,z), moved by less than a pixel so that sprite texels land on screen pixels."""
    pos = Vector((x, y, z))
    o, _, bw, _ = ham
    u = (pos - LOOK).dot(RIGHT) * PPU + W / 2 - bw / 2          # left edge in 540-px screen
    v = (pos - LOOK).dot(UP) * PPU + H / 2                      # bottom edge
    pos += RIGHT * ((round(u) - u) / PPU)
    pos.z += (round(v) - v) / PPU / math.cos(ELEV)
    o.location = pos
    blob.location = (pos.x, pos.y, z + .012)


# ---------------------------------------------------------------- rendering and compositing
def render(name, w, h, samples, filt):
    sc = bpy.context.scene
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.eevee.taa_render_samples = samples
    sc.render.filter_size = filt
    sc.render.filepath = os.path.join(TMP, name + ".png")
    bpy.ops.render.render(write_still=True)
    return load_png(sc.render.filepath)


def blur(a, r):
    for axis in (0, 1):
        for _ in range(3):
            pad = [(r + 1, r) if i == axis else (0, 0) for i in range(a.ndim)]
            c = np.cumsum(np.pad(a, pad, mode="edge"), axis=axis, dtype=np.float64)
            n = a.shape[axis]
            a = (np.take(c, range(2 * r + 1, 2 * r + 1 + n), axis) - np.take(c, range(n), axis)) / (2 * r + 1)
    return a


def backdrop(alpha, night):
    """plain cream-pink (or night) background with a soft shadow of the room slab."""
    h, w = alpha.shape
    k = w / 1080
    yy = np.linspace(0, 1, h)[:, None, None]
    top, bot = ((.16, .15, .27), (.11, .10, .19)) if night else ((.975, .905, .875), (.955, .865, .84))
    bg = np.array(top) * (1 - yy) + np.array(bot) * yy
    bg = np.repeat(bg, w, axis=1)
    lower = alpha * np.clip((np.arange(h)[:, None] / h - .48) / .22, 0, 1)
    dy = int(34 * k)
    sh = np.zeros_like(alpha)
    sh[dy:] = lower[:-dy]
    sh = blur(sh, max(1, int(22 * k)))[..., None]
    return bg * (1 - sh * np.array((.16, .22, .22)))


def over(rgb, layer):
    a = layer[..., 3:4]
    return rgb * (1 - a) + layer[..., :3] * a


def lamp_halo(shape, night):
    """soft warm bloom round the lamp shade (screen space, no geometry)."""
    h, w = shape
    p = Vector((.48, .48, 2.62)) - LOOK
    cx, cy = (W / 2 + p.dot(RIGHT) * PPU) * w / W, (H / 2 - p.dot(UP) * PPU) * h / H
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.hypot(xx - cx, yy - cy) / (w / W * PPU)
    return (np.exp(-(d / .75) ** 2) * (.28 if night else .09))[..., None] * np.array((1.0, .70, .34))


def screen(rgb, add):
    return 1 - (1 - rgb) * (1 - add)


def glow_scale(o, k):
    for d in o.data.attributes["glow"].data:
        d.value *= k
    o.data.update()


def hamster_layer(ham, others, w, h):
    """hamster alone, one sample and no filter: exact texel colours, still hidden by furniture."""
    for o in others:
        o.is_holdout = True
    ham[0].hide_render = False
    layer = render("hamster", w, h, 1, 0.0)
    for o in others:
        o.is_holdout = False
    layer[..., 3] = (layer[..., 3] > .5).astype(np.float32)
    return layer


def light_sprite(layer, mode):
    """the sprite is unlit, so give it the room light: blue and dim, warm on the side facing the lamp."""
    if mode == "day":
        return layer
    ys, xs = np.nonzero(layer[..., 3] > .5)
    if mode == "unlit":
        layer[..., :3] *= np.array((.58, .57, .72), np.float32)
        return layer
    h, w = layer.shape[:2]
    lp = Vector((.48, .48, 2.62)) - LOOK
    lamp_at = np.array(((W / 2 + lp.dot(RIGHT) * PPU) * w / W, (H / 2 - lp.dot(UP) * PPU) * h / H))
    mid = np.array(((xs.min() + xs.max()) / 2, (ys.min() + ys.max()) / 2))
    to = (lamp_at - mid) / np.linalg.norm(lamp_at - mid)
    t = ((xs - mid[0]) * to[0] + (ys - mid[1]) * to[1]) / ((ys.max() - ys.min()) / 2)
    cool, warm = (np.array(c, np.float32) for c in ((.56, .49, .63), (.95, .76, .55)))
    k = np.clip((t + .5) / 1.5, 0, 1)[:, None]                  # soft blend: a hard step read as a stripe
    tint = cool + (warm - cool) * k
    layer[ys, xs, :3] *= tint
    return layer


def smooth(name, ham, others, mode):
    ham[0].hide_render = True
    night = mode != "day"
    room = render(name + "_room", 1080, 1440, 64, 1.5)
    rgb = over(backdrop(room[..., 3], night), room)
    if mode != "unlit":
        rgb = screen(rgb, lamp_halo(rgb.shape[:2], night))
    rgb = over(rgb, light_sprite(hamster_layer(ham, others, 1080, 1440), mode))
    save_png(os.path.join(OUT, name + ".png"), rgb)


def nearest_index(rgb, pal):
    wt = np.array((.55, .72, .43), np.float32)
    flat = rgb.reshape(-1, 3).astype(np.float32) * wt
    pw = pal * wt
    out = np.empty(len(flat), np.int32)
    for s in range(0, len(flat), 50000):
        d = ((flat[s:s + 50000, None, :] - pw[None]) ** 2).sum(-1)
        out[s:s + 50000] = d.argmin(1)
    return out.reshape(rgb.shape[:2])


def floor_top():
    """world x, y on the floor plane (z = 0) behind every pixel."""
    yy, xx = np.mgrid[0:H, 0:W] + .5
    a = -(H / 2 - yy) / PPU * math.sqrt(2) / math.sin(ELEV)
    b = (xx - W / 2) / PPU * math.sqrt(2)
    return LOOK.x + (a - b) / 2, LOOK.y + (a + b) / 2


def plank_lines(out, ids, floor_ids):
    """crisp one-pixel plank seams on the floor (the rendered gaps break up at this size)."""
    x, y = floor_top()
    half = math.sqrt(2) / math.sin(ELEV) / PPU / 4             # half a pixel row, in world units
    seam = np.zeros((H, W), bool)
    for y0, y1, cut in PLANKS:
        seam |= (np.abs(y - (y1 + .011)) < half) & (y1 < 5.9)
        seam |= (np.abs(x - cut) < half) & (y > y0) & (y < y1)
    floor = np.isin(ids, floor_ids) & (x > .1) & (y > .1) & (x < 6.0) & (y < 6.0)
    out[floor & seam] = RGB[NAMES.index("wood_mid")]
    return out


def flat_blob(out, ids, floor_ids, at):
    """two-step pixel shadow under the feet."""
    p = at - LOOK
    cx, cy = W / 2 + p.dot(RIGHT) * PPU, H / 2 - p.dot(UP) * PPU
    yy, xx = np.mgrid[0:H, 0:W]
    d = np.hypot((xx - cx) / (.6 * PPU), (yy - cy) / (.6 * PPU * math.sin(ELEV)))
    for lim, k in ((1.0, .9), (.66, .88)):
        out[(d < lim) & np.isin(ids, floor_ids)] *= np.array((k, k * .98, k * .98), np.float32)
    return out


def flat_pass(objs, name, material_of):
    """one sample, no filter, every object with a plain emission material."""
    keep = {}
    for i, o in enumerate(objs):
        keep[o] = o.data.materials[0]
        o.data.materials[0] = material_of(i, o)
    a = render(name, W, H, 1, 0.0)
    for o, m in keep.items():
        o.data.materials[0] = m
    return a


def emission(name, color=None, image=None):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    em = nt.nodes.new("ShaderNodeEmission")
    if image:
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image, tex.interpolation = image, "Closest"
        nt.links.new(tex.outputs["Color"], em.inputs["Color"])
    else:
        em.inputs["Color"].default_value = color
    nt.links.new(em.outputs[0], nt.nodes["Material Output"].inputs["Surface"])
    return m


def majority3(level):
    votes = np.stack([sum(np.roll(level == k, (dy, dx), (0, 1)).astype(np.int8)
                          for dy in (-1, 0, 1) for dx in (-1, 0, 1)) for k in range(3)])
    return votes.argmax(0)


def pixel(name, ham, others, objs, mat):
    ham[0].hide_render = True
    blob = others[-1]
    blob.hide_render = True
    lit = render(name + "_lit", W, H, 32, 1.0)
    sc = bpy.context.scene
    image = next(n.image for n in mat.node_tree.nodes if n.type == "TEX_IMAGE")
    plain = emission("albedo", image=image)
    albedo = flat_pass(objs, "albedo", lambda i, o: plain)
    sc.view_settings.view_transform = "Raw"
    ids = flat_pass(objs, "ids", lambda i, o: emission("id%d" % i, ((i + 1) / 20, 0, 0, 1)))
    sc.view_settings.view_transform = "Standard"
    blob.hide_render = False
    solid = albedo[..., 3] > .5
    ids = np.where(solid, np.rint(ids[..., 0] * 20), 0).astype(np.int32)
    names = {i + 1: o.name for i, o in enumerate(objs)}
    part = nearest_index(albedo[..., :3], RGB)                  # which of the 32 colours each pixel is
    # the dark slab seen through the plank gaps would show as specks: paint the top one plank colour
    fx, fy = floor_top()
    slab = np.isin(ids, [i for i, n in names.items() if n == "floor"])
    top = slab & (np.maximum(fx, fy) <= 6.04)
    part[top] = NAMES.index("wood_hi")
    part[slab & ~top] = NAMES.index("wood_lo")                  # front edge: one clean band, no bevel nubs
    base = RGB[part]
    weight = np.array((.3, .55, .15), np.float32)
    light = (lit[..., :3] @ weight) / np.maximum(base @ weight, .05)
    left = np.mgrid[0:H, 0:W][1] < W / 2

    # light steps, judged inside one colour of one object (walls: one side at a time)
    level = np.ones((H, W), np.int64)
    for i, n in names.items():
        for c in np.unique(part[ids == i]):
            for side in ((left, ~left) if n == "walls" else (True,)):
                m = (ids == i) & (part == c) & side
                if not m.any():
                    continue
                mid = np.median(light[m])
                if n != "walls":                              # walls stay one flat tone
                    level[m & (light < mid * .87)] = 0
                if n not in ("walls", "floor", "window", "rug"):
                    level[m & (light > mid * 1.09)] = 2
    level = np.where(solid, majority3(level), 1)
    level[slab] = np.where(~top & (fx > 6.04) & (fy <= 6.04), 0, level)[slab]
    level[top & ((level == 2) | (np.maximum(fx, fy) > 5.86))] = 1

    out = base.copy()
    out[level == 0] *= np.array((.87, .80, .79), np.float32)
    out[level == 2] += (1 - out[level == 2]) * .22
    wall = np.isin(ids, [i for i, n in names.items() if n == "walls"])
    out[wall & left & (level == 1)] *= np.array((.945, .925, .91), np.float32)   # the left wall one step darker
    floor_ids = [i for i, n in names.items() if n == "floor"]
    out = plank_lines(out, ids, floor_ids)

    # one-pixel dark outline: the nearer thing gets it
    rank = {"walls": 1, "wall_trim": 2, "floor": 2, "window": 3, "picture": 3, "rug": 3}
    order = np.zeros_like(ids)
    for i, n in names.items():
        order[ids == i] = rank.get(n, 5) * 100 + i
    edge = np.zeros(ids.shape, bool)
    for a in (0, 1):
        for d in (1, -1):
            edge |= order > np.roll(order, d, a)
    line = RGB[NAMES.index("outline")]
    out[edge] = out[edge] * .25 + line * .75
    out = flat_blob(out, ids, [i for i, n in names.items() if n in ("floor", "rug")], ham[0].location)
    out = over(backdrop(solid.astype(np.float32), False), np.dstack([out, solid]))
    out = over(out, hamster_layer(ham, others, W, H))
    save_png(os.path.join(OUT, name + ".png"), np.repeat(np.repeat(out, 2, 0), 2, 1))


# ---------------------------------------------------------------- main
def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["all"]
    t0 = time.time()
    os.makedirs(TMP, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    write_palette()
    mat = toy_material()
    pieces = [floor(), walls(), wall_trim(), window(), bed(), lamp(), plant(), tv_table(), picture(), rug(), coins(), mailbox(), bowl()]
    objs = [p.build(mat) for p in pieces]
    night_win = window(night=True)
    night_win.name = "window_night"
    nwin = night_win.build(mat)
    nwin.hide_render = nwin.hide_viewport = True

    extra = [cardboard().build(mat)]
    bare = window(night=True, bare=True)
    bare.name = "window_bare"
    extra.append(bare.build(mat))
    for o in extra:
        o.hide_render = o.hide_viewport = True
    dg = bpy.context.evaluated_depsgraph_get()
    print("TRIS table")
    total = 0
    over_limit = []
    for o in objs:
        me = o.evaluated_get(dg).data
        me.calc_loop_triangles()
        n = len(me.loop_triangles)
        total += n
        print("TRIS %-10s %5d" % (o.name, n))
        if n > MAX_PIECE:
            over_limit.append(o.name)
    print("TRIS %-10s %5d" % ("TOTAL", total))
    for o in extra:
        me = o.evaluated_get(dg).data
        me.calc_loop_triangles()
        print("TRIS %-13s %5d (starting state only)" % (o.name, len(me.loop_triangles)))
        if len(me.loop_triangles) > MAX_PIECE:
            over_limit.append(o.name)
    if over_limit or total > MAX_SCENE:
        sys.exit("triangle limit broken: %s total=%d" % (over_limit, total))

    key, fill, lampl = setup_scene()
    hpath = os.path.join(OUT, "hamster.png")
    if not os.path.exists(hpath):
        hpath = os.path.join(TMP, "placeholder.png")
        a = np.zeros((96, 88, 4), np.float32)
        a[:] = (.97, .72, .2, 1)
        save_png(hpath, a)
        print("NOTE hamster.png missing, placeholder used")
    ham = hamster(hpath)
    blob = blob_shadow()
    print("HAMSTER px", ham[2], ham[3], "units", ham[3] / PPU)
    everything = objs + [nwin] + extra + [blob]

    def timed(label, fn):
        t = time.time()
        fn()
        print("TIME %-14s %.1fs" % (label, time.time() - t))

    front = (4.2, 4.1, .082)
    mood(False, key, fill, lampl)
    place(ham, blob, *front)
    timed("room-smooth", lambda: smooth("room-smooth", ham, everything, "day"))
    if args[0] != "day":
        timed("room-pixel", lambda: pixel("room-pixel", ham, everything, objs, mat))
        bedo = next(o for o in objs if o.name == "bed")
        bedo.location.x += .55                                # pulled off the wall to leave room behind it
        place(ham, blob, .9, 3.2, 0)
        timed("room-behind", lambda: smooth("room-behind", ham, everything, "day"))
        bedo.location.x -= .55
        place(ham, blob, *front)
        win = next(o for o in objs if o.name == "window")
        lampo = next(o for o in objs if o.name == "lamp")
        win.hide_render, nwin.hide_render = True, False
        mood(True, key, fill, lampl)
        glow_scale(lampo, 3.4)
        timed("room-night", lambda: smooth("room-night", ham, everything, "night"))
        win.hide_render, nwin.hide_render = False, True

        keep = ("floor", "walls", "wall_trim")                # starting state: bare room and one box
        for o in objs:
            o.hide_render = o.name not in keep
        for o in extra:
            o.hide_render = False
        mood_unlit(key, fill, lampl)
        place(ham, blob, BOX_AT[0] - .06, BOX_AT[1] - .06, .06)
        blob.hide_render = True
        timed("room-empty", lambda: smooth("room-empty", ham, everything, "unlit"))
        blob.hide_render = False
        for o in objs:
            o.hide_render = False
        for o in extra:
            o.hide_render = True
        place(ham, blob, *front)
        mood(False, key, fill, lampl)
        glow_scale(lampo, 1 / 3.4)
    ham[0].hide_render = False
    bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = 1080, 1440
    bpy.context.scene.eevee.taa_render_samples = 64
    bpy.context.scene.render.filter_size = 1.5
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "room.blend"))
    print("TIME total %.1fs" % (time.time() - t0))


if __name__ == "__main__":
    main()
