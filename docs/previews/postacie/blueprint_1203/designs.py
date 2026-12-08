# 6 propozycji modelu gracza (blueprint 03.12.2026). Jednostki: metry, układ Unity (+X prawo, +Y góra, +Z przód).
# Każda część = otoczka wypukła kul (sphere-swept): box / frustum / kapsuła / elipsoida. Części z sym=True są lustrzane na L.
import numpy as np

def _sph(c, r, n=14):
    c = np.array(c, float)
    u = np.linspace(0, np.pi, n); v = np.linspace(0, 2 * np.pi, 2 * n)
    uu, vv = np.meshgrid(u, v)
    p = np.stack([np.sin(uu) * np.cos(vv), np.cos(uu), np.sin(uu) * np.sin(vv)], -1).reshape(-1, 3)
    return c + p * r

def box(c, w, h, d, r=0.02):
    pts = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                pts.append(_sph((c[0] + sx * (w / 2 - r), c[1] + sy * (h / 2 - r), c[2] + sz * (d / 2 - r)), r, 6))
    return np.vstack(pts)

def frustum(y0, y1, wb, db, wt, dt, r=0.04, z=0.0):
    pts = []
    for y, w, d in ((y0, wb, db), (y1, wt, dt)):
        yy = y + r if y == y0 else y - r
        for sx in (-1, 1):
            for sz in (-1, 1):
                pts.append(_sph((sx * (w / 2 - r), yy, z + sz * (d / 2 - r)), r, 6))
    return np.vstack(pts)

def cap(p1, p2, r1, r2=None):
    r2 = r1 if r2 is None else r2
    return np.vstack([_sph(p1, r1), _sph(p2, r2)])

def ell(c, rx, ry, rz):
    p = _sph((0, 0, 0), 1.0, 18)
    return np.array(c, float) + p * np.array([rx, ry, rz])

def P(name, pts, color, sym=False, tag=''):
    return dict(name=name, pts=pts, color=color, sym=sym, tag=tag)

SKIN = '#e8b48a'

DESIGNS = []

# 1 ---------------------------------------------------------------------------------------------
c = dict(hood='#4f6d8f', jeans='#3b4a66', shoe='#e9e9e9', sole='#9a9a9a', hair='#3a2a20')
DESIGNS.append(dict(
    key='1_Ziomek', name='Ziomek', sub='stylizowany realizm',
    idea='Normalny chłopak z bluzą, jeansami i sneakersami. Proporcje jak w kreskówkowych '
         'grach party: głowa ok. 1/4,5 wzrostu, szerokie uda, duże buty. Najbliżej obecnego '
         'stylu gry, tylko poprawione proporcje.',
    mats=[('Bluza z kapturem (mat, lekki szum tkaniny)', c['hood']), ('Jeansy (ciemne, przetarcia na kolanach)', c['jeans']),
          ('Sneakersy (biały + szara podeszwa)', c['shoe']), ('Skóra / twarz (zdjęcie lub prosta mimika)', SKIN), ('Włosy (bryła, nie pasma)', c['hair'])],
    tris=1800,
    parts=[
        P('noga góra', cap((0.11, 0.64, 0), (0.11, 0.35, 0.0), 0.100, 0.092), c['jeans'], True, 'leg'),
        P('noga dół', cap((0.11, 0.35, 0.0), (0.11, 0.11, -0.01), 0.090, 0.080), c['jeans'], True, 'leg'),
        P('but', box((0.11, 0.055, 0.035), 0.15, 0.11, 0.30, 0.045), c['shoe'], True, 'foot'),
        P('podeszwa', box((0.11, 0.015, 0.035), 0.155, 0.03, 0.305, 0.012), c['sole'], True, 'foot'),
        P('biodra', frustum(0.60, 0.74, 0.37, 0.22, 0.38, 0.22, 0.05), c['jeans'], False, 'torso'),
        P('bluza', frustum(0.66, 1.33, 0.39, 0.23, 0.43, 0.24, 0.07), c['hood'], False, 'torso'),
        P('kieszeń', box((0, 0.86, 0.105), 0.24, 0.12, 0.03, 0.012), '#456281', False, ''),
        P('kaptur', ell((0, 1.32, -0.10), 0.16, 0.07, 0.08), '#466382', False, ''),
        P('ramię', cap((0.275, 1.26, 0), (0.285, 1.00, 0), 0.066, 0.062), c['hood'], True, 'arm'),
        P('przedramię', cap((0.285, 1.00, 0), (0.29, 0.77, 0.01), 0.060, 0.054), c['hood'], True, 'arm'),
        P('dłoń', ell((0.29, 0.715, 0.01), 0.045, 0.062, 0.052), SKIN, True, 'arm'),
        P('szyja', cap((0, 1.30, 0), (0, 1.40, 0.0), 0.060), SKIN, False, ''),
        P('głowa', ell((0, 1.565, 0.01), 0.17, 0.21, 0.19), SKIN, False, 'head'),
        P('włosy', ell((0, 1.655, -0.015), 0.178, 0.135, 0.195), c['hair'], False, 'head'),
    ]))

# 2 ---------------------------------------------------------------------------------------------
c = dict(top='#d9773a', pants='#5b4a7a', shoe='#3b3b3b', sole='#d9d2c0', hair='#6b4226')
DESIGNS.append(dict(
    key='2_Kluska', name='Kluska', sub='chibi',
    idea='Duża okrągła głowa (ponad 1/4 wzrostu), krótki pękaty tułów, grube nogi i '
         'wielkie buty. Najbardziej "słodki" i czytelny z daleka - widać kto jest kim po '
         'samej głowie. Śmiesznie wygląda przy zabijaniu i ragdollu.',
    mats=[('Koszulka / sweter (pomarańcz)', c['top']), ('Spodnie (fiolet)', c['pants']),
          ('Buty (ciemne, jasna gruba podeszwa)', c['shoe']), ('Skóra, duże oczy na teksturze', SKIN), ('Grzywka (bryła)', c['hair'])],
    tris=1500,
    parts=[
        P('noga', cap((0.11, 0.62, 0), (0.11, 0.15, 0.0), 0.112, 0.102), c['pants'], True, 'leg'),
        P('but', ell((0.11, 0.075, 0.045), 0.125, 0.075, 0.185), c['shoe'], True, 'foot'),
        P('podeszwa', box((0.11, 0.02, 0.045), 0.20, 0.04, 0.34, 0.018), c['sole'], True, 'foot'),
        P('tułów', ell((0, 0.97, 0), 0.215, 0.37, 0.165), c['top'], False, 'torso'),
        P('ręka', cap((0.235, 1.20, 0), (0.255, 0.80, 0.01), 0.072, 0.066), c['top'], True, 'arm'),
        P('dłoń', ell((0.258, 0.735, 0.01), 0.060, 0.065, 0.060), SKIN, True, 'arm'),
        P('głowa', ell((0, 1.56, 0.02), 0.27, 0.25, 0.25), SKIN, False, 'head'),
        P('grzywka', ell((0, 1.67, -0.005), 0.28, 0.16, 0.265), c['hair'], False, 'head'),
    ]))

# 3 ---------------------------------------------------------------------------------------------
c = dict(coat='#6f8f5a', pants='#4b3b33', shoe='#7a4b2a', beanie='#b84a4a')
DESIGNS.append(dict(
    key='3_Gruszka', name='Gruszka', sub='wąskie barki, ciężki dół',
    idea='Sylwetka gruszki: wąskie, opadające barki, szerokie biodra i bardzo grube uda. '
         'Głowa jajowata w czapce. Postać wygląda niezgrabnie i bezbronnie - pasuje do '
         'chowania się i uciekania przed zabójcą.',
    mats=[('Kurtka / parka (oliwka, pikowanie)', c['coat']), ('Spodnie sztruksowe (brąz)', c['pants']),
          ('Buty za kostkę (skóra)', c['shoe']), ('Czapka beanie (czerwona, prążki)', c['beanie']), ('Skóra', SKIN)],
    tris=1700,
    parts=[
        P('udo', cap((0.12, 0.63, 0), (0.115, 0.33, 0.0), 0.128, 0.098), c['pants'], True, 'leg'),
        P('łydka', cap((0.115, 0.33, 0.0), (0.11, 0.12, -0.01), 0.094, 0.078), c['pants'], True, 'leg'),
        P('but', box((0.11, 0.06, 0.03), 0.15, 0.12, 0.28, 0.05), c['shoe'], True, 'foot'),
        P('biodra', frustum(0.58, 0.80, 0.47, 0.29, 0.46, 0.28, 0.08), c['pants'], False, 'torso'),
        P('kurtka', frustum(0.66, 1.32, 0.48, 0.30, 0.30, 0.20, 0.08), c['coat'], False, 'torso'),
        P('ramię', cap((0.205, 1.24, 0), (0.25, 0.99, 0.0), 0.062, 0.058), c['coat'], True, 'arm'),
        P('przedramię', cap((0.25, 0.99, 0.0), (0.27, 0.77, 0.01), 0.056, 0.050), c['coat'], True, 'arm'),
        P('dłoń', ell((0.272, 0.715, 0.01), 0.042, 0.058, 0.048), SKIN, True, 'arm'),
        P('szyja', cap((0, 1.29, 0), (0, 1.39, 0.0), 0.055), SKIN, False, ''),
        P('głowa', ell((0, 1.56, 0.01), 0.19, 0.225, 0.20), SKIN, False, 'head'),
        P('czapka', ell((0, 1.67, -0.01), 0.198, 0.15, 0.208), c['beanie'], False, 'head'),
    ]))

# 4 ---------------------------------------------------------------------------------------------
c = dict(shirt='#3f8fa8', pants='#2f3a48', shoe='#c9c3b5', hair='#2c2420')
DESIGNS.append(dict(
    key='4_Klocek', name='Klocek 2.0', sub='zaokrąglone klocki',
    idea='Rozwinięcie obecnego ludzika z klocków: te same bryły pod animacje, ale fazowane '
         'krawędzie, węższy tułów, ręce bliżej ciała, grube kwadratowe nogi i oddzielny but. '
         'Najmniej ryzyka - animacje były robione pod klocki.',
    mats=[('Koszulka (morski)', c['shirt']), ('Spodnie (granat)', c['pants']), ('Buty (beż)', c['shoe']),
          ('Skóra + twarz ze zdjęcia na przodzie głowy', SKIN), ('Włosy (płyta na czubku)', c['hair'])],
    tris=700,
    parts=[
        P('noga góra', box((0.105, 0.50, 0), 0.20, 0.34, 0.21, 0.03), c['pants'], True, 'leg'),
        P('noga dół', box((0.105, 0.20, 0), 0.20, 0.30, 0.21, 0.03), c['pants'], True, 'leg'),
        P('but', box((0.105, 0.045, 0.03), 0.21, 0.09, 0.28, 0.03), c['shoe'], True, 'foot'),
        P('tułów', box((0, 1.00, 0), 0.40, 0.66, 0.24, 0.04), c['shirt'], False, 'torso'),
        P('ramię', box((0.275, 1.12, 0), 0.15, 0.25, 0.15, 0.03), c['shirt'], True, 'arm'),
        P('przedramię', box((0.275, 0.87, 0), 0.14, 0.26, 0.14, 0.03), SKIN, True, 'arm'),
        P('dłoń', box((0.275, 0.71, 0), 0.13, 0.07, 0.13, 0.03), SKIN, True, 'arm'),
        P('głowa', box((0, 1.575, 0), 0.44, 0.44, 0.40, 0.06), SKIN, False, 'head'),
        P('włosy', box((0, 1.74, -0.01), 0.45, 0.11, 0.42, 0.04), c['hair'], False, 'head'),
    ]))

# 5 ---------------------------------------------------------------------------------------------
c = dict(body='#e6dfcf', overall='#c94f5d', shoe='#2f2f35', cap='#2d6fb3')
DESIGNS.append(dict(
    key='5_Winylek', name='Winylek', sub='figurka winylowa',
    idea='Jak kolekcjonerska figurka z winylu: duża zaokrąglona głowa-pudełko, proste rurki '
         'zamiast rąk i nóg, półmatowy plastik. Bardzo mało trójkątów, łatwo zrobić wiele '
         'wariantów kolorów i nadruków.',
    mats=[('Plastik ciała (kość słoniowa, półmat)', c['body']), ('Ogrodniczki (czerwień)', c['overall']),
          ('Buty (grafit)', c['shoe']), ('Daszek czapki (niebieski)', c['cap']), ('Twarz: proste oczy-kropki na teksturze', SKIN)],
    tris=1100,
    parts=[
        P('noga', cap((0.10, 0.64, 0), (0.10, 0.11, 0.0), 0.096), c['overall'], True, 'leg'),
        P('stopa', ell((0.10, 0.065, 0.045), 0.105, 0.065, 0.165), c['shoe'], True, 'foot'),
        P('tułów', box((0, 0.99, 0), 0.37, 0.64, 0.23, 0.11), c['overall'], False, 'torso'),
        P('ręka', cap((0.245, 1.23, 0), (0.262, 0.79, 0.01), 0.060), c['body'], True, 'arm'),
        P('dłoń', ell((0.264, 0.725, 0.012), 0.058, 0.062, 0.058), c['body'], True, 'arm'),
        P('szyja', cap((0, 1.30, 0), (0, 1.40, 0.0), 0.05), c['body'], False, ''),
        P('głowa', box((0, 1.575, 0.01), 0.46, 0.42, 0.40, 0.15), c['body'], False, 'head'),
        P('czapka', box((0, 1.765, -0.01), 0.44, 0.07, 0.40, 0.035), c['cap'], False, 'head'),
        P('daszek', box((0, 1.74, 0.23), 0.30, 0.025, 0.14, 0.01), c['cap'], False, 'head'),
    ]))

# 6 ---------------------------------------------------------------------------------------------
c = dict(hoodie='#5e5f66', hood='#55565c', cargo='#6d6a4f', shoe='#2a2a2a', sole='#cfcfcf')
DESIGNS.append(dict(
    key='6_Kapturek', name='Kapturek', sub='oversize bluza + bojówki',
    idea='Za duża bluza z kapturem na głowie (głowa + kaptur dają dużą czytelną bryłę), '
         'rękawy do połowy dłoni, workowate bojówki z kieszeniami na udach i ciężkie buty. '
         'Pasuje do klimatu opuszczonych miejsc i nocnych akcji.',
    mats=[('Bluza oversize (szary grafit, ściągacze)', c['hoodie']), ('Kaptur (wnętrze ciemniejsze)', c['hood']),
          ('Bojówki (khaki, kieszenie)', c['cargo']), ('Buty (czarne, biała podeszwa)', c['shoe']), ('Skóra / twarz w cieniu kaptura', SKIN)],
    tris=2000,
    parts=[
        P('udo', cap((0.11, 0.63, 0), (0.115, 0.33, 0.0), 0.112, 0.104), c['cargo'], True, 'leg'),
        P('łydka', cap((0.115, 0.33, 0.0), (0.12, 0.15, -0.005), 0.104, 0.110), c['cargo'], True, 'leg'),
        P('kieszeń', box((0.205, 0.44, 0.0), 0.05, 0.15, 0.13, 0.015), '#625f46', True, ''),
        P('but', box((0.12, 0.06, 0.035), 0.155, 0.10, 0.30, 0.04), c['shoe'], True, 'foot'),
        P('podeszwa', box((0.12, 0.018, 0.035), 0.16, 0.036, 0.305, 0.014), c['sole'], True, 'foot'),
        P('bluza', frustum(0.60, 1.35, 0.45, 0.27, 0.38, 0.24, 0.08), c['hoodie'], False, 'torso'),
        P('ściągacz', frustum(0.60, 0.66, 0.44, 0.265, 0.44, 0.265, 0.03), '#55565c', False, ''),
        P('rękaw', cap((0.235, 1.26, 0), (0.265, 0.98, 0.0), 0.076, 0.072), c['hoodie'], True, 'arm'),
        P('rękaw dół', cap((0.265, 0.98, 0.0), (0.28, 0.75, 0.01), 0.072, 0.068), c['hoodie'], True, 'arm'),
        P('dłoń', ell((0.282, 0.71, 0.01), 0.040, 0.045, 0.045), SKIN, True, 'arm'),
        P('kaptur', ell((0, 1.585, -0.02), 0.23, 0.25, 0.23), c['hood'], False, 'head'),
        P('twarz', ell((0, 1.55, 0.04), 0.155, 0.19, 0.17), SKIN, False, 'head'),
        P('sznurki', box((0, 1.27, 0.125), 0.12, 0.14, 0.012, 0.005), '#d8d8d8', False, ''),
    ]))
