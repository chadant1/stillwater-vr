"""Lettering as geometry: title plate, field orders, and what somebody scratched beside them."""
import bpy, numpy as np, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swlib import *
def text(s, size, col, align='CENTER', ex=.0015, sp=1.15, shear=0):
    c = bpy.data.curves.new("t", 'FONT'); c.body = s; c.size = size; c.extrude = ex; c.align_x = align; c.space_line = sp; c.shear = shear; c.resolution_u = 1
    o = bpy.data.objects.new("t", c); bpy.context.scene.collection.objects.link(o); dg = bpy.context.evaluated_depsgraph_get(); dg.update(); m = o.evaluated_get(dg).to_mesh(); m.calc_loop_triangles()
    v = np.array([p.co[:] for p in m.vertices]); t = np.array([x.vertices[:] for x in m.loop_triangles]).reshape(-1); n = np.array([x.normal[:] for x in m.loop_triangles]).repeat(3, 0); bpy.data.objects.remove(o)
    V = v[t]*np.array([1, 1, -1]); N = n*np.array([1, 1, -1]); return M(V, N, np.tile(col, (len(V), 1)), np.arange(len(V)).reshape(-1, 3))
B, S, W = (.75, .50, .17, .7), (.62, .60, .52, .1), (.55, .50, .40, .1)
save("text_title", merge([text("STILLWATER", .17, B, ex=.006), text("MUNICIPAL HYDROGRAPHIC SURVEY", .044, B).xf(None, (0, -.085, 0)), text("THE BONE CISTERNS", .044, B).xf(None, (0, -.15, 0))]))
save("text_orders", merge([text("FIELD ORDERS", .046, S).xf(None, (0, .205, 0)),
    text("Left stick\nRight stick\nGrip\nTrigger\n\nX or A\nB", .031, B, "LEFT", ex=0, sp=1.32).xf(None, (-.33, .135, 0)),
    text("wade. A light push is a quiet step\nturn\ntake from chest or belt, hold, throw\nlantern sleeve: open, slit, shut\npay out the sounding line\nreel the line in\ncrouch, or simply crouch", .031, S, "LEFT", ex=0, sp=1.32).xf(None, (-.13, .135, 0)),
    text("Lay a palm on each brass mark to log it.", .029, S).xf(None, (0, -.215, 0))]))
save("text_scratch", merge([text(a, z, W, ex=0, shear=sh).xf(rot('z', r), (x, y, 0)) for a, z, sh, r, x, y in (("IT IS BLIND", .115, .12, 2.5, -.02, .16), ("hands out of the water", .062, .2, -1.5, .03, .035), ("shut the lamp when it is close. it feels the heat", .036, .2, 1, 0, -.045), ("MOVE WITH THE RAIN", .085, .1, -2.2, .02, -.16))]))
save("text_mode", merge([text("CHOOSE BY TOUCH", .036, S).xf(None, (0, .165, 0)),
    text("EASIER", .036, B).xf(None, (-.15, -.055, 0)), text("ORIGINAL", .036, B).xf(None, (.15, -.055, 0)),
    text("It rattles when it is near.\nShut the lamp. Keep still.", .0255, S, ex=0, sp=1.3).xf(None, (-.15, -.095, 0)), text("No warning.", .0255, S, ex=0).xf(None, (.15, -.095, 0)),
    text("Hold Y at any time to change.", .0255, S, ex=0).xf(None, (0, -.195, 0))]))
