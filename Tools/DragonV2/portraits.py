"""Render the actual meshes with the studio lighting stored in DrakesV2.blend."""
import bpy
from pathlib import Path

source=Path(bpy.data.filepath)
if not bpy.app.background or source.name!='DrakesV2.blend':
    raise RuntimeError("Run in a background session with the saved DrakesV2 scene.")
scene=bpy.context.scene
draft=source.parent.name=='drake-review'
output=source.parent if draft else source.parents[1]/'Documentation'/'DragonV2Models'
scene.render.resolution_x=1350
scene.render.resolution_y=900
scene.render.resolution_percentage=62 if draft else 100
camera=scene.camera
for name,x,y,width in [('Cinder',687,267,615),('Glacia',683,275,573),
                       ('Vesper',689,355,488),('Volta',694,272,626)]:
    for group in scene.collection.children:
        if group.name.endswith(' V2'):
            group.hide_render=group.name!=name+' V2'
    root=scene.objects[name+' V2']
    camera.location=(root.location.x+(x-768)/150,-28,root.location.z+(512-y)/150)
    camera.data.ortho_scale=width/150
    scene.render.filepath=str(output/(name+'Portrait.png'))
    bpy.ops.render.render(write_still=True)
