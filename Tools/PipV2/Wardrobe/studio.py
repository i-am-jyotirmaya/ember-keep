"""Assemble a scene per skin from the rig and six baked meshes.
Use -- export to stage edited fittings. No game files are written directly.
"""
from pathlib import Path
import sys
import re
import struct

import bpy
from mathutils import Euler,Vector
from math import radians
import numpy as np

root=Path(__file__).resolve().parents[3]
sys.dont_write_bytecode=True
sys.path.insert(0,str(root/'Tools/Wardrobe'))
from Rebuild import validate

out=root/'Temp/OutfitsV2'
rig=root/'Temp/PipV2'
gear=root/'Assets/Emberkeep/Resources/Emberkeep/Outfits/V2'
source=(root/'Assets/Emberkeep/Runtime/ProgressBook.cs').read_text()
palettes=re.findall(r'\("([^"]+)",0x(\w+),0x(\w+),0x(\w+),0x(\w+)\)',
                    source.split('[] Skins=')[1].split('};')[0])
assert len(palettes)==8

def read(path,width=6):
    with path.open('rb') as src:
        nv,nf=np.fromfile(src,'<i4',2)
        p=np.fromfile(src,'<f4',width*nv).reshape(nv,width)
        c=np.fromfile(src,'u1',4*nv).reshape(-1,4)
        f=np.fromfile(src,'<i4',nf).reshape(-1,3)
    return p,c,f

def character(name,id):
    # A posed mannequin, separate from the production fur and shape keys.
    data,c,f=read(rig/(name+'.bin'),14)
    if name=='Pip':
        data[:,:3]+=.38*data[:,7:10]
    if id:
        mask=data[:,12]
        f=f[(mask[f]>=0).all(1)]
        fur,ribbon,barrel,trim=np.array([list(bytes.fromhex(h)) for h in palettes[id][1:]],float)
        rgb=c[:,:3].astype(float)
        red=rgb[:,0:1]
        weight=np.where(mask>=1,np.clip(2-mask,0,1),0)[:,None]
        dyed=rgb+weight*(red*fur/242-rgb)
        for key,pigment in [(3,trim*red/246),(4,ribbon*rgb[:,1:].max(1,keepdims=True)/204),
                            (5,.26*rgb+.74*barrel*red/141),(6,.17*rgb+.83*(.78*barrel+.22*ribbon)*red/128)]:
            dyed[mask==key]=pigment[mask==key]
        c[:,:3]=dyed.clip(0,255).round()
    used,indices=np.unique(f.ravel(),return_inverse=True)
    return data[used,:6],c[used],indices.reshape(-1,3)

def geometry(name,data,editable):
    p,c,f=data
    m=bpy.data.meshes.new(name)
    m.from_pydata(p[:,[0,2,1]].tolist(),[],f[:,::-1].tolist())
    m.update()
    normals=p[:,[3,5,4]]
    m.polygons.foreach_set('use_smooth',np.ones(len(f),bool))
    m.normals_split_custom_set_from_vertices(normals.tolist())
    m.color_attributes.new('Paint','BYTE_COLOR','POINT').data.foreach_set('color_srgb',(c.astype('f')/255).ravel())
    if editable:
        m.attributes.new('Direction','FLOAT_VECTOR','POINT').data.foreach_set('vector',normals.flatten())
    m.materials.append(enamel)
    return m

def assemble(id,title):
    sc=bpy.data.scenes.new(str(id+1)+'  '+title)
    sc.world=world
    fixed=bpy.data.collections.new(title+' • fit reference')
    fixed.hide_select=True
    sc.collection.children.link(fixed)
    main=bpy.data.collections.new(title+' • costume and carriage')
    sc.collection.children.link(main)

    def place(name,mesh,location=(0,0,0),angles=(0,0,0),edit=False):
        obj=bpy.data.objects.new(name,mesh)
        (main if edit else fixed).objects.link(obj)
        obj.location=location
        obj.rotation_euler=Euler(tuple(map(radians,angles)),'XYZ')
        return obj

    def piece(label,*args):
        name=str(id)+'_'+label
        data=geometry(name,read(gear/(name+'.regalia')),True)
        obj=place(title+' • '+label,data,*args,edit=True)
        obj['fitting']=name
        return obj

    pose=([-.38,-.036,.707],[8,0,-129])
    pip=place(title+' • rider',geometry(title,character('Pip',id),False),*pose)
    place(title+' • tail',geometry('Brush',character('Brush',id),False),[-.487,-.088,.638],[-2,-2,0])
    for point,grip in [([-.044,-.326,.409],[.19,.468,.178]),([-.113,.321,.412],[-.404,.047,.166])]:
        aim=pip.location+pip.rotation_euler.to_matrix()@Vector(grip)-Vector(point)
        lever=place('Handle',tiller,point)
        lever.rotation_euler=Vector((0,0,1)).rotation_difference(aim).to_euler()
        lever.scale.z=aim.length/.5

    piece('Hat',*pose)
    piece('Suit',*pose)
    piece('Silk',[-.548,-.225,1.01])
    piece('Carriage')
    piece('Mortar',[.222,0,.75],[60,0,-36])
    wheel=piece('Wheel',[-.47,-.348,.285])
    for x,y in [(.47,-.348),(-.47,.348),(.47,.348)]:
        place('Linked wheel',wheel.data,[x,y,.285]).scale.y=-1 if y>0 else 1
    return sc

def stage(obj):
    name=obj['fitting']
    m=obj.data
    n=len(m.vertices)
    def field(data,key):
        v=np.empty(n*3,'f')
        data.foreach_get(key,v)
        return v.reshape(-1,3)[:,[0,2,1]]
    p=field(m.vertices,'co')
    # Keep the original smooth normals on undisturbed detail. Remove the
    # Direction attribute in Blender to recalculate after major reshaping.
    normals=field(m.attributes['Direction'].data,'vector') if 'Direction' in m.attributes else field(m.vertices,'normal')
    colors=np.empty(n*4,'f')
    m.color_attributes['Paint'].data.foreach_get('color_srgb',colors)
    f=np.empty(len(m.loop_triangles)*3,'<i4')
    m.loop_triangles.foreach_get('vertices',f)
    f=f.reshape(-1,3)[:,::-1]
    a,b,d=p[f].transpose(1,0,2)
    flip=(np.cross(b-a,d-a)*normals[f].mean(1)).sum(1)<0
    f[flip]=f[flip,::-1]
    data=struct.pack('<ii',n,f.size)+np.c_[p,normals].astype('<f4').tobytes()
    data+=(colors*255).round().clip(0,255).astype('u1').tobytes()+f.tobytes()
    validate(name,data)
    dest=out/(name+'.regalia')
    if not dest.exists() or dest.read_bytes()!=data:
        dest.write_bytes(data)
        print('Staged',name)

if '--' in sys.argv and sys.argv[-1]=='export':
    out.mkdir(parents=True,exist_ok=True)
    objects=[o for o in bpy.data.objects if o.get('fitting')]
    assert len({o['fitting'] for o in objects})==len(objects)==48
    for obj in objects:
        stage(obj)
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    empty=bpy.context.scene
    world=bpy.data.worlds.new('Studio')
    world.color=(.14,.18,.24)
    enamel=bpy.data.materials.new('Paint and enamel')
    enamel.use_nodes=True
    graph=enamel.node_tree
    paint=graph.nodes.new('ShaderNodeVertexColor')
    paint.layer_name='Paint'
    paint.location=(-390,160)
    graph.links.new(paint.outputs['Color'],graph.nodes['Principled BSDF'].inputs['Base Color'])
    tiller=geometry('Handle',read(rig/'Tiller.bin',14),False)
    scenes=[assemble(i,row[0].title()) for i,row in enumerate(palettes)]
    bpy.context.window.scene=scenes[0]
    bpy.data.scenes.remove(empty)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type!='VIEW_3D': continue
            view=area.spaces.active
            view.overlay.show_overlays=False
            view.shading.color_type='VERTEX'
            view.shading.show_cavity=True
            view.shading.cavity_type='WORLD'
            view.region_3d.view_distance=3.86
            view.region_3d.view_location=(-.21,0,1.06)
            view.region_3d.view_rotation=Euler((radians(81),0,radians(12))).to_quaternion()
    bpy.data.texts.new('Read me').write(
        'Choose one of the eight scenes. The six costume and carriage objects are editable. '
        'Use Edit Mode to keep joint coordinates fixed. The rear wheel drives all four. '
        'The rider and controls are references from PipV2.blend. See Documentation/PipV2.md.')
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(root/'Temp/Wardrobe.blend'),compress=True)
