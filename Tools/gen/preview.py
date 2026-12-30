"""blender -b -P preview.py -- out.png name:x:y:z:yaw:scale ...   quick look at generated meshes"""
import bpy, struct, sys, os, numpy as np
from mathutils import Matrix, Vector
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")
a = sys.argv[sys.argv.index("--")+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
mat = bpy.data.materials.new("m"); mat.use_nodes = True; nt = mat.node_tree; bs = nt.nodes["Principled BSDF"]; vc = nt.nodes.new("ShaderNodeVertexColor"); vc.layer_name = "Col"
nt.links.new(vc.outputs[0], bs.inputs["Base Color"]); bs.inputs["Roughness"].default_value = .45
for s in a[1:]:
    q = s.split(":"); n = q[0]; x, y, z, yaw, sc = [float(v) for v in q[1:6]]
    b = open(os.path.join(D, n+".swm"), "rb").read(); _, nv, ntr, fl = struct.unpack_from("<4sIII", b, 0); o = 16
    v = np.frombuffer(b, "<f4", nv*3, o).reshape(-1, 3); o += nv*12; nr = np.frombuffer(b, "<f4", nv*3, o).reshape(-1, 3); o += nv*12
    c = np.frombuffer(b, np.uint8, nv*4, o).reshape(-1, 4)/255.; o += nv*4; t = np.frombuffer(b, "<u4", ntr*3, o).reshape(-1, 3)
    w = lambda p: np.stack([p[:, 0], p[:, 2], p[:, 1]], 1)      # Unity -> Blender
    me = bpy.data.meshes.new(n); me.from_pydata(w(v).tolist(), [], t[:, [0, 1, 2]].tolist()); 
    ca = me.color_attributes.new("Col", 'FLOAT_COLOR', 'POINT'); ca.data.foreach_set("color", np.c_[c[:, :3], np.ones(nv)].astype('f4').ravel())
    me.normals_split_custom_set_from_vertices(w(nr).tolist()); me.materials.append(mat)
    ob = bpy.data.objects.new(n, me); bpy.context.scene.collection.objects.link(ob); ob.matrix_world = Matrix.Translation((x, z, y)) @ Matrix.Rotation(np.radians(yaw), 4, 'Z') @ Matrix.Scale(sc, 4)
sc = bpy.context.scene
def light(p, e, c, s): l = bpy.data.lights.new("l", 'AREA'); l.energy = e; l.color = c; l.size = s; o = bpy.data.objects.new("l", l); sc.collection.objects.link(o); o.location = p; o.rotation_euler = (Vector((0, 0, .3))-Vector(p)).to_track_quat('-Z', 'Y').to_euler()
light((-2.2, 3, 2.2), 160, (1, .72, .42), .5); light((3, 1, 1.5), 50, (.4, .6, 1), 1.5)
cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; cam.ortho_scale = float(os.environ.get("ORTHO", "4.2")); co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); co.location = (0, 8, .2); co.rotation_euler = (np.pi/2, 0, np.pi); sc.camera = co
w = bpy.data.worlds.new("w"); sc.world = w; w.color = (.01, .012, .015)
sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x, sc.render.resolution_y = 1400, 800; sc.render.filepath = a[0]; sc.eevee.taa_render_samples = 16
bpy.ops.render.render(write_still=True)
