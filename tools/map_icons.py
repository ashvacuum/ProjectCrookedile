"""Draws the map pin icons, one per campaign location, in the battle icon set's style (docs/art-bible.md §4).

Each icon is a few shapes on a 128 x 128 board. The style is in the helpers, not the icons: a dark ink outline round
every shape and a heavier one round the whole icon, flat colour, and halftone dots towards the lower right. A headless
Chrome or Edge renders the sheet, which is then cut into one file per icon.

    py tools/map_icons.py            writes Assets/Art/AI/UI/Kit/Icons/map-*.png and docs/design/map-icon-sheet.png
"""

import math
import os
import subprocess
import sys
import tempfile

from PIL import Image

OUT = "Assets/Art/AI/UI/Kit/Icons/"
SHEET = "docs/design/map-icon-sheet.png"
BROWSERS = [
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    "/opt/pw-browsers/chromium",
]
COLUMNS, CELL, SCALE = 10, 128, 4

INK = "#1e1526"
RED, MAROON, PINK = "#cf3a2e", "#8f2620", "#f0938a"
TEAL, PINE, GREEN = "#23958a", "#15635c", "#62a845"
GOLD, ORANGE, WOOD, TAN = "#f4b531", "#e67f2a", "#a8622f", "#d29a56"
CREAM, WHITE = "#f8e4bd", "#fff7e6"
NAVY, BLUE, SKY = "#343c66", "#3f86c4", "#8fcdea"
PURPLE, GREY, STEEL, COAL = "#76428a", "#9a97a3", "#c9ccd6", "#4a4656"


# ---- Shapes -------------------------------------------------------------------------------------------------------
def p(d, fill, w=5.0, dots=True):
    """A filled, inked path, with halftone shading unless the shape is too small for it."""
    out = f'<path d="{d}" fill="{fill}"/>'
    if dots:
        out += f'<path d="{d}" fill="url(#dots)" mask="url(#fade)"/>'
    return out + f'<path d="{d}" fill="none" stroke="{INK}" stroke-width="{w}"/>'


def r(x, y, w, h, rx, fill, ink=5.0, dots=True):
    rx = min(rx, w / 2, h / 2)
    d = (
        f"M{x + rx} {y}H{x + w - rx}A{rx} {rx} 0 0 1 {x + w} {y + rx}V{y + h - rx}A{rx} {rx} 0 0 1 {x + w - rx} {y + h}"
        f"H{x + rx}A{rx} {rx} 0 0 1 {x} {y + h - rx}V{y + rx}A{rx} {rx} 0 0 1 {x + rx} {y}Z"
    )
    return p(d, fill, ink, dots)


def c(x, y, rad, fill, ink=5.0, dots=True):
    return p(f"M{x - rad} {y}a{rad} {rad} 0 1 1 {2 * rad} 0a{rad} {rad} 0 1 1 {-2 * rad} 0Z", fill, ink, dots)


def line(d, w=4.0, colour=INK):
    return f'<path d="{d}" fill="none" stroke="{colour}" stroke-width="{w}"/>'


def bar(d, w, colour, ink=4.0):
    """A coloured stroke with an ink edge."""
    return line(d, w + 2 * ink) + line(d, w, colour)


def shine(d, w=4.0):
    return f'<path d="{d}" fill="none" stroke="#fff" stroke-opacity=".7" stroke-width="{w}"/>'


def g(transform, *shapes):
    return f'<g transform="{transform}">{"".join(shapes)}</g>'


def clip(name, d, *shapes):
    return f'<clipPath id="{name}"><path d="{d}"/></clipPath><g clip-path="url(#{name})">{"".join(shapes)}</g>'


def spikes(x, y, points, outer, inner, turn=-90.0):
    step = 180 / points
    xy = [
        (x + rad * math.cos(math.radians(turn + i * step)), y + rad * math.sin(math.radians(turn + i * step)))
        for i in range(2 * points)
        for rad in [outer if i % 2 == 0 else inner]
    ]
    return "M" + "L".join(f"{a:.1f} {b:.1f}" for a, b in xy) + "Z"


def star(x, y, rad, fill=GOLD, ink=4.0):
    return p(spikes(x, y, 5, rad, rad * 0.45), fill, ink, False)


def rays(x, y, *angles, near=6, far=30):
    """Gold shout marks fanning out from a point."""
    out = ""
    for a in angles:
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        tip, base = (x + near * ca, y + near * sa), (x + far * ca, y + far * sa)
        out += p(
            f"M{tip[0]:.1f} {tip[1]:.1f}L{base[0] - 7 * sa:.1f} {base[1] + 7 * ca:.1f}"
            f"L{base[0] + 7 * sa:.1f} {base[1] - 7 * ca:.1f}Z",
            GOLD,
            2.5,
            False,
        )
    return out


def bubble(x, y, w, h, fill, tail="left"):
    a, b = (x + w * 0.2, x + w * 0.42) if tail == "left" else (x + w * 0.8, x + w * 0.58)
    k = min(16, h / 2)
    left, right = min(a, b), max(a, b)
    return p(
        f"M{x + k} {y}H{x + w - k}A{k} {k} 0 0 1 {x + w} {y + k}V{y + h - k}A{k} {k} 0 0 1 {x + w - k} {y + h}"
        f"H{right}L{a} {y + h + 16}L{left} {y + h}H{x + k}A{k} {k} 0 0 1 {x} {y + h - k}V{y + k}A{k} {k} 0 0 1 {x + k} {y}Z",
        fill,
    )


def drop(x, y, h, fill=SKY):
    return p(f"M{x} {y}C{x + h * .15} {y + h * .3} {x + h * .4} {y + h * .45} {x + h * .4} {y + h * .65}"
             f"A{h * .4} {h * .37} 0 0 1 {x - h * .4} {y + h * .65}C{x - h * .4} {y + h * .45} {x - h * .15} {y + h * .3} {x} {y}Z",
             fill, 4, False)


def peso(x, y, s, colour):
    return line(f"M{x - 6 * s} {y + 17 * s}V{y - 15 * s}H{x + 3 * s}a{9 * s} {9 * s} 0 0 1 0 {18 * s}H{x - 6 * s}"
                f"M{x - 14 * s} {y - 9 * s}H{x + 16 * s}M{x - 14 * s} {y - 2 * s}H{x + 16 * s}", 5 * s, colour)


def mic(flag, head=COAL):
    """A reporter's microphone standing on (0, 0), head up."""
    return (
        p("M-7 -34H7L5 34H-5Z", NAVY, 4.5)
        + r(-13, -48, 26, 20, 3, flag, 4.5)
        + c(0, -62, 17, head, 4.5)
        + line("M-12 -70L10 -52M-15 -60L3 -47M-4 -77L14 -62", 2.2, GREY)
    )


def bill(x, y, w, h):
    return r(x, y, w, h, 3, GREEN, 4.5) + c(x + w / 2, y + h / 2, h * 0.24, CREAM, 3.5, False)


def fan():
    def at(rad, deg):
        return f"{64 + rad * math.cos(math.radians(deg)):.1f} {106 + rad * math.sin(math.radians(deg)):.1f}"

    leaf = f"M{at(34, 205)}L{at(90, 205)}A90 90 0 0 1 {at(90, 335)}L{at(34, 335)}A34 34 0 0 0 {at(34, 205)}Z"
    folds = "".join(f"M{at(6, a)}L{at(88, a)}" for a in range(205, 336, 26))
    trim = f"M{at(78, 206)}A78 78 0 0 1 {at(78, 334)}"
    return p(leaf, RED) + line(trim, 7, GOLD) + line(folds, 4) + c(64, 106, 8, GOLD, 4, False)


# ---- Icons --------------------------------------------------------------------------------------------------------
ICONS = {
    "headquarters": lambda: r(24, 46, 80, 68, 3, TEAL) + p("M14 48L64 14L114 48Z", RED) + star(64, 36, 11)
    + r(34, 60, 18, 18, 2, GOLD, 4, False) + r(76, 60, 18, 18, 2, GOLD, 4, False) + r(53, 82, 22, 32, 2, WOOD, 4.5),
    "agitators": lambda: g("rotate(16 84 70)", r(80, 56, 8, 62, 2, WOOD, 4), r(56, 18, 56, 44, 4, GOLD))
    + g("rotate(-10 48 70)", r(42, 60, 9, 60, 2, WOOD, 4), r(12, 16, 68, 52, 4, RED),
        bar("M46 26V44", 8, WHITE, 3), c(46, 56, 4.5, WHITE, 3, False)),
    "incumbent": lambda: bar("M48 48L40 24M80 48L88 24", 4, GREY, 3) + c(38, 20, 10, COAL) + c(90, 20, 10, COAL)
    + p("M28 56H100L90 116H38Z", NAVY) + r(18, 42, 92, 17, 4, WOOD) + c(64, 86, 17, GOLD) + star(64, 87, 11, RED, 3),
    "photo-op": lambda: rays(94, 34, -100, -50, 0) + p("M40 46L47 30H77L84 46Z", COAL) + r(10, 44, 100, 66, 10, TEAL)
    + r(10, 56, 100, 12, 0, PINE, 0, False) + c(60, 78, 26, STEEL) + c(60, 78, 16, NAVY, 4) + shine("M52 74a10 10 0 0 1 8 -6")
    + r(88, 51, 14, 9, 2, GOLD, 3.5, False),
    "group-chat": lambda: r(36, 8, 56, 112, 11, NAVY) + r(43, 20, 42, 84, 3, CREAM, 4) + bubble(6, 28, 58, 26, TEAL)
    + bubble(58, 64, 62, 26, RED, "right") + line("M20 41H50M72 77H106", 5, WHITE),
    "endorsement": lambda: p("M46 70L28 116L46 108L56 120L68 78Z", RED) + p("M82 70L100 116L82 108L72 120L60 78Z", MAROON)
    + p(spikes(64, 48, 14, 42, 34), GOLD) + c(64, 48, 24, CREAM, 4) + star(64, 49, 17, RED),
    "ambush-interview": lambda: g("translate(44 88) rotate(24) scale(1.15)", mic(RED)) + rays(88, 26, -40, 5, 50, near=10, far=34),
    "street-interview": lambda: c(34, 32, 18, STEEL) + c(68, 28, 21, STEEL) + c(34, 32, 5, INK, 0, False) + c(68, 28, 6, INK, 0, False)
    + p("M80 66L118 46V106L80 88Z", GREY) + r(10, 48, 76, 58, 8, NAVY) + c(28, 64, 7, RED, 4, False) + r(44, 60, 30, 32, 4, SKY, 4)
    + shine("M51 80L62 67"),
    "vlogger": lambda: bar("M64 84L38 118M64 84L90 118M64 80V116", 5, COAL)
    + '<path d="M64 6a42 42 0 1 1 0 84a42 42 0 1 1 0 -84ZM64 20a28 28 0 1 0 0 56a28 28 0 1 0 0 -56Z" fill-rule="evenodd" '
    + f'fill="{WHITE}" stroke="{INK}" stroke-width="5"/>' + line("M36 30a36 36 0 0 1 20 -16", 5, GOLD)
    + r(50, 24, 28, 50, 5, NAVY) + r(55, 31, 18, 32, 1, RED, 3, False) + p("M60 39L70 47L60 55Z", WHITE, 0, False),
    "focus-group": lambda: r(20, 18, 88, 100, 8, WOOD) + r(29, 30, 70, 80, 2, WHITE, 4) + r(46, 8, 36, 20, 5, STEEL)
    + r(38, 74, 14, 28, 1, RED, 4, False) + r(57, 54, 14, 48, 1, GOLD, 4, False) + r(76, 64, 14, 38, 1, TEAL, 4, False)
    + line("M38 44H72", 4),
    "old-friend": lambda: r(22, 58, 84, 58, 4, TEAL) + r(14, 42, 100, 22, 4, TEAL) + r(54, 42, 20, 74, 0, GOLD, 4.5)
    + p("M64 42C52 12 22 8 22 24C22 38 44 42 64 42Z", GOLD) + p("M64 42C76 12 106 8 106 24C106 38 84 42 64 42Z", GOLD),
    "caught-lying": lambda: bubble(10, 14, 108, 76, CREAM) + bar("M44 34L84 70M84 34L44 70", 11, RED),
    "debt-collector": lambda: p("M46 40L34 14L52 22L64 10L76 22L94 14L82 40Z", TAN)
    + p("M48 40C14 58 4 118 40 118H88C124 118 114 58 80 40Z", TAN) + bar("M44 41H84", 7, RED, 3.5) + peso(64, 82, 1.25, INK),
    "whistleblower": lambda: rays(92, 36, -110, -60, -10) + p("M8 44H82A35 35 0 1 1 47 79V70H8Z", RED)
    + c(82, 79, 15, MAROON, 4.5, False) + c(82, 82, 7, GOLD, 3.5, False) + r(46, 44, 18, 12, 1, INK, 0, False) + shine("M16 52H38"),
    "denial": lambda: bubble(10, 14, 108, 78, TEAL, "right")
    + bar("M50 40C50 24 80 24 80 41C80 53 65 51 65 63", 9, WHITE, 3.5) + c(65, 78, 5.5, WHITE, 3.5, False),
    "fiesta": lambda: "".join(p(f"M{x} {y}L{x + 24} {y + d}L{x + 8} {y + 38}Z", f, 4.5) for x, y, d, f in
        [(6, 16, 9, RED), (32, 26, 4, GOLD), (59, 30, -3, TEAL), (88, 26, -9, ORANGE)])
    + line("M2 14C36 38 92 38 126 14", 5) + "".join(p(f"M{x} {y}L{x + 26} {y + d}L{x + 9} {y + 40}Z", f, 4.5) for x, y, d, f in
        [(14, 66, 9, BLUE), (47, 76, 1, RED), (81, 76, -9, GREEN)]) + line("M2 58C36 86 92 86 126 58", 5),
    "debate-prep": lambda: r(16, 12, 74, 104, 4, WHITE) + line("M44 36H76M44 60H76M44 84H64", 5, GREY)
    + line("M25 36L31 42L39 28M25 60L31 66L39 52", 5, RED)
    + g("translate(88 74) rotate(38)", r(-9, -44, 18, 62, 1, GOLD, 4.5), r(-9, -54, 18, 13, 3, PINK, 4.5, False),
        p("M-9 18H9L0 38Z", CREAM, 4.5, False), p("M-3.5 30H3.5L0 38Z", INK, 0, False)),
    "envelope": lambda: g("rotate(-7 64 50)", bill(26, 14, 76, 48)) + r(8, 46, 112, 70, 4, TAN) + p("M8 48L64 92L120 48Z", "#dfae6e"),
    "fixers-offer": lambda: line("M36 20L22 62M92 20L106 62M64 26V58", 3) + bar("M30 16H98M64 6V28", 7, WOOD)
    + bill(18, 74, 92, 42) + bill(12, 60, 92, 42) + r(48, 60, 20, 42, 0, CREAM, 4, False),
    "back-room": lambda: r(28, 6, 74, 114, 3, WOOD) + r(38, 16, 54, 104, 0, GOLD, 4) + p("M38 16L78 26V126L38 120Z", PURPLE)
    + c(69, 76, 5.5, GOLD, 4, False) + line("M46 32L68 37V62L46 60Z", 3.5) + p("M84 58H92V74H84Z", ORANGE, 0, False),
    "burnout": lambda: r(98, 58, 16, 28, 4, COAL) + r(8, 42, 94, 60, 9, STEEL) + r(18, 52, 74, 40, 3, NAVY, 4)
    + r(24, 58, 15, 28, 1, RED, 3.5, False) + drop(106, 12, 30) + drop(80, 8, 24),
    "data-leak": lambda: g("translate(60 52) rotate(-38)", r(30, -17, 32, 34, 2, STEEL), r(42, -9, 8, 6, 0, INK, 0, False),
        r(42, 4, 8, 6, 0, INK, 0, False), r(-52, -26, 84, 52, 10, RED), c(-34, 0, 6, CREAM, 4, False), shine("M-20 -14H18"))
    + drop(86, 78, 36) + drop(110, 66, 24),
    "town-hall": lambda: r(20, 50, 88, 52, 0, MAROON) + "".join(r(x, 54, 13, 46, 1, WHITE, 4) for x in (24, 47, 70, 92))
    + p("M8 50L64 12L120 50Z", CREAM) + c(64, 36, 8, GOLD, 4, False) + r(12, 100, 104, 16, 2, CREAM),
    "grassroots": lambda: p("M8 116C20 84 108 84 120 116Z", WOOD) + bar("M64 96C62 80 66 66 64 52", 6, GREEN)
    + p("M64 64C36 68 14 48 12 20C44 18 64 36 64 64Z", GREEN) + p("M64 78C66 48 86 34 116 36C114 64 92 80 64 78Z", "#8cc94f")
    + line("M26 32L52 54M104 46L78 68", 3),
    "tambay": lambda: "".join(g(f"translate({x} 64) rotate({a})",
        p("M0 -52C24 -52 25 -16 18 4C14 22 20 52 0 52C-20 52 -14 22 -18 4C-25 -16 -24 -52 0 -52Z", BLUE),
        bar("M0 -28L-17 4M0 -28L17 4", 6, RED, 3.5)) for x, a in ((38, -10), (90, 10))),
    "chismosa": fan,
    "tanod": lambda: p("M64 8L112 24C114 72 98 102 64 120C30 102 14 72 16 24Z", BLUE)
    + p("M64 22L99 33C100 70 88 92 64 106C40 92 28 70 29 33Z", NAVY, 4) + star(64, 64, 28),
    "troll-farm": lambda: r(50, 88, 28, 18, 0, COAL) + r(32, 102, 64, 14, 4, COAL) + r(8, 12, 112, 80, 8, COAL)
    + r(18, 22, 92, 60, 3, GREEN, 4) + line("M36 34L54 44M92 34L74 44", 6) + c(49, 52, 5, INK, 0, False) + c(79, 52, 5, INK, 0, False)
    + p("M38 64L47 72L56 64L64 72L72 64L81 72L90 64V76H38Z", WHITE, 4, False),
    "tabloid": lambda: r(96, 40, 22, 74, 4, GREY) + r(10, 12, 92, 104, 4, WHITE) + r(20, 22, 72, 18, 0, RED, 0, False)
    + line("M28 31H84", 6, WHITE) + r(20, 50, 34, 34, 0, SKY, 4) + star(37, 68, 11, GOLD, 3)
    + line("M64 54H90M64 66H90M64 78H90M22 96H90M22 106H72", 4.5, COAL),
    "fence-sitters": lambda: r(4, 50, 120, 14, 2, TAN) + r(4, 86, 120, 14, 2, TAN)
    + "".join(p(f"M{x} 118V32L{x + 11} 14L{x + 22} 32V118Z", WHITE) for x in (9, 38, 67, 96)),
    "bouncer": lambda: bar("M6 42L20 34M122 42L108 34", 6, GOLD) + p("M8 40H60C63 84 50 94 33 94C14 94 6 76 8 40Z", COAL)
    + p("M120 40H68C65 84 78 94 95 94C114 94 122 76 120 40Z", COAL) + bar("M10 40H118", 6, GOLD)
    + shine("M20 72L38 52M30 80L48 60M80 72L98 52M90 80L108 60", 5),
    "radio": lambda: bar("M92 46L112 10", 4, STEEL, 3) + c(113, 10, 5, RED, 4, False) + bar("M30 46V30H74V46", 6, COAL)
    + r(8, 44, 112, 72, 9, RED) + c(42, 80, 25, COAL) + c(42, 80, 13, GREY, 4) + r(76, 56, 34, 18, 2, CREAM, 4)
    + line("M94 56V74", 4, RED) + c(84, 96, 8, GOLD, 4, False) + c(105, 96, 8, GOLD, 4, False),
    "dead-air": lambda: bar("M24 74V60a40 40 0 0 1 80 0V74", 10, NAVY) + r(8, 66, 32, 50, 12, RED) + r(88, 66, 32, 50, 12, RED)
    + r(34, 72, 10, 38, 4, COAL, 4) + r(84, 72, 10, 38, 4, COAL, 4) + line("M54 84L74 104M74 84L54 104", 6, COAL),
    "merienda": lambda: bar("M86 40L104 6", 6, STEEL, 3.5) + c(54, 34, 22, PURPLE) + r(66, 26, 28, 16, 4, GOLD)
    + clip("glass", "M24 44H104L90 114H38Z", r(20, 44, 90, 72, 0, WHITE, 0), r(20, 62, 90, 16, 0, GREEN, 3.5),
           r(20, 78, 90, 16, 0, GOLD, 3.5), r(20, 94, 90, 24, 0, RED, 3.5))
    + line("M24 44H104L90 114H38Z", 5.5) + shine("M37 56L44 100") + r(34, 112, 60, 8, 3, STEEL, 4, False),
    "business-meeting": lambda: bar("M46 44V26H82V44", 7, COAL) + r(8, 42, 112, 72, 9, WOOD) + r(8, 66, 112, 12, 0, MAROON, 4, False)
    + r(54, 62, 20, 22, 3, GOLD, 4.5),
    "briefing": lambda: bar("M84 62H98a14 14 0 0 1 0 30H84", 8, RED) + r(18, 48, 72, 68, 9, RED) + star(54, 83, 20)
    + bar("M36 36C28 26 44 22 36 10M56 36C48 26 64 22 56 10M76 36C68 26 84 22 76 10", 4, WHITE, 3),
    "healing": lambda: p(spikes(64, 64, 14, 60, 40), GOLD) + p("M52 22H76V46H98V68H76V108H52V68H30V46H52Z", WHITE),
    "vigil": lambda: p("M12 104H116C112 120 16 120 12 104Z", WOOD) + r(44, 54, 40, 52, 4, WHITE) + p("M44 58V54H84V76C78 84 74 62 68 62C62 62 60 74 54 72C48 70 50 62 44 62Z", CREAM, 4, False)
    + line("M64 54V44", 5) + p("M64 4C78 20 84 30 78 40C72 50 56 50 50 40C44 30 56 20 64 4Z", ORANGE) + p("M64 24C70 32 71 36 68 40C66 43 62 43 60 40C57 36 60 32 64 24Z", GOLD, 0, False),
    "procession": lambda: bar("M64 6V32M54 15H74", 5, GOLD, 3.5) + r(8, 74, 112, 42, 2, CREAM) + p("M4 76L28 54H100L124 76Z", RED)
    + r(42, 52, 44, 64, 1, WHITE) + p("M34 54L64 26L94 54Z", RED) + c(64, 68, 8, SKY, 4, False)
    + p("M54 116V96a10 10 0 0 1 20 0V116Z", WOOD, 4.5) + r(20, 88, 12, 16, 1, SKY, 4, False) + r(96, 88, 12, 16, 1, SKY, 4, False),
    "agila": lambda: p("M18 94L8 34L40 62L64 16L88 62L120 34L110 94Z", GOLD) + r(16, 88, 96, 24, 4, RED)
    + c(64, 16, 7, RED, 4, False) + c(10, 34, 6, TEAL, 4, False) + c(118, 34, 6, TEAL, 4, False)
    + c(64, 100, 6, WHITE, 3.5, False) + c(38, 100, 6, SKY, 3.5, False) + c(90, 100, 6, SKY, 3.5, False),
    "clubhouse": lambda: c(64, 28, 9, GOLD, 4.5) + p("M14 90a50 52 0 0 1 100 0Z", STEEL) + r(4, 88, 120, 17, 8, GOLD)
    + shine("M28 80a36 38 0 0 1 22 -30", 6) + rays(98, 38, -85, -35),
    "homeowners": lambda: r(84, 22, 14, 30, 1, MAROON, 4.5) + r(22, 58, 84, 58, 2, CREAM) + p("M8 62L64 14L120 62Z", PURPLE)
    + r(54, 80, 22, 36, 2, TEAL, 4.5) + r(30, 74, 16, 18, 1, SKY, 4, False) + r(84, 74, 16, 18, 1, SKY, 4, False)
    + c(18, 108, 13, GREEN, 4.5) + c(110, 108, 13, GREEN, 4.5),
    "donor-gate": lambda: bar("M36 112V52M50 112V42M64 112V38M78 112V42M92 112V52", 4, COAL, 2.5)
    + bar("M30 58C44 30 84 30 98 58M30 94H98", 5, GOLD, 3.5) + "".join(r(x, 40, 24, 76, 2, STEEL) + r(x - 4, 32, 32, 12, 2, GREY, 4.5)
        + c(x + 12, 20, 11, GOLD, 4.5) for x in (8, 96)),
    "trending": lambda: r(6, 14, 116, 98, 10, NAVY) + line("M22 40H106M22 64H106M22 88H106", 2.5, "#5a639a")
    + bar("M22 92L48 64L66 78L94 44", 9, RED) + p("M78 32H110V64Z", RED, 5, False),
    "market": lambda: bar("M20 50V114M108 50V114", 6, WOOD) + c(44, 80, 9, GREEN, 4, False) + c(64, 78, 10, RED, 4, False)
    + c(84, 80, 9, GOLD, 4, False) + r(14, 84, 100, 32, 3, WOOD) + line("M14 100H114", 3.5)
    + "".join(p(f"M{x + 6} 14H{x + 24 if i < 4 else x + 18}L{x + 24} 46a12 12 0 0 1 -24 0Z", f, 4.5) for i, (x, f) in
        enumerate(((4, RED), (28, WHITE), (52, RED), (76, WHITE), (100, RED)))),
    "print-coop": lambda: p("M44 14L6 34L20 66L34 58V116H94V58L108 66L122 34L84 14C78 32 50 32 44 14Z", TEAL) + star(64, 74, 24),
    "listening": lambda: bubble(38, 8, 84, 56, TEAL, "right") + bubble(6, 44, 84, 56, GOLD) + line("M22 62H72M22 80H56", 6),
    "recruitment": lambda: bar("M44 6L62 42M84 6L66 42", 8, RED) + r(24, 44, 80, 72, 7, WHITE) + r(24, 44, 80, 20, 0, TEAL, 4.5, False)
    + r(52, 36, 24, 13, 4, STEEL, 4) + star(50, 90, 16, RED, 3.5) + line("M74 82H94M74 98H94", 5, GREY)
    + c(102, 106, 17, GREEN, 4.5) + line("M102 97V115M93 106H111", 6, WHITE),
    "baptism": lambda: p("M52 34C48 24 58 20 57 10C58 2 70 2 71 10C70 20 80 24 76 34Z", TAN) + r(34, 48, 60, 70, 14, WHITE)
    + p("M37 74H91V104a11 11 0 0 1 -11 11H48a11 11 0 0 1 -11 -11Z", SKY, 0) + r(30, 32, 68, 20, 6, PINK)
    + line("M64 62H90M74 78H90M64 94H90", 4.5) + line("M34 62V104", 5),
    "first-impressions": lambda: bar("M64 76V110", 7, STEEL) + r(34, 106, 60, 13, 6, COAL) + r(40, 8, 48, 74, 24, GREY)
    + line("M44 26H84M42 42H86M42 58H86M64 10V80", 3.5) + r(38, 46, 52, 12, 2, RED, 4.5, False),
    "crowd": lambda: p("M8 118C8 92 52 92 52 118Z", TEAL) + c(16, 62, 9, WOOD, 4.5) + c(44, 62, 9, WOOD, 4.5) + c(30, 76, 21, WOOD)
    + c(23, 74, 3, INK, 0, False) + c(37, 74, 3, INK, 0, False) + p("M76 118C76 92 120 92 120 118Z", PURPLE)
    + p("M84 70C74 74 74 92 82 94ZM112 70C122 74 122 92 114 94Z", COAL, 4.5) + c(98, 76, 20, STEEL) + c(91, 74, 3, INK, 0, False) + c(105, 74, 3, INK, 0, False)
    + p("M34 120C34 82 94 82 94 120Z", RED) + p("M40 48L38 14L60 28ZM88 48L90 14L68 28Z", ORANGE) + c(64, 52, 28, ORANGE)
    + c(54, 48, 4, INK, 0, False) + c(74, 48, 4, INK, 0, False) + line("M56 62C60 67 64 66 64 61C64 66 68 67 72 62", 3.5),
    "mall-show": lambda: r(10, 12, 108, 92, 3, NAVY) + p("M64 14L96 104H32Z", GOLD, 0, False) + star(64, 66, 25, WHITE)
    + p("M8 12H44C42 52 30 76 26 104H8Z", RED) + p("M120 12H84C86 52 98 76 102 104H120Z", RED) + r(4, 8, 120, 16, 3, MAROON)
    + r(4, 100, 120, 17, 2, WOOD),
    "end-of-day": lambda: p("M80 10A56 56 0 1 0 118 86A46 46 0 0 1 80 10Z", GOLD) + star(96, 34, 15, WHITE) + star(84, 66, 9, WHITE, 3.5),
    "barber": lambda: clip("pole", "M44 28H84V100H44Z", r(44, 28, 40, 72, 0, WHITE, 0), line("M30 56L98 22M30 104L98 70", 13, RED),
        line("M30 80L98 46M30 128L98 94", 13, BLUE)) + line("M44 28H84V100H44Z", 5.5) + c(64, 12, 8, GOLD, 4.5)
    + r(36, 16, 56, 16, 4, STEEL) + r(36, 98, 56, 18, 4, STEEL),
    "empty-seats": lambda: bar("M34 84L26 118M94 84L102 118", 8, SKY) + p("M30 74L36 14C52 6 76 6 92 14L98 74Z", SKY)
    + line("M50 24L48 62M64 22V62M78 24L80 62", 5) + p("M20 72H108L102 92H26Z", BLUE) + bar("M20 52V74M108 52V74", 7, SKY),
    "second-shift": lambda: p("M18 88C16 40 40 22 64 22C88 22 112 40 110 88Z", GOLD) + p("M50 86V20C54 14 74 14 78 20V86Z", ORANGE)
    + r(4, 82, 120, 20, 9, GOLD) + shine("M30 68C32 54 36 46 42 40", 6),
    "press-scrum": lambda: g("translate(40 92) rotate(-24)", mic(TEAL)) + g("translate(88 92) rotate(24)", mic(GOLD))
    + g("translate(64 86) scale(1.08)", mic(RED)),
    "price-hike": lambda: bar("M44 34C38 22 42 14 34 8M48 34C50 22 56 18 54 8", 4, GREEN, 3)
    + p("M46 30C46 42 6 46 6 82C6 106 26 116 46 116C66 116 86 106 86 82C86 46 46 42 46 30Z", "#a8408a")
    + line("M46 44C28 60 26 96 42 114M46 44C64 60 66 96 50 114", 3.5) + p("M98 12L122 46H110V104H86V46H74Z", RED),
    "transport-strike": lambda: r(18, 98, 20, 20, 4, COAL) + r(90, 98, 20, 20, 4, COAL) + r(30, 6, 68, 18, 3, GOLD) + p("M20 22H108L114 60H14Z", RED)
    + p("M28 30H60V54H24ZM68 30H100L104 54H68Z", SKY, 4, False) + r(8, 58, 112, 42, 7, STEEL) + r(42, 66, 44, 26, 3, COAL, 4)
    + line("M52 68V90M64 68V90M76 68V90", 4, STEEL) + c(25, 78, 10, GOLD, 4.5) + c(103, 78, 10, GOLD, 4.5) + r(4, 96, 120, 10, 4, RED, 4.5, False),
    "miting": lambda: rays(94, 60, -50, 0, 50, near=10, far=32) + p("M30 74L40 114H58L50 74Z", MAROON) + r(8, 42, 30, 36, 6, RED)
    + p("M36 42L86 14V106L36 78Z", WHITE) + p("M86 10a14 50 0 0 1 0 100a14 50 0 0 1 0 -100Z", RED) + p("M88 42a7 18 0 0 1 0 36Z", GOLD, 4, False),
}


# ---- Rendering ----------------------------------------------------------------------------------------------------
def sheet_svg():
    rows = math.ceil(len(ICONS) / COLUMNS)
    cells = "".join(
        f'<g transform="translate({i % COLUMNS * CELL} {i // COLUMNS * CELL})"><g filter="url(#ink)">'
        f'<g transform="translate(7 7) scale(.89)">{draw()}</g></g></g>'
        for i, draw in enumerate(ICONS.values())
    )
    return f"""<svg xmlns="http://www.w3.org/2000/svg" width="{COLUMNS * CELL}" height="{rows * CELL}"
 stroke-linejoin="round" stroke-linecap="round"><defs>
<pattern id="dots" width="5" height="5" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
<circle cx="2.5" cy="2.5" r="1.5" fill="{INK}" fill-opacity=".45"/></pattern>
<linearGradient id="slope" x1="0" y1="0" x2="1" y2="1"><stop offset=".45" stop-color="#000"/><stop offset="1" stop-color="#fff"/></linearGradient>
<mask id="fade" maskContentUnits="objectBoundingBox"><rect width="1" height="1" fill="url(#slope)"/></mask>
<filter id="ink" x="-10" y="-10" width="148" height="148" filterUnits="userSpaceOnUse" color-interpolation-filters="sRGB">
<feTurbulence type="fractalNoise" baseFrequency=".035" numOctaves="2" seed="4" result="noise"/>
<feDisplacementMap in="SourceGraphic" in2="noise" scale="3" xChannelSelector="R" yChannelSelector="G" result="wobble"/>
<feMorphology in="wobble" operator="dilate" radius="1.6" result="fat"/>
<feFlood flood-color="{INK}"/><feComposite in2="fat" operator="in"/><feMerge><feMergeNode/><feMergeNode in="wobble"/></feMerge>
</filter></defs>{cells}</svg>"""


def render():
    browser = next((b for b in BROWSERS if os.path.exists(b)), None)
    if browser is None:
        raise SystemExit("Needs Chrome or Edge; add its path to BROWSERS.")
    rows = math.ceil(len(ICONS) / COLUMNS)
    with tempfile.TemporaryDirectory() as folder:
        page, shot = os.path.join(folder, "sheet.html"), os.path.join(folder, "sheet.png")
        with open(page, "w", encoding="utf8") as f:
            f.write(f'<!doctype html><body style="margin:0">{sheet_svg()}')
        subprocess.run(
            [browser, "--headless", "--disable-gpu", "--no-sandbox", f"--user-data-dir={os.path.join(folder, 'profile')}",
             "--hide-scrollbars", "--default-background-color=00000000", f"--force-device-scale-factor={SCALE}",
             f"--window-size={COLUMNS * CELL},{rows * CELL}", f"--screenshot={shot}", "file:///" + page.replace(os.sep, "/")],
            check=True, capture_output=True, timeout=60,
        )
        with Image.open(shot) as image:
            return image.convert("RGBA")


def run():
    big = render()
    side = CELL * SCALE
    for i, name in enumerate(ICONS):
        x, y = i % COLUMNS * side, i // COLUMNS * side
        big.crop((x, y, x + side, y + side)).resize((CELL, CELL), Image.LANCZOS).save(f"{OUT}map-{name}.png")
    big.resize((big.width // 2, big.height // 2), Image.LANCZOS).save(SHEET)
    print(f"{len(ICONS)} icons written to {OUT}")


if __name__ == "__main__":
    sys.exit(run())
