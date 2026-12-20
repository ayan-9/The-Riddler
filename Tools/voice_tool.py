"""
Scratch-voice director for THE RIDDLER.

  python Tools/voice_tool.py build  <jobs.json>   -> writes SSML jobs for every dialogue line
  python Tools/voice_tool.py post                 -> trims, levels and adds room tone to the WAVs
  python Tools/voice_tool.py build-seeded <lines.json> <jobs.json>   -> jobs for the run-time lines (Seeded/)
  python Tools/voice_tool.py post-seeded  <lines.json>

Each line is "performed" from its emotion tag in dialogue_database.json:
pace, pitch, loudness, pauses at commas and ellipses, rising questions, falling statement
endings, stressed CAPITALS, drawn-out words (WHYYYY) and laughs built syllable by syllable.
These are still synthetic placeholders - record real actors and drop the takes in
The Riddler > Audio Library (or over the same file names).
"""
import array, json, os, random, re, sys, wave
from xml.sax.saxutils import escape

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DLG = os.path.join(ROOT, "Assets", "_Project", "Resources", "Dialogue")

# character: OneCore voice, base pitch %, base rate %
CAST = {
    "Detective":     ("Microsoft George", -7, -5),
    "PoliceOfficer": ("Microsoft Mark",    0, -3),
    "Riddler":       ("Microsoft David", -12, -7),
    "FemaleOfficer": ("Microsoft Susan",  -3, -6),
    "Joker":         ("Microsoft David", -16, -4),
    "Hania":         ("Microsoft Zira",   28,  2),   # the detective's daughter, eight years old
    "Shopkeeper":    ("Microsoft David",   6,  3),   # shop workers along the trail
    "ShopkeeperF":   ("Microsoft Hazel",   0,  0),
    "Witness":       ("Microsoft Mark",   -6,  2),   # the people the trail points at
    "WitnessF":      ("Microsoft Zira",   -5, -2),
}
# emotion: rate %, pitch %, volume, pause multiplier, pitch spread (how much it moves)
EMO = {
    "Neutral":    (-3,   0, "medium", 1.00, 3),
    "Sad":        (-13, -5, "soft",   1.30, 2),
    "Grief":      (-20, -9, "soft",   1.65, 2),
    "Tired":      (-12, -7, "medium", 1.25, 2),
    "Angry":      (2,    3, "loud",   0.85, 5),
    "Rage":       (6,    7, "x-loud", 0.70, 7),
    "Shocked":    (5,    9, "loud",   0.80, 6),
    "Determined": (-7,  -3, "medium", 1.05, 3),
    "Smirk":      (-12, -4, "medium", 1.30, 5),
    "Manic":      (4,   10, "loud",   0.80, 8),
}
PAUSE = {",": 170, ";": 260, ":": 260, ".": 380, "?": 340, "!": 300, "...": 650, "…": 650, "—": 250, "": 0}
LOUD_DB = {"soft": -5.5, "medium": -3.0, "loud": -1.8, "x-loud": -1.0}


def pct(v):
    v = int(round(v))
    return ("+%d%%" % v) if v >= 0 else ("%d%%" % v)


def word_ssml(w):
    """Emphasis for SHOUTED words, slow stretch for elongated ones (WHYYYY)."""
    core = re.sub(r"[^A-Za-z']", "", w)
    stretched = re.search(r"([A-Za-z])\1\1", core)
    if stretched:
        plain = re.sub(r"([A-Za-z])\1{2,}", r"\1", core).lower()
        return '<prosody rate="-55%%" pitch="+22%%" volume="x-loud">%s</prosody>' % escape(plain)
    if len(core) > 1 and core.isupper() and "." not in w:
        return '<emphasis level="strong">%s</emphasis>' % escape(w.lower())
    return escape(w)


def laugh(text, base_pitch, rng, low=False):
    """Laughs, syllable by syllable: each 'ha' its own pitch, short gaps, building up."""
    out, n = [], 0
    for tok in re.findall(r"[A-Za-z]+|\.\.\.|[.!?,]", text):
        if tok in ("...", ".", "!", "?", ","):
            out.append('<break time="%dms"/>' % (rng.randint(260, 420) if tok == "..." else 160))
            continue
        loud = tok.isupper()
        syl = "heh" if tok.lower().startswith("he") else "hah"
        p = base_pitch + (6 if loud else 0) + n * (1.2 if not low else 0.6) + rng.uniform(-5, 5)
        out.append('<prosody pitch="%s" rate="%s" volume="%s">%s</prosody>' % (
            pct(p), pct(rng.uniform(-10, 15)), "x-loud" if loud else "medium", syl))
        out.append('<break time="%dms"/>' % rng.randint(40, 110))
        n += 1
    return "".join(out)


def line_ssml(line):
    voice, cp, cr = CAST.get(line["character"], CAST["PoliceOfficer"])
    er, ep, vol, pm, spread = EMO.get(line.get("expression", "Neutral"), EMO["Neutral"])
    rng = random.Random(line["id"])
    text = line["text"].strip()
    text = re.sub(r"\b([A-Z])\.([A-Z])\.", r"\1 \2", text)          # I.G. -> I G (not two sentences)
    lang = "en-GB" if voice in ("Microsoft George", "Microsoft Susan", "Microsoft Hazel") else "en-US"
    body = []
    if re.fullmatch(r"[HhEeAa .!?,]+", text.replace("...", " ")):          # a laugh
        body.append(laugh(text, cp + ep, rng, low=line["character"] == "Joker"))
    else:
        segs = re.findall(r"(.+?)(\.\.\.|…|[.,;:?!—]+|$)", text)
        segs = [(t.strip(), p) for t, p in segs if t.strip()]
        for i, (t, p) in enumerate(segs):
            last = i == len(segs) - 1
            p1 = p[0] if p and p not in ("...", "…") else p
            pitch = cp + ep + rng.uniform(-spread, spread) * 0.6
            rate = cr + er + rng.uniform(-4, 4)
            if line.get("expression") in ("Rage", "Manic"): pitch += i * 3   # anger builds
            if "?" in p: pitch += 5                      # questions rise
            elif last: pitch -= 3; rate -= 4              # statements settle at the end
            if t.split()[0].lower() in ("sir", "sir?"): rate -= 6
            words = " ".join(word_ssml(w) for w in t.split())
            # the last word of a clause falls (or rises for questions): a contour, not a flat line
            if "?" not in p and len(t.split()) > 2:
                parts = words.rsplit(" ", 1)
                words = '%s <prosody pitch="-6%%">%s</prosody>' % (parts[0], parts[1])
            body.append('<prosody rate="%s" pitch="%s" volume="%s">%s</prosody>' % (pct(rate), pct(pitch), vol, words))
            pause = PAUSE.get(p if p in PAUSE else p1, 300) * pm * rng.uniform(0.85, 1.2)
            if not last and pause > 0:
                body.append('<break time="%dms"/>' % pause)
    ssml = '<speak version="1.0" xmlns="http://www.w3.org/2001/10/synthesis" xml:lang="%s">%s</speak>' % (lang, "".join(body))
    return voice, ssml


def load_db():
    with open(os.path.join(DLG, "dialogue_database.json"), encoding="utf-8") as f:
        return json.load(f)


def build(jobs_path):
    db = load_db()
    jobs = []
    for l in db["lines"]:
        voice, ssml = line_ssml(l)
        jobs.append({"voice": voice, "ssml": ssml, "out": os.path.join(DLG, l["character"], l["id"] + ".wav")})
    with open(jobs_path, "w", encoding="utf-8") as f:
        json.dump(jobs, f, indent=1)
    print("built %d jobs" % len(jobs))


def seeded_path(l):
    return os.path.join(DLG, "Seeded", l["character"], l["id"] + ".wav")


def build_seeded(lines_path, jobs_path):
    with open(lines_path, encoding="utf-8-sig") as f:
        lines = json.load(f)
    jobs = []
    for l in lines:
        voice, ssml = line_ssml(l)
        jobs.append({"voice": voice, "ssml": ssml, "out": seeded_path(l)})
    with open(jobs_path, "w", encoding="utf-8") as f:
        json.dump(jobs, f, indent=1)
    print("built %d seeded jobs" % len(jobs))


def post(lines=None, path_of=None):
    """Trim silence, level each take by its delivery, add a faint room tone so gaps are not dead digital silence."""
    if lines is None:
        lines = load_db()["lines"]
        path_of = lambda l: os.path.join(DLG, l["character"], l["id"] + ".wav")
    for l in lines:
        path = path_of(l)
        if not os.path.exists(path): continue
        w = wave.open(path, "rb"); fr = w.getframerate(); ch = w.getnchannels(); sw = w.getsampwidth()
        raw = w.readframes(w.getnframes()); w.close()
        if sw != 2 or ch != 1: continue
        d = array.array("h", raw)
        thr = 350
        s = next((i for i, x in enumerate(d) if abs(x) > thr), 0)
        e = len(d) - next((i for i, x in enumerate(reversed(d)) if abs(x) > thr), 0)
        d = d[max(0, s - int(fr * 0.03)):min(len(d), e + int(fr * 0.12))]
        vol = EMO.get(l.get("expression", "Neutral"), EMO["Neutral"])[2]
        peak = max(1, max(abs(x) for x in d))
        g = (32767 * 10 ** (LOUD_DB[vol] / 20.0)) / peak
        rng = random.Random(l["id"]); lp = 0.0
        pad = int(fr * 0.04)
        out = array.array("h", [0] * pad)
        for x in d:
            lp += 0.05 * (rng.uniform(-1, 1) - lp)           # dark, low room noise
            out.append(max(-32768, min(32767, int(x * g + lp * 60))))
        w = wave.open(path, "wb"); w.setnchannels(1); w.setsampwidth(2); w.setframerate(fr)
        w.writeframes(out.tobytes()); w.close()
    print("post-processed")


if __name__ == "__main__":
    if sys.argv[1] == "build": build(sys.argv[2])
    elif sys.argv[1] == "post": post()
    elif sys.argv[1] == "build-seeded": build_seeded(sys.argv[2], sys.argv[3])
    elif sys.argv[1] == "post-seeded":
        with open(sys.argv[2], encoding="utf-8-sig") as f:
            post(json.load(f), seeded_path)
