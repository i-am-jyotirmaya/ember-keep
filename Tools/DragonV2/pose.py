"""Render an alternate articulated pose from the saved V2 file, without saving any edits."""
import bpy
from math import radians
from pathlib import Path

if not bpy.app.background or Path(bpy.data.filepath).name!='DrakesV2.blend':
    raise RuntimeError("Run in background Blender on DrakesV2.blend.")
scene=bpy.context.scene
for name,heading,gape,stroke in [('Cinder',-9,21,18),('Glacia',13,16,24),
                                 ('Vesper',-12,23,14),('Volta',9,20,20)]:
    def joint(s): return scene.objects[name+' V2 - '+s]
    joint('Crown').rotation_euler.z=radians(heading)
    joint('Crown').rotation_euler.x=radians(-2)
    joint('Teeth').rotation_euler.x=radians(gape)
    for side,s in [('Left',-1),('Right',1)]:
        joint('Wing '+side).rotation_euler.z=radians(stroke*s)
        joint('Talons '+side).rotation_euler.x=radians(-9)
    joint('Spade').rotation_euler.z=radians(7)
scene.render.filepath=str(Path(bpy.data.filepath).parents[1]/'Documentation'/'DragonV2Models'/'Attack.png')
bpy.ops.render.render(write_still=True)
