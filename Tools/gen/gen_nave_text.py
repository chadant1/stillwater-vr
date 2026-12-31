"""Lettering for the Drowned Nave, and the plate on the cistern ledge that leads there."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import importlib.util, swlib
from swlib import *
# gen_text writes its own plates when imported; borrow only its lettering function so level 1's files are left alone
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "gen_text.py"), encoding="utf8").read().split("\nB, S, W =")[0]; exec(compile(src, "gen_text", "exec"))
B, S, W = (.75, .50, .17, .7), (.62, .60, .52, .1), (.55, .50, .40, .1)
save("ntext_title", merge([text("THE DROWNED NAVE", .096, B, ex=.005), text("SECTION THREE", .040, B).xf(None, (0, -.075, 0))]))
save("ntext_orders", merge([text("FIELD ORDERS", .046, S).xf(None, (0, .205, 0)),
    text("Keep the lamp above the water. Hold it high,\nor hang it on an iron hook to free your hands.\nIt swims. What it feels is moving water.\nStand still and it will pass you by.\nWatch the candles.\nTwo bell ropes raise the gate. Haul gently,\nor while the organ is sounding.\nIt cannot leave the water.", .0335, S, "LEFT", ex=0, sp=1.32).xf(None, (-.335, .135, 0))]))
save("ntext_scratch", merge([text(a, z, W, ex=0, shear=sh).xf(rot('z', r), (x, y, 0)) for a, z, sh, r, x, y in (("THEY WERE FACING", .10, .1, 2, -.02, .10), ("THE ALTAR", .13, .14, -1.5, .02, -.05), ("when I came in", .055, .22, 1, .05, -.15))]))
save("ntext_go", merge([text("THE DROWNED NAVE", .036, B).xf(None, (0, .085, 0)), text("Lay a palm here to go\nstraight to the next section.", .0245, S, ex=0, sp=1.3).xf(None, (0, -.095, 0))]))
save("ntext_back", merge([text("THE BONE CISTERNS", .036, B).xf(None, (0, .085, 0)), text("Lay a palm here\nto go back up.", .0245, S, ex=0, sp=1.3).xf(None, (0, -.095, 0))]))
save("ntext_lamp", merge([text("LAMP", .058, W, ex=0, shear=.12)]))
print("NTEXT OK")
