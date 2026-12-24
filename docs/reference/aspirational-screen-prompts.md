# Aspirational screen prompts

> **Kind:** Reference · **Status:** Draft · **Updated:** 2026-12-24
>
> **Summary:** Image prompts for the target look of six more screens, each built on the G1 battle reference.
>
> **Source of truth:** this doc · **Related:** [`art-bible.md`](../art-bible.md) · [`ui-look-prompts.md`](ui-look-prompts.md) · [`battle-ui-mock-prompt.md`](battle-ui-mock-prompt.md)

The battle screen's target look is [`crookedile-style-g1.webp`](../design/crookedile-style-g1.webp). These prompts take
that look to the rest of the game, one screen each, so the beta UI (the Crookedile UI Screens canvas) has a target to
grow into. Screen IDs match the UI spec's Screen catalogue.

**2026-12-13:** the look is now the G2 card mocks (art bible §0.1): swap each prompt's style lines for the §0.1 style
block and attach the G2 images; G1 still sets the composition. The cast changed the same day (art bible §0.2): the
player is their class's animal (Faith Leader a tamaraw, Celebrity a cat, Nepo Baby a monkey) and the only crocodile is
The Incumbent. The prompts below are recast.

**How to use them:** attach `docs/design/crookedile-style-g1.webp` as the style reference for every generation, paste
one whole block, and generate at 16:9. Save results beside this file as `aspire-<screen>-1.png` and add a line under
the screen's Notes. Each block repeats the style lines so it can be pasted alone.

**Every block carries two fixes** from the art bible's known misses: every character is an anthropomorphic animal, and
signs carry short slogans, never the prompt's describing words.

---

## F6 Main menu

```text
A 16:9 video game main menu, matching the attached image's style exactly: hand-drawn 2D, confident thick ink
outlines with varied weight, characters drawn like an animated cartoon with strong expressive acting, softly
painted backgrounds with visible brushwork, warm lighting, rich but slightly muted mustard, teal, brick red,
cream and olive. Every character is an anthropomorphic animal.

Scene: the right two thirds show The Incumbent, a heavy-set older crocodile politician in a plain barong, on a campaign stage at
dusk, waving to an unseen crowd, his face a practised deadpan smile; behind him a huge painted campaign
tarpaulin with his own portrait and the slogan "TAPAT. TOTOO." in hand-lettered type; strings of bulb lights.
Left third, a cream panel with dark ink outlines holding the game title "CROOKEDILE" in a bold hand-lettered
poster face, and a menu in one bold condensed sans-serif: a large mustard "CONTINUE" button with a small line
"Faith Leader · Day 3 · 72 Credibility" under it, then NEW RUN, COLLECTION, STATS, SETTINGS, QUIT as plain cream
buttons. A small profile tag in the bottom left: "CANDIDATE 1".

NOT photoreal, NOT 3D, NOT anime, NOT flat vector, NOT grimdark.
```

**Notes:**

## P1 Class selection

Layout: the selected candidate takes over the whole screen, details on the left, a row of small class portraits
along the bottom to switch between them (the familiar roguelike character-select pattern).

```text
A 16:9 video game character select screen, matching the attached image's style exactly: hand-drawn 2D,
confident thick ink outlines with varied weight, characters drawn like an animated cartoon with strong
expressive acting, softly painted backgrounds with visible brushwork, warm lighting, rich but slightly muted
mustard, teal, brick red, cream and olive. Every character is an anthropomorphic animal.

Full-screen illustration of the selected candidate: a stocky tamaraw politician with a dark coat, wide curved
horns and gold-rimmed glasses as the FAITH LEADER, in a cream barong and a woven maroon and gold sash, standing on the steps of a small parish church at golden
hour, hands folded, serene and unreadable, a modest crowd of animal parishioners blurred behind him. He fills the
right two thirds of the frame.

Left third, over a soft cream gradient so it stays readable, in one bold condensed sans-serif: the class name
"FAITH LEADER" large, a one-line pitch under it ("The converter. Stack Guilt to convert enemies into Fanatics
who follow your lead."), three stat chips in a row (CREDIBILITY 90, FUNDS 150, ENERGY 3), a small round ally
portrait with "THE DEACON - +1 energy on your first turn", and a short row of four tiny card thumbnails labelled
"STARTER DECK".

Along the bottom edge, a row of three small square portrait buttons with the class names under them: FAITH
LEADER (a tamaraw; selected, outlined in mustard and slightly raised), CELEBRITY (a sleek cream cat in sunglasses and a teal puffer jacket), NEPO BABY
(a young monkey in a dark green blazer and a gold chain, a small brick "NEW" tag). Bottom right, a large mustard "START CAMPAIGN"
button; top left, a small cream "BACK" button.

NOT photoreal, NOT 3D, NOT anime, NOT flat vector, NOT grimdark.
```

**Notes:**

## C1 Campaign map

```text
A 16:9 video game campaign map, matching the attached image's style exactly: hand-drawn 2D, confident thick
ink outlines with varied weight, softly painted surfaces with visible brushwork, warm daylight, rich but slightly
muted mustard, teal, brick red, cream and olive. Every character is an anthropomorphic animal.

A Filipino city seen from above in a 2:1 isometric view: corrugated tin roofs, a church plaza, a public market
with tarpaulin awnings, a riverside barangay, a civic hall, jeepneys on the roads, tangled overhead wires.
Districts read as clear painted zones. On top, five map markers as cream ink-outlined pins, each with a small
icon and a label: "CAMPAIGN HQ", "INTERVIEW", "MERIENDA AT ALING CORAZON'S" (highlighted in mustard),
"ENDORSEMENT OFFER", and one greyed out "BARANGAY TANOD - CLOSED". One road glows brick red for rush-hour traffic.
Top bar in cream panels: "DAY 3 OF 7", a clock "10:45" with a mustard bar for the hours left, "CREDIBILITY
72/90", "FUNDS 150". A cream preview card on the right for the highlighted location: travel 25 min, rush hour
1.5x, arrive 11:10, finish 12:10, and a mustard "GO" button. Bottom left a row of small round ally portraits;
bottom right "WAIT 15 MIN" and "END DAY" buttons. One bold condensed sans-serif for all labels.

NOT photoreal, NOT 3D, NOT anime, NOT flat vector, NOT grimdark, NOT perspective.
```

**Notes:**

## C3 Event

```text
A 16:9 video game event screen, matching the attached image's style exactly: hand-drawn 2D, confident thick ink
outlines with varied weight, characters drawn like an animated cartoon with strong expressive acting, softly
painted backgrounds with visible brushwork, warm lighting, rich but slightly muted mustard, teal, brick red,
cream and olive. Every character is an anthropomorphic animal.

Left half, an illustrated scene: a back-room office, a stocky tamaraw politician (the Faith Leader) in a cream barong and a woven sash
seated across a desk from a smug, well-fed anthropomorphic pig congressman's chief of staff, who slides a manila
folder across the desk; a rally poster on the wall behind them. Right half, a cream panel with dark ink outlines:
a small teal "EVENT" tag, the title "ENDORSEMENT OFFER" in a bold condensed sans-serif, two short lines of body
text, and three option buttons stacked, each with small result chips: "ACCEPT" (chips "ALLY JOINS", "NEXT BATTLE
+1 HOSTILITY"), "DECLINE" highlighted in mustard (chip "+15 CREDIBILITY"), "ACCEPT QUIETLY, DENY LATER" (chip
"ALLY JOINS").

NOT photoreal, NOT 3D, NOT anime, NOT flat vector, NOT grimdark.
```

**Notes:**

## R2 Card reward

```text
A 16:9 video game card reward screen, matching the attached image's style exactly: hand-drawn 2D, confident
thick ink outlines with varied weight, softly painted background with visible brushwork, warm lighting, rich
but slightly muted mustard, teal, brick red, cream and olive. Every character is an anthropomorphic animal.

The committee hall from the attached image behind a soft blur, the crowd cheering. Centre top: "VICTORY · STRONG
WIN" in a bold condensed sans-serif and a small Opinion bar at 84 with ticks at 60 and 80. Three large cards
side by side, cream with dark ink-outlined frames and cost circles, each with a pen-and-ink line drawing and no
colour fill in the art: "STILL SMALL VOICE" (a single candle in an empty pew), "FIRE AND BRIMSTONE" (a pulpit
with flames curling from an open book), "TITHE" (a collection basket with a few coins). The middle card is
lifted and outlined in mustard as selected, a small "IN DECK: 1" tag under it. A cream "SKIP" button below.

NOT photoreal, NOT 3D, NOT anime, NOT flat vector, NOT grimdark.
```

**Notes:**

## B12 Boss debate

```text
A 16:9 video game boss battle screen, matching the attached image's style exactly: hand-drawn 2D, confident
thick ink outlines with varied weight, characters drawn like an animated cartoon with strong expressive acting,
softly painted backgrounds with visible brushwork, warm but dramatic lighting, rich but slightly muted mustard,
teal, brick red, cream and olive. Every character is an anthropomorphic animal.

The committee hall from the attached image, grander: a raised central podium for the rival, THE INCUMBENT, an
old, immaculately dressed anthropomorphic carabao politician in a pressed barong with a pin of the flag, calm and
contemptuous, one hand on a thick binder. Flanking him, four audience members behind the panel: a loyal partisan
dog, a devotee goat, a swing voter cat, a stern tanod warty pig. The packed gallery behind them waves campaign
fans with short slogans. The player's tamaraw at the lower centre podium, back to camera. A cream plan panel
under the rival's podium reads "PROTECT THE LEAD" and lists three moves in order with arrows to their targets:
"INCUMBENCY", "RED-TAGGING → SWING VOTER", "RECORD OF SERVICE". The Opinion bar across the top is longer, with
three marks labelled 90, 120 and 150. Same counters, hand of four ink-drawn cards and mustard "END TURN" button
as the attached image.

NOT photoreal, NOT 3D, NOT anime, NOT flat vector, NOT grimdark.
```

**Notes:**
