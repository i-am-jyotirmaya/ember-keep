"""Run with Blender --background --factory-startup --python-exit-code 1 -P build.py -- [--preview]."""
import sys, os, json, struct
from pathlib import Path
sys.dont_write_bytecode=True
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here))
from sculpt import *
from heads import skull, forms
from wings import wings
from bodies import body, arms
from mathutils.bvhtree import BVHTree
import numpy as np

if not bpy.app.background or bpy.data.filepath:
    raise RuntimeError("Start a fresh background Blender session to build the V2 models.")
preview='--preview' in sys.argv
import tempfile
output=Path(os.getenv('DRAKE_TMP',tempfile.gettempdir()))/'drake-review' if preview else here.parent
renders=output if preview else here.parents[1]/'Documentation'/'DragonV2Models'
glb=output/'DrakesV2-Mobile'
blend_name='DrakesV2.blend'
if LIGHT:
    glb=glb/'Light'
    renders=renders/'Light'
    blend_name='DrakesV2-Light.blend'
renders.mkdir(exist_ok=True,parents=True)
glb.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.name="Emberkeep | Flight of Four"
scene.render.engine='CYCLES'
scene.cycles.samples=4 if preview else 16
scene.cycles.use_denoising=True
scene.cycles.max_bounces=3
scene.cycles.diffuse_bounces=1
scene.cycles.use_adaptive_sampling=True
scene.cycles.adaptive_threshold=.035
scene.render.resolution_x=1536
scene.render.resolution_y=1024
scene.render.resolution_percentage=67 if preview else 100
scene.view_settings.view_transform='Standard'
scene.world=bpy.data.worlds.new('Twilight')
scene.world.use_nodes=True
nodes=scene.world.node_tree.nodes
link=scene.world.node_tree.links.new
env=nodes.get('Background')
env.inputs[0].default_value=(.42,.45,.55,1)
env.inputs[1].default_value=.64
studio=nodes.new('ShaderNodeBackground')
studio.inputs[0].default_value=(.011,.026,.036,1)
mix=nodes.new('ShaderNodeMixShader')
link(nodes.new('ShaderNodeLightPath').outputs['Is Camera Ray'],mix.inputs[0])
link(env.outputs[0],mix.inputs[1]);link(studio.outputs[0],mix.inputs[2])
link(mix.outputs[0],nodes.get('World Output').inputs[0])
import atlas
mat,tex,mix,surface=atlas.material(LIGHT)

def attach(col,name,data,pos):
    o=bpy.data.objects.new(name,data)
    col.objects.link(o);o.location=pos
    return o

def tones(mesh,cs):
    colors=np.array(cs,float)
    if not mesh.name.endswith('Eyes'):
        # Keep the hue of the painted scales through the atlas and AO bake.
        # Roll the highlights off gently so the pale tips retain their grain.
        colors*=1.16
        colors=np.minimum(colors,217)+38*(1-np.exp(-np.maximum(0,colors-217)/42))
    if not preview and not mesh.name.endswith('Eyes'):
        tree=BVHTree.FromPolygons([v.co for v in mesh.vertices],[list(f.vertices) for f in mesh.polygons])
        rays=[V((cos(i*2.4)*sqrt(1-z*z),sin(i*2.4)*sqrt(1-z*z),z)) for i in range(16) for z in [(i+.5)/8-1]]
        for i,v in enumerate(mesh.vertices):
            n=v.normal; o=v.co+n*.003
            occlusion=0
            for r in rays:
                k=r.dot(n)
                if k<=.05: continue
                d=tree.ray_cast(o,r,.25)[3]
                if d is not None: occlusion+=k*(1-d/.25)
            colors[i]*=max(.69,1-occlusion*.073)
    attr=mesh.color_attributes.new(name='Finish',type='BYTE_COLOR',domain='POINT')
    rgba=np.column_stack((np.clip(colors/255.,0,1),np.ones(len(colors)))).astype('f')
    attr.data.foreach_set('color_srgb',rgba.ravel())
    mesh.color_attributes.active_color=attr
    mesh.materials.append(mat)

def cull_orphans(id,part):
    # A scale on a tight bend can miss its supporting surface. Only retain
    # the cluster attached to the joint, and both halves of the eye pair.
    from collections import Counter
    groups=list(range(len(part.p)))
    def rep(i):
        while groups[i]!=i:
            groups[i]=groups[groups[i]]
            i=groups[i]
        return i
    for f in part.f:
        a=rep(f[0])
        for j in f[1:]:
            groups[rep(j)]=a
    tree=BVHTree.FromPolygons(part.p,part.f)
    for i,j in tree.overlap(tree):
        if i<j:groups[rep(part.f[j][0])]=rep(part.f[i][0])
    counts=Counter(rep(i) for i in range(len(groups)))
    keep={g for g,_ in counts.most_common(2 if id.endswith("Eyes") else 1)}
    if len(counts)==len(keep):return
    remap={i:j for j,i in enumerate(i for i in range(len(groups)) if rep(i) in keep)}
    print('Culled',id,len(groups)-len(remap),'of',len(groups),flush=True)
    part.f=[tuple(remap[i] for i in f) for f in part.f if f[0] in remap]
    part.p,part.c,part.uv=([data[i] for i in remap] for data in (part.p,part.c,part.uv))

def meshbuild(id,part):
    cull_orphans(id,part)
    rot=Matrix.Rotation(-part.angle,3,'Z')
    pts=[rot@(x-part.pivot)/SCALE for x in part.p]
    me=bpy.data.meshes.new(id)
    me.from_pydata(pts,[],part.f)
    bm=bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold and e.is_contiguous for e in bm.edges),id
    bm.normal_update()
    for f in bm.faces: f.smooth=True
    for e in bm.edges:
        if e.calc_face_angle(0)>radians(69): e.smooth=False
    bm.to_mesh(me)
    bm.free()
    me.update()
    assert not me.validate(verbose=True),id
    assert len(pts)==len(me.vertices) and len(pts)<65535
    tones(me,part.c)
    atlas.coordinates(me,part)
    return me

def export(name,col):
    bpy.ops.object.select_all(action='DESELECT')
    for o in col.objects: o.select_set(True)
    bpy.context.view_layer.update()
    filename=glb/(name+'V2.glb')
    # glTF multiplies baseColorTexture by COLOR_0 directly at runtime.
    connect=mat.node_tree.links.new
    normal=surface.inputs['Normal'].links[0]
    bump=normal.from_socket
    mat.node_tree.links.remove(normal)
    connect(tex.outputs[0],surface.inputs['Base Color'])
    bpy.ops.export_scene.gltf(filepath=str(filename),export_format='GLB',use_selection=True,export_animations=False,
        export_vertex_color='ACTIVE',export_materials='EXPORT',export_texcoords=True,export_image_format='AUTO',export_normals=True,
        export_tangents=False,export_yup=True,export_extras=True)
    connect(mix.outputs[0],surface.inputs['Base Color'])
    connect(bump,surface.inputs['Normal'])
    data=filename.read_bytes()
    doc=json.loads(data[20:20+struct.unpack_from('<I',data,12)[0]])
    total=[0,0]
    assert not doc['materials'][0].get('doubleSided')
    assert len(doc['meshes'])==9 and len(doc['materials'])==1 and len(doc['textures'])==1
    assert doc['materials'][0]['pbrMetallicRoughness']['baseColorTexture']['index']==0
    assert len(doc['images'])==1 and 'bufferView' in doc['images'][0]
    for mesh in doc['meshes']:
        pr,=mesh['primitives']
        assert set(pr['attributes'])=={'POSITION','NORMAL','COLOR_0','TEXCOORD_0'}
        indices=doc['accessors'][pr['indices']]
        assert indices['componentType']==5123, (mesh['name'],doc['accessors'][pr['attributes']['POSITION']]['count'])
        total[0]+=doc['accessors'][pr['attributes']['POSITION']]['count']
        total[1]+=indices['count']//3
    return [*total,len(data)]

groups=[]
info={}
for idx,name in enumerate(forms):
    parts=start()
    body(name)
    mouth=skull(name)
    arms(name)
    wings(name)
    assert len(parts)==9
    col=bpy.data.collections.new(name+' V2')
    scene.collection.children.link(col)
    root=attach(col,name+' V2',None,(0,0,0))
    root.empty_display_type='PLAIN_AXES';root.empty_display_size=.12
    nodes={}
    for partname,p in parts.items():
        ident=name+' V2 - '+partname
        mesh=meshbuild(ident,p)
        obj=attach(col,ident,mesh,(0,0,0))
        nodes[partname]=obj
        obj['joint']=partname
        par=parts.get(p.parent)
        obj.parent=nodes[p.parent] if par else root
        parentangle=par.angle if par else 0
        obj.rotation_euler.z=p.angle-parentangle
        obj.location=Matrix.Rotation(-parentangle,3,'Z')@(p.pivot-(par.pivot if par else V()))/SCALE
    breath=attach(col,name+' V2 - Breath',None,(0,0,0))
    breath.empty_display_type='SINGLE_ARROW';breath.empty_display_size=.10
    breath.parent=nodes['Crown']
    breath.location=Matrix.Rotation(-parts['Crown'].angle,3,'Z')@(mouth-parts['Crown'].pivot)/SCALE
    breath.rotation_euler.x=pi/2
    bpy.context.view_layer.update()
    tris=sum(len(o.data.loop_triangles) for o in nodes.values())
    verts=sum(len(o.data.vertices) for o in nodes.values())
    print('SCULPT',name,verts,tris,flush=True)
    if not preview or "--test" in sys.argv:
        gdata=export(name,col)
        print("EXPORTED",name,gdata,flush=True)
        assert gdata[1]==tris
        info[name]=dict(points=verts,triangles=tris,glb_vertices=gdata[0],file_bytes=gdata[2])
    x=-5.34 if idx%2==0 else 5.34
    z=3.58 if idx<2 else -3.58
    root.location=(x,0,z)
    groups.append((name,col,root))
    bpy.context.view_layer.update()

stage=bpy.data.collections.new('Studio | press F12 for the lineup')
scene.collection.children.link(stage)
def sun(name,vec,power,hue,size):
    data=bpy.data.lights.new(name,'SUN')
    o=attach(stage,name,data,V(vec)*5)
    o.rotation_euler=(-V(vec)).to_track_quat('-Z','Y').to_euler()
    data.energy=power;data.angle=size;data.color=hue
sun('Sun | warm',(-.87,-.72,1),3.32,(1,.84,.67),.36)
sun('Fill | sky',(.73,-.5,.23),.79,(.66,.78,1),.6)
sun('Rim | silver',(.4,.8,.66),5.5,(.91,.93,1),.30)
camera=attach(stage,'Flight of four',bpy.data.cameras.new('Gallery'),(0,-32,0))
camera.rotation_euler=(pi/2,0,0)
camera.data.type='ORTHO'
camera.data.ortho_scale=21.72
scene.camera=camera
for o in stage.objects: o.hide_set(True)
bpy.ops.object.select_all(action='DESELECT')
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            sp=area.spaces.active
            sp.shading.type='MATERIAL'
            sp.shading.use_scene_lights=True
            sp.shading.use_scene_world=True
            sp.shading.light='STUDIO'
            sp.shading.color_type='VERTEX'
            sp.shading.show_cavity=False
            sp.shading.cavity_type='WORLD'
            sp.shading.show_specular_highlight=False
            sp.overlay.show_overlays=False
            sp.region_3d.view_rotation=camera.rotation_euler.to_quaternion()
            sp.region_3d.view_location=(0,0,0)
            sp.region_3d.view_distance=20.4
            sp.region_3d.view_perspective='ORTHO'
if not preview or "--test" in sys.argv:
    bpy.context.preferences.filepaths.save_version=0
    bpy.context.preferences.filepaths.file_preview_type="NONE"
    note=bpy.data.texts.new("Read me | Drakes V2")
    instructions="""EMBERKEEP    /    DRAGONS V2

Each collection holds one original creature with nine articulation meshes.
Select the top-level empty to move a whole dragon. Front is Blender -Y.
The Crown yaw is a presentation pose. Set its local Z rotation to zero
to aim the muzzle forward. Rotate Teeth around its local X for a bite.
The other children follow the part they attach to. Scale Eyes along
local Z for a blink. The Breath empty marks the tip of the muzzle.

Each closed mesh carries its own Finish colors and baked crevice shading.
One opaque material multiplies these colors by the packed 1K atlas.
Use Material Preview or F12 for the full textured finish. Solid mode
shows vertex colors only. The Studio collection is hidden only in the viewport.
The models have no external texture dependencies or animation tracks.

Mobile glTFs are in DrakesV2-Mobile next to this file. Use the four
collection names to locate the corresponding models. Generator sources
are in DragonV2. Save manual edits separately before rebuilding.
"""
    if LIGHT:
        instructions=instructions.replace("packed 1K","packed 512 × 512").replace("in DrakesV2-Mobile ","in DrakesV2-Mobile/Light ")
    note.write(instructions)
    (renders/'geometry.json').write_text(json.dumps(info,indent=2)+'\n')
    bpy.ops.wm.save_as_mainfile(filepath=str(output/blend_name),compress=True)
    if preview:
        for n,c,r in groups:
            head=bpy.data.objects[n+" V2 - Crown"]
            head.rotation_euler.z=0
            bpy.data.objects[n+" V2 - Teeth"].rotation_euler.x=radians(24)
            for s in ("Left","Right"):
                bpy.data.objects[n+" V2 - Wing "+s].rotation_euler.z=radians(24 if s=="Right" else -24)
        scene.render.resolution_percentage=100
    scene.render.filepath=str(renders/'Lineup.png')
    bpy.ops.render.render(write_still=True)
if "--test" in sys.argv or (LIGHT and not preview): sys.exit(0)
camera.data.ortho_scale=10.46
for name,col,root in groups:
    for _,other,_root in groups: other.hide_render=other!=col
    camera.location=(root.location.x,-28,root.location.z)
    scene.render.filepath=str(renders/(name+'.png'))
    bpy.ops.render.render(write_still=True)
