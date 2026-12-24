"""Emberkeep • reliefs for Pip's wheels and kite shield.
Blender -b --factory-startup --python-exit-code 1 -P Trim.py
Set EMBER_TRIM_REFERENCE to the base Pip binary folder to check clearances.
Uses local Unity coordinates, with the carved face pointing toward -Z.
"""
import bpy, mathutils, os, struct
import numpy as np
from math import pi,cos,sin,hypot
from pathlib import Path
from mathutils.bvhtree import BVHTree

out=Path('baked')
out.mkdir(exist_ok=True)
reference=os.environ.get('EMBER_TRIM_REFERENCE')
palettes=[
 # shadow, enamel, fluting, trim, highlight, inset
 ('140d38','292254','59459d','a7a6ff','efeaff','ffca45'),
 ('082924','0e493b','22805c','ffb83b','fff29a','ffa0a6'),
 ('102754','174e99','307fd7','79deff','edfffe','72fff9'),
 ('260d50','4a1d7a','803ec2','ffad24','fff786','ffee32'),
 ('300c2a','5c102e','ac2441','fa7325','ffde66','ffb325'),
 ('1c114e','382675','7350ba','f092d5','ffe2ff','77ffec'),
 ('300b37','5e174f','95358b','ffae1d','fff69a','ff3259')]

def color(c,s=1,a=255):
 return tuple(np.clip(np.array(list(bytes.fromhex(c)),float)*s,0,255).astype('B'))+(a,)

def xy(r,a): return np.array((r*cos(a),r*sin(a)))
def rot(a): return np.array(((cos(a),sin(a)),(-sin(a),cos(a))))
def unit(a): return a/np.linalg.norm(a,axis=-1,keepdims=True)

def vertex(p,z,c):
 x,y=np.array(p)*R
 pos.append([x,y,-front+bend*(x*x+y*y)-z*R])
 col.append(c)
 return len(pos)-1

def join(a,b,flip=False,wrap=True):
 for j in range(len(a) if wrap else len(a)-1):
  k=(j+1)%len(a)
  for tri in ((a[j],b[j],b[k]),(a[j],b[k],a[k])):
   if len(set(tri))==3: faces.append(tri[::-1] if flip else tri)
def base():
 # Raise the cap over the original radiating ward and wheel axle. Follow
 # the convex shield edging precisely so the original gold studs still show.
 if ward:
  ring=np.array([(-.59,.39),(-.38,.455),(0,.58),(.38,.455),(.59,.39),(.565,.06),(.476,-.22),(.338,-.442),(0,-.71),(-.338,-.442),(-.476,-.22),(-.565,.06)])
  for _ in range(2): ring=np.stack([ring*.84+np.roll(ring,1,axis=0)*.16,ring*.84+np.roll(ring,-1,axis=0)*.16],1).reshape(-1,2)
  ring*=.857/R
 else: ring=np.array([xy(.247/R,-j*pi/18) for j in range(36)])
 n=len(ring)
 last=[vertex((0,0),0,color(mid))]*n
 for i,(scale,lift,c1,c2) in enumerate([
   (.43,0,mid,mid),(.805,0,ink,mid),(.836,.022,ink,ink),
   (.861,.045,light,trim),(.89,.018,trim,trim),(.946,.012,flute,mid),
   (.966,.041,trim,light),(1.,0.,trim,trim),(1.,-.04,ink,ink)]):
  row=[]
  for j,p in enumerate(ring*scale):
   c=color(c2 if (j%3==1 if i==5 else (j+i//2)%4>=2) else c1,1 if i!=1 or j%2 else .68)
   idx=vertex(p,lift,c)
   if i==8:
    x,y,_=pos[idx]
    # Stop at the bronze border without touching the baked vertices.
    pos[idx][2]=.32*x*x+.09*y*y-.044 if ward else -.134
   row.append(idx)
  join(last,row)
  last=row

def cut(points,triangles,pigment,z0=.023,z1=.093,glow=False):
 # Facets are split at the ridge to keep the gem highlights sharp.
 ids={}
 for a,b,c in triangles:
  e,f,g=(np.asarray(points[i][:2]) for i in (a,b,c))
  l,r=f-e,g-e
  det=l[0]*r[1]-l[1]*r[0]
  if abs(det)<1.e-7: continue
  if det>0:b,c=c,b
  hue=tuple(pigment) if not isinstance(pigment,str) else (pigment,)*3
  handles=[]
  for i in (a,b,c):
   x,y,w=points[i]
   if i not in ids:
    h=hue[2] if w>.85 else hue[1] if w>.35 else hue[0]
    ids[i]=vertex((x,y),z0+(z1-z0)*w,color(h,.90+.1*y if w<.35 else 1,240 if glow else 255))
   handles.append(ids[i])
  faces.append(tuple(handles))

def shape(outline,center,pigment,z=.02,h=.106,glow=False):
 # Fan-cut stones. Raising a central ridge gives the impression of a cut gem.
 n=len(outline)
 pts=[(*p,0) for p in outline]+[(*center,1)]
 cut(pts,[(i,(i+1)%n,n) for i in range(n)],pigment,z,h,glow)
 side(outline,z,pigment)

def side(outline,z,c):
 if len(outline)<3: return
 area=sum(x*v-y*u for (x,y),(u,v) in zip(outline,[*outline[1:],outline[0]]))
 edge=c if isinstance(c,str) else c[0]
 if area>0: outline=outline[::-1]
 top=[vertex(p,z,color(edge,.7)) for p in outline]
 base=[vertex(p,-.028,color(ink,.72)) for p in outline]
 join(top,base)
def strip(left,right,pigment,z=.024,h=.108,glow=False):
 pts=[];tris=[]
 for j,(a,b) in enumerate(zip(left,right)):
  pts.extend([(*a,0),(*((np.array(a)+b)*.5),1),(*b,0)])
  if j:
   k=(j-1)*3
   for i in (k,k+1):tris.extend([(i,i+1,i+3),(i+1,i+4,i+3)])
 cut(pts,tris,pigment,z,h,glow)
 side([*left,*right[::-1]],z,pigment)

def jewel(x,y,w,h,tint,base=.03,hi=.112,glow=False,n=4,a=0):
 pts=[np.array([x,y])+(xy(1,2*pi*i/n)*(w,h))@rot(a) for i in range(n)]
 shape(pts,(x,y),tint,base,hi,glow)
def motif():
 gold=('f8a329','ffcd37','fff8ac')
 if kind==1:
  # A pair of indigo bat wings cradling a crescent and morning star.
  for s in (-1,1):
   pts=np.array([(.25,.17),(.56,.48),(.96,.52),(.82,.26),(.93,.07),(.72,.037),(.66,-.16),(.48,-.14),(.34,-.32)])
   shape(pts*[s,1],(.58*s,.13),('6159bd',trim,'e9eaff'),.016,.083)
  outer=[xy(.741,t)+(.035,0) for t in np.linspace(1.385,4.902,15)]
  inner=[xy(.577,t)+(.304,0.) for t in np.linspace(1.812,4.47,15)]
  inner[0]=outer[0]+(.012,-.007)
  inner[-1]=outer[-1]+(.012,.007)
  strip(outer,inner,gold,.102,.202)
  jewel(.27,.01,.252,.383,('fed335','ffff82','fffbea'),.125,.218,True)
 elif kind==2:
  # Five variegated leaves and a five-petalled wild rose.
  for i in range(5):
   a=pi*.4*i+pi*.5
   leaf=np.array([(.18,-.035),(.52,-.20),(.79,-.167),(.977,-.015),(.7,.196),(.412,.20)])@rot(a+.6)
   shape(leaf,xy(.556,a+.6),('3eb94f','bbde59','f7ff93'),.024,.103)
   petal=np.array([(.095,-.062),(.384,-.236),(.608,-.245),(.757,-.116),(.723,.0),(.757,.116),(.608,.245),(.384,.236),(.095,.062)])@rot(a)
   shape(petal,xy(.453,a),('fe5280','ffb79d','ffebe5'),.105,.202)
  jewel(0,0,.283,.283,gold,.212,.248,n=10)
  jewel(0,0,.162,.162,('ffaa06','ffff51','fffee3'),.253,.308,True,n=6)
 elif kind==3:
  ice=('78e5ff','dcffff','ffffff')
  for i in range(6):
   a=i*pi/3+pi*.5
   shape(np.array([(.083,0),(.476,-.107),(.979,0),(.476,.107)])@rot(a),xy(.536,a),ice)
   for s in (-1,1):
    pts=np.array([(.379,.039),(.666,.298),(.653,.133),(.505,.011)])*[1,s]@rot(a)
    shape(pts,(np.array((.543,.108*s))@rot(a)),ice,.031,.102)
  jewel(0,0,.33,.33,('2487e4','acd7ff','d7faff'),.109,.14,n=6)
  jewel(0,0,.221,.221,('46edff','afffff','ffffff'),.142,.251,True,n=6)
 elif kind==4:
  for s in (1,-1):
   for j in range(3):
    x=.958-.12*j; y=.466-.254*j
    feather=np.array([(.107,y-.32),(.477,y-.263),(x-.071,y-.15),(x,y),(.432,y-.047),(.155,y-.128)])*[s,1]
    shape(feather,(.494*s,y-.147),('a383ff','c2bfff','f6f5fc'),.021,.099)
  strip([(.076,.86),(-.215,.444),(-.505,-.065)],[(.562,.86),(.307,.485),(-.081,-.062)],gold,.109,.205)
  strip([(-.344,.191),(-.116,.028),(-.202,-.422),(-.328,-.911)],[(.535,.191),(.409,.029),(-.016,-.422),(-.314,-.909)],gold,.114,.218)
  jewel(.064,.027,.106,.177,('fff441','fff794','ffffff'),.224,.261,True,a=-.34)
 elif kind==5:
  fire=('ff3316','ff8c16','ffca21')
  for s in (-1,1):
   outer=np.array([(.635,.445),(.637,.225),(.711,.014),(.711,-.196),(.609,-.45),(.323,-.681),(.013,-.831)])
   inner=np.array([(.625,.448),(.489,.251),(.328,.139),(.168,-.07),(.082,-.328),(.048,-.573),(.008,-.811)])
   strip(outer*[s,1],inner*[s,1],fire,.024,.113)
  strip([(-.199,.925),(-.12,.687),(-.167,.435),(-.41,.105),(-.47,-.171),(-.312,-.543),(-.012,-.815)],
        [(-.179,.924),(.124,.706),(.323,.443),(.392,.15),(.481,-.18),(.343,-.545),(.012,-.814)],fire,.078,.149)
  strip([(-.049,.428),(.004,.196),(-.186,-.048),(-.296,-.31),(-.231,-.552),(-.012,-.783)],
        [(-.032,.425),(.176,.193),(.282,-.061),(.293,-.279),(.243,-.541),(.011,-.782)],('ff9908','fff961','fffee3'),.155,.202)
  jewel(0,-.37,.118,.241,('ffe982','fffacb','fffde8'),.215,.244,True)
 elif kind==6:
  for i in range(4):
   a=(2*i+1)*pi/4
   x,y=xy(.658,a)
   jewel(x,y,.312,.138,('d883ff','ffcde7','ffebf1'),.018,.081,a=a)
  star=[xy(.974 if j%2==0 else .33,j*pi/4) for j in range(8)]
  shape(star,(0,0),('ef6cb1','ffc7f2','ffefff'),.093,.165)
  shape(np.array(star)*.704,(0,0),('3dd7ee','ffffff','efffee'),.172,.238)
  jewel(0,0,.175,.24,('cafffa','ffffff','ffffff'),.253,.284,True)
 elif kind==7:
  for s in (-1,1):
   shape(np.array([(.069,-.339),(.568,-.319),(.848,.488),(.363,.178)])*[s,1],(.47*s,-.068),gold,.02,.116)
   jewel(.827*s,.508,.095,.102,gold,.104,.157,n=8)
   jewel(.405*s,-.114,.082,.115,('ee3961','ff7782','ffffbc'),.137,.191)
  jewel(0,.196,.395,.655,gold,.119,.195)
  jewel(0,.838,.137,.137,gold,.179,.208,n=8)
  jewel(0,.096,.196,.315,('c5014a','ff1c4c','ff98ab'),.212,.279,True)
  strip([(-.59,-.295),(0,-.333),(.59,-.295)],[(-.526,-.55),(0,-.595),(.526,-.55)],gold,.132,.202)
  jewel(0,-.49,.131,.117,('c90145','ff6b75','ffccc1'),.209,.236)
def finish():
 v=np.array(pos,dtype='<f4')
 idx=np.array(faces,dtype='<i4')
 f=np.cross(v[idx[:,1]]-v[idx[:,0]],v[idx[:,2]]-v[idx[:,0]])
 assert (np.linalg.norm(f,axis=1)>1e-9).all(),(kind,ward,np.where(np.linalg.norm(f,axis=1)<1e-9)[0])
 n=np.zeros_like(v)
 for j in range(3):np.add.at(n,idx[:,j],f)
 assert (np.linalg.norm(n,axis=1)>0).all()
 n=unit(n)
 c=np.array(col,'B')
 # Split tight corners where averaging could reverse a tiny bevel.
 hard=np.nonzero((f*n[idx].sum(1)).sum(1)<=0)[0]
 if len(hard):
  old=idx[hard].flatten()
  idx[hard]=np.arange(len(v),len(v)+len(old)).reshape(-1,3)
  v=np.vstack((v,v[old]))
  c=np.vstack((c,c[old]))
  n=np.vstack((n,np.repeat(unit(f[hard]),3,axis=0)))
 assert ((f*n[idx].sum(1)).sum(1)>0).all()
 name=f"{kind}_{'Ward' if ward else 'Wheel'}"
 mesh=bpy.data.meshes.new(name)
 mesh.from_pydata(v.tolist(),[],idx.tolist())
 mesh.update()
 assert not mesh.validate()
 m=bpy.data.objects.new(name,mesh)
 bpy.context.collection.objects.link(m)
 pigment=mesh.color_attributes.new(name='Enamel',type='BYTE_COLOR',domain='POINT')
 for tint,rgb in zip(pigment.data,c):tint.color_srgb=tuple(rgb[:3]/255)+(1.,)
 m.location=(kind*1.45-5.8,.37 if ward else -.64,0)
 if not ward:m.scale=(1.55,)*3
 if reference:
  data=(Path(reference)/("Pip_"+("Ward" if ward else "Wheel Left")+".bin")).read_bytes()
  n0,k=struct.unpack_from('<ii',data)
  vp=np.frombuffer(data,'<f4',n0*6,8).reshape(-1,6)[:,:3]
  ip=np.frombuffer(data,'<i4',k,8+28*n0).reshape(-1,3)
  tree=BVHTree.FromPolygons(vp.tolist(),ip.tolist(),all_triangles=True)
  cap=BVHTree.FromPolygons(v.tolist(),idx.tolist(),all_triangles=True)
  overlap=tree.overlap(cap)
  assert not overlap,(name,'intersecting pairs',len(overlap),overlap[:5])
  if not ward: assert np.linalg.norm(v[:,:2],axis=1).max()<np.linalg.norm(vp[:,:2],axis=1).max()
 with (out/(name+'.bin')).open('wb') as b:
  b.write(struct.pack('<ii',len(v),idx.size))
  b.write(np.column_stack((v,n)).astype('<f4').tobytes())
  b.write(c.tobytes())
  b.write(idx.tobytes())
 print(name,len(v),'vertices',len(idx),'triangles')
 assert len(idx)<1500

for kind,(ink,mid,flute,trim,light,gem) in enumerate(palettes,1):
 for ward in (False,True):
  pos=[];col=[];faces=[]
  R,front,bend=(.389,.232,.52) if ward else (.187,.283,1.66)
  base()
  motif()
  finish()
