"""
THE RIDDLER - teaser trailer assembler.

  python Tools/make_trailer.py <footage_dir> <work_dir> <out.mp4>

footage_dir : frames filmed by the PlayMode "Trailer" tests (one folder per shot, 24 fps JPGs)
work_dir    : scratch folder for the finished frames and sound layers
out.mp4     : the trailer

Cuts land on the hits measured in the theme music (The Riddler > Analyze Trailer Music):
2-second pulses to 13.7 s, swell to 18.7 s, a hit every second to 34 s, drop at 35 s,
big hit at 36.7 s. Pictures, text and sound layers follow Docs/TRAILER_BLUEPRINT.md.
Encoding uses Windows' built-in media composer (Tools/encode_mp4.ps1), so no ffmpeg is needed.
"""
import array, glob, math, os, random, subprocess, sys, wave
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageEnhance, ImageChops

FPS, W, H = 24, 1920, 1080
TOTAL = 43.5
BAR = 138                              # 2.39:1 letterbox
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MUSIC = os.path.join(ROOT, "Assets", "_Project", "Resources", "Audio", "trailer_theme.mp3")
VO = os.path.join(ROOT, "Assets", "_Project", "Resources", "Dialogue", "Riddler", "GM_R01.wav")
FONTS = "C:/Windows/Fonts/"
GREEN = (63, 174, 90)
OFFWHITE = (236, 230, 218)
rng = random.Random(1947)


def font(name, size):
    return ImageFont.truetype(FONTS + name, size)


SERIF = lambda s: font("georgia.ttf", s)
MONO = lambda s: font("consola.ttf", s)
MONOB = lambda s: font("consolab.ttf", s)


def title_font(size):
    f = font("bahnschrift.ttf", size)
    try: f.set_variation_by_name("Bold Condensed")
    except Exception: pass
    return f


# ------------------------------------------------------------------ footage

class Shot:
    def __init__(self, folder):
        self.files = sorted(glob.glob(os.path.join(folder, "*.jpg")))
        self.cache = {}

    def frame(self, u):
        """u in 0..1 across the shot"""
        if not self.files: return Image.new("RGB", (W, H))
        i = min(len(self.files) - 1, max(0, int(u * (len(self.files) - 1))))
        if i not in self.cache:
            self.cache.clear()
            self.cache[i] = Image.open(self.files[i]).convert("RGB")
        return self.cache[i].copy()


SHOTS = {}


def shot(name):
    if name not in SHOTS: SHOTS[name] = Shot(os.path.join(FOOT, name))
    return SHOTS[name]


# ------------------------------------------------------------------ graphics (laptop-style screen inserts)

def screen_base():
    im = Image.new("RGB", (W, H), (6, 10, 8))
    d = ImageDraw.Draw(im)
    for y in range(0, H, 4): d.line([(0, y), (W, y)], fill=(9, 15, 11))     # scanlines
    return im, d


def insert_gps(u):
    im, d = screen_base()
    # street grid of Saddar
    for x in range(-200, W + 200, 140): d.line([(x + int(u * 40), 0), (x - 120 + int(u * 40), H)], fill=(20, 48, 30), width=2)
    for y in range(80, H, 120): d.line([(0, y), (W, y + 60)], fill=(20, 48, 30), width=2)
    cx, cy = W // 2 + 40, H // 2
    drop = max(0.0, 1 - u * 3)
    py = cy - int(drop * 260)
    r = 26 + int(10 * (1 - drop))
    if u > 0.33:
        rr = int((u - 0.33) * 900)
        d.ellipse([cx - rr, cy - rr * 0.4, cx + rr, cy + rr * 0.4], outline=GREEN, width=3)
    d.polygon([(cx, py + 70), (cx - r, py), (cx + r, py)], fill=GREEN)
    d.ellipse([cx - r, py - r, cx + r, py + r], fill=GREEN)
    d.ellipse([cx - 9, py - 9, cx + 9, py + 9], fill=(6, 10, 8))
    d.text((70, 170), "EXIF  GPSLatitude   24\u00b051'38.2\"N", font=MONO(40), fill=GREEN)
    d.text((70, 225), "      GPSLongitude  67\u00b001'47.9\"E", font=MONO(40), fill=GREEN)
    d.text((70, H - 230), "LOCATION RESOLVED", font=MONOB(46), fill=GREEN if u > 0.5 else (20, 60, 30))
    return im


def insert_hash(u):
    im, d = screen_base()
    r = random.Random(int(u * 30))
    f = MONO(34)
    for row in range(22):
        y = 150 + row * 36
        line = "".join(r.choice("0123456789abcdef") for _ in range(64))
        col = GREEN if row == 11 else (24, 80, 40)
        d.text((150, y), line, font=f, fill=col)
    d.text((150, 110), "sha256 --verify evidence_07.bin", font=MONOB(36), fill=GREEN)
    return im


def insert_cipher(u):
    im, d = screen_base()
    target = "THE CITY IS THE BOARD"
    r = random.Random(int(u * 40))
    shown = ""
    for i, c in enumerate(target):
        if c == " " or u * 1.6 > (i + 1) / len(target): shown += c
        else: shown += r.choice("ABCDEFGHIJKLMNOPQRSTUVWXYZ#%&")
    f = MONOB(92)
    tw = d.textlength(shown, font=f)
    d.text(((W - tw) / 2, H / 2 - 60), shown, font=f, fill=GREEN)
    d.text((150, 230), "CIPHER  //  shift = ?", font=MONO(38), fill=(30, 100, 50))
    return im


def insert_speaker(u):
    im, d = screen_base()
    mid = H // 2
    for x in range(0, W, 6):
        a = math.sin(x * 0.02 + u * 30) * math.sin(x * 0.0031 + 1) * (120 + 100 * math.sin(u * 9))
        d.line([(x, mid - abs(a)), (x, mid + abs(a))], fill=GREEN if abs(x - W / 2) < 600 else (20, 70, 35))
    d.text((150, 210), "AUDIO MESSAGE  //  SENDER: UNKNOWN", font=MONO(38), fill=GREEN)
    return im


def insert_export(u):
    im, d = screen_base()
    files = ["R01_photo.jpg", "R02_letter.txt", "R03_capture.pcap", "R04_stego.png", "R05_archive.zip",
             "R06_hashes.txt", "R07_auth.log", "R08_keypair.pub", "R09_timeline.csv", "R10_memory.dmp"]
    d.text((150, 180), "C:\\Users\\Detective\\Documents\\The Riddler\\Run_7741\\", font=MONOB(38), fill=GREEN)
    n = min(len(files), int(u * 14) + 1)
    for i in range(n):
        d.text((190, 260 + i * 56), "+  " + files[i], font=MONO(40), fill=GREEN if i == n - 1 else (30, 110, 55))
    return im


def insert_counter(u):
    im = Image.new("RGB", (W, H), (4, 5, 7))
    d = ImageDraw.Draw(im)
    f = MONO(58)
    d.text((300, 420), "CASE 11/2026  -  RUN 1", font=f, fill=(150, 150, 150))
    d.text((300, 520), "RIDDLES SOLVED  1/20", font=MONOB(86), fill=OFFWHITE)
    return im


def card_death(u):
    im = Image.new("RGB", (W, H), (40, 0, 0) if u < 0.5 else (14, 0, 0))
    d = ImageDraw.Draw(im)
    f = title_font(110)
    t = "THE INVESTIGATION ENDS HERE"
    tw = d.textlength(t, font=f)
    d.text(((W - tw) / 2, H / 2 - 80), t, font=f, fill=(230, 40, 40))
    return im


# ------------------------------------------------------------------ finishing

def grade(im, warm=False):
    im = ImageEnhance.Contrast(im).enhance(1.08)
    if warm: return im
    r, g, b = im.split()
    b = b.point(lambda v: min(255, int(v * 1.04 + 4)))
    r = r.point(lambda v: int(v * 0.97))
    return Image.merge("RGB", (r, g, b))


GRAIN = [Image.effect_noise((W // 2, H // 2), 40).resize((W, H)).convert("RGB") for _ in range(6)]


def finish(im, t, grain=True):
    if grain:
        im = ImageChops.add(im, GRAIN[int(t * FPS) % 6].point(lambda v: v // 9), 1.0, -14)
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, BAR], fill=(0, 0, 0)); d.rectangle([0, H - BAR, W, H], fill=(0, 0, 0))
    return im


def caption(im, text, alpha=1.0, y=None, size=58, color=OFFWHITE, f=None):
    if alpha <= 0: return im
    f = f or SERIF(size)
    layer = Image.new("RGBA", im.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    tw = d.textlength(text, font=f)
    y = y if y is not None else H - BAR - 150
    d.text(((W - tw) / 2 + 2, y + 3), text, font=f, fill=(0, 0, 0, int(200 * alpha)))
    d.text(((W - tw) / 2, y), text, font=f, fill=color + (int(255 * alpha),))
    return Image.alpha_composite(im.convert("RGBA"), layer).convert("RGB")


def text_card(text, u, size=78):
    im = Image.new("RGB", (W, H), (0, 0, 0))
    a = min(1.0, u * 6)
    return caption(im, text, a, y=H / 2 - size * 0.7, size=size)


def punch(im, u, amount=0.05):
    """zoom punch on a hit: starts scaled up, settles"""
    k = 1 + amount * max(0.0, 1 - u * 5)
    if k <= 1.0005: return im
    w, h = int(W * k), int(H * k)
    big = im.resize((w, h), Image.BILINEAR)
    return big.crop(((w - W) // 2, (h - H) // 2, (w - W) // 2 + W, (h - H) // 2 + H))


def flash(im, u, strength=0.55):
    a = strength * max(0.0, 1 - u * 8)
    return Image.blend(im, Image.new("RGB", im.size, (255, 255, 255)), a) if a > 0 else im


def fade(im, a):
    return Image.blend(Image.new("RGB", im.size), im, max(0.0, min(1.0, a)))


# ------------------------------------------------------------------ the edit (seconds, matched to the music)

def footage(name, warm=False, blur=0):
    def f(u):
        im = shot(name).frame(u)
        if blur: im = im.filter(ImageFilter.GaussianBlur(blur))
        return grade(im, warm)
    return f


EDIT = [
    # start, end, picture(u), caption, options
    (0.0, 0.7, lambda u: Image.new("RGB", (W, H)), None, {}),
    (0.7, 2.7, footage("menu_sky"), None, {"fadein": 0.6}),
    (2.7, 4.7, footage("open_window"), "Karachi never sleeps.", {}),
    (4.7, 6.7, footage("open_lamp"), "It keeps secrets.", {}),
    (6.7, 8.7, footage("open_photo", warm=True, blur=16), None, {}),
    (8.7, 10.7, insert_speaker, "One message.", {"screen": True}),
    (10.7, 12.7, footage("open_door"), "One name.", {}),
    (12.7, 13.7, footage("open_bilal"), None, {"src": (0.0, 0.35)}),
    (13.7, 14.7, insert_speaker, None, {"screen": True}),
    (14.7, 16.0, footage("st_saddar"), None, {"punch": 0.03}),
    (16.0, 17.4, footage("st_empress"), "Every clue...", {}),
    (17.4, 18.7, footage("st_envelope"), "...is a question.", {}),
    (18.7, 19.7, insert_gps, None, {"screen": True, "punch": 0.05}),
    (19.7, 20.7, insert_hash, None, {"screen": True, "punch": 0.04}),
    (20.7, 21.7, lambda u: text_card("This isn't a case.", u), None, {"flash": True}),
    (21.7, 22.7, footage("st_burns"), None, {"punch": 0.04}),
    (22.7, 23.7, lambda u: text_card("It's a game.", u), None, {"flash": True}),
    (23.7, 24.7, footage("st_traffic"), None, {"punch": 0.04}),
    (24.7, 25.7, insert_cipher, None, {"screen": True, "flash": True}),
    (25.7, 26.7, footage("st_frere"), "And the city is the board.", {"punch": 0.03}),
    (26.7, 27.7, footage("open_bilal"), None, {"src": (0.45, 1.0), "flash": True}),
    (27.7, 28.7, footage("open_turn"), None, {"punch": 0.05}),
    (28.7, 29.7, insert_counter, "Twenty questions.", {"flash": True}),
    (29.7, 30.7, insert_export, None, {"screen": True, "punch": 0.04}),
    (30.7, 31.7, card_death, "No second chances.", {"flash": True}),
    (31.7, 32.7, footage("roof_masked2"), None, {"punch": 0.04}),
    (32.7, 33.7, footage("menu_parapet"), None, {"flash": True}),
    (33.7, 35.0, footage("open_eyes"), "He knows your name.", {"punch": 0.03, "caption_from": 0.35}),
]


def picture_at(t):
    for (a, b, pic, cap, o) in EDIT:
        if a <= t < b:
            u = (t - a) / (b - a)
            s0, s1 = o.get("src", (0.0, 1.0))
            im = pic(s0 + (s1 - s0) * u)
            if "punch" in o: im = punch(im, u, o["punch"])
            if o.get("flash"): im = flash(im, u)
            if "fadein" in o: im = fade(im, (t - a) / o["fadein"])
            if cap:
                cu = (u - o.get("caption_from", 0.08)) / 0.15
                im = caption(im, cap, max(0.0, min(1.0, cu)))
            return im
    return None


def drop_and_title(t):
    """35.0 -> end: typed question, title slam on 36.7, Coming Soon in the tail."""
    im = Image.new("RGB", (W, H))
    if t < 36.7:
        q = "Are you ready, Detective?"
        n = int(min(1.0, (t - 35.05) / 1.3) * len(q)) if t > 35.05 else 0
        cursor = "_" if int(t * 4) % 2 == 0 else " "
        return caption(im, q[:n] + cursor, 1.0, y=H / 2 - 30, f=MONO(52), color=GREEN)
    u = t - 36.7
    f = title_font(230)
    title = "THE RIDDLER"
    layer = Image.new("RGB", (W, H))
    d = ImageDraw.Draw(layer)
    tw = d.textlength(title, font=f)
    x, y = (W - tw) / 2, H / 2 - 170
    split = 14 if u < 0.12 else (5 if u < 0.25 else 0)        # chromatic split on the hit
    if split:
        d.text((x - split, y), title, font=f, fill=(170, 20, 20))
        d.text((x + split, y), title, font=f, fill=(20, 120, 60))
    d.text((x, y), title, font=f, fill=OFFWHITE)
    k = 1 + 0.08 * max(0.0, 1 - u * 6)                     # slam scale
    if k > 1.001:
        w2, h2 = int(W * k), int(H * k)
        layer = layer.resize((w2, h2), Image.BILINEAR).crop(((w2 - W) // 2, (h2 - H) // 2, (w2 - W) // 2 + W, (h2 - H) // 2 + H))
    im = layer
    if u < 0.1: im = flash(im, u * 0.8, 0.8)
    green_q(im, u)
    if t >= 38.7:
        a = min(1.0, (t - 38.7) / 1.0)
        im = caption(im, "Coming Soon...", a, y=H / 2 + 110, f=SERIF(64))
    if t >= 41.0:
        im = fade(im, 1 - (t - 41.0) / 2.0)
    return im


def green_q(im, u):
    """a green question mark flickers once beside the title, the Riddler's sign"""
    if not (0.35 < u < 1.5) or int(u * 16) % 4 == 0: return
    d = ImageDraw.Draw(im)
    f = title_font(150)
    d.text((W / 2 + 610, H / 2 - 150), "?", font=f, fill=GREEN)


# ------------------------------------------------------------------ sound layers (mixed over the music)

def write_wav(path, samples, rate=44100):
    w = wave.open(path, "wb"); w.setnchannels(1); w.setsampwidth(2); w.setframerate(rate)
    w.writeframes(array.array("h", [max(-32767, min(32767, int(s))) for s in samples]).tobytes()); w.close()


def knocks(path):
    rate = 44100; out = [0.0] * int(rate * 1.0)
    for k, at in enumerate([0.0, 0.3, 0.6]):
        s = int(at * rate); lp = 0.0
        for i in range(int(rate * 0.25)):
            t = i / rate
            lp += 0.15 * (rng.uniform(-1, 1) - lp)
            v = (math.sin(2 * math.pi * 95 * t) * 0.8 + lp * 0.9) * math.exp(-t * 28) * 22000
            out[s + i] += v
    write_wav(path, out)


def typing(path, count=25, length=1.3):
    rate = 44100; out = [0.0] * int(rate * (length + 0.2))
    for c in range(count):
        s = int((c / count) * length * rate + rng.uniform(0, 0.02) * rate)
        for i in range(int(rate * 0.02)):
            out[s + i] += rng.uniform(-1, 1) * math.exp(-i / rate * 400) * 9000
    write_wav(path, out)


def vo_clip(path, seconds=1.95):
    w = wave.open(VO, "rb"); rate = w.getframerate()
    d = array.array("h", w.readframes(int(rate * seconds))); w.close()
    n = len(d)
    for i in range(int(rate * 0.12)):           # soft tail so it does not click
        d[n - 1 - i] = int(d[n - 1 - i] * i / (rate * 0.12))
    # small-speaker colour: thin out the lows
    prev = 0; hp = []
    for x in d:
        y = x - prev * 0.9; prev = x; hp.append(y * 1.4)
    write_wav(path, hp, rate)


# ------------------------------------------------------------------ main

def main():
    global FOOT
    FOOT, work, out = sys.argv[1], sys.argv[2], sys.argv[3]
    frames_dir = os.path.join(work, "frames"); os.makedirs(frames_dir, exist_ok=True)
    for f in glob.glob(os.path.join(frames_dir, "*.jpg")): os.remove(f)
    n = int(TOTAL * FPS)
    listing = []
    for i in range(n):
        t = i / FPS
        im = picture_at(t)
        if im is None: im = drop_and_title(t)
        im = finish(im, t, grain=t < 35.0)
        p = os.path.join(frames_dir, "%04d.jpg" % i)
        im.save(p, quality=92)
        listing.append(p)
        if i % 120 == 0: print("frame", i, "/", n, flush=True)
    with open(os.path.join(work, "clips.txt"), "w") as f:
        for p in listing: f.write("%s|%.6f\n" % (p, 1.0 / FPS))
    kn, ty, vo = (os.path.join(work, x) for x in ("knocks.wav", "typing.wav", "vo.wav"))
    knocks(kn); typing(ty); vo_clip(vo)
    with open(os.path.join(work, "audio.txt"), "w") as f:
        f.write("%s|0|1.0\n" % MUSIC)
        f.write("%s|12.72|0.9\n" % kn)
        f.write("%s|13.72|1.0\n" % vo)
        f.write("%s|35.05|0.6\n" % ty)
    enc = os.path.join(ROOT, "Tools", "encode_mp4.ps1")
    subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", enc,
                    "-Clips", os.path.join(work, "clips.txt"), "-Audio", os.path.join(work, "audio.txt"), "-Out", out], check=True)


if __name__ == "__main__":
    main()
