"""Replace the studio subjects in memory with their actual exported GLBs."""
from pathlib import Path
import bpy

source=Path(bpy.data.filepath)
if not bpy.app.background or source.name not in ('DrakesV2.blend','DrakesV2-Light.blend'):
    raise RuntimeError('Use a background Blender session on one of the V2 scenes.')
light=source.name=='DrakesV2-Light.blend'
subdir='Light' if light else ''
files=source.parent/'DrakesV2-Mobile'/subdir
dest=source.parents[1]/'Documentation'/'DragonV2Models'/subdir
scene=bpy.context.scene
positions={}
for col in list(scene.collection.children):
    if col.name.endswith(' V2'):
        positions[col.name]=bpy.data.objects[col.name].location.copy()
        for obj in list(col.objects):
            bpy.data.objects.remove(obj,do_unlink=True)
        bpy.data.collections.remove(col)
assert len(positions)==4
for name,position in positions.items():
    src=files/(name.replace(' ','')+'.glb')
    bpy.ops.import_scene.gltf(filepath=str(src))
    obj=scene.objects[name]
    obj.location=position
    assert len([o for o in obj.children_recursive if o.type=='MESH'])==9
scene.render.filepath=str(dest/'Imported.png')
scene.cycles.samples=8
bpy.ops.render.render(write_still=True)
