#!/usr/bin/env python3
"""Sinh bộ icon món ăn dạng glyph vàng champagne khắc chìm (48x48) cho JohnChef."""
import math, sys

G = 'url(#gGlyph)'          # nền vàng
D = '#47300a'               # nét khắc (nâu đồng đậm)


def f(d, extra=''):            # hình đặc vàng
    return f'<path d="{d}" fill="{G}" {extra}/>'


def e(d, w=1.5):               # nét khắc chìm
    return f'<path d="{d}" fill="none" stroke="{D}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>'


def s(d, w=2.4):               # nét vàng (đũa, ống hút, tay cầm…)
    return f'<path d="{d}" fill="none" stroke="{G}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>'


def dot(x, y, r=1.3):
    return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{D}"/>'


def circ(x, y, r):
    return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{G}"/>'


def ring(x, y, r, w=1.4):
    return f'<circle cx="{x}" cy="{y}" r="{r}" fill="none" stroke="{D}" stroke-width="{w}"/>'


def rect(x, y, w, h, r=0):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{G}"/>'


def grp(t, *a):
    return f'<g transform="{t}">' + ''.join(a) + '</g>'


def star_pts(cx, cy, ro, ri, n=5):
    pts = []
    for i in range(n * 2):
        r = ro if i % 2 == 0 else ri
        a = -math.pi / 2 + i * math.pi / n
        pts.append(f'{cx + r * math.cos(a):.2f},{cy + r * math.sin(a):.2f}')
    return pts


ICONS = {}

ICONS['bowl'] = ''.join([
    s('M10 6c-2 3 2 5 0 8M15 4c-2 3 2 5 0 8', 1.8),
    s('M27 3 19 21M32 5 24 22', 2),
    f('M5 22h38c0 11-8 20-19 20S5 33 5 22z'), rect(16, 41, 16, 3.5, 1.7),
    e('M9 28c3 2 5-2 8 0s5 2 8 0 5-2 8 0 4 2 6 0', 1.4),
])
ICONS['steak'] = ''.join([
    f('M5 21C5 10 14 5 25 6c10 1 18 6 18 15 0 8-5 12-9 16-3 3-7 5-12 5C12 42 5 33 5 21z'),
    '<ellipse cx="24" cy="21" rx="12" ry="9.5" fill="none" stroke="%s" stroke-width="1.6"/>' % D,
    e('M17 15l11 11M22 13l10 10M14 20l8 8M26 12l7 7M14 27l13-13M18 29l14-14', 1.2),
    ring(35, 34, 3.4, 1.5),
])
ICONS['fish'] = ''.join([
    f('M3 24C9 14 22 11 32 19l12-8v26l-12-8C22 37 9 34 3 24z'),
    dot(11, 22, 1.7),
    e('M17 16c3 4 3 12 0 16M23 18c2 3 2 9 0 12M29 20c1.5 2 1.5 6 0 8', 1.4),
])
ICONS['shrimp'] = ''.join([
    s('M32 11c9 4 11 14 4 22-5 6-14 6-20 2', 8.5),
    f('M17 33c-4-3-8-3-11-2 2 3 2 6 0 10 5 0 10-2 13-4z'),
    s('M36 10c2-4 6-5 9-3M33 8c1-3 3-4 6-4', 1.6),
    dot(36, 16, 1.6),
    e('M40 21l-6 2M41 27l-6 1M37 33l-5-3M29 37l-1-6', 1.4),
])
ICONS['crab'] = ''.join([
    f('M5 6c-2 9 2 15 10 16l2-6c-5 0-7-3-7-10z'), f('M43 6c2 9-2 15-10 16l-2-6c5 0 7-3 7-10z'),
    f('M24 18c9 0 16 5 16 12s-7 12-16 12S8 37 8 30s7-12 16-12z'),
    s('M9 31 3 35M10 37l-4 6M39 31l6 4M38 37l4 6', 2.6),
    dot(19, 24, 1.8), dot(29, 24, 1.8),
    e('M19 31c3 3 7 3 10 0', 1.5), e('M15 37c5 2 13 2 18 0', 1.2),
])
ICONS['shell'] = ''.join([
    f('M24 43C13 38 4 29 5 20 6 11 14 5 24 5s18 6 19 15c1 9-8 18-19 23z'),
    rect(17, 39, 14, 5, 2.5),
    e('M24 37 11 14M24 37 17 9M24 37V8M24 37l7-28M24 37 37 14', 1.5),
])
ICONS['squid'] = ''.join([
    f('M24 3c8 5 10 15 6 24H18c-4-9-2-19 6-24z'), f('M24 3 12 12l7 3zM24 3l12 9-7 3z'),
    s('M18 27c-1 6-4 9-5 14M21 27c0 7-1 10-1 16M24 27v17M27 27c0 7 1 10 1 16M30 27c1 6 4 9 5 14', 2.4),
    e('M24 9v14', 1.4), dot(20, 22, 1.5), dot(28, 22, 1.5),
])
ICONS['salad'] = ''.join([
    f('M6 27h36c0 10-7 16-18 16S6 37 6 27z'),
    f('M9 27c-3-8 3-14 9-12 2-6 12-6 14 0 6-2 12 4 7 12z'),
    e('M17 21c3 2 5 2 8 0', 1.5), ring(32, 20, 3, 1.5), e('M12 24l4-3M24 17v-1', 1.4),
    e('M10 33c8 4 20 4 28 0', 1.4),
])
ICONS['soup'] = ''.join([
    s('M16 7c-3 3 3 5 0 9M24 4c-3 3 3 5 0 9M32 7c-3 3 3 5 0 9', 2),
    f('M5 21h38c0 12-8 20-19 20S5 33 5 21z'), rect(3, 19, 42, 4.5, 2.2), rect(16, 40, 16, 4, 2),
    e('M10 30c9 4 19 4 28 0', 1.4),
])
ICONS['pizza'] = ''.join([
    f('M3 12C16 5 32 5 45 12L24 45z'),
    e('M6 16C18 10 30 10 42 16', 1.8),
    ring(18, 22, 3.1, 1.5), ring(30, 21, 3.1, 1.5), ring(24, 31, 3.1, 1.5),
    dot(24, 20, 1.1), dot(22, 38, 1.1),
])
ICONS['burger'] = ''.join([
    f('M5 21C5 11 13 5 24 5s19 6 19 16z'),
    '<g fill="%s"><ellipse cx="15" cy="13" rx="1.8" ry="1" transform="rotate(-20 15 13)"/><ellipse cx="24" cy="9.5" rx="1.8" ry="1"/><ellipse cx="33" cy="13" rx="1.8" ry="1" transform="rotate(20 33 13)"/><ellipse cx="20" cy="16.5" rx="1.8" ry="1"/><ellipse cx="29" cy="16.5" rx="1.8" ry="1"/></g>' % D,
    s('M5 25c3 3 6-2 9 0s6 3 9 0 6 3 9 0 6 3 9 0 3-1 4 0', 3.4),
    rect(5, 30, 38, 5.5, 2.7),
    f('M5 38h38c0 4-3 6-7 6H12c-4 0-7-2-7-6z'),
])
ICONS['pasta'] = ''.join([
    s('M24 3v15', 2.4), s('M19.5 3v6c0 2.5 2 3.5 4.5 3.5s4.5-1 4.5-3.5V3', 1.8),
    f('M3 34h42c-2 6-9 10-21 10S5 40 3 34z'),
    f('M9 34c0-9 6-15 15-15s15 6 15 15z'),
    e('M14 31c4-6 16-6 20 0M18 31c3-3 9-3 12 0', 1.5), e('M12 38c8 3 16 3 24 0', 1.3),
])
ICONS['cake'] = ''.join([
    f('M4 25c0-5 5-7 10-7h20c5 0 10 2 10 7v16c0 2-1 3-3 3H7c-2 0-3-1-3-3z'),
    f('M4 25h40v3c-2.5 4-4.5 4-6.5 0-2 4-4 4-6 0-2 4-4 4-6 0-2 4-4 4-6 0-2 4-4 4-6.5 0z'),
    e('M5 37h38', 1.5), e('M12 33v1M22 33v1M33 33v1', 1.6),
    circ(24, 12, 4.2), s('M24 8c0-3 3-4 6-4', 1.6),
])
ICONS['flan'] = ''.join([
    circ(24, 9, 3.4),
    f('M8 38 11 21c1-5 25-5 26 0l3 17z'),
    e('M12 22c3 3 21 3 24 0', 1.5),
    e('M17 24v4M24 25v7M31 24v4', 2),
    f('M3 40h42c0 3-8 5-21 5S3 43 3 40z'),
])
ICONS['icecream'] = ''.join([
    circ(24, 7, 3),
    f('M11 25C9 16 15 11 24 11s15 5 13 14z'), rect(9, 23, 30, 6, 3),
    f('M13 31h22L24 45z'),
    e('M17 33l8 9M23 33l7 8M31 33l-9 9M25 33l-8 8', 1.3),
])
ICONS['coffee'] = ''.join([
    s('M16 5c-3 3 3 5 0 9M24 3c-3 3 3 5 0 9M32 5c-3 3 3 5 0 9', 2),
    f('M6 19h28v9c0 8-6 13-14 13S6 36 6 28z'),
    s('M34 22h3c5 0 5 9 0 9h-4', 3),
    rect(3, 41.5, 38, 3.5, 1.75),
    e('M12 25v5', 1.6),
])
ICONS['tea'] = ''.join([
    circ(24, 8.5, 2.6),
    f('M15 19c0-5 3-7 9-7s9 2 9 7z'),
    f('M12 21h24c3 5 3 14-2 18H14c-5-4-5-13-2-18z'),
    s('M35 25c4 0 8-3 9-9', 3.2), s('M12 25c-6 0-8 8-2 10', 2.6),
    rect(12, 40, 24, 4, 2), e('M15 29c5 3 13 3 18 0', 1.4),
])
ICONS['juice'] = ''.join([
    s('M30 3 26 13', 2.4),
    f('M10 12h28l-3 31H13z'),
    f('M11 12m-7 0a7 7 0 1 0 14 0a7 7 0 1 0-14 0'),
    ring(11, 12, 7, 1.3), e('M11 6v12M5.5 9l11 6M5.5 15l11-6', 1.1),
    e('M13 24h22', 1.4), dot(24, 32, 1.4), dot(29, 36, 1.2),
])
ICONS['smoothie'] = ''.join([
    s('M26 2 24 12', 2.4),
    f('M10 15C10 7 38 7 38 15z'),
    f('M11 17h26l-3 26H14z'),
    e('M12 24h24', 1.4), e('M18 31c3-3 5 2 8 0s4-2 5 0', 1.5), dot(21, 38, 1.3), dot(28, 36, 1.2),
])
ICONS['cocktail'] = ''.join([
    s('M33 3 20 16', 1.9),
    f('M4 9h40L24 27z'), rect(22.5, 26, 3, 14),
    rect(13, 40, 22, 3.5, 1.75),
    circ(20, 15.5, 3.4), ring(20, 15.5, 3.4, 1.3),
    e('M9 13h30', 1.4),
])
ICONS['wine'] = ''.join([
    f('M13 3h22c1 13 0 22-11 22S12 16 13 3z'),
    rect(22.5, 24, 3, 15), f('M13 43c0-3 5-5 11-5s11 2 11 5z'),
    e('M13.5 12c3.3 2.3 6.6 2.3 10.5 0s7.2-2.3 10.5 0', 1.5),
])
ICONS['beer'] = ''.join([
    circ(12, 11, 5), circ(20, 8.5, 6), circ(28, 10, 5.5),
    f('M8 12h24v28c0 2-1 3-3 3H11c-2 0-3-1-3-3z'),
    s('M32 19h5c4 0 5 3 5 6v6c0 3-1 6-5 6h-5', 3.8),
    e('M15 20v18M20 20v18M25 20v18', 1.8),
])
ICONS['cola'] = ''.join([
    s('M30 3 28 11M30 3h6', 2.2),
    rect(8, 11, 32, 5.5, 2.7),
    f('M11 18h26l-3 26H14z'),
    e('M12.5 27h23', 1.4), ring(24, 36, 3.2, 1.4),
])
ICONS['water'] = ''.join([
    rect(18.5, 2.5, 11, 5.5, 1.8),
    f('M20 8h8v4c0 2 7 4 7 10v19c0 3-2 5-5 5H18c-3 0-5-2-5-5V22c0-6 7-8 7-10z'),
    e('M20 12h8', 1.4),
    f('M24 24c-3 4-5 6-5 9a5 5 0 0 0 10 0c0-3-2-5-5-9z', '').replace(G, D),
])
ICONS['bread'] = grp('rotate(-32 24 24)', rect(2, 15, 44, 18, 9),
                     e('M13 18c3 3 3 9 0 12M22 17c3 3 3 11 0 14M31 18c3 3 3 9 0 12', 1.7))
ICONS['rice'] = ''.join([
    s('M30 3 20 15M35 5 26 16', 1.9),
    f('M5 26h38c0 11-8 17-19 17S5 37 5 26z'),
    f('M9 26c0-9 7-12 15-12s15 3 15 12z'),
    e('M16 21l2 1M23 18l2 1M30 21l2 1M20 24l2 1M27 24l2 1', 1.5),
    e('M9 34c9 4 21 4 30 0', 1.4),
])
ICONS['sausage'] = ''.join([
    f('M3 9l3 2-1 3 1 3-3 3z'), f('M45 9l-3 2 1 3-1 3 3 3z'),
    rect(5, 8, 38, 13, 6.5),
    e('M13 11l2 6M20 10l2 8M27 10l2 8M34 11l2 6', 1.4),
    s('M19 22v6c0 3 2 4 5 4s5-1 5-4v-6', 2.2), rect(21.5, 32, 5, 11, 2.5),
])
ICONS['drumstick'] = ''.join([
    s('M10 38 23 25', 4.5), circ(7.5, 36.5, 3.4), circ(11.5, 41, 3.4),
    '<ellipse cx="29" cy="19" rx="15" ry="11.5" transform="rotate(-45 29 19)" fill="%s"/>' % G,
    dot(27, 14, 1.4), dot(34, 18, 1.4), dot(30, 24, 1.4),
    e('M21 25c2 3 6 5 9 4', 1.5),
])
ICONS['meat'] = ''.join([
    s('M34 15 41 8', 4.5), circ(42, 6, 3.3), circ(45, 10, 3.3),
    '<ellipse cx="21" cy="28" rx="17" ry="12.5" transform="rotate(-30 21 28)" fill="%s"/>' % G,
    e('M10 31c4 6 13 8 19 4', 1.6), dot(18, 23, 1.4), dot(25, 26, 1.4), dot(21, 31, 1.3), dot(14, 28, 1.2),
])
ICONS['bamboo'] = ''.join([
    rect(7, 8, 7, 38, 3), rect(20, 3, 8, 43, 3.5), rect(34, 10, 7, 36, 3),
    e('M7 18h7M7 31h7M20 14h8M20 27h8M20 39h8M34 22h7M34 35h7', 1.6),
    f('M14 19c4-5 9-5 11-3-3 5-8 6-11 3z'), f('M41 25c3-5 6-6 7-4-2 4-5 6-7 4z'),
])
ICONS['leaf'] = ''.join([
    s('M10 40 4 45', 2.2),
    f('M8 41C5 21 18 8 43 5c1 24-10 38-31 38z'),
    e('M10 40C19 30 28 20 37 11', 1.6),
    e('M18 33l-2-9M18 33l9-2M25 26l-1-9M25 26l8-1', 1.4),
])
ICONS['pancake'] = ''.join([
    rect(18, 6, 12, 7, 2), e('M21 9h6', 1.2),
    rect(10, 15, 28, 8, 4), rect(8, 24, 32, 8, 4), rect(6, 33, 36, 8, 4),
    e('M12 19c4 2 10 2 14 0', 1.2),
    rect(3, 42.5, 42, 3, 1.5),
])
ICONS['skewer'] = ''.join([
    s('M24 4v41', 1.8), circ(24, 4.5, 2.8),
    rect(14, 10, 20, 8, 4), rect(15, 20, 18, 8, 2), rect(13, 30, 22, 8, 4),
    e('M18 14h12M19 24h10M17 34h14', 1.4),
])
ICONS['duck'] = ''.join([
    f('M10 11 3 14l7 3z'), circ(15, 12, 7),
    f('M9 15h12l4 13H12z'),
    '<ellipse cx="28" cy="31" rx="17" ry="11" fill="%s"/>' % G,
    f('M42 27l5-7v13z'),
    dot(14, 10.5, 1.5), e('M21 31c5-5 11-5 15 0', 1.5), e('M14 42c6 2 14 2 20 0', 1.3),
])
ICONS['chocolate'] = grp('rotate(-10 24 24)',
                         rect(8, 5, 32, 38, 4),
                         e('M8 17.7h32M8 30.3h32M18.7 5v38M29.3 5v38', 1.5),
                         e('M11 8.5 14 8', 1.3))
ICONS['fries'] = ''.join([
    '<g transform="rotate(-6 14 14)">' + rect(11, 4, 4.5, 22, 1.5) + '</g>',
    rect(17.5, 2, 4.5, 24, 1.5), rect(24, 5, 4.5, 21, 1.5),
    '<g transform="rotate(7 33 14)">' + rect(30.5, 3, 4.5, 23, 1.5) + '</g>',
    '<g transform="rotate(14 38 16)">' + rect(36, 8, 4, 18, 1.5) + '</g>',
    f('M9 25h30l-3.5 20H12.5z'),
    '<ellipse cx="24" cy="35" rx="6" ry="4" fill="none" stroke="%s" stroke-width="1.6"/>' % D,
])
ICONS['plate'] = ''.join([
    circ(24, 9, 3.2),
    f('M5 34C5 20 13 13 24 13s19 7 19 21z'),
    rect(2.5, 35.5, 43, 3.2, 1.6),
    f('M7 40h34c-2 3-8 5-17 5S9 43 7 40z'),
    e('M12 29c1-6 5-10 11-11', 1.6),
])
ICONS['mountain'] = ''.join([
    circ(38, 11, 4.5),
    f('M2 43 17 14l8 15 6-9 15 23z'),
    e('M11 27l3.5 2.5 2.5-3 3 3 2.5-3.5', 1.4), e('M28 28l2.5 2 2-2.5 2.5 2.5', 1.3),
])
_sp = star_pts(24, 25.5, 20.5, 8.6)
_sp2 = star_pts(24, 25.5, 11, 4.6)
ICONS['star'] = f'<polygon points="{" ".join(_sp)}" fill="{G}" stroke="{G}" stroke-width="3" stroke-linejoin="round"/>' + \
    f'<polygon points="{" ".join(_sp2)}" fill="none" stroke="{D}" stroke-width="1.4" stroke-linejoin="round"/>'
ICONS['pot'] = ''.join([
    s('M17 5c-3 2 3 4 0 7M24 3c-3 2 3 4 0 7M31 5c-3 2 3 4 0 7', 1.9),
    f('M8 22h32v12c0 6-4 9-9 9H17c-5 0-9-3-9-9z'),
    rect(3, 25, 7, 4.5, 2.2), rect(38, 25, 7, 4.5, 2.2),
    f('M9 20c0-5 6-8 15-8s15 3 15 8z'),
    e('M8 30h32', 1.4), e('M17 36h14', 1.3),
])
ICONS['basket'] = ''.join([
    s('M11 22C11 4 37 4 37 22', 3.2),
    f('M4 22h40l-4 21H8z'),
    e('M6 29h36M8 36h32M14 22l1.5 21M24 22v21M34 22l-1.5 21', 1.4),
])
ICONS['chef'] = ''.join([
    circ(14, 17, 8), circ(24, 12, 9), circ(34, 17, 8),
    f('M12 22h24v18c0 2.5-1 4-3 4H15c-2 0-3-1.5-3-4z'),
    e('M12 31h24', 1.5), e('M19 24v5M24 24v5M29 24v5', 1.5),
])
ICONS['terrace'] = ''.join([
    circ(24, 4.5, 2.4),
    f('M3 21C5 11 15 6 24 6s19 5 21 15c-3-3-6-3-8.500 0-3-3-6-3-9 0-3-3-6-3-9 0-2.500-3-5.500-3-8.500 0z'),
    e('M24 7C19 11 16 15 14 20M24 7c5 4 8 8 10 13M24 7v12', 1.3),
    rect(23, 21, 2.2, 21), rect(8, 30, 32, 3, 1.5), rect(15, 41, 18, 3.5, 1.75),
])
ICONS['wineset'] = ''.join([
    f('M8 3h6v9c0 4 4 5 4 11v21H4V23c0-6 4-7 4-11z'),
    e('M6.5 28h9v9h-9z', 1.4), e('M8 14h4', 1.2),
    f('M26 5h18c0 11-3 19-9 19S26 16 26 5z'),
    rect(33.800, 23, 2.4, 15), rect(28, 38, 14, 3.5, 1.75),
    e('M27 12c3 1.500 6 1.500 8.500 0s5-1.500 7.500 0', 1.3),
])
ICONS['all'] = ''.join([
    s('M10 4v9c0 4 2 6 6 6s6-2 6-6V4', 2.2), s('M16 4v14M16 18v26', 2.4),
    f('M30 4c7 2 9 12 6 22h-6z'), rect(29.5, 25, 5, 19, 2.5),
])


def symbols():
    out = []
    for k, v in ICONS.items():
        out.append(f'<symbol id="fd-{k}" viewBox="0 0 48 48">{v}</symbol>')
    return '\n'.join(out)


DEFS = ('<linearGradient id="gGlyph" gradientUnits="userSpaceOnUse" x1="6" y1="2" x2="42" y2="46">'
        '<stop offset="0" stop-color="#f9e29a"/><stop offset=".45" stop-color="#dcae4a"/>'
        '<stop offset="1" stop-color="#9a6516"/></linearGradient>')

if __name__ == '__main__':
    print(len(ICONS), 'icons', file=sys.stderr)
