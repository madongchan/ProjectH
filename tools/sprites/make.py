"""게임의 동전 그림(game/Assets/Sprites/Coins/coin00~09.png)을 만든다. 점 1개 = 1px.

사용: python tools/sprites/make.py   (numpy, Pillow 필요)
입력: coin_src/*.png 는 이 PC의 그림 생성기(ComfyUI)에서 고른 결과(768px)이고,
      햄스터만 docs/art/ref/hamster.png 의 머리를 잘라 쓴다.
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
OUT = ROOT / "game/Assets/Sprites/Coins"
HERO = Image.open(ROOT / "docs/art/ref/hamster.png").convert("RGBA")
DIAM = [48, 60, 76, 96, 118, 144, 172, 204, 240, 280]

PAL = dict(
    line=(80, 22, 6), eye=(43, 19, 13), white=(255, 255, 255), snow=(255, 252, 244), cream=(254, 248, 214),
    cshade=(252, 227, 176), gold=(255, 198, 75), gold_l=(254, 215, 91), orange=(240, 142, 62), peach=(253, 210, 161),
    blush=(255, 176, 150), pink=(253, 166, 170), rose=(218, 103, 127), rust=(182, 82, 40), rust_d=(146, 58, 28),
    brown=(132, 78, 38), brown_d=(98, 50, 24), tan_d=(184, 122, 68), tan=(226, 164, 92), tan_l=(242, 196, 122),
    sand=(240, 208, 140), mole=(172, 134, 108), mole_d=(136, 102, 84), mole_l=(198, 164, 136),
    fog=(236, 236, 242), grey_l=(214, 216, 228), grey=(178, 182, 198), grey_d=(138, 142, 164),
    green=(96, 164, 52), green_d=(58, 108, 40), lilacw=(232, 222, 234), red=(196, 72, 34), chip=(190, 98, 46), honey=(250, 170, 66), honey_l=(255, 190, 88))
NAMES = list(PAL)
RGB = np.array([PAL[k] for k in NAMES])
K = {k: i for i, k in enumerate(NAMES)}


# ---------------- small helpers ----------------
def shift(m, dx, dy):
    out = np.zeros_like(m)
    h, w = m.shape
    out[max(dy, 0):h + min(dy, 0), max(dx, 0):w + min(dx, 0)] = m[max(-dy, 0):h + min(-dy, 0), max(-dx, 0):w + min(-dx, 0)]
    return out


def dilate(m, n, diag=False):
    for i in range(n):
        a = m.copy()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            a |= shift(m, dx, dy)
        if diag or i % 2:
            for dx, dy in ((1, 1), (-1, -1), (1, -1), (-1, 1)):
                a |= shift(m, dx, dy)
        m = a
    return m


def erode(m, n):
    return ~dilate(~m, n)


def disc(n, r):
    y, x = np.mgrid[0:n, 0:n] + .5 - n / 2
    return x * x + y * y <= r * r


def quant(a):
    return ((a[..., None, :].astype(int) - RGB[None, None]) ** 2 * np.array([3, 4, 2])).sum(-1).argmin(-1)


# ---------------- source pictures ----------------
def load(name, seed_at):
    """picture -> (palette index image, silhouette without blue ground and white sticker rim)"""
    im = Image.open(HERE / f"coin_src/{name}.png").convert("RGB")
    a = np.array(im).astype(int)
    passable = (a[..., 2] > 170) & ~((a[..., 0] > 200) & (a[..., 2] < a[..., 0] - 12))
    m = Image.fromarray(np.where(passable, 255, 0).astype(np.uint8)).copy()
    for p in ((0, 0), (767, 0), (0, 767), (767, 767)):
        ImageDraw.floodfill(m, p, 128)
    fg = np.array(m) != 128
    lab = Image.fromarray(np.where(fg, 255, 0).astype(np.uint8)).copy()
    ImageDraw.floodfill(lab, seed_at, 100)
    return a, np.array(lab) == 100


# per animal: picture, eyes in picture px, face width (sets eye size), top of the skull (without ears/props)
OLD_EYE = (32, 38)      # half size of the generated eyes, in picture px


def overlay(a, fg, shapes):
    """hand exaggerations for the small coins, drawn over the picture: (colour, edge, polygon)"""
    im = Image.fromarray(a.astype(np.uint8)).copy()
    cover = Image.new("L", im.size, 0)
    d, dc = ImageDraw.Draw(im), ImageDraw.Draw(cover)
    for col, edge, pts in shapes:
        d.polygon(pts, fill=PAL[col], outline=PAL[edge] if edge else None, width=12 if edge else 1)
        dc.polygon(pts, fill=255)
    return np.array(im).astype(int), fg | (np.array(cover) > 0)


# ---------------- last fixes: hand changes drawn over (or behind) the chosen pictures ----------------
BLUE = (16, 154, 255)


def shapes(a, fg, items):
    """(colour, outline, polygon) drawn over the picture"""
    im = Image.fromarray(a.astype(np.uint8)).copy()
    cover = Image.new("L", im.size, 0)
    d, dc = ImageDraw.Draw(im), ImageDraw.Draw(cover)
    for col, edge, pts in items:
        d.polygon(pts, fill=PAL[col])
        dc.polygon(pts, fill=255)
        if edge:
            d.line(list(pts) + [pts[0], pts[1]], fill=PAL[edge], width=14, joint="curve")
    return np.array(im).astype(int), fg | (np.array(cover) > 0)


def keep_head(a, fg, poly, behind):
    """cut the head out along poly (drops the old ears) and set new ears behind it"""
    m = Image.new("L", (768, 768), 0)
    ImageDraw.Draw(m).polygon(poly, fill=255)
    head = fg & (np.array(m) > 0)
    canvas = np.zeros_like(a)
    canvas[:] = BLUE
    canvas, cover = shapes(canvas, np.zeros_like(fg), behind)
    out = canvas.copy()
    out[head] = a[head]
    im = Image.fromarray(out.astype(np.uint8)).copy()
    ImageDraw.Draw(im).line(list(poly) + [poly[0]], fill=PAL["line"], width=14, joint="curve")
    line = (np.array(im).astype(int) != out).any(2) & cover & dilate(head, 3)
    out[line] = PAL["line"]
    return out, head | cover | line


def mirrored(items, mid=384, swap={}):
    return items + [(swap.get(c, c), e, [(2 * mid - x, y) for x, y in pts]) for c, e, pts in items]


def rabbit(a, fg):
    dome = [(0, 768), (0, 540), (168, 540), (180, 465), (215, 380), (260, 320), (320, 283), (385, 270), (450, 283),
            (510, 320), (555, 380), (595, 465), (610, 540), (768, 540), (768, 768)]
    ears = mirrored([("snow", "line", oval(292, 262, 60, 108, -.16)), ("pink", None, oval(292, 262, 28, 76, -.16))])
    return keep_head(a, fg, dome, ears)


def guinea(a, fg):
    head = [(175, 630), (168, 480), (180, 380), (212, 285), (268, 208), (338, 186), (338, 110), (448, 110), (448, 186),
            (510, 208), (566, 285), (592, 380), (604, 480), (596, 630)]
    a, fg = keep_head(a, fg, head, [])
    a, _ = shapes(a, fg, [("orange", None, [(180, 250), (265, 225), (250, 330), (205, 420), (200, 520), (180, 530), (172, 420)]),
                         ("brown_d", None, [(590, 250), (505, 225), (525, 330), (570, 420), (575, 520), (596, 530), (600, 420)])])
    petal = [(262, 232), (200, 222), (138, 258), (98, 322), (86, 384), (116, 402), (172, 382), (222, 330), (262, 266)]
    inner = [(232, 250), (188, 250), (142, 286), (116, 346), (122, 376), (164, 362), (206, 318), (236, 272)]
    a, fg = shapes(a, fg, [("brown", "line", petal), ("rose", None, inner)])
    return shapes(a, fg, [("brown_d", "line", [(768 - x, y) for x, y in petal]), ("rose", None, [(768 - x, y) for x, y in inner])])


def prairie(a, fg):
    skull = [(0, 768), (0, 440), (130, 430), (150, 340), (188, 262), (245, 212), (320, 196), (450, 196), (525, 212),
             (582, 262), (620, 340), (640, 430), (768, 440), (768, 768)]
    ears = mirrored([("tan", "line", oval(172, 262, 40, 34, -.6)), ("brown", None, oval(172, 264, 18, 15, -.6))])
    a = a.copy()
    for x0, x1 in ((0, 292), (478, 768)):   # fur over what is left of the old ears
        a[:345, x0:x1][fg[:345, x0:x1]] = PAL["tan_l"]
    a, fg = keep_head(a, fg, skull, ears)
    fur = "tan_l"
    a, fg2 = shapes(a, fg, [(fur, None, [(205, 330), (262, 235), (330, 210), (445, 210), (515, 235), (565, 330), (560, 425), (215, 425)]),
                           ("peach", None, [(420, 420), (478, 420), (492, 505), (446, 520), (440, 450)])])
    return a, fg


def chipmunk(a, fg):
    a = np.zeros_like(a)
    a[:] = BLUE
    none = np.zeros_like(fg)
    ears = mirrored([("chip", "line", oval(232, 222, 62, 68, -.3)), ("pink", None, oval(232, 228, 30, 36, -.3))])
    head = [(384, 196), (465, 205), (535, 245), (575, 320), (590, 395), (650, 462), (668, 535), (628, 598), (520, 632),
            (384, 642), (248, 632), (140, 598), (100, 535), (118, 462), (178, 395), (193, 320), (233, 245), (303, 205)]
    a, fg = shapes(a, none, ears + [("chip", "line", head)])
    face = [("cream", None, oval(384, 565, 180, 70)), ("cream", None, oval(232, 540, 105, 68)), ("cream", None, oval(536, 540, 105, 68)),
            ("brown_d", None, [(360, 202), (408, 202), (400, 345), (368, 345)])]
    side = [("cream", None, [(305, 352), (262, 325), (190, 338), (132, 420), (170, 420), (215, 378), (262, 362)]),
            ("brown_d", None, [(222, 404), (188, 392), (112, 462), (108, 512), (160, 474), (224, 436)])]
    return shapes(a, fg, face + mirrored(side))


def mouse(a, fg):
    a = np.zeros_like(a)
    a[:] = BLUE
    none = np.zeros_like(fg)
    ears = mirrored([("red", "line", oval(210, 255, 104, 108)), ("pink", None, oval(210, 258, 72, 76))])
    head = [(384, 232), (462, 248), (518, 305), (535, 385), (530, 455), (488, 520), (430, 585), (384, 605), (338, 585),
            (280, 520), (238, 455), (233, 385), (250, 305), (306, 248)]
    a, fg = shapes(a, none, ears + [("red", "line", head)])
    return shapes(a, fg, [("snow", None, [(244, 462), (300, 455), (350, 480), (384, 450), (418, 480), (468, 455), (524, 462),
                                         (488, 516), (430, 578), (384, 596), (338, 578), (280, 516)])])


def hedgehog(a, fg):
    cover = [(150, 228), (240, 228), (268, 262), (262, 292), (232, 335), (172, 368), (146, 330)]
    a, fg = shapes(a, fg, mirrored([("brown_d", None, cover)]) + spikes(fg))
    ear = [("cream", "line", oval(226, 338, 34, 36)), ("pink", None, oval(228, 342, 15, 17)),
           ("brown_d", None, [(178, 318), (214, 282), (228, 316), (258, 290), (262, 330), (238, 312), (206, 322)])]
    return shapes(a, fg, mirrored(ear))


def shrew(a, fg):
    return shapes(a, fg, [("mole", None, [(300, 415), (352, 432), (372, 492), (300, 530), (190, 588), (132, 622), (108, 596), (196, 500), (262, 448)]),
                         ("mole_d", None, [(372, 492), (300, 530), (190, 588), (200, 566), (300, 505), (352, 462)]),
                         ("mole_l", None, [(300, 428), (322, 445), (240, 500), (170, 556), (222, 490), (270, 448)])])


def capybara(a, fg):
    a, fg = a.copy(), fg.copy()
    fg[:250, 270:506] = False
    a[:250, 270:506] = BLUE
    crown = [(258, 262), (270, 236), (330, 229), (446, 229), (506, 236), (518, 262)]
    a, fg = shapes(a, fg, [("tan_l", None, crown)])
    im = Image.fromarray(a.astype(np.uint8)).copy()
    ImageDraw.Draw(im).line(crown, fill=PAL["line"], width=14, joint="curve")
    a = np.array(im).astype(int)
    a, fg = shapes(a, fg, [("orange", "line", oval(388, 220, 66, 66)), ("gold", None, oval(378, 208, 46, 44)),
                           ("cream", None, oval(362, 194, 13, 11))])
    return shapes(a, fg, [("green_d", None, [(380, 162), (390, 126), (404, 128), (394, 164)]),
                          ("green", "green_d", [(398, 148), (420, 122), (468, 118), (456, 146), (424, 158)])])


def oval(x, y, rx, ry, ang=0):
    t = np.linspace(0, 2 * np.pi, 24, endpoint=False)
    c, s = np.cos(ang), np.sin(ang)
    return [(x + rx * np.cos(v) * c - ry * np.sin(v) * s, y + rx * np.cos(v) * s + ry * np.sin(v) * c) for v in t]


def wheat():
    out = [("tan_d", "line", [(228, 292), (246, 288), (222, 190), (204, 194)])]
    for x, y, ang in ((168, 268, .7), (250, 245, -.7), (158, 212, .7), (236, 190, -.7), (192, 158, 0)):
        out.append(("gold", "line", oval(x, y, 33, 50, ang)))
    return out


def spikes(fg):
    """tips all around the upper three quarters of the hedgehog"""
    ys, xs = np.nonzero(fg)
    cx, cy = (xs.min() + xs.max()) / 2, (ys.min() + ys.max()) / 2
    ang = np.arctan2(ys - cy, xs - cx)
    rad = np.hypot(xs - cx, ys - cy)
    out = []
    for deg in range(-205, 26, 23):
        t = np.radians(deg)
        near = np.abs(np.angle(np.exp(1j * (ang - t)))) < .05
        r = rad[near].max()
        pt = lambda a, k: (cx + k * np.cos(a), cy + k * np.sin(a))
        out.append(("brown_d", None, [pt(t - .19, r - 40), pt(t, r + 42), pt(t + .19, r - 40)]))
    return out


def stripes():
    """chipmunk cheek stripes through the eyes: cream, dark, cream"""
    out = []
    for sx in (-1, 1):
        f = lambda x, y: (370 + sx * x, y)
        for col, pts in (("cream", [(150, 370), (255, 388), (250, 415), (148, 397)]),
                         ("brown_d", [(146, 397), (262, 420), (255, 462), (146, 432)]),
                         ("cream", [(146, 432), (252, 462), (240, 488), (146, 462)])):
            out.append((col, None, [f(*q) for q in pts]))
    return out


ART = {
    "hedgehog": dict(src="hedgehog-r3-3", eyes=[(287, 434), (486, 434)], face=520, crown=70, nose=(386, 501, 30, "eye"), build=hedgehog),
    "mouse": dict(src="mouse-r8-2", eyes=[(279, 420), (471, 423)], face=500, crown=250, nose=(376, 500, 22, "rose"), honey=True,
                  keep="honey honey_l", whiskers=True, keep_eyes=True),
    "chipmunk": dict(src="chipmunk-r8-1", eyes=[(240, 393), (471, 393)], face=500, crown=200, keep="chip", keep_eyes=True),
    "shrew": dict(src="shrew-r2-2", eyes=[(229, 411), (429, 413)], face=470, crown=238, soften=True),
    "chinchilla": dict(src="chinchilla-r6-5", eyes=[(269, 411), (483, 411)], face=520, crown=185),
    "guinea": dict(src="guinea-r5-7", eyes=[(265, 381), (486, 381)], face=470, crown=190, build=guinea),
    "prairie": dict(src="prairie-r3-2", eyes=[(260, 370), (488, 370)], face=500, crown=200, build=prairie, dark_nose=(373, 478, 56, 30)),
    "rabbit": dict(src="rabbit-r1-2", eyes=[(286, 464), (486, 464)], face=450, crown=275, build=rabbit, limit=.073),
    "capybara": dict(src="capybara-r5-5", eyes=[(252, 387), (505, 387)], face=500, crown=235, lid=True, build=capybara, limit=.077),
}


def prepare(spec):
    a, fg = load(spec["src"], spec["eyes"][1])
    a = a.copy()
    y, x = np.mgrid[0:768, 0:768]
    for ex, ey in ([] if spec.get("keep_eyes") else spec["eyes"]):    # paint the generated eyes out with the fur around them
        d = ((x - ex) / OLD_EYE[0]) ** 2 + ((y - ey) / OLD_EYE[1]) ** 2
        ring = (d > 1.35) & (d < 2.1)
        col = a[ring][a[ring].sum(1) > 200]
        a[d <= 1.3] = np.median(col, 0)
    if "nose" in spec:
        nx, ny = spec["nose"][:2]
        d = ((x - nx) / 62.0) ** 2 + ((y - ny - 22) / 55.0) ** 2
        ring = (d > 1.05) & (d < 1.7)
        a[d <= 1] = np.median(a[ring][a[ring].sum(1) > 380], 0)
    if spec.get("warm"):                    # charcoal stripes -> warm dark brown
        a[(a.sum(2) < 330) & (abs(a[..., 0] - a[..., 2]) < 35)] = PAL["brown_d"]
    banned = [K[k] for k in ("mole", "mole_d", "mole_l", "grey", "grey_d", "grey_l")]
    greens = [K["green"], K["green_d"]]
    if not spec["src"].startswith("capybara"):
        banned_all = greens
    else:
        banned_all = []
    if spec.get("honey"):                   # mouse: golden orange, not the hamster's yellow
        for c, to in (("gold_l", "honey_l"), ("gold", "honey")):
            a[quant(a) == K[c]] = PAL[to]
        ears = (y < 340) & (a[..., 0] > 235) & (a[..., 1] > 140) & (a[..., 1] < 222) & (a[..., 2] > 135)
        a[ears] = PAL["pink"]
    if spec.get("soften"):                  # shrew: the dark line where the nose leaves the face, one tone lighter
        root = (((x - 232) / 52.0) ** 2 + ((y - 452) / 46.0) ** 2 <= 1) & (a.sum(2) < 260) & (((x - 229) / 36.0) ** 2 + ((y - 411) / 42.0) ** 2 > 1)
        a[root] = PAL["mole_d"]
    if "build" in spec:
        a, fg = spec["build"](a, fg)
    idx = quant(a)
    if spec["src"].split("-")[0] != "chinchilla" and spec["src"].split("-")[0] != "shrew":
        keep = np.array([i for i in range(len(RGB)) if i not in banned + banned_all + [K[k] for k in ("red", "chip", "honey", "honey_l") if k not in spec.get("keep", "").split()]])
        idx = keep[((a[..., None, :] - RGB[keep][None, None]) ** 2 * np.array([3, 4, 2])).sum(-1).argmin(-1)]
    idx[idx == K["eye"]] = K["line"]
    body = erode(fg, 1)
    for _ in range(11):                     # strip the generated outline; ours is added at dot size
        body &= ~(shift(~body, 1, 0) | shift(~body, -1, 0) | shift(~body, 0, 1) | shift(~body, 0, -1)) | (idx != K["line"])
    eyes, crown = spec["eyes"], spec["crown"]
    if "squash" in spec:                    # shorter (still long) ears so the rabbit's skull stays near the middle
        s, cut = spec["squash"], crown
        top = int(np.argwhere(body)[:, 0].min())
        new_top = int(cut - (cut - top) * s)
        rows = np.arange(768)
        src = np.where(rows >= cut, rows, np.clip(top + (rows - new_top) / s, 0, 767).astype(int))
        keep = (rows >= new_top)[:, None]
        idx, body = idx[src], body[src] & keep
    return idx, body, eyes, crown


ORDER = ["hedgehog", "mouse", "hamster", "chipmunk", "shrew", "chinchilla", "guinea", "prairie", "rabbit", "capybara"]
PASTEL = [(206, 190, 240), (255, 184, 172), (182, 230, 206), (255, 226, 140), (190, 214, 244),
          (255, 196, 150), (156, 214, 226), (244, 168, 196), (186, 220, 140), (255, 208, 96)]


# ---------------- coin ----------------
def rimw(n):
    return max(2, round(n * .03))


def inner_r(n):
    return n / 2 - 2 - rimw(n)


def coin_base(i):
    n = DIAM[i]
    img = np.zeros((n, n, 4), np.uint8)
    y, x = np.mgrid[0:n, 0:n] + .5 - n / 2

    def put(m, c):
        img[m] = (*c, 255)
    R, r = n / 2, inner_r(n)
    put(disc(n, R), PAL["line"])
    body = disc(n, R - 2)
    put(body, (255, 244, 218))
    put(body & (x + y > R * .55), (232, 204, 164))
    put(body & (x + y < -R * .55) & ~disc(n, R - 2 - max(1, rimw(n) * .55)), (255, 254, 244))
    fld = disc(n, r)
    put(fld, PASTEL[i])
    put(fld & ((x - r * .07) ** 2 + (y - r * .09) ** 2 > (r * .98) ** 2) & (x + y < r * .2), tuple(int(v * .9) for v in PASTEL[i]))
    return img


# ---------------- picture -> dots ----------------
def render(idx, body, n, s, ox, oy):
    """n x n palette image: picture scaled by s, picture point (ox, oy) at the coin centre; majority colour per dot"""
    side = n / s
    box = (ox - side / 2, oy - side / 2, ox + side / 2, oy + side / 2)

    def cov(m):
        return np.array(Image.fromarray(m.astype(np.float32), "F").transform((n * 8, n * 8), Image.EXTENT, box, Image.NEAREST)
                        .resize((n, n), Image.BOX))
    present = np.unique(idx[body])
    stack = np.stack([cov(body & (idx == c)) * (1.5 if c == K["line"] else 1.0) for c in present])
    total = cov(body)
    mask = total >= .5
    out = present[stack.argmax(0)]
    return out, mask


def placed(idx, body, crown, n, gap, limit=.079):
    """largest scale with equal space above and below, centred left-right, all dots (with 2-dot outline) inside"""
    ys, xs = np.nonzero(body)
    x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    ox, oy = (x0 + x1) / 2, (y0 + y1) / 2
    lo, hi = .02, 1.0
    yy, xx = np.mgrid[0:n, 0:n] + .5 - n / 2
    rr = np.sqrt(xx * xx + yy * yy)
    for _ in range(14):
        s = (lo + hi) / 2
        _, m = render(idx, body, n, s, ox, oy)
        full = dilate(m, 2)
        head_off = s * ((crown + y1) / 2 - oy) / n
        ok = rr[full].max() + .5 <= inner_r(n) - gap and head_off <= limit
        lo, hi = (s, hi) if ok else (lo, s)
    return lo, ox, oy


def despeckle(out, mask):
    """a dot unlike all four neighbours takes the most common neighbour"""
    nb = np.stack([np.roll(out, s, a) for s, a in ((1, 0), (-1, 0), (1, 1), (-1, 1))])
    lonely = mask & (nb != out).all(0) & (out != K["line"])
    for y, x in zip(*np.nonzero(lonely)):
        v = nb[:, y, x]
        out[y, x] = np.bincount(v).argmax()
    return out


def eye_stamp(rgba, cx, cy, w, h, lid):
    """the one eye of the set: dark oval, one white glint upper left"""
    x0, y0 = int(round(cx - w / 2)), int(round(cy - h / 2))
    y, x = np.mgrid[0:h, 0:w] + .5
    m = ((x - w / 2) / (w / 2)) ** 2 + ((y - h / 2) / (h / 2)) ** 2 <= 1.08
    if lid:
        m &= y > h * .13
    g = max(1, round(w * .36))
    gx, gy = max(0, round(w * .2)), max(1 if w > 3 else 0, round(h * (.24 if lid else .17)))
    reg = rgba[y0:y0 + h, x0:x0 + w]
    reg[m] = (*PAL["eye"], 255)
    spot = np.ones((g, g), bool)
    if g >= 4:
        spot[0, 0] = spot[0, -1] = spot[-1, 0] = spot[-1, -1] = False
    reg[gy:gy + g, gx:gx + g][spot] = (*PAL["white"], 255)


def blush_stamp(rgba, mask, cx, cy, rx, ry):
    n = rgba.shape[0]
    y, x = np.mgrid[0:n, 0:n] + .5
    m = mask & (((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1)
    for c, to in (("snow", (255, 214, 200)), ("cream", (255, 206, 170)), ("cshade", (255, 196, 160)), ("fog", (250, 206, 204)),
                  ("grey_l", (240, 190, 190))):
        m2 = m & (rgba[..., :3] == PAL[c]).all(-1)
        rgba[m2] = (*to, 255)
    other = m & ~(rgba[..., :3] == PAL["line"]).all(-1) & (rgba[..., :3].astype(int).sum(-1) > 330)
    soft = np.array((255, 160, 130))
    done = np.zeros_like(other)
    for c, to in (("snow", 0), ("cream", 0), ("cshade", 0), ("fog", 0), ("grey_l", 0)):
        done |= m
    rest = other & np.isin(quant(rgba[..., :3]), [K[k] for k in ("gold", "gold_l", "honey", "honey_l", "tan", "tan_l", "sand", "rust", "mole", "mole_l", "orange", "peach")])
    rgba[rest, :3] = (rgba[rest, :3] * .45 + soft * .55).astype(np.uint8)


def finish(out, mask):
    """palette dots + the shared 2-dot outline"""
    n = out.shape[0]
    out = despeckle(out, mask)
    full = dilate(mask, 2)
    rgba = np.zeros((n, n, 4), np.uint8)
    rgba[full] = (*PAL["line"], 255)
    rgba[mask, :3] = RGB[out[mask]]
    return rgba


HEAD_OFF = {}


def animal(i):
    name, n = ORDER[i], DIAM[i]
    gap = 2 if i >= 6 else 1
    if name == "hamster":
        return hamster(n)
    spec = ART[name]
    idx, body, eyes, crown = prepare(spec)
    s, ox, oy = placed(idx, body, crown, n, gap + (i >= 6) + .4 * (i == 1), spec.get("limit", .079))
    out, mask = render(idx, body, n, s, ox, oy)
    if spec.get("clean"):                   # no one-dot nubs beside the long ears
        mask &= dilate(erode(mask, 4), 5)
    to = lambda x, y: (n / 2 + (x - ox) * s, n / 2 + (y - oy) * s)
    rgba = finish(out, mask)
    w = max(3, int(round(.108 * spec["face"] * s)))
    h = max(4, int(round(w * 1.18)))
    for k, (ex, ey) in enumerate(eyes):
        px, py = to(ex, ey)
        side = -1 if k == 0 else 1
        if name != "shrew" or k == 1:
            blush_stamp(rgba, mask, px + side * w * .75, py + h * 1.25, max(2, w * .95), max(1.2, w * .6))
    if "dark_nose" in spec:
        cx, cy, rx, ry = spec["dark_nose"]
        px, py = to(cx, cy)
        yy, xx = np.mgrid[0:n, 0:n] + .5
        rgba[((xx - px) / (rx * s)) ** 2 + (((yy - py) / (ry * s)) ** 2) <= 1] = (*PAL["eye"], 255)
    for ex, ey in eyes:
        eye_stamp(rgba, *to(ex, ey), w, h, spec.get("lid", False))
    if spec.get("whiskers"):                # two short ones each side, dot by dot
        ex, ey = spec["eyes"][0]
        xs_ = np.nonzero(mask)[1]
        y0 = int(round(to(ex, ey)[1])) + h
        for row, slope in ((y0 + 1, 0), (y0 + 4, 1)):
            cols = np.nonzero(mask[min(row, n - 1)])[0]
            for edge_x, out_ in ((cols.min(), -1), (cols.max(), 1)):
                for k_ in range(-4, 4):
                    xx_, yy_ = edge_x + out_ * k_, row + (slope if k_ > -1 else 0)
                    rgba[yy_, xx_] = (*PAL["brown"], 255)
    if "nose" in spec:                      # nose and smile dot by dot
        cx, cy, r, col = spec["nose"]
        px, py = to(cx, cy)
        nw, nh = max(2, round(2 * r * s * 1.2)), max(2, round(2 * r * s * .9))
        nw += (nw % 2) != (n % 2)
        x0, y0 = int(round(px - nw / 2)), int(round(py - nh / 2))
        rgba[y0:y0 + nh, x0:x0 + nw] = (*PAL[col], 255)
        for dx in (0, nw - 1):
            if nw > 3:
                rgba[y0 + nh - 1, x0 + dx] = rgba[y0 + nh, x0 + dx]
        half = nw // 2
        my = int(round(to(cx, cy + 45)[1]))
        mid = x0 + half
        rgba[y0 + nh:my, mid - 1:mid + 1] = (*PAL["line"], 255)
        span = max(2, round(half * 1.2))
        rgba[my, mid - span:mid + span] = (*PAL["line"], 255)
        for x in (mid - span - 1, mid + span):
            rgba[my - 1, x] = (*PAL["line"], 255)
    ys, xs = np.nonzero(rgba[..., 3])
    dx, dy = (n - xs.min() - xs.max() - 1) // 2, (n - ys.min() - ys.max() - 1) // 2
    head = (to(0, crown)[1] + ys.max() + 1) / 2 + dy
    HEAD_OFF[name] = (head - n / 2) / n
    return np.roll(rgba, (dy, dx), (0, 1))


def hamster(n):
    """the hero's own head, cut from the game sprite at its native dots"""
    a = np.array(HERO)
    h, w = a.shape[:2]
    y, x = np.mgrid[0:h, 0:w] + .5
    m = (a[..., 3] > 128) & ((y <= 37) | (((x - 34) / 29.0) ** 2 + ((y - 29) / 17.0) ** 2 <= 1)) & (y <= 46)
    lum = a[..., :3].astype(int).sum(-1)
    brow = m & (y > 16) & (y < 22) & (x > 14) & (x < 46) & (lum < 420)      # no brows on any coin
    a[brow, :3] = PAL["gold"]
    cut = m & ~erode(m, 2) & (y > 36)
    a[cut, :3] = PAL["line"]
    ys, xs = np.nonzero(m)
    crop = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1].copy()
    cm = m[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    crop[~cm] = 0
    crop[cm, 3] = 255
    ch, cw = cm.shape
    img = np.zeros((n, n, 4), np.uint8)
    y0, x0 = (n - ch) // 2, (n - cw) // 2
    img[y0:y0 + ch, x0:x0 + cw] = crop
    return img


# ---------------- files ----------------
def main():
    for i, n in enumerate(DIAM):
        a = animal(i)
        base = coin_base(i)
        m = a[..., 3] > 0
        base[m] = a[m]
        c = Image.fromarray(base, "RGBA")
        assert c.size == (n, n) and c.getpixel((0, 0))[3] == 0
        c.save(OUT / f"coin{i:02}.png")


if __name__ == "__main__":
    main()
