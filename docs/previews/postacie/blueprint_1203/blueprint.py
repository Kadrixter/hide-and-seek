# Blueprinty 6 modeli gracza. python blueprint.py <out_dir>
# Rzut przód / bok / góra z wymiarami, szkielet rigu (stały w grze), duch obecnego modelu (LowPolyHuman), tabela proporcji.
import sys, os, json
import numpy as np
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.patches import Polygon
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from designs import DESIGNS

OUT = sys.argv[1] if len(sys.argv) > 1 else '.'
os.makedirs(OUT, exist_ok=True)
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..', '..'))
CUR = os.path.join(ROOT, 'Assets', '_Project', 'Characters', 'Resources', 'LowPolyHuman', 'LowPolyHumanMesh.json')

BG = '#14305a'; GRID = '#21477d'; LINE = '#e8f0ff'; DIM = '#ffd36b'; RIG = '#ff8a3d'; GHOST = '#9fb3d1'
PX = 1.8 / 32
RIGJ = {'Pelvis': (0, 12 * PX), 'Neck': (0, 24 * PX), 'ShR': (6 * PX, 22 * PX), 'ShL': (-6 * PX, 22 * PX),
        'ElR': (6 * PX, 18 * PX), 'ElL': (-6 * PX, 18 * PX), 'HaR': (6 * PX, 12 * PX), 'HaL': (-6 * PX, 12 * PX),
        'HiR': (2 * PX, 12 * PX), 'HiL': (-2 * PX, 12 * PX), 'KnR': (2 * PX, 6 * PX), 'KnL': (-2 * PX, 6 * PX)}
BONES = [('Pelvis', 'Neck'), ('ShR', 'ShL'), ('ShR', 'ElR'), ('ElR', 'HaR'), ('ShL', 'ElL'), ('ElL', 'HaL'),
         ('HiR', 'HiL'), ('HiR', 'KnR'), ('HiL', 'KnL')]

# view: (horizontal axis index, vertical axis index, depth index, depth sign: draw far first)
VIEWS = {'front': (0, 1, 2, 1), 'side': (2, 1, 0, -1), 'top': (0, 2, 1, 1)}


def hull(p):
    p = sorted(set(map(tuple, np.round(p, 5))))
    if len(p) < 3: return np.array(p)
    def cross(o, a, b): return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    lo, up = [], []
    for q in p:
        while len(lo) >= 2 and cross(lo[-2], lo[-1], q) <= 0: lo.pop()
        lo.append(q)
    for q in reversed(p):
        while len(up) >= 2 and cross(up[-2], up[-1], q) <= 0: up.pop()
        up.append(q)
    return np.array(lo[:-1] + up[:-1])


def expand(d):
    out = []
    for p in d['parts']:
        out.append(dict(p, side='R' if p['sym'] else ''))
        if p['sym']:
            q = p['pts'].copy(); q[:, 0] *= -1
            out.append(dict(p, pts=q, side='L'))
    return out


def ghost_mask(view, ext, res=0.004):
    d = json.load(open(CUR))
    h, v, _, _ = VIEWS[view]
    (x0, x1), (y0, y1) = ext
    W, H = int((x1 - x0) / res), int((y1 - y0) / res)
    img = Image.new('L', (W, H), 0); dr = ImageDraw.Draw(img)
    for part in d['parts']:
        pos = np.array(part['pos']).reshape(-1, 3)
        tri = np.array(part['tri']).reshape(-1, 3) if part['tri'] else np.arange(len(pos)).reshape(-1, 3)
        for t in tri:
            pts = [((pos[i, h] - x0) / res, (y1 - pos[i, v]) / res) for i in t]
            dr.polygon(pts, fill=255)
    return np.array(img) / 255.0, (x0, x1, y0, y1)


def ghost_stats():
    d = json.load(open(CUR))
    P = {p['name']: np.array(p['pos']).reshape(-1, 3) for p in d['parts']}
    allp = np.vstack(list(P.values()))
    head = P['Head']; leg = P['LegR']; arm = np.vstack([P['ArmR'], P['ArmL']]); tor = P['Torso']
    def slice_w(pos, y):
        xs = []
        for t in pos.reshape(-1, 3, 3):
            for a, b in ((0, 1), (1, 2), (2, 0)):
                p, q = t[a], t[b]
                if (p[1] - y) * (q[1] - y) <= 0 and p[1] != q[1]:
                    k = (y - p[1]) / (q[1] - p[1]); xs.append(p[0] + k * (q[0] - p[0]))
        return max(xs) - min(xs) if xs else 0
    return dict(height=allp[:, 1].max(), head_w=np.ptp(head[:, 0]), head_h=np.ptp(head[:, 1]),
                shoulders=max(np.ptp(arm[:, 0]), np.ptp(tor[:, 0])), torso=slice_w(tor, 1.0), leg=slice_w(leg, 0.5))


def stats(parts):
    def grp(tag, side=None):
        L = [p['pts'] for p in parts if p['tag'] == tag and (side is None or p['side'] in (side, ''))]
        return np.vstack(L) if L else np.zeros((1, 3))
    allp = np.vstack([p['pts'] for p in parts])
    head = grp('head'); arm = grp('arm'); tor = grp('torso'); leg = grp('leg', 'R')
    def hslice(tag, y, side=None):
        xs = []
        for p in parts:
            if p['tag'] != tag or (side is not None and p['side'] not in (side, '')): continue
            hp = hull(p['pts'][:, [0, 1]])
            for a, b in zip(hp, np.roll(hp, -1, 0)):
                if (a[1] - y) * (b[1] - y) <= 0 and a[1] != b[1]:
                    xs.append(a[0] + (y - a[1]) / (b[1] - a[1]) * (b[0] - a[0]))
        return max(xs) - min(xs) if xs else 0
    return dict(height=allp[:, 1].max(), head_w=np.ptp(head[:, 0]), head_h=np.ptp(head[:, 1]),
                shoulders=np.ptp(np.vstack([arm, tor])[:, 0]), torso=hslice('torso', 1.0), leg=hslice('leg', 0.5, 'R'))


def setup(ax, ext, title):
    (x0, x1), (y0, y1) = ext
    ax.set_facecolor(BG); ax.set_xlim(x0, x1); ax.set_ylim(y0, y1); ax.set_aspect('equal')
    for g in np.arange(np.ceil(x0 * 10) / 10, x1, 0.1): ax.axvline(g, color=GRID, lw=0.6, zorder=0)
    for g in np.arange(np.ceil(y0 * 10) / 10, y1, 0.1): ax.axhline(g, color=GRID, lw=0.6, zorder=0)
    ax.set_xticks([]); ax.set_yticks([])
    for s in ax.spines.values(): s.set_color(LINE); s.set_linewidth(1.2)
    ax.set_title(title, color=LINE, fontsize=13, fontweight='bold', loc='left', family='monospace')


def draw_view(ax, parts, view, ext, ghost=True, rig=False, lw=1.3):
    h, v, dpt, sg = VIEWS[view]
    if ghost:
        m, (x0, x1, y0, y1) = ghost_mask(view, ext)
        rgba = np.zeros(m.shape + (4,)); rgba[..., :3] = matplotlib.colors.to_rgb(GHOST); rgba[..., 3] = m * 0.22
        ax.imshow(rgba, extent=(x0, x1, y0, y1), zorder=1, interpolation='bilinear')
        ax.contour(np.linspace(x0, x1, m.shape[1]), np.linspace(y1, y0, m.shape[0]), m, [0.5],
                   colors=[GHOST], linewidths=1.0, linestyles='--', zorder=1.5)
    order = sorted(parts, key=lambda p: sg * p['pts'][:, dpt].mean())
    for i, p in enumerate(order):
        hp = hull(p['pts'][:, [h, v]])
        ax.add_patch(Polygon(hp, closed=True, fc=p['color'], ec=LINE, lw=lw, alpha=0.93, zorder=2 + i * 0.01))
    if rig:
        for a, b in BONES:
            ax.plot([RIGJ[a][0], RIGJ[b][0]], [RIGJ[a][1], RIGJ[b][1]], color=RIG, lw=1.2, zorder=5, alpha=0.9)
        for k, (x, y) in RIGJ.items():
            ax.plot(x, y, 'o', ms=5, mfc=BG, mec=RIG, mew=1.6, zorder=6)


def dim(ax, a, b, txt, off, vertical=False, size=10):
    (x0, y0), (x1, y1) = a, b
    if vertical:
        X = off
        ax.annotate('', (X, y0), (X, y1), arrowprops=dict(arrowstyle='<->', color=DIM, lw=1.1), zorder=8)
        for y, xx in ((y0, x0), (y1, x1)): ax.plot([xx, X], [y, y], color=DIM, lw=0.6, ls=':', zorder=7)
        ax.text(X + 0.012, (y0 + y1) / 2, txt, color=DIM, fontsize=size, va='center', ha='left', rotation=90, zorder=9, family='monospace')
    else:
        Y = off
        ax.annotate('', (x0, Y), (x1, Y), arrowprops=dict(arrowstyle='<->', color=DIM, lw=1.1), zorder=8)
        for x, yy in ((x0, y0), (x1, y1)): ax.plot([x, x], [yy, Y], color=DIM, lw=0.6, ls=':', zorder=7)
        ax.text((x0 + x1) / 2, Y + 0.012, txt, color=DIM, fontsize=size, ha='center', va='bottom', zorder=9, family='monospace')


def m(v): return ('%.2f m' % v).replace('.', ',')


def ext_of(parts, tag, side=None):
    L = [p['pts'] for p in parts if p['tag'] == tag and (side is None or p['side'] in (side, ''))]
    a = np.vstack(L); return a.min(0), a.max(0)


def sheet(d, G):
    parts = expand(d); S = stats(parts)
    fig = plt.figure(figsize=(19.2, 10.8), dpi=100, facecolor=BG)
    FE = ((-0.62, 0.62), (-0.16, 2.0)); SE = ((-0.42, 0.42), (-0.16, 2.0)); TE = ((-0.5, 0.5), (-0.3, 0.32))
    axF = fig.add_axes([0.015, 0.03, 0.335, 0.86]); setup(axF, FE, 'PRZÓD')
    axS = fig.add_axes([0.355, 0.03, 0.235, 0.86]); setup(axS, SE, 'BOK (lewy)')
    axT = fig.add_axes([0.61, 0.03, 0.375, 0.25]); setup(axT, TE, 'GÓRA')
    draw_view(axF, parts, 'front', FE, rig=True)
    draw_view(axS, parts, 'side', SE)
    draw_view(axT, parts, 'top', TE, lw=1.0)
    # wymiary - przód
    top = S['height']
    dim(axF, (0.0, 0), (0.0, top), 'wzrost ' + m(top), -0.57, vertical=True)
    hmin, hmax = ext_of(parts, 'head')
    dim(axF, (hmax[0], hmin[1]), (hmax[0], hmax[1]), 'głowa ' + m(hmax[1] - hmin[1]), 0.50, vertical=True)
    dim(axF, (hmin[0], hmax[1]), (hmax[0], hmax[1]), m(hmax[0] - hmin[0]), top + 0.06)
    amin, amax = ext_of(parts, 'arm'); tmin, tmax = ext_of(parts, 'torso')
    lo = min(amin[0], tmin[0]); hi = max(amax[0], tmax[0])
    dim(axF, (lo, 1.0), (hi, 1.0), 'barki ' + m(hi - lo), -0.11, size=9)
    lmin, lmax = ext_of(parts, 'leg', 'R')
    dim(axF, (lmin[0], 0.5), (lmax[0], 0.5), 'noga ' + m(S['leg']), 0.03 - 0.0, size=9) if False else None
    ax_leg_y = 0.50
    axF.annotate('', (lmin[0], ax_leg_y), (lmax[0], ax_leg_y), arrowprops=dict(arrowstyle='<->', color=DIM, lw=1.1), zorder=8)
    axF.text(lmax[0] + 0.02, ax_leg_y, 'udo ' + m(S['leg']), color=DIM, fontsize=9, va='center', zorder=9, family='monospace')
    # wymiary - bok
    dim(axS, (hmin[2], hmax[1]), (hmax[2], hmax[1]), 'głowa ' + m(hmax[2] - hmin[2]), top + 0.06, size=9)
    fmin, fmax = ext_of(parts, 'foot', 'R')
    dim(axS, (fmin[2], 0), (fmax[2], 0), 'but ' + m(fmax[2] - fmin[2]), -0.06, size=9)
    dim(axS, (0, 0), (0, 0.675), 'biodro 0,68', -0.38, vertical=True, size=9)
    dim(axS, (0, 0.675), (0, 1.35), 'tułów 0,68', -0.38, vertical=True, size=9)
    # panel
    fig.text(0.61, 0.955, '%s' % d['name'].upper(), color=LINE, fontsize=30, fontweight='bold', family='monospace')
    fig.text(0.61, 0.925, d['sub'] + '  |  03.12.2026  |  ~%d tri' % d['tris'], color=GHOST, fontsize=12, family='monospace')
    import textwrap
    fig.text(0.61, 0.905, textwrap.fill(d['idea'], 74), color=LINE, fontsize=11.5, va='top', linespacing=1.4)
    # tabela proporcji
    y = 0.765
    fig.text(0.61, y, 'PROPORCJE', color=DIM, fontsize=12, fontweight='bold', family='monospace')
    fig.text(0.76, y, 'obecny', color=GHOST, fontsize=11, family='monospace')
    fig.text(0.83, y, 'nowy', color=LINE, fontsize=11, family='monospace')
    fig.text(0.89, y, 'zmiana', color=LINE, fontsize=11, family='monospace')
    rows = [('wzrost', 'height'), ('głowa szer.', 'head_w'), ('głowa wys.', 'head_h'), ('barki (z rękami)', 'shoulders'),
            ('klatka szer.', 'torso'), ('udo grubość', 'leg')]
    for i, (lab, k) in enumerate(rows):
        yy = y - 0.026 * (i + 1)
        g, n = G[k], S[k]
        ch = (n / g - 1) * 100 if g else 0
        col = '#8be38b' if ((k in ('head_w', 'head_h', 'leg') and ch > 0) or (k == 'shoulders' and ch < 0)) else LINE
        fig.text(0.61, yy, lab, color=LINE, fontsize=11, family='monospace')
        fig.text(0.76, yy, m(g), color=GHOST, fontsize=11, family='monospace')
        fig.text(0.83, yy, m(n), color=LINE, fontsize=11, family='monospace')
        fig.text(0.89, yy, '%+d%%' % round(ch), color=col, fontsize=11, family='monospace')
    # materiały
    y2 = y - 0.026 * 7 - 0.012
    fig.text(0.61, y2, 'CZĘŚCI / MATERIAŁY', color=DIM, fontsize=12, fontweight='bold', family='monospace')
    for i, (lab, col) in enumerate(d['mats']):
        yy = y2 - 0.026 * (i + 1)
        fig.patches.append(matplotlib.patches.Rectangle((0.61, yy - 0.003), 0.012, 0.018, transform=fig.transFigure,
                                                        fc=col, ec=LINE, lw=0.8))
        fig.text(0.627, yy, lab, color=LINE, fontsize=11)
    # legenda
    fig.text(0.61, 0.335, '- - -  obecny model (switchmodel)      o—o  stawy rigu (bez zmian, animacje działają)',
             color=GHOST, fontsize=10, family='monospace')
    fig.savefig(os.path.join(OUT, d['key'] + '.png'), facecolor=BG)
    plt.close(fig)
    return parts, S


def overview(all_parts, G):
    fig = plt.figure(figsize=(19.2, 7.6), dpi=100, facecolor=BG)
    fig.text(0.012, 0.94, 'MODEL GRACZA - 6 PROPOZYCJI (przód + bok)', color=LINE, fontsize=24, fontweight='bold', family='monospace')
    fig.text(0.012, 0.895, 'przerywana linia = obecny model ze switchmodel (mała głowa, cienkie nogi, barki 0,82 m)   |   kratka 10 cm',
             color=GHOST, fontsize=12, family='monospace')
    W = 1 / 6
    for i, (d, parts, S) in enumerate(all_parts):
        FE = ((-0.4, 0.4), (-0.05, 1.92)); SE = ((-0.24, 0.24), (-0.05, 1.92))
        axF = fig.add_axes([i * W + 0.004, 0.15, W * 0.60, 0.70]); setup(axF, FE, '%d %s' % (i + 1, d['name']))
        axS = fig.add_axes([i * W + 0.004 + W * 0.60, 0.15, W * 0.36, 0.70]); setup(axS, SE, '')
        draw_view(axF, parts, 'front', FE, lw=1.0); draw_view(axS, parts, 'side', SE, lw=1.0)
        fig.text(i * W + 0.008, 0.10, d['sub'], color=LINE, fontsize=11, family='monospace')
        fig.text(i * W + 0.008, 0.06, 'głowa %s  barki %s' % (m(S['head_w']), m(S['shoulders'])), color=DIM, fontsize=10, family='monospace')
        fig.text(i * W + 0.008, 0.025, 'udo %s  ~%d tri' % (m(S['leg']), d['tris']), color=DIM, fontsize=10, family='monospace')
    fig.savefig(os.path.join(OUT, '0_wszystkie.png'), facecolor=BG)
    plt.close(fig)


if __name__ == '__main__':
    G = ghost_stats()
    print('obecny:', {k: round(v, 3) for k, v in G.items()})
    res = []
    for d in DESIGNS:
        parts, S = sheet(d, G)
        print(d['key'], {k: round(v, 3) for k, v in S.items()})
        res.append((d, parts, S))
    overview(res, G)
