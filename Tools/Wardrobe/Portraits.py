"""Regenerate wardrobe portraits from Unity meshes and palette.
Use blender -b --factory-startup -P Portraits.py -- /path/to/DragonSlayer2D
For Pip V2, export the rider and gear first, then add -- v2 from the repo root.
V1 writes here. V2 writes into Temp/OutfitsV2.
"""
import bpy, numpy as np, mathutils as mu, re,sys
from math import radians, cos,sin
from pathlib import Path
from mathutils import Matrix,Vector,Quaternion
here=Path(__file__).resolve().parent
v2='--' in sys.argv and sys.argv[-1]=='v2'
root=((Path(sys.argv[-1]) if '--' in sys.argv and not v2 else Path.cwd())/'Assets/Emberkeep').resolve()
target_dir=Path.cwd()/'Temp/OutfitsV2' if v2 else here
bpy.ops.wm.read_factory_settings(use_empty=True)
def read(path):
 s=path.read_text()
 data=bytes.fromhex(re.search('_typelessdata: (.+)',s)[1])
 stride=len(data)//int(re.search('m_VertexCount: (.*)',s)[1])
 v=np.ndarray((len(data)//stride,6),'f',data,strides=(stride,4))
 c=np.ndarray((len(v),4),'B',data,offset=24,strides=(stride,1))
 idx=np.frombuffer(bytes.fromhex(re.search('m_IndexBuffer: ([0-9a-f]+)',s)[1]),'<u2').reshape(-1,3)
 return v,c,idx
material=bpy.data.materials.new('Burnished pigments')
material.use_nodes=True
t=material.node_tree;paint=t.nodes.new('ShaderNodeVertexColor');paint.layer_name='Finish'
paint.location=(-320,70)
t.links.new(paint.outputs[0],t.nodes['Principled BSDF'].inputs['Base Color'])
t.nodes['Principled BSDF'].inputs['Roughness'].default_value=.52


palettes=re.findall(r'\("[^"]+",0x(\w+),0x(\w+),0x(\w+),0x(\w+)\)',(root/'Runtime/ProgressBook.cs').read_text().split('[] Skins=')[1].split('};')[0])
assert len(palettes)==8
def recolor(skin,c):
 fur,ribbon,barrel,trim=np.array([list(bytes.fromhex(code)) for code in palettes[skin]])
 c=c.astype(float)
 r,g,b,alpha=c.T.copy()
 cloth=(g>r+50)&(b>r+50)
 warm=(r>g+22)&(g>b+12)&(r>78)&~cloth
 orange=(g<r*.65)&warm
 blue=(b>r+24)&(b>85)&~cloth&~warm
 c[cloth,:3]=ribbon*np.maximum(g,b)[cloth,None]/204
 c[warm,:3]=trim*r[warm,None]/246
 c[orange,:3]=fur*r[orange,None]/242
 c[blue,:3]=barrel*b[blue,None]/123
 return c.clip(0,255)
def rider(path,skin):
 # Pip V2 uses Blender's pose regions to isolate the head and remove the flight cap.
 with path.open('rb') as f:
  count,index=np.fromfile(f,'i',2)
  data=np.fromfile(f,'f',14*count).reshape(-1,14)
  c=np.fromfile(f,'B',count*4).reshape(-1,4).astype(float)
  i=np.fromfile(f,'i',index).reshape(-1,3)
 mask=data[:,12]
 use=(data[:,6]>0)&(data[:,6]<=13)&(data[:,6]!=12)
 if skin:
  use&=mask>=0
  fur=np.array(list(bytes.fromhex(palettes[skin][0])))
  blend=np.where(mask>=1,np.clip(2-mask,0,1),0)[:,None]
  c[:,:3]+=blend*(fur*c[:,0:1]/242-c[:,:3])
 i=i[use[i].all(axis=1)]
 return data[:,:6],c.clip(0,255),i

scene=bpy.context.scene
camdata=bpy.data.cameras.new('Camera')
cam=bpy.data.objects.new('Look',camdata)
scene.collection.objects.link(cam)
scene.camera=cam

yaw=radians(16 if v2 else 26)
dir=Vector((sin(yaw),cos(yaw),.082)).normalized()
cam.data.type='ORTHO'
rot=(-dir).to_track_quat('-Z','Y')@Quaternion((0,0,1),radians(-4))
cam.rotation_euler=rot.to_euler()
target=Vector((0,0,.72))
scene.render.engine='CYCLES'
scene.cycles.samples=24
scene.cycles.use_denoising=True
scene.cycles.max_bounces=1
scene.cycles.device='CPU'
scene.render.film_transparent=True
scene.render.image_settings.file_format='PNG'
scene.render.image_settings.color_mode='RGBA'
scene.render.resolution_x=scene.render.resolution_y=256
scene.render.resolution_percentage=100
scene.view_settings.view_transform='Standard'
scene.world=bpy.data.worlds.new('Dawn');scene.world.color=(.21,.29,.49)
def area(x,y,z,pow,color):
 data=bpy.data.lights.new('Preview',type='AREA');data.energy=pow;data.color=color;data.shape='DISK';data.size=3.9
 obj=bpy.data.objects.new('Preview',data);scene.collection.objects.link(obj)
 obj.location=(x,y,z);obj.rotation_euler=(target-obj.location).to_track_quat('-Z','Y').to_euler()

area(-2.71,5,4.9,530,(1,.93,.88))
area(5,1.7,3,274,(.73,.88,1))
area(.1,-4.5,5,712,(1,.71,.44))
area(1,3,-.38,27,(1,.87,.93))
for skin in range(8):
 points=[]
 col=bpy.data.collections.new('Skin '+str(skin));scene.collection.children.link(col)
 sources=[root/'Meshes/Pip/Pip.asset',root/'Resources/Emberkeep/Outfits'/f'{skin}_Pip.regalia']
 if v2: sources=[Path.cwd()/'Temp/PipV2/Pip.bin',target_dir/f'{skin}_Hat.regalia']
 for source in sources:
  if source.suffix=='.regalia':
   with open(source,'rb') as f:
    count,index=np.fromfile(f,'i',2);v=np.fromfile(f,'f',6*count).reshape(-1,6)
    c=np.fromfile(f,'B',count*4).reshape(-1,4);i=np.fromfile(f,'i',index).reshape(-1,3)
  elif v2:
   v,c,i=rider(source,skin)
  else:
   v,c,i=read(source)

   # Filter whole connected components above the shoulders.
   runs=np.maximum.accumulate(i.max(axis=1))
   starts=np.r_[0,np.where(i[1:].min(axis=1)>runs[:-1])[0]+1]
   y=np.maximum.reduceat(v[i,1].max(1),starts)
   i=i[np.repeat(y>.31,np.diff(np.r_[starts,len(i)]))]
   if skin:c=recolor(skin,c)
  p=v[:,[0,2,1]];n=v[:,[3,5,4]]
  # Orient faces to the authored split normals before building the Blender edit mesh.
  a,b,d=p[i].transpose(1,0,2)
  flip=(np.cross(b-a,d-a)*n[i].mean(axis=1)).sum(1)<0
  i=i.copy();i[flip]=i[flip,::-1]
  name=str(skin)+' - '+source.stem
  m=bpy.data.meshes.new(name);m.from_pydata(p.tolist(),[],i.tolist());m.update()
  m.polygons.foreach_set('use_smooth',np.ones(len(i),bool))
  m.normals_split_custom_set_from_vertices(n.tolist())
  attr=m.color_attributes.new(name='Finish',type='BYTE_COLOR',domain='POINT')
  cols=(c.astype('f')/255);cols[:,3]=1
  attr.data.foreach_set('color_srgb',cols.ravel());m.materials.append(material)
  o=bpy.data.objects.new(name,m);col.objects.link(o)

  points.append(p[np.unique(i)])
 # Orthographic bounds include the tips of the antlers, wings and crown.
 frame=np.vstack(points)@np.array(rot.to_matrix())
 lo=frame.min(axis=0);hi=frame.max(axis=0)
 cam.location=rot@Vector((lo+hi)*.5)+dir*9
 cam.data.ortho_scale=1.058*max((hi-lo)[:2])
 scene.render.filepath=str(target_dir/(str(skin)+('_Portrait.png' if v2 else '.png')))
 bpy.ops.render.render(write_still=True)
 col.hide_render=True
