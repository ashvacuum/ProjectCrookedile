# Bakes ambient occlusion for a hero building model into its own UVs (HeroBuildingMaps > Bake Occlusion).
# blender -b --factory-startup -P HeroBakeOcclusion.py -- <model.fbx> <out.png> <size>
import sys

import bpy
import mathutils

model, out, size = sys.argv[sys.argv.index("--") + 1 :]
size = int(size)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=model)
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]

# AO reach: a tenth of the model's largest side, so it darkens corners and crevices, not whole walls.
points = [o.matrix_world @ mathutils.Vector(c) for o in meshes for c in o.bound_box]
extent = max(max(p[i] for p in points) - min(p[i] for p in points) for i in range(3))

scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 64
scene.world = bpy.data.worlds.new("bake")
scene.world.light_settings.distance = extent * 0.1

image = bpy.data.images.new("occlusion", size, size, alpha=False)
image.colorspace_settings.name = "Non-Color"
for obj in meshes:
    for slot in obj.material_slots:
        material = slot.material
        material.use_nodes = True
        node = material.node_tree.nodes.new("ShaderNodeTexImage")
        node.image = image
        material.node_tree.nodes.active = node

bpy.ops.object.select_all(action="DESELECT")
for obj in meshes:
    obj.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
bpy.ops.object.bake(type="AO", margin=16, use_clear=True)

image.filepath_raw = out
image.file_format = "PNG"
image.save()
print("BAKED", out)
