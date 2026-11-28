# Wstępne szkice nowych map (rzuty pięter): galeria, szkoła, szpital.
# Uruchomienie: C:\Python314\python.exe szkice.py [folder_wyjściowy]
# Jednostki w danych: metry, (0,0) = lewy górny róg, północ u góry.
import os
import sys
from PIL import Image, ImageDraw, ImageFont

S = 7  # px na metr
PAD = 26
BG = (24, 26, 30)
PANEL = (33, 36, 42)
WALL = (16, 17, 20)
TEXT = (232, 234, 238)
DIM = (150, 156, 166)
COL = {
    'room': (86, 96, 110),     # sklep / klasa / sala
    'hall': (104, 112, 96),    # duża hala
    'corr': (150, 150, 140),   # korytarz / pasaż
    'serv': (112, 88, 70),     # zaplecze / techniczne
    'out': (58, 84, 66),       # na zewnątrz
    'void': (40, 43, 50),      # pustka (atrium, nad salą)
    'wet': (74, 104, 118),     # toalety, natryski
}
TASK = (240, 196, 60)
EXIT = (226, 84, 70)
SEEK = (200, 60, 160)
ICON = (225, 228, 232)


def font(size, bold=True):
    return ImageFont.truetype(r"C:\Windows\Fonts\segoeuib.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf", size)


def wrap(d, text, f, maxw):
    lines, cur = [], ""
    for w in text.split(" "):
        t = (cur + " " + w).strip()
        if d.textlength(t, font=f) <= maxw or not cur:
            cur = t
        else:
            lines.append(cur)
            cur = w
    if cur:
        lines.append(cur)
    return lines


def label(d, box, text, color=TEXT, maxsize=17):
    x0, y0, x1, y1 = box
    w, h = x1 - x0 - 6, y1 - y0 - 4
    for size in range(maxsize, 8, -1):
        f = font(size)
        lines = wrap(d, text, f, w)
        lh = size + 3
        if len(lines) * lh <= h and all(d.textlength(l, font=f) <= w for l in lines):
            break
    y = (y0 + y1) / 2 - len(lines) * lh / 2
    for l in lines:
        d.text(((x0 + x1) / 2 - d.textlength(l, font=f) / 2, y), l, font=f, fill=color)
        y += lh


def hatch(d, box, color, step=9):
    x0, y0, x1, y1 = [int(v) for v in box]
    for k in range(-(y1 - y0), x1 - x0, step):
        a = (x0 + max(k, 0), y0 + max(-k, 0))
        e = min(x1 - x0 - k, y1 - y0)
        b = (x0 + k + e, y0 + e)
        d.line([a, b], fill=color, width=1)


def draw_floor(d, ox, oy, size, name, items):
    W, H = size
    d.rectangle([ox - 8, oy - 34, ox + W * S + 8, oy + H * S + 8], fill=PANEL)
    d.text((ox, oy - 31), name, font=font(20), fill=TEXT)

    def px(x, y, w, h):
        return [ox + x * S, oy + y * S, ox + (x + w) * S, oy + (y + h) * S]

    icons = []
    for it in items:
        kind = it[0]
        if kind in COL:
            _, x, y, w, h, text = it
            b = px(x, y, w, h)
            d.rectangle(b, fill=COL[kind], outline=WALL, width=2)
            if kind == 'void':
                hatch(d, b, (70, 74, 84))
            if text:
                label(d, b, text, DIM if kind == 'void' else TEXT)
        else:
            icons.append(it)
    for it in icons:
        kind = it[0]
        if kind in ('stairs', 'esc'):
            _, x, y, w, h = it
            b = px(x, y, w, h)
            d.rectangle(b, fill=(52, 55, 62), outline=ICON, width=2)
            horiz = w >= h
            n = int((w if horiz else h) / (1.0 if kind == 'esc' else 1.4))
            for i in range(1, n):
                if horiz:
                    xx = b[0] + (b[2] - b[0]) * i / n
                    d.line([xx, b[1] + 2, xx, b[3] - 2], fill=ICON if kind == 'stairs' else (120, 200, 230), width=1)
                else:
                    yy = b[1] + (b[3] - b[1]) * i / n
                    d.line([b[0] + 2, yy, b[2] - 2, yy], fill=ICON if kind == 'stairs' else (120, 200, 230), width=1)
            if kind == 'esc':
                d.rectangle(b, outline=(120, 200, 230), width=2)
        elif kind == 'elev':
            _, x, y, w, h = it
            b = px(x, y, w, h)
            d.rectangle(b, fill=(52, 55, 62), outline=ICON, width=2)
            d.line([b[0], b[1], b[2], b[3]], fill=ICON, width=2)
            d.line([b[0], b[3], b[2], b[1]], fill=ICON, width=2)
        elif kind in ('task', 'exit', 'seek', 'chute'):
            _, x, y, text = it
            cx, cy, r = ox + x * S, oy + y * S, 12
            if kind == 'task':
                d.polygon([(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)], fill=TASK, outline=WALL)
                tc = (20, 20, 20)
            elif kind == 'exit':
                d.rectangle([cx - r, cy - r + 2, cx + r, cy + r - 2], fill=EXIT, outline=WALL)
                tc = (255, 255, 255)
            elif kind == 'seek':
                d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=SEEK, outline=WALL)
                tc = (255, 255, 255)
            else:
                d.ellipse([cx - r + 2, cy - r + 2, cx + r - 2, cy + r - 2], fill=(90, 200, 150), outline=WALL)
                tc = (20, 20, 20)
            f = font(13)
            d.text((cx - d.textlength(text, font=f) / 2, cy - 10), text, font=f, fill=tc)


def legend(d, x, y, w, title, lines):
    d.text((x, y), title, font=font(26), fill=TEXT)
    y += 40
    f = font(16, False)
    samples = [('room', 'sklep / sala / pokój'), ('hall', 'duża hala'), ('corr', 'korytarz / pasaż'), ('serv', 'zaplecze / techniczne'),
               ('wet', 'toalety / natryski'), ('out', 'na zewnątrz'), ('void', 'pustka (widać niższe piętro)')]
    cx = x
    for k, t in samples:
        d.rectangle([cx, y, cx + 22, y + 16], fill=COL[k], outline=WALL)
        d.text((cx + 28, y - 3), t, font=f, fill=DIM)
        cx += 44 + d.textlength(t, font=f)
        if cx > x + w - 220:
            cx = x
            y += 24
    y += 28
    cx = x
    marks = [('schody (paski białe)', ICON), ('schody ruchome (paski niebieskie)', (120, 200, 230)), ('winda (X)', ICON),
             ('żółty romb = zadanie', TASK), ('czerwony = wyjście / cel ucieczki', EXIT), ('różowy S = start szukającego', SEEK),
             ('zielony = skrót (zsyp, tunel)', (90, 200, 150))]
    for t, c in marks:
        d.rectangle([cx, y + 2, cx + 14, y + 14], fill=c)
        d.text((cx + 20, y - 3), t, font=f, fill=DIM)
        cx += 38 + d.textlength(t, font=f)
        if cx > x + w - 260:
            cx = x
            y += 24
    y += 34
    for l in lines:
        if l.startswith('#'):
            y += 6
            d.text((x, y), l[1:].strip(), font=font(18), fill=TEXT)
            y += 28
            continue
        for wl in wrap(d, l, f, w):
            d.text((x, y), wl, font=f, fill=(205, 208, 214))
            y += 22
    return y


def render(path, title, size, floors, notes, cols=2):
    W, H = size
    fw, fh = W * S + 16, H * S + 42
    rows = (len(floors) + cols - 1) // cols
    iw = PAD * 2 + cols * fw + (cols - 1) * PAD
    grid_h = rows * fh + (rows - 1) * PAD
    probe = ImageDraw.Draw(Image.new('RGB', (10, 10)))
    full = len(floors) % cols == 0
    lw = iw - PAD * 2 if full else fw - 16
    lh = legend(probe, 0, 0, lw, title, notes)
    ih = PAD * 2 + grid_h + (lh + PAD if full else 0)
    if not full:
        ih = max(ih, PAD * 2 + (rows - 1) * (fh + PAD) + max(fh, lh + 10))
    img = Image.new('RGB', (iw, ih), BG)
    d = ImageDraw.Draw(img)
    for i, (name, items) in enumerate(floors):
        r, c = divmod(i, cols)
        draw_floor(d, PAD + 8 + c * (fw + PAD), PAD + 34 + r * (fh + PAD), size, name, items)
    if full:
        legend(d, PAD, PAD + grid_h + PAD, lw, title, notes)
    else:
        r, c = divmod(len(floors), cols)
        legend(d, PAD + 8 + c * (fw + PAD), PAD + r * (fh + PAD), lw, title, notes)
    img.save(path)
    print(path, img.size)


# ====================================================================== GALERIA (150 x 90 m)
def galeria():
    A = (54, 39, 16, 12)   # atrium zachodnie
    B = (100, 39, 16, 12)  # atrium wschodnie
    common = [
        ('stairs', 72, 6, 8, 10), ('stairs', 144, 0, 6, 6), ('stairs', 144, 84, 6, 6), ('stairs', 0, 84, 6, 6),
        ('elev', 82, 42, 3, 3), ('elev', 86, 42, 3, 3), ('elev', 42, 0, 5, 6),
    ]
    esc_up = [('esc', 56, 36.6, 12, 2), ('esc', 102, 51.4, 12, 2)]
    esc_dn = [('esc', 56, 51.4, 12, 2), ('esc', 102, 36.6, 12, 2)]
    f0 = [
        ('serv', 0, 0, 20, 10, 'RAMPA DOSTAW'), ('serv', 20, 0, 22, 10, 'MAGAZYN + AGREGAT'),
        ('hall', 0, 10, 42, 66, 'HIPERMARKET (regały, kasy, chłodnie)'), ('room', 0, 76, 42, 14, 'WEJŚCIE ZACHODNIE (wózki)'),
        ('serv', 47, 0, 79, 6, 'korytarz techniczny (zaplecze sklepów)'), ('serv', 126, 0, 18, 6, 'ROZDZ.'),
        ('serv', 42, 84, 102, 6, 'korytarz techniczny (zaplecze sklepów)'),
        ('room', 42, 6, 16, 30, 'ODZIEŻ'), ('room', 58, 6, 14, 30, 'OBUWIE'), ('wet', 72, 16, 8, 20, 'WC'),
        ('room', 80, 6, 16, 30, 'KSIĘGARNIA'), ('room', 96, 6, 14, 30, 'APTEKA'), ('room', 110, 6, 16, 30, 'JUBILER'),
        ('corr', 42, 36, 84, 18, ''),
        ('room', 42, 54, 18, 30, 'SPORT'), ('room', 60, 54, 14, 30, 'ZABAWKI'),
        ('corr', 74, 54, 20, 30, 'WEJŚCIE GŁÓWNE (hol, roleta)'), ('serv', 74, 76, 7, 8, ''),
        ('room', 94, 54, 16, 30, 'KAWIARNIA'), ('room', 110, 54, 16, 30, 'BANK (skarbiec)'),
        ('hall', 126, 6, 24, 78, 'ELEKTRO- MARKET'),
        ('corr', A[0], A[1], A[2], A[3], 'FONTANNA (sucha)'), ('corr', B[0], B[1], B[2], B[3], 'STOISKA / wyspy'),
    ] + common + esc_up + [
        ('task', 141.5, 3, '1'), ('task', 40, 2, '2'), ('task', 77.5, 80, '3'), ('task', 118, 76, '5'), ('task', 72.5, 45, '4'),
        ('exit', 87, 81, 'W1'), ('exit', 2, 2, 'W2'), ('seek', 39.5, 78.2, 'S'),
    ]
    f1 = [
        ('serv', 0, 0, 42, 10, 'MAGAZYN MEBLI'), ('hall', 0, 10, 42, 66, 'MEBLE / DOM I OGRÓD (ekspozycje pokoi)'),
        ('room', 0, 76, 42, 14, 'SIŁOWNIA'),
        ('serv', 47, 0, 97, 6, 'korytarz techniczny'), ('serv', 42, 84, 102, 6, 'korytarz techniczny'),
        ('room', 42, 6, 16, 30, 'ODZIEŻ 2'), ('room', 58, 6, 14, 30, 'TELEFONY / GSM'), ('wet', 72, 16, 8, 20, 'WC'),
        ('room', 80, 6, 16, 30, 'FRYZJER'), ('room', 96, 6, 14, 30, 'OPTYK'), ('room', 110, 6, 16, 30, 'BIELIZNA'),
        ('corr', 42, 36, 84, 18, ''),
        ('room', 42, 54, 32, 30, 'SALA ZABAW (basen z kulkami, zjeżdżalnie)'),
        ('room', 74, 54, 20, 30, 'ANTRESOLA nad wejściem'),
        ('serv', 94, 54, 32, 30, 'BIURA ADMINISTRACJI + MONITORING'),
        ('hall', 126, 6, 24, 78, 'KRĘGIELNIA'),
        ('void', A[0], A[1], A[2], A[3], 'ATRIUM'), ('void', B[0], B[1], B[2], B[3], 'ATRIUM'),
    ] + common + esc_up + esc_dn + [
        ('task', 124, 56, '3'), ('task', 40, 2, '6'), ('task', 138, 20, '7'),
    ]
    f2 = [
        ('out', 0, 0, 42, 90, 'PARKING NA DACHU (wraki aut, rampa zjazdowa)'),
        ('serv', 47, 0, 97, 6, 'maszynownia wentylacji / dach techniczny'), ('serv', 42, 84, 102, 6, 'korytarz techniczny'),
        ('room', 42, 6, 30, 30, 'FOOD COURT - lokale, stoliki w pasażu'), ('wet', 72, 16, 8, 20, 'WC'),
        ('room', 80, 6, 30, 30, 'SALON GIER (automaty)'),
        ('corr', 42, 36, 84, 18, ''),
        ('room', 42, 54, 32, 30, 'RESTAURACJA'), ('corr', 74, 54, 20, 30, 'HOL KINA (bar, kasy)'),
        ('hall', 94, 54, 32, 30, 'KINO - SALA 1'), ('hall', 110, 6, 40, 30, 'KINO - SALA 2'),
        ('hall', 126, 36, 24, 48, 'KINO - SALA 3'),
        ('serv', 94, 54, 8, 8, ''),
        ('void', A[0], A[1], A[2], A[3], 'ATRIUM'), ('void', B[0], B[1], B[2], B[3], 'ATRIUM'),
    ] + common + esc_dn + [
        ('task', 98, 58, '8'), ('task', 141, 3, '9'), ('exit', 21, 62, 'W3'), ('chute', 44.5, 8.5, 'Z'),
    ]
    notes = [
        '# Założenia',
        'Rzut 150 x 90 m, 3 piętra po ok. 5 m. Środkiem biegnie pasaż z dwoma atriami (pustka przez wszystkie piętra, szklany dach) - widać i słychać między piętrami, da się zeskoczyć albo zrzucić przedmiot.',
        'Schody ruchome stoją (zwykłe schody); po włączeniu prądu ruszają: szybciej, ale głośno. Za sklepami obiega budynek korytarz techniczny - druga, ciemna sieć dróg (jak zaplecza w prawdziwej galerii).',
        'Sklepy mają rolety: część otwarta, część uchylona (czołganie), część zamknięta do otwarcia z monitoringu.',
        '# Zadania (propozycje miejsc)',
        '1 rozdzielnia główna - bezpieczniki.  2 agregat przy rampie - paliwo i rozruch.  3 ochrona / monitoring - kamery, rolety sklepów.  4 sterownia schodów ruchomych.  5 skarbiec banku - karta lub kod.',
        '6 magazyn mebli - wózek widłowy / paleta jako most.  7 kręgielnia - maszynownia torów.  8 kabina projekcyjna - projektor jako wabik.  9 wentylatornia - wejście w kanały.',
        '# Wyjścia',
        'W1 wejście główne (roleta, jak dzisiejsza brama).  W2 rampa dostaw.  W3 zjazd z parkingu na dachu.  Z = zsyp na śmieci z food courtu na rampę (skrót tylko w dół).',
    ]
    render(os.path.join(OUT, 'galeria.png'), 'OPUSZCZONA GALERIA HANDLOWA - szkic wstępny',
           (150, 90), [('PIĘTRO 0 - parter', f0), ('PIĘTRO +1', f1), ('PIĘTRO +2 - food court i kino', f2)], notes)


# ====================================================================== SZKOŁA (110 x 76 m)
def szkola():
    st = [('stairs', 0, 0, 10, 9), ('stairs', 100, 0, 10, 9), ('stairs', 0, 68, 10, 8), ('stairs', 104, 46, 6, 8), ('elev', 95, 1, 4, 4)]
    yard = ('out', 24, 24, 56, 52, 'DZIEDZINIEC (boisko, zarośnięte)')
    yard_up = ('void', 24, 24, 56, 52, 'dziedziniec')
    f0 = [
        yard, ('out', 80, 24, 6, 22, ''),
        ('room', 10, 0, 10, 9, 'KLASA'), ('room', 20, 0, 10, 9, 'PIELĘGN.'), ('room', 30, 0, 12, 9, 'SEKRETARIAT'),
        ('room', 42, 0, 10, 9, 'DYREKTOR'), ('room', 52, 0, 16, 9, 'POKÓJ NAUCZYCIELSKI'), ('room', 68, 0, 13, 9, 'KLASA'),
        ('room', 81, 0, 13, 9, 'KLASA'), ('corr', 94, 0, 6, 9, ''),
        ('corr', 0, 9, 110, 6, 'korytarz główny'),
        ('room', 24, 15, 14, 9, 'SKLEPIK'), ('serv', 38, 15, 6, 9, 'PORT.'), ('corr', 44, 15, 22, 9, 'HOL / WEJŚCIE'),
        ('room', 66, 15, 20, 9, 'KLASA'),
        ('hall', 0, 15, 24, 39, 'STOŁÓWKA'), ('serv', 0, 54, 24, 14, 'KUCHNIA'), ('corr', 10, 68, 14, 8, ''),
        ('corr', 86, 15, 6, 31, ''), ('room', 92, 15, 18, 17, 'SZATNIE WF'), ('serv', 92, 32, 18, 14, 'MAGAZYN SPRZĘTU'),
        ('hall', 80, 46, 30, 30, 'SALA GIMNASTYCZNA (wys. 2 piętra)'),
    ] + st + [
        ('task', 41, 1.2, '3'), ('exit', 55, 74, 'W1'), ('exit', 17, 73, 'W2'), ('exit', 108, 73.5, 'W3'), ('seek', 64.5, 22.5, 'S'),
    ]
    f1 = [
        yard_up, ('void', 80, 24, 6, 22, ''),
        ('room', 10, 0, 12, 9, 'KLASA'), ('room', 22, 0, 22, 9, 'PRACOWNIA CHEMICZNA'), ('serv', 44, 0, 8, 9, 'ODCZ.'),
        ('room', 52, 0, 20, 9, 'PRACOWNIA BIOLOGICZNA'), ('room', 72, 0, 11, 9, 'KLASA'), ('room', 83, 0, 11, 9, 'KLASA'),
        ('corr', 94, 0, 6, 9, ''),
        ('corr', 0, 9, 110, 6, 'korytarz główny'),
        ('room', 24, 15, 12, 9, 'KLASA'), ('hall', 36, 15, 30, 9, 'BIBLIOTEKA (regały)'), ('room', 66, 15, 20, 9, 'CZYTELNIA'),
        ('room', 0, 15, 9, 13, 'KLASA'), ('room', 0, 28, 9, 13, 'KLASA'), ('room', 0, 41, 9, 13, 'KLASA'), ('wet', 0, 54, 9, 14, 'WC'),
        ('corr', 9, 15, 6, 61, ''), ('room', 15, 15, 9, 13, 'KLASA'), ('room', 15, 28, 9, 16, 'KLASA'), ('room', 15, 44, 9, 16, 'KLASA'),
        ('room', 15, 60, 9, 16, 'KLASA'),
        ('corr', 86, 15, 6, 31, ''), ('room', 92, 15, 18, 31, 'PRACOWNIA KOMPUTEROWA'),
        ('void', 80, 46, 30, 30, 'pustka nad salą'), ('corr', 80, 46, 30, 5, 'BALKON / antresola'),
    ] + st + [('task', 51, 1.2, '5')]
    f2 = [
        yard_up, ('void', 80, 24, 6, 22, ''),
        ('room', 10, 0, 24, 9, 'PRACOWNIA FIZYCZNA'), ('corr', 0, 9, 34, 6, ''), ('corr', 74, 9, 36, 6, ''),
        ('hall', 34, 0, 40, 24, 'AULA (scena, widownia, kotary)'),
        ('room', 74, 0, 20, 9, 'SALA MUZYCZNA'), ('corr', 94, 0, 6, 9, ''),
        ('room', 24, 15, 10, 9, 'KLASA'), ('room', 74, 15, 12, 9, 'PLASTYKA'),
        ('room', 0, 15, 9, 13, 'KLASA'), ('room', 0, 28, 9, 13, 'KLASA'), ('room', 0, 41, 9, 13, 'KLASA'), ('wet', 0, 54, 9, 14, 'WC'),
        ('corr', 9, 15, 6, 61, ''), ('serv', 15, 15, 9, 9, 'RADIO- WĘZEŁ'), ('room', 15, 24, 9, 18, 'KLASA'),
        ('room', 15, 42, 9, 17, 'KLASA'), ('room', 15, 59, 9, 17, 'KLASA'),
        ('corr', 86, 15, 6, 31, ''), ('serv', 92, 15, 18, 31, 'STRYCH / MAGAZYN (stare ławki)'),
        ('out', 80, 46, 30, 30, 'DACH SALI GIMNASTYCZNEJ'),
    ] + st + [('task', 23, 16.2, '4'), ('task', 54, 5, '7'), ('chute', 95, 55, 'D')]
    fm = [
        ('void', 24, 24, 56, 52, 'grunt'), ('void', 86, 0, 24, 46, 'grunt'), ('void', 80, 24, 6, 22, ''),
        ('serv', 10, 0, 24, 9, 'KOTŁOWNIA'), ('serv', 34, 0, 14, 9, 'SKŁAD OPAŁU'), ('serv', 48, 0, 10, 9, 'ROZDZ.'),
        ('room', 58, 0, 28, 9, 'SCHRON (drzwi stalowe)'),
        ('corr', 0, 9, 86, 6, 'korytarz piwnicy'),
        ('room', 24, 15, 62, 9, 'SZATNIE (boksy z siatki)'),
        ('serv', 0, 15, 24, 24, 'MAGAZYN KUCHNI / chłodnia'), ('serv', 0, 39, 24, 15, 'WARSZTAT WOŹNEGO'),
        ('room', 0, 54, 24, 14, 'ARCHIWUM'), ('corr', 10, 68, 14, 8, ''),
        ('serv', 24, 56, 56, 5, 'TUNEL TECHNICZNY pod dziedzińcem'),
        ('wet', 80, 46, 30, 16, 'NATRYSKI'), ('room', 80, 62, 30, 14, 'SIŁOWNIA / magazyn materacy'),
        ('stairs', 0, 0, 10, 9), ('stairs', 0, 68, 10, 8), ('stairs', 104, 46, 6, 8),
        ('task', 57, 1.2, '1'), ('task', 33, 1.2, '2'), ('task', 23, 40.2, '6'), ('chute', 26.5, 58.5, 'T'),
    ]
    notes = [
        '# Założenia',
        'Budynek w kształcie litery U, 110 x 76 m, 4 poziomy (piwnica, parter, +1, +2). Skrzydło zachodnie: stołówka i klasy, wschodnie: sala gimnastyczna na dwa piętra. Długie korytarze z szafkami, w klasach przewrócone ławki.',
        'Dziedziniec jest otwarty - z okien pięter widać, kto po nim biegnie. T = tunel techniczny pod dziedzińcem (czołganie, łączy piwnicę z natryskami pod salą). D = dach sali: zejście drabiną pożarową na dziedziniec (tylko w dół).',
        '# Zadania (propozycje miejsc)',
        '1 rozdzielnia - bezpieczniki.  2 kotłownia - zawór i piec (para zasłania widok w piwnicy).  3 sekretariat - gablota z kluczami.  4 radiowęzeł - dzwonek / komunikat jako wabik (obecny system głośników).',
        '5 zaplecze chemii - odczynniki do przepalenia kłódki.  6 warsztat woźnego - nożyce do łańcucha.  7 aula - reżyserka (światła sceny, kurtyna).',
        '# Wyjścia',
        'W1 brama dziedzińca (łańcuch z kłódką).  W2 wyjście kuchenne.  W3 drzwi ewakuacyjne sali gimnastycznej.',
    ]
    render(os.path.join(OUT, 'szkola.png'), 'OPUSZCZONA SZKOŁA - szkic wstępny', (110, 76),
           [('PIĘTRO -1 - piwnica', fm), ('PIĘTRO 0 - parter', f0), ('PIĘTRO +1', f1), ('PIĘTRO +2', f2)], notes)


# ====================================================================== SZPITAL (130 x 80 m)
def szpital():
    hub = [('corr', 50, 30, 30, 9, ''), ('stairs', 52, 31, 9, 7), ('elev', 65, 31, 5, 5), ('elev', 72, 31, 5, 5)]
    st = [('stairs', 0, 45, 10, 9), ('stairs', 120, 45, 10, 9), ('stairs', 62, 0, 6, 6)]
    corr = [('corr', 0, 39, 130, 6, ''), ('corr', 22, 45, 6, 35, ''), ('corr', 102, 45, 6, 35, ''), ('corr', 62, 6, 6, 24, '')]
    ground = [('out', 0, 0, 50, 30, ''), ('out', 80, 0, 50, 30, ''), ('out', 40, 54, 50, 26, ''), ('out', 0, 54, 10, 26, ''),
              ('out', 120, 54, 10, 26, '')]
    air = [('void', 0, 0, 50, 30, ''), ('void', 80, 0, 50, 30, ''), ('void', 40, 54, 50, 26, ''), ('void', 0, 54, 10, 26, ''),
           ('void', 120, 54, 10, 26, '')]
    f0 = ground + corr + [
        ('out', 40, 54, 50, 26, 'PLAC PRZED WEJŚCIEM (zarośnięty)'),
        ('room', 0, 30, 16, 9, 'RTG'), ('room', 16, 30, 16, 9, 'TOMOGRAF'), ('room', 32, 30, 18, 9, 'GIPSOWNIA'),
        ('room', 80, 30, 30, 9, 'PORADNIE (gabinety)'), ('room', 110, 30, 20, 9, 'PUNKT POBRAŃ'),
        ('room', 10, 45, 12, 9, 'SOR'), ('room', 28, 45, 12, 9, 'OBSERWACJA'), ('room', 40, 45, 10, 9, 'APTEKA'),
        ('corr', 50, 45, 30, 9, 'HOL GŁÓWNY + REJESTRACJA'), ('room', 80, 45, 22, 9, 'BUFET'), ('room', 108, 45, 12, 9, 'SZATNIA'),
        ('room', 10, 54, 12, 20, 'SALA ZABIEGOWA'), ('room', 28, 54, 12, 20, 'REANI- MACJA'),
        ('out', 0, 74, 40, 6, 'PODJAZD KARETEK'),
        ('hall', 90, 54, 12, 26, 'SALA ĆWICZEŃ'), ('wet', 108, 54, 12, 26, 'BASEN REHAB. (pusty)'),
        ('serv', 50, 0, 12, 18, 'KUCHNIA'), ('hall', 50, 18, 12, 12, 'STOŁÓWKA'),
        ('room', 68, 0, 12, 14, 'ADMINI- STRACJA'), ('room', 68, 14, 12, 16, 'KAPLICA'),
    ] + hub + st + [
        ('task', 49, 46.2, '2'), ('task', 79, 1.2, '8'), ('exit', 65, 56, 'W1'), ('exit', 38, 77, 'W2'), ('seek', 52, 52.4, 'S'),
    ]
    f1 = air + corr + [
        ('hall', 0, 30, 16, 9, 'SALA OPER. 1'), ('hall', 16, 30, 16, 9, 'SALA OPER. 2'), ('serv', 32, 30, 18, 9, 'STERYLIZACJA'),
        ('room', 80, 30, 30, 9, 'LABORATORIUM'), ('serv', 110, 30, 20, 9, 'BANK KRWI'),
        ('room', 10, 45, 12, 9, 'ŚLUZA'), ('room', 28, 45, 22, 9, 'SALA POOPERACYJNA'),
        ('corr', 50, 45, 30, 9, 'POCZEKALNIA'), ('room', 80, 45, 22, 9, 'DYŻURKA LEKARSKA'), ('room', 108, 45, 12, 9, 'USG'),
        ('hall', 10, 54, 12, 26, 'OIOM'), ('hall', 28, 54, 12, 26, 'OIOM'),
        ('room', 90, 54, 12, 26, 'PORODÓWKA'), ('room', 108, 54, 12, 26, 'NOWO- RODKI'),
        ('room', 50, 0, 12, 30, 'INTERNA - sale'), ('room', 68, 0, 12, 12, 'SALE CHORYCH'),
        ('serv', 68, 12, 12, 8, 'DYŻURKA PIEL.'), ('room', 68, 20, 12, 10, 'SALE CHORYCH'),
    ] + hub + st + [
        ('task', 79, 13.2, '3'), ('task', 129, 31.2, '4'), ('task', 49, 31.2, '5'), ('chute', 25, 76, 'Z'),
    ]
    f2 = air + corr + [
        ('room', 0, 30, 50, 9, 'PSYCHIATRIA - izolatki (kraty w oknach)'), ('room', 80, 30, 50, 9, 'PEDIATRIA - sale'),
        ('serv', 10, 45, 12, 9, 'KRATA / śluza'), ('room', 28, 45, 22, 9, 'GABINET ZABIEGOWY (EW)'),
        ('corr', 50, 45, 30, 9, 'HOL PIĘTRA'), ('room', 80, 45, 22, 9, 'DYŻURKA'), ('room', 108, 45, 12, 9, 'KUCHENKA'),
        ('room', 10, 54, 12, 26, 'SALE'), ('hall', 28, 54, 12, 26, 'ŚWIETLICA'),
        ('room', 90, 54, 12, 26, 'SALE'), ('hall', 108, 54, 12, 26, 'POKÓJ ZABAW'),
        ('out', 50, 0, 30, 30, ''), ('out', 50, 6, 12, 24, 'TARAS'), ('out', 68, 6, 12, 24, 'LĄDOWISKO (H)'),
    ] + hub + st + [
        ('task', 21, 46.2, '7'), ('chute', 25, 76, 'Z'), ('exit', 78, 8, 'W4'),
    ]
    fm = [('void', 0, 0, 62, 30, 'grunt'), ('void', 68, 0, 62, 30, 'grunt'), ('void', 40, 54, 50, 26, 'grunt'),
          ('void', 0, 54, 10, 26, ''), ('void', 120, 54, 10, 26, '')] + corr[:3] + [
        ('serv', 62, 0, 6, 30, 'TUNEL'),
        ('room', 0, 30, 24, 9, 'KOSTNICA (chłodnie)'), ('room', 24, 30, 26, 9, 'PROSEKTORIUM'),
        ('serv', 80, 30, 20, 9, 'KOTŁOWNIA'), ('serv', 100, 30, 30, 9, 'AGREGAT + ROZDZIELNIA'),
        ('serv', 10, 45, 12, 9, 'SPALARNIA'), ('serv', 28, 45, 22, 9, 'MAGAZYN BRUDNY'),
        ('room', 50, 45, 30, 9, 'ARCHIWUM (kartoteki)'), ('serv', 80, 45, 22, 9, 'GAZY MEDYCZNE'), ('serv', 108, 45, 12, 9, 'SKŁAD'),
        ('serv', 10, 54, 12, 26, 'PRALNIA'), ('serv', 28, 54, 12, 26, 'MAGAZYN BIELIZNY'),
        ('serv', 90, 54, 12, 26, 'MAGAZYN APTECZNY'), ('serv', 108, 54, 12, 26, 'WARSZTAT'),
    ] + hub + [('stairs', 0, 45, 10, 9), ('stairs', 120, 45, 10, 9)] + [
        ('task', 129, 31.2, '1'), ('task', 23, 31.2, '6'), ('task', 79, 46.2, '9'), ('exit', 65, 3, 'W3'), ('chute', 25, 76, 'Z'),
    ]
    notes = [
        '# Założenia',
        'Blok główny 130 m z korytarzem przez całą długość, skrzydło północne i dwa południowe; 4 poziomy (piwnica, parter, +1, +2). W środku hol z klatką główną i dwiema windami łóżkowymi (duże - mieszczą kilka osób i łóżko).',
        'Korytarze zastawione łóżkami, wózkami i parawanami (zasłony = kryjówki, przez które widać cień). Z = zsyp na bieliznę z pięter do pralni w piwnicy (szybki zjazd tylko w dół, głośny).',
        'Piętro +2: psychiatria za kratą (osobny klucz), pediatria, taras z lądowiskiem na dachu skrzydła północnego.',
        '# Zadania (propozycje miejsc)',
        '1 agregat + rozdzielnia - prąd (windy, światła).  2 apteka - leki do apteczek.  3 dyżurka pielęgniarek - klucze do oddziałów.  4 bank krwi / laboratorium - wirówka, próbka.  5 sterylizacja - autoklaw (hałas, para).',
        '6 kostnica - klucz w jednej z chłodni.  7 krata psychiatrii - otwierana z dyżurki.  8 administracja - sejf z kodem.  9 archiwum - kod do sejfu w kartotece.',
        '# Wyjścia',
        'W1 wejście główne.  W2 podjazd karetek (brama SOR).  W3 tunel techniczny z piwnicy do zewnętrznej kotłowni.  W4 lądowisko - wezwanie pomocy z dachu (alternatywny cel: flara / radio).',
    ]
    render(os.path.join(OUT, 'szpital.png'), 'OPUSZCZONY SZPITAL - szkic wstępny', (130, 80),
           [('PIĘTRO -1 - piwnica', fm), ('PIĘTRO 0 - parter', f0), ('PIĘTRO +1', f1), ('PIĘTRO +2', f2)], notes)


OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.abspath(__file__))
os.makedirs(OUT, exist_ok=True)
galeria()
szkola()
szpital()
