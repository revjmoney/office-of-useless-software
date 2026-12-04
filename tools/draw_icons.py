# Draws the Windows 95 style icons for every Office of Useless Software program.
# Needs Python and Pillow. Usage: draw_icons.py <out folder> [preview.png]
# Each icon is drawn once on a 32 x 32 pixel grid with hard edges. The .ico holds 16, 32, 48, 64, 128 and 256:
# big sizes are the 32 grid blown up pixel for pixel, 16 is drawn down from it, 48 is 16 tripled.
import os
import sys
from PIL import Image, ImageDraw

K, W, LG, DG = (0, 0, 0), (255, 255, 255), (192, 192, 192), (128, 128, 128)
R, DR, Y, DY = (255, 0, 0), (128, 0, 0), (255, 255, 0), (128, 128, 0)
G, DGN, C, TL = (0, 255, 0), (0, 128, 0), (0, 255, 255), (0, 128, 128)
B, N, M, P = (0, 0, 255), (0, 0, 128), (255, 0, 255), (128, 0, 128)
BR, TN = (128, 64, 0), (192, 128, 64)   # the two 256-color extras: cardboard and brass shadow


class Pad:
    def __init__(self):
        self.im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)

    def box(self, x0, y0, x1, y1, fill=None, line=None):
        self.d.rectangle((x0, y0, x1, y1), fill=fill, outline=line)

    def bevel(self, x0, y0, x1, y1, face=LG):
        # raised Windows 95 button: black rim, white top left, gray bottom right
        self.box(x0, y0, x1, y1, face, K)
        self.d.line((x0 + 1, y0 + 1, x1 - 1, y0 + 1), W); self.d.line((x0 + 1, y0 + 1, x0 + 1, y1 - 1), W)
        self.d.line((x0 + 1, y1 - 1, x1 - 1, y1 - 1), DG); self.d.line((x1 - 1, y0 + 1, x1 - 1, y1 - 1), DG)

    def line(self, pts, c, w=1):
        self.d.line(pts, c, w)

    def poly(self, pts, fill=None, line=None):
        self.d.polygon(pts, fill=fill, outline=line)

    def oval(self, x0, y0, x1, y1, fill=None, line=None):
        self.d.ellipse((x0, y0, x1, y1), fill=fill, outline=line)

    def px(self, c, *pts):
        for x, y in pts:
            self.im.putpixel((x, y), c + (255,))

    def text(self, x, y, rows, c):
        # rows: strings of '#' and '.'
        for j, r in enumerate(rows):
            for i, ch in enumerate(r):
                if ch == "#": self.px(c, (x + i, y + j))

    def shadow(self):
        # Windows 95 drop shadow: the shape again in dark gray, one pixel down and right, behind
        s = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
        a = self.im.split()[3]
        s.paste((128, 128, 128, 255), (1, 1), a.crop((0, 0, 31, 31)))
        s.alpha_composite(self.im)
        self.im = s
        self.d = ImageDraw.Draw(self.im)


DIGITS = {
    "0": ["###", "#.#", "#.#", "#.#", "###"], "5": ["###", "#..", "###", "..#", "###"],
    "7": ["###", "..#", ".#.", ".#.", ".#."], "1": [".#.", "##.", ".#.", ".#.", "###"],
}


def bigletters(p):
    p.bevel(2, 3, 28, 28)
    p.box(5, 6, 25, 24, LG)                       # dished top of the key
    p.line((5, 6, 25, 6), DG); p.line((5, 6, 5, 24), DG)
    p.text(8, 10, ["..###..", ".##.##.", "##...##", "##...##", "##...##", "#######", "##...##", "##...##", "##...##", "##...##"], K)
    p.box(19, 9, 23, 11, R, K)                    # Caps Lock light, on
    p.px(W, (20, 10))
    p.shadow()


def quillington(p):
    # fountain pen lying corner to corner, nib bottom left, with his top hat on the cap
    p.poly([(4, 27), (9, 19), (12, 22)], Y, K)            # gold nib
    p.line((5, 26, 9, 22), K)                             # nib slit
    p.px(K, (8, 22))
    p.poly([(10, 19), (23, 6), (27, 10), (14, 23)], N, K)  # barrel
    p.line((12, 19, 23, 8), B)                            # shine
    p.poly([(13, 16), (15, 14), (19, 18), (17, 20)], Y, K)  # gold band
    p.box(22, 1, 29, 3, K)                                # hat crown
    p.box(23, 0, 28, 1, K)
    p.box(20, 4, 31, 5, K)                                # brim
    p.line((23, 3, 28, 3), R)                             # hat band
    p.px(C, (3, 29), (2, 30))                             # ink drop
    p.px(B, (3, 30))
    p.shadow()


def gravity(p):
    # a Windows 95 monitor, upside down: stand on top, title bar at the bottom of the screen
    p.box(11, 0, 20, 2, LG, K)                            # stand base
    p.box(14, 3, 17, 5, DG, K)                            # neck
    p.bevel(1, 6, 30, 29)                                 # case
    p.box(4, 9, 27, 25, TL, K)                            # screen, teal desktop
    p.box(7, 12, 24, 22, W, K)                            # window
    p.box(8, 19, 23, 21, N)                               # its title bar, now at the bottom
    p.px(W, (21, 20), (22, 20))
    p.line((9, 14, 18, 14), DG); p.line((9, 16, 15, 16), DG)
    p.px(G, (6, 27))                                      # power light, top left now
    p.shadow()


def grief(p):
    # Recycle Bin wire basket with a funeral wreath on the front
    p.poly([(5, 6), (27, 6), (24, 30), (8, 30)], W, K)
    for x in range(8, 26, 3): p.line((x, 7, x + (16 - x) // 6, 29), DG)
    for y in (12, 18, 24): p.line((6, y, 26, y), DG)
    p.box(3, 3, 29, 6, LG, K)                             # rim
    p.line((4, 4, 28, 4), W)
    p.oval(9, 12, 23, 26, DGN, K)                         # wreath
    p.oval(12, 15, 20, 23, W, DGN)
    p.oval(13, 16, 19, 22, (0, 0, 0, 0))
    p.px(G, (11, 15), (21, 17), (10, 21), (22, 22), (14, 25), (18, 13))
    p.poly([(14, 22), (16, 25), (18, 22)], R, K)          # black-edged red bow
    p.box(15, 22, 17, 24, R)
    p.px(K, (16, 23))
    p.shadow()


def cursor(p):
    # the Windows arrow, wearing a license plate
    arrow = [(2, 1), (2, 20), (7, 15), (10, 22), (13, 21), (10, 14), (16, 14)]
    p.poly(arrow, W, K)
    p.bevel(11, 19, 31, 30, Y)                            # plate
    p.box(13, 21, 29, 28, Y)
    p.text(14, 22, ["###.###.###"], N); p.text(14, 22, [""], N)
    p.text(14, 22, DIGITS["5"], N); p.text(18, 22, DIGITS["0"], N); p.text(22, 22, DIGITS["0"], N)
    p.box(26, 22, 28, 26, R)                              # expired sticker
    p.shadow()


def lost(p):
    # a lost window and the claim tag tied to it
    p.box(1, 4, 21, 20, W, K)
    p.box(2, 5, 20, 7, N)
    p.px(W, (18, 6), (19, 6))
    p.line((3, 10, 15, 10), DG); p.line((3, 13, 12, 13), DG); p.line((3, 16, 14, 16), DG)
    p.line((16, 18, 22, 15), K)                           # string
    p.poly([(19, 14), (24, 11), (31, 25), (26, 28), (21, 25)], Y, K)   # manila tag
    p.poly([(20, 15), (24, 12), (25, 14)], DY)
    p.oval(22, 13, 24, 15, W, K)                          # eyelet
    p.text(24, 18, [".#.", "#.#", "..#", ".#.", "...", ".#."], R)   # ?
    p.line((22, 23, 28, 21), K)
    p.shadow()


def quiet(p):
    # a time clock at night, crescent moon behind
    for y in range(0, 15):                                # crescent moon
        for x in range(16, 32):
            inside = (x - 24) ** 2 + (y - 7) ** 2 <= 49
            bite = (x - 20) ** 2 + (y - 5) ** 2 <= 36
            if inside and not bite: p.px(Y, (x, y))
    edge = [(x, y) for y in range(15) for x in range(16, 32) if p.im.getpixel((x, y))[3] == 0
            and any(0 <= x + a < 32 and 0 <= y + b < 32 and p.im.getpixel((x + a, y + b))[:3] == Y and p.im.getpixel((x + a, y + b))[3]
                    for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    p.px(K, *edge)
    p.bevel(2, 8, 25, 31)                                 # time clock case
    p.oval(5, 11, 22, 28, W, K)                           # face
    for a, b in ((13, 12), (13, 27), (6, 19), (21, 19)): p.px(K, (a, b))
    p.line((13, 19, 13, 14), K); p.line((13, 19, 17, 21), K)   # ten past ... late
    p.px(R, (13, 19))
    p.text(24, 15, ["###", "..#", ".#.", "#..", "###"], N)     # z
    p.shadow()


def overtime(p):
    # a punched time card behind a mug of coffee
    p.box(10, 1, 28, 25, W, K)
    p.box(10, 1, 28, 4, C, K)
    for y in range(7, 23, 3): p.line((12, y, 26, y), DG)
    p.box(20, 13, 26, 19, None, R)                        # red OVERTIME stamp
    p.line((21, 14, 25, 18), R); p.line((25, 14, 21, 18), R)
    p.box(2, 16, 15, 30, W, K)                            # mug
    p.box(3, 17, 14, 19, BR)                              # coffee
    p.oval(14, 19, 19, 26, None, K); p.oval(15, 20, 18, 25, None, K)
    p.line((5, 23, 12, 23), N)
    p.px(DG, (5, 13), (6, 12), (5, 11), (9, 14), (10, 13), (9, 12), (10, 11))   # steam
    p.shadow()


def dispatch(p):
    # a parcel with string, and the bell that rings when it arrives
    p.poly([(2, 12), (16, 6), (30, 12), (16, 18)], TN, K)  # top
    p.poly([(2, 12), (16, 18), (16, 31), (2, 25)], BR, K)  # left side
    p.poly([(16, 18), (30, 12), (30, 25), (16, 31)], TN, K)
    p.line((9, 9, 23, 15), W); p.line((23, 9, 9, 15), W)  # string on top
    p.line((9, 15, 9, 28), W); p.line((23, 15, 23, 28), W)
    p.box(1, 6, 11, 7, DG, K)                             # delivery bell
    p.poly([(2, 6), (3, 3), (5, 1), (7, 1), (9, 3), (10, 6)], Y, K)
    p.box(5, 0, 7, 0, K)
    p.px(W, (4, 3), (4, 4))
    p.shadow()


def weights(p):
    # brass balance scale over a ruler
    p.line((16, 3, 16, 21), DY, 2)                        # post
    p.box(10, 20, 22, 22, Y, K)                           # foot
    p.line((4, 6, 28, 6), K, 2)                           # beam
    p.oval(14, 1, 18, 5, Y, K)                            # pivot
    p.line((5, 7, 2, 15), K); p.line((5, 7, 8, 15), K)
    p.line((27, 7, 24, 15), K); p.line((27, 7, 30, 15), K)
    p.poly([(1, 15), (9, 15), (7, 18), (3, 18)], Y, K)    # pans
    p.poly([(23, 15), (31, 15), (29, 18), (25, 18)], Y, K)
    p.px(R, (4, 14), (5, 14))                             # a capital letter being weighed
    p.box(1, 24, 30, 30, Y, K)                            # ruler
    for i, x in enumerate(range(3, 30, 3)): p.line((x, 25, x, 27 if i % 2 else 28), K)
    p.shadow()


def frontdesk(p):
    # Doris's service bell, and a ticket with your number
    p.box(2, 23, 25, 27, DG, K)                           # bell base
    p.line((3, 24, 24, 24), LG)
    p.poly([(4, 23), (5, 16), (8, 12), (13, 10), (18, 12), (21, 16), (22, 23)], Y, K)  # dome
    p.line((7, 16, 9, 13), W); p.px(W, (6, 18))
    p.box(12, 6, 14, 9, DG, K)                            # plunger
    p.box(10, 5, 16, 6, LG, K)
    p.bevel(19, 17, 31, 30, W)                            # take-a-number ticket
    p.box(21, 19, 29, 21, R)
    p.text(21, 23, DIGITS["7"], K); p.text(25, 23, DIGITS["1"], K)
    p.shadow()


ICONS = [
    ("BigLetters95", bigletters), ("Quillington", quillington), ("GravityCompliance", gravity),
    ("GriefCounseling", grief), ("CursorRegistration", cursor), ("LostAndFound", lost),
    ("QuietHours", quiet), ("OvertimeAuthorization", overtime), ("DispatchOffice", dispatch),
    ("WeightsAndMeasures", weights), ("FrontDesk", frontdesk),
]


def small(im):
    # 32 -> 16: each 2x2 block becomes one pixel. Dark outline pixels win, so edges stay crisp.
    out = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    for y in range(16):
        for x in range(16):
            blk = [im.getpixel((2 * x + i, 2 * y + j)) for j in (0, 1) for i in (0, 1)]
            solid = [c for c in blk if c[3] > 0]
            if len(solid) < 2: continue
            black = [c for c in solid if c[:3] == K]
            if len(black) >= 2: out.putpixel((x, y), (0, 0, 0, 255)); continue
            best = max(set(c[:3] for c in solid if c[:3] != K) or {K}, key=lambda c: sum(1 for s in solid if s[:3] == c))
            out.putpixel((x, y), best + (255,))
    return out


def ico(im, path):
    # Written by hand so 16 to 64 are plain bitmaps (Windows Forms reads those for the tray and windows)
    # and only 128 and 256 are PNG (Explorer's big views), which keeps each exe small.
    import io, struct
    s16 = small(im)
    imgs = [s16, im, s16.resize((48, 48), Image.NEAREST)] + [im.resize((n, n), Image.NEAREST) for n in (64, 128, 256)]
    blobs = []
    for i in imgs:
        n = i.width
        if n >= 128:
            b = io.BytesIO(); i.save(b, "PNG"); blobs.append(b.getvalue()); continue
        px = i.load()
        head = struct.pack("<IiiHHIIiiII", 40, n, n * 2, 1, 32, 0, 0, 0, 0, 0, 0)
        rows = b"".join(bytes(c for x in range(n) for c in (px[x, y][2], px[x, y][1], px[x, y][0], px[x, y][3])) for y in range(n - 1, -1, -1))
        stride = ((n + 31) // 32) * 4
        mask = b""
        for y in range(n - 1, -1, -1):
            bits = bytearray(stride)
            for x in range(n):
                if px[x, y][3] == 0: bits[x // 8] |= 0x80 >> (x % 8)
            mask += bytes(bits)
        blobs.append(head + rows + mask)
    out = struct.pack("<HHH", 0, 1, len(imgs))
    off = 6 + 16 * len(imgs)
    for i, b in zip(imgs, blobs):
        n = i.width % 256
        out += struct.pack("<BBBBHHII", n, n, 0, 0, 1, 32, len(b), off); off += len(b)
    open(path, "wb").write(out + b"".join(blobs))


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    drawn = []
    for name, f in ICONS:
        p = Pad(); f(p)
        ico(p.im, os.path.join(out, name + ".ico"))
        drawn.append((name, p.im))
    if len(sys.argv) > 2:
        cols = 4; cw, ch = 300, 230
        sheet = Image.new("RGB", (cols * cw, ((len(drawn) + cols - 1) // cols) * ch), TL)
        d = ImageDraw.Draw(sheet)
        for i, (name, im) in enumerate(drawn):
            x, y = (i % cols) * cw + 20, (i // cols) * ch + 14
            sheet.paste(im.resize((128, 128), Image.NEAREST), (x, y), im.resize((128, 128), Image.NEAREST))
            s = small(im)
            sheet.paste(im, (x + 150, y + 20), im)
            sheet.paste(s, (x + 150, y + 70), s)
            sheet.paste(s.resize((48, 48), Image.NEAREST), (x + 190, y + 60), s.resize((48, 48), Image.NEAREST))
            d.text((x, y + 140), name, fill=W)
        sheet.save(sys.argv[2])


if __name__ == "__main__":
    main()
