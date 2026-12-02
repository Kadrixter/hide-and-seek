# Source of Resources/PanCards.png (2026-12-02, user picked 5 = Krolewski).
# Generates 5 card styles for PAN: per style an atlas HTML (5x5 tiles 256x376: 24 faces + back) and a preview HTML.
import os, sys

OUT = os.path.dirname(os.path.abspath(__file__))
TW, TH = 256, 376
RANKS = ["9", "10", "J", "D", "K", "A"]  # J = jopek
SUITS = ["heart", "diamond", "club", "spade"]  # kier, karo, trefl, pik (card = rank*4 + suit)

SUIT_DEFS = """
<symbol id="heart" viewBox="0 0 100 100"><path d="M50 92 C22 68 4 50 4 31 C4 15 16 6 29 6 C39 6 46 12 50 21 C54 12 61 6 71 6 C84 6 96 15 96 31 C96 50 78 68 50 92Z"/></symbol>
<symbol id="diamond" viewBox="0 0 100 100"><path d="M50 3 Q66 28 88 50 Q66 72 50 97 Q34 72 12 50 Q34 28 50 3Z"/></symbol>
<symbol id="club" viewBox="0 0 100 100"><circle cx="50" cy="27" r="20"/><circle cx="27" cy="57" r="20"/><circle cx="73" cy="57" r="20"/><path d="M44 50 L56 50 C56 72 60 84 70 95 L30 95 C40 84 44 72 44 50Z"/></symbol>
<symbol id="spade" viewBox="0 0 100 100"><path d="M50 4 C34 26 6 40 6 61 C6 75 17 83 29 83 C37 83 43 79 47 73 C46 83 42 90 33 96 L67 96 C58 90 54 83 53 73 C57 79 63 83 71 83 C83 83 94 75 94 61 C94 40 66 26 50 4Z"/></symbol>
<symbol id="crown" viewBox="0 0 100 100"><path d="M10 78 L6 30 L28 52 L50 18 L72 52 L94 30 L90 78Z"/><rect x="10" y="82" width="80" height="10" rx="3"/><circle cx="6" cy="27" r="6"/><circle cx="50" cy="14" r="7"/><circle cx="94" cy="27" r="6"/></symbol>
<symbol id="tiara" viewBox="0 0 100 100"><path d="M8 80 C8 50 26 34 50 34 C74 34 92 50 92 80 C78 70 64 66 50 66 C36 66 22 70 8 80Z"/><circle cx="50" cy="22" r="11"/><circle cx="24" cy="38" r="6"/><circle cx="76" cy="38" r="6"/><rect x="8" y="84" width="84" height="8" rx="3"/></symbol>
<symbol id="jack" viewBox="0 0 100 100"><path d="M50 6 L86 20 L86 50 C86 72 70 88 50 96 C30 88 14 72 14 50 L14 20Z"/></symbol>
"""

STYLES = {
 "1_klasyczny": dict(
   name="Klasyczny", paper="#fbf8f0", paper2="#f1ebdc", edge="#c9bfa8", red="#c4161c", blk="#15151a",
   font="Georgia, 'Times New Roman', serif", fw="700", idx=58, face_bg_r="#f6dfa8", face_bg_b="#c9d7ea",
   face="frame", back="lattice", back1="#7a0f14", back2="#9c1b20", back3="#f1e4c4", felt="#1d4d33"),
 "2_vintage": dict(
   name="Vintage", paper="#efe2c4", paper2="#dcc89f", edge="#8c7550", red="#9e2a20", blk="#2b2116",
   font="'Palatino Linotype', 'Book Antiqua', Georgia, serif", fw="700", idx=56, face_bg_r="#e6c98e", face_bg_b="#b9c2a8",
   face="deco", back="deco", back1="#1e2c45", back2="#2b3e5e", back3="#d8b56a", felt="#3a2a1c"),
 "3_neon": dict(
   name="Neon", paper="#101018", paper2="#1a1a28", edge="#3a3a55", red="#ff3d7f", blk="#35e0ff",
   font="'Segoe UI', Arial, sans-serif", fw="800", idx=60, face_bg_r="#2a0f22", face_bg_b="#0b2430",
   face="neon", back="neon", back1="#07070d", back2="#16162a", back3="#b14cff", felt="#0b0b14"),
 "4_nowoczesny": dict(
   name="Nowoczesny (4 kolory)", paper="#ffffff", paper2="#f2f4f7", edge="#d5dae2", red="#e0262f", blk="#1b1e24",
   four=["#e0262f", "#1f6fe0", "#169c4a", "#1b1e24"],
   font="'Segoe UI', Arial, sans-serif", fw="800", idx=66, face_bg_r="#fde7e8", face_bg_b="#e5ecf8",
   face="flat", back="flat", back1="#17a589", back2="#1abc9c", back3="#ffffff", felt="#2c3e50"),
 "5_krolewski": dict(
   name="Królewski (złoto)", paper="#fffaf0", paper2="#f3e9d2", edge="#b08d3c", red="#a3121c", blk="#121212",
   font="Cambria, Georgia, serif", fw="700", idx=56, face_bg_r="#1a1a1a", face_bg_b="#1a1a1a",
   face="gold", back="gold", back1="#0d0d0d", back2="#1c1c1c", back3="#d4af37", felt="#3b0d14"),
}

def col(st, suit):
    if "four" in st: return st["four"][suit]
    return st["red"] if suit < 2 else st["blk"]

def pip(suit, x, y, s, c, flip=False, extra=""):
    t = f"translate({x - s/2:.1f},{y - s/2:.1f})"
    if flip: t = f"rotate(180 {x:.1f} {y:.1f}) " + t
    return f'<use href="#{SUITS[suit]}" transform="{t}" width="{s:.1f}" height="{s:.1f}" fill="{c}" {extra}/>'

def gold_grad(st):
    return f"""<linearGradient id="gold" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#f7e08a"/><stop offset=".45" stop-color="#d4af37"/><stop offset=".7" stop-color="#a8822a"/><stop offset="1" stop-color="#f3d77a"/></linearGradient>
<linearGradient id="paper" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{st['paper']}"/><stop offset="1" stop-color="{st['paper2']}"/></linearGradient>
<radialGradient id="vign" cx=".5" cy=".5" r=".75"><stop offset=".6" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#5a3a10" stop-opacity=".28"/></radialGradient>
<filter id="glow" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="4" result="b"/><feMerge><feMergeNode in="b"/><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge></filter>
<filter id="grain"><feTurbulence type="fractalNoise" baseFrequency=".9" numOctaves="2" seed="3"/><feColorMatrix values="0 0 0 0 .35  0 0 0 0 .25  0 0 0 0 .1  0 0 0 .22 0"/><feComposite in2="SourceGraphic" operator="in"/></filter>"""

def card_base(st, key):
    r = 16
    s = f'<rect x="2" y="2" width="{TW-4}" height="{TH-4}" rx="{r}" fill="url(#paper)" stroke="{st["edge"]}" stroke-width="3"/>'
    if key == "2_vintage":
        s += f'<rect x="2" y="2" width="{TW-4}" height="{TH-4}" rx="{r}" fill="url(#vign)"/>'
        s += f'<rect x="2" y="2" width="{TW-4}" height="{TH-4}" rx="{r}" fill="#000" filter="url(#grain)"/>'
        s += f'<rect x="12" y="12" width="{TW-24}" height="{TH-24}" rx="9" fill="none" stroke="{st["edge"]}" stroke-width="1.5"/>'
    if key == "3_neon":
        s += f'<rect x="10" y="10" width="{TW-20}" height="{TH-20}" rx="11" fill="none" stroke="#2c2c48" stroke-width="2"/>'
    if key == "5_krolewski":
        s += f'<rect x="9" y="9" width="{TW-18}" height="{TH-18}" rx="11" fill="none" stroke="url(#gold)" stroke-width="3.5"/>'
        s += f'<rect x="15" y="15" width="{TW-30}" height="{TH-30}" rx="8" fill="none" stroke="url(#gold)" stroke-width="1"/>'
    return s

def index(st, rank, suit, c, glow):
    f = st["font"]; sz = st["idx"]; ls = -6 if rank == "10" else 0
    x0 = 36 if rank != "10" else 40
    g = 'filter="url(#glow)"' if glow else ""
    out = ""
    for flip in (False, True):
        tr = f'transform="rotate(180 {TW/2} {TH/2})"' if flip else ""
        out += f'<g {tr} {g}><text x="{x0}" y="{22+sz*0.78:.0f}" font-family="{f}" font-weight="{st["fw"]}" font-size="{sz}" fill="{c}" text-anchor="middle" letter-spacing="{ls}">{rank}</text>'
        out += pip(suit, 36, 22 + sz*0.78 + 26, 34, c) + "</g>"
    return out

PIPS9 = [(-1,-1.5),(-1,-.5),(-1,.5),(-1,1.5),(1,-1.5),(1,-.5),(1,.5),(1,1.5),(0,0)]
PIPS10 = PIPS9[:8] + [(0,-1.0),(0,1.0)]

def face_card(st, key, rank, suit, c, glow):
    cx, cy = TW/2, TH/2
    g = 'filter="url(#glow)"' if glow else ""
    out = ""
    if rank in ("9", "10"):
        dx, dy, s = 46, 54, 46
        for (px, py) in (PIPS9 if rank == "9" else PIPS10):
            out += pip(suit, cx + px*dx, cy + py*dy, s, c, py > 0.1, g)
        return out
    if rank == "A":
        if key == "1_klasyczny":
            out += f'<circle cx="{cx}" cy="{cy}" r="74" fill="none" stroke="{c}" stroke-width="2" opacity=".35"/><circle cx="{cx}" cy="{cy}" r="66" fill="none" stroke="{c}" stroke-width="1" opacity=".35"/>'
        if key == "2_vintage":
            for a in range(0, 360, 30):
                out += f'<line x1="{cx}" y1="{cy-62}" x2="{cx}" y2="{cy-86}" stroke="{c}" stroke-width="3" opacity=".5" transform="rotate({a} {cx} {cy})"/>'
        if key == "5_krolewski":
            out += f'<circle cx="{cx}" cy="{cy}" r="80" fill="#151515" stroke="url(#gold)" stroke-width="4"/><circle cx="{cx}" cy="{cy}" r="70" fill="none" stroke="url(#gold)" stroke-width="1.2"/>'
            c = "url(#gold)"
        if key == "4_nowoczesny":
            out += f'<circle cx="{cx}" cy="{cy}" r="78" fill="{c}" opacity=".1"/>'
        return out + pip(suit, cx, cy, 110 if key != "5_krolewski" else 96, c, False, g)
    # J / D / K
    icon = {"J": "jack", "D": "tiara", "K": "crown"}[rank]
    fx, fy, fw_, fh = 54, 74, TW - 108, TH - 148
    bg = st["face_bg_r"] if suit < 2 else st["face_bg_b"]
    if key == "1_klasyczny":
        out += f'<rect x="{fx}" y="{fy}" width="{fw_}" height="{fh}" rx="8" fill="{bg}" stroke="{c}" stroke-width="3"/>'
        out += f'<rect x="{fx+6}" y="{fy+6}" width="{fw_-12}" height="{fh-12}" rx="5" fill="none" stroke="{c}" stroke-width="1" opacity=".6"/>'
        out += f'<use href="#{icon}" x="{cx-40}" y="{fy+16}" width="80" height="62" fill="{c}"/>'
        out += f'<text x="{cx}" y="{cy+38}" font-family="{st["font"]}" font-weight="700" font-size="92" fill="{c}" text-anchor="middle">{rank}</text>'
        out += pip(suit, cx, fy + fh - 34, 40, c)
    elif key == "2_vintage":
        out += f'<rect x="{fx}" y="{fy}" width="{fw_}" height="{fh}" fill="{bg}" stroke="{st["blk"]}" stroke-width="2.5"/>'
        for (x, y) in ((fx, fy), (fx+fw_, fy), (fx, fy+fh), (fx+fw_, fy+fh)):
            out += f'<rect x="{x-7}" y="{y-7}" width="14" height="14" fill="{st["paper"]}" stroke="{st["blk"]}" stroke-width="2" transform="rotate(45 {x} {y})"/>'
        out += f'<line x1="{fx+10}" y1="{cy}" x2="{fx+fw_-10}" y2="{cy}" stroke="{st["blk"]}" stroke-width="1.2" opacity=".5"/>'
        out += f'<use href="#{icon}" x="{cx-34}" y="{fy+18}" width="68" height="52" fill="{c}"/>'
        out += f'<text x="{cx}" y="{cy-6}" font-family="{st["font"]}" font-weight="700" font-size="62" fill="{c}" text-anchor="middle">{rank}</text>'
        out += f'<g transform="rotate(180 {cx} {cy})"><use href="#{icon}" x="{cx-34}" y="{fy+18}" width="68" height="52" fill="{c}"/><text x="{cx}" y="{cy-6}" font-family="{st["font"]}" font-weight="700" font-size="62" fill="{c}" text-anchor="middle">{rank}</text></g>'
    elif key == "3_neon":
        out += f'<rect x="{fx}" y="{fy}" width="{fw_}" height="{fh}" rx="14" fill="{bg}" stroke="{c}" stroke-width="3" {g}/>'
        out += f'<g {g}><use href="#{icon}" x="{cx-40}" y="{fy+18}" width="80" height="62" fill="none" stroke="{c}" stroke-width="5"/></g>'
        out += f'<text x="{cx}" y="{cy+40}" font-family="{st["font"]}" font-weight="800" font-size="96" fill="none" stroke="{c}" stroke-width="4" text-anchor="middle" {g}>{rank}</text>'
        out += pip(suit, cx, fy + fh - 32, 38, c, False, g)
    elif key == "4_nowoczesny":
        out += f'<rect x="{fx-10}" y="{fy}" width="{fw_+20}" height="{fh}" rx="20" fill="{c}"/>'
        out += f'<use href="#{icon}" x="{cx-34}" y="{fy+18}" width="68" height="52" fill="#fff" opacity=".9"/>'
        out += f'<text x="{cx}" y="{cy+44}" font-family="{st["font"]}" font-weight="800" font-size="108" fill="#fff" text-anchor="middle">{rank}</text>'
        out += pip(suit, cx, fy + fh - 30, 34, "#fff")
    else:  # gold
        out += f'<rect x="{fx}" y="{fy}" width="{fw_}" height="{fh}" rx="10" fill="#141414" stroke="url(#gold)" stroke-width="3"/>'
        out += f'<rect x="{fx+7}" y="{fy+7}" width="{fw_-14}" height="{fh-14}" rx="6" fill="none" stroke="url(#gold)" stroke-width="1"/>'
        out += f'<use href="#{icon}" x="{cx-40}" y="{fy+16}" width="80" height="62" fill="url(#gold)"/>'
        out += f'<text x="{cx}" y="{cy+38}" font-family="{st["font"]}" font-weight="700" font-size="90" fill="url(#gold)" text-anchor="middle">{rank}</text>'
        out += pip(suit, cx, fy + fh - 34, 38, c if c != st["blk"] else "#e8e8e8")
    return out

def back(st, key):
    w, h, cx, cy = TW, TH, TW/2, TH/2
    o = f'<rect x="2" y="2" width="{w-4}" height="{h-4}" rx="16" fill="{st["back1"]}" stroke="{st["edge"]}" stroke-width="3"/>'
    if key == "1_klasyczny":
        o = f'<rect x="2" y="2" width="{w-4}" height="{h-4}" rx="16" fill="#fbf8f0" stroke="#c9bfa8" stroke-width="3"/>'
        o += f'<pattern id="lat" width="22" height="22" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="22" height="22" fill="{st["back1"]}"/><path d="M0 0H22M0 0V22" stroke="{st["back2"]}" stroke-width="5"/><circle cx="11" cy="11" r="2.5" fill="{st["back3"]}" opacity=".45"/></pattern>'
        o += f'<rect x="16" y="16" width="{w-32}" height="{h-32}" rx="8" fill="url(#lat)"/>'
        o += f'<rect x="24" y="24" width="{w-48}" height="{h-48}" rx="5" fill="none" stroke="{st["back3"]}" stroke-width="2"/>'
        o += f'<circle cx="{cx}" cy="{cy}" r="44" fill="{st["back1"]}" stroke="{st["back3"]}" stroke-width="3"/>'
        o += f'<text x="{cx}" y="{cy+11}" font-family="Georgia" font-weight="700" font-size="30" fill="{st["back3"]}" text-anchor="middle">PAN</text>'
    elif key == "2_vintage":
        o += f'<rect x="14" y="14" width="{w-28}" height="{h-28}" fill="none" stroke="{st["back3"]}" stroke-width="3"/>'
        o += f'<rect x="22" y="22" width="{w-44}" height="{h-44}" fill="none" stroke="{st["back3"]}" stroke-width="1"/>'
        for i in range(9):
            o += f'<path d="M{cx} {cy} L{cx-120} {cy-170} L{cx+120} {cy-170}Z" fill="{st["back2"]}" opacity=".55" transform="rotate({i*40} {cx} {cy})"/>'
        for r in (70, 56, 40):
            o += f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="{st["back3"]}" stroke-width="{2 if r != 56 else 1}"/>'
        for a in range(0, 360, 45):
            o += f'<path d="M{cx} {cy-40} L{cx+6} {cy-52} L{cx} {cy-64} L{cx-6} {cy-52}Z" fill="{st["back3"]}" transform="rotate({a} {cx} {cy})"/>'
        o += f'<text x="{cx}" y="{cy+11}" font-family="Palatino Linotype" font-weight="700" font-size="25" fill="{st["back3"]}" text-anchor="middle" letter-spacing="1">PAN</text>'
        for (x, y) in ((40, 40), (w-40, 40), (40, h-40), (w-40, h-40)):
            o += f'<use href="#spade" x="{x-9}" y="{y-9}" width="18" height="18" fill="{st["back3"]}"/>'
        o += f'<rect x="2" y="2" width="{w-4}" height="{h-4}" rx="16" fill="#000" filter="url(#grain)" opacity=".6"/>'
    elif key == "3_neon":
        o += f'<pattern id="ngrid" width="24" height="24" patternUnits="userSpaceOnUse"><path d="M24 0H0V24" fill="none" stroke="#1d1d38" stroke-width="2"/></pattern>'
        o += f'<rect x="10" y="10" width="{w-20}" height="{h-20}" rx="11" fill="url(#ngrid)"/>'
        o += f'<rect x="14" y="14" width="{w-28}" height="{h-28}" rx="10" fill="none" stroke="{st["back3"]}" stroke-width="3" filter="url(#glow)"/>'
        o += f'<g filter="url(#glow)"><path d="M{cx} {cy-70} L{cx+52} {cy} L{cx} {cy+70} L{cx-52} {cy}Z" fill="none" stroke="#35e0ff" stroke-width="4"/>'
        o += f'<path d="M{cx} {cy-46} L{cx+34} {cy} L{cx} {cy+46} L{cx-34} {cy}Z" fill="none" stroke="#ff3d7f" stroke-width="3"/></g>'
        o += f'<text x="{cx}" y="{cy+11}" font-family="Segoe UI" font-weight="800" font-size="28" fill="#fff" text-anchor="middle" filter="url(#glow)">PAN</text>'
    elif key == "4_nowoczesny":
        o = f'<rect x="2" y="2" width="{w-4}" height="{h-4}" rx="16" fill="{st["back1"]}"/>'
        for i in range(-8, 12):
            o += f'<rect x="{i*30}" y="-40" width="14" height="{h+80}" fill="{st["back2"]}" transform="rotate(30 {cx} {cy})" opacity=".6"/>'
        o += f'<rect x="2" y="2" width="{w-4}" height="{h-4}" rx="16" fill="none" stroke="#fff" stroke-width="10"/>'
        o += f'<circle cx="{cx}" cy="{cy}" r="50" fill="#fff"/>'
        o += f'<text x="{cx}" y="{cy+13}" font-family="Segoe UI" font-weight="800" font-size="34" fill="{st["back1"]}" text-anchor="middle">PAN</text>'
    else:
        o += f'<rect x="10" y="10" width="{w-20}" height="{h-20}" rx="11" fill="none" stroke="url(#gold)" stroke-width="3"/>'
        o += f'<rect x="17" y="17" width="{w-34}" height="{h-34}" rx="7" fill="none" stroke="url(#gold)" stroke-width="1"/>'
        for i in range(16):
            o += f'<ellipse cx="{cx}" cy="{cy-48}" rx="13" ry="44" fill="none" stroke="url(#gold)" stroke-width="1.5" transform="rotate({i*22.5} {cx} {cy})"/>'
        o += f'<circle cx="{cx}" cy="{cy}" r="30" fill="{st["back1"]}" stroke="url(#gold)" stroke-width="3"/>'
        o += f'<use href="#crown" x="{cx-17}" y="{cy-15}" width="34" height="28" fill="url(#gold)"/>'
        for (x, y) in ((44, 44), (w-44, 44), (44, h-44), (w-44, h-44)):
            o += f'<use href="#diamond" x="{x-10}" y="{y-10}" width="20" height="20" fill="url(#gold)"/>'
    return o

def card_svg(st, key, cid):
    inner = f'<g clip-path="url(#cc)">{back(st, key)}</g>' if cid == 24 else None
    if inner is None:
        rank, suit = RANKS[cid >> 2], cid & 3
        c = col(st, suit); glow = key == "3_neon"
        inner = card_base(st, key) + face_card(st, key, rank, suit, c, glow) + index(st, rank, suit, c, glow)
    return inner

def defs(st):
    return f'<defs>{SUIT_DEFS}{gold_grad(st)}<clipPath id="cc"><rect x="2" y="2" width="{TW-4}" height="{TH-4}" rx="16"/></clipPath></defs>'

def atlas_html(key, st):
    tiles = ""
    for cid in range(25):
        x, y = (cid % 5) * TW, (cid // 5) * TH
        tiles += f'<g transform="translate({x},{y})">{card_svg(st, key, cid)}</g>'
    return f'<!DOCTYPE html><html><body style="margin:0;background:transparent"><svg xmlns="http://www.w3.org/2000/svg" width="{5*TW}" height="{5*TH}">{defs(st)}{tiles}</svg></body></html>'

def preview_html(key, st, num):
    hand = [20, 16, 13, 11, 6, 3, 0]  # A kier, K kier, D karo, W pik, 10 trefl, 9 pik, 9 kier
    W, H = 1600, 1000
    s = ""
    n = len(hand)
    for i, cid in enumerate(hand):
        a = (i - (n-1)/2) * 11
        s += f'<g transform="translate({W/2 - 128},{430}) rotate({a} {TW/2} {TH+380}) scale(1.0)"><g filter="url(#shadow)">{card_svg(st, key, cid)}</g></g>'
    # backs pile + last played on table
    s += f'<g transform="translate(190,140) rotate(-8 128 188) scale(.8)"><g filter="url(#shadow)">{card_svg(st, key, 24)}</g></g>'
    s += f'<g transform="translate(205,150) rotate(4 128 188) scale(.8)"><g filter="url(#shadow)">{card_svg(st, key, 24)}</g></g>'
    for j, cid in enumerate((9, 15, 16)):
        s += f'<g transform="translate({W-600 + j*150},{120 + (j==1)*-12}) rotate({(j-1)*5} 128 188) scale(.8)"><g filter="url(#shadow)">{card_svg(st, key, cid)}</g></g>'
    # small strip of all faces
    strip = ""
    for cid in range(24):
        strip += f'<g transform="translate({60 + cid*62},{H-60 - 0}) scale(.21)">{card_svg(st, key, cid)}</g>'
    label = f'<text x="{W/2}" y="70" font-family="Segoe UI" font-weight="800" font-size="46" fill="#fff" text-anchor="middle" opacity=".92">{num}. {st["name"]}</text>'
    return f'''<!DOCTYPE html><html><body style="margin:0"><svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}">{defs(st)}
<filter id="shadow" x="-20%" y="-20%" width="140%" height="140%"><feDropShadow dx="4" dy="8" stdDeviation="8" flood-opacity=".45"/></filter>
<radialGradient id="felt" cx=".5" cy=".45" r=".8"><stop offset="0" stop-color="{st['felt']}"/><stop offset="1" stop-color="#000"/></radialGradient>
<rect width="{W}" height="{H}" fill="url(#felt)"/>{label}{s}<g transform="translate(0,-78)">{strip}</g></svg></body></html>'''

if __name__ == "__main__":
    # Game uses style 5 (Krolewski). Render: msedge --headless --screenshot=PanCards.png --window-size=1280,1880
    #   --default-background-color=00000000 atlas_5_krolewski.html  -> ../Resources/PanCards.png
    OUT = sys.argv[1] if len(sys.argv) > 1 else OUT
    for i, (key, st) in enumerate(STYLES.items(), 1):
        open(os.path.join(OUT, f"atlas_{key}.html"), "w", encoding="utf-8").write(atlas_html(key, st))
        open(os.path.join(OUT, f"preview_{key}.html"), "w", encoding="utf-8").write(preview_html(key, st, i))
    print("ok")
