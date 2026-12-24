"""Accessories for the Emberkeep wardrobe. Coordinates are relative to
Pip's joint or Sun mortar. The four sets share small lapidary tools.
Run with NumPy available, then use Finish.py in Blender to bake."""
from math import sin,cos,pi
import numpy as np
from pathlib import Path
Path('raw').mkdir(exist_ok=True)
parts=[]
V=lambda q:np.asarray(q,float)
def unit(v):return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1.e-10)
def dye(name):
 if isinstance(name,str):
  return V(list(bytes.fromhex(name[0:6]))+[240 if name.endswith('*') else 255])
 return V(name)
def ramp(palette,x):
 c=V([dye(q) for q in palette])
 t=np.clip(x,0.,1.)*(len(c)-1)
 j=np.minimum(t.astype(int),len(c)-2)
 out=c[j]+(c[j+1]-c[j])*(t-j)[...,None]
 out[...,3]=np.where(out[...,3]>247,255,240)
 return out
def part(p,n,c,idx):
 p=V(p).reshape(-1,3);n=unit(V(n).reshape(-1,3));idx=np.asarray(idx,int).reshape(-1,3)
 c=np.broadcast_to(dye(c),(len(p),4)).copy()
 parts.append((p,n,c,idx))
def grid(r,s):
 k=np.arange(r*s).reshape(r,s)[:-1,:-1].flatten()[:,None]
 return k+np.array([0,1,s+1,0,s+1,s])
def save(name):
 off=0;t=[]
 for p,n,c,i in parts:
  t.append(i+off);off+=len(p)
 p,n,c=[np.vstack(m) for m in list(zip(*parts))[:3]]
 f=np.vstack([m.reshape(-1,3) for m in t])
 assert np.isfinite(p).all() and np.min(np.linalg.norm(n,axis=1))>.9999
 assert set(np.unique(c[:,3]))<={255,240}
 print(name,len(p),len(f))
 np.savez('raw/'+name+'.npz',p=p.astype('f'),n=n.astype('f'),c=c.clip(0,255).astype('B'),i=f.astype('i'))
 parts.clear()
class Frame:
 def __init__(self,origin=(0,0,0),right=(1,0,0),up=(0,1,0),face=(0,0,1)):
  self.o=V(origin);self.axes=V([right,up,face])
 def __call__(self,x,y=None,z=0):
  return self.o+(V(x) if y is None else np.stack(np.broadcast_arrays(x,y,z),axis=-1))@self.axes
 def child(self,x=0,y=0,z=0,r=0,k=1):
  return Frame(self(x,y,z),*([ [cos(r)*k,sin(r),0],[-sin(r)*k,cos(r),0],[0,0,1] ]@self.axes))
space=Frame()
# Each temple motif faces away from the face with forward along local +z.
def temple(s):return Frame((s*.375,.749,-.036),(0,0,1),(0,1,0),(s,0,0))
def gun(a,z=.485,r=.264):
 return Frame((cos(a)*r,sin(a)*r,z),(sin(a),-cos(a),0),(0,0,1),(cos(a),sin(a),0))
def ellipse(o,r,c,n=10,frame=space):
 a,b=np.mgrid[-pi/2:pi/2:complex(n//2+1),0:2*pi:complex(n+1)]
 v=np.stack([np.cos(a)*np.cos(b),np.sin(a),np.cos(a)*np.sin(b)],axis=-1)
 p=V(o)+(v*V(r))@frame.axes
 part(p,(v/V(r))@frame.axes,c,grid(*a.shape))
def ball(o,r,c,n=9):ellipse(o,[r]*3,c,n)
def smooth(arr,steps):
 arr=V(arr)
 t=np.linspace(0,len(arr)-1,(len(arr)-1)*steps+1)
 j=t.clip(0,len(arr)-2).astype(int);x=(t-j)[:,None]
 d=np.gradient(arr,axis=0)
 return arr[j]+x*(d[j]+x*((3-2*x)*(arr[j+1]-arr[j])+(x-2)*d[j]+(x-1)*d[j+1]))
def arc(p,r,c,n=8,steps=2,oval=1):
 # Parallel transport keeps the etched ribbons smooth through bends.
 p=V(p);v=smooth(np.c_[p,np.broadcast_to(r,(len(p),))],steps)
 t=unit(np.gradient(v[:,:3],axis=0))
 a=np.linspace(0,pi*2,n+1)
 u=np.eye(3)[np.argmin(abs(t[0]))];frames=[]
 for q in t:
  w=unit(np.cross(q,u));u=unit(np.cross(w,q))
  frames.append(np.outer(np.cos(a),u)*oval+np.outer(np.sin(a),w))
 P=v[:,None,:3]+np.maximum(.00035,v[:,None,3:])*V(frames)
 d=np.gradient(P,axis=1);d[:,0]=d[:,-1]=P[:,1]-P[:,-2]
 N=unit(np.cross(d,np.gradient(P,axis=0)))
 C=np.repeat(ramp(c,np.linspace(0,1,len(v))),n+1,axis=0) if isinstance(c,list) else c
 part(P,N,C,grid(len(P),n+1))
def ring(frame,r,t,c,depth=0,n=24,m=7,ellipse=1):
 a,b=np.mgrid[0:2*pi:complex(n+1),0:2*pi:complex(m+1)]
 N=np.stack([np.cos(a)*np.cos(b),np.sin(a)*np.cos(b),np.sin(b)],axis=2)
 P=frame(r*np.cos(a),r*ellipse*np.sin(a),depth)+t*(N@frame.axes)
 part(P,N@frame.axes,c,grid(*a.shape))
def tri(frame,q,c):
 p=frame(q)
 n=np.cross(p[1]-p[0],p[2]-p[0])
 if n@frame.axes[2]<0:n=-n
 part(p,np.tile(unit(n),(3,1)),c,[[0,1,2]])
def facet(frame,outline,depth,colors,edge=None,center=(0,0),base=0):
 # Gem cut with a raised table, alternating facet colours and dark girdle.
 p=V(outline);u,v=center
 for j,((x,y),(z,w)) in enumerate(zip(p,np.roll(p,-1,axis=0))):
  tri(frame,[[x,y,base],[z,w,base],[u,v,base+depth]],colors[j%len(colors)])
  if edge:
   tri(frame,[[x,y,base],[u,v,base-.023],[z,w,base]],edge)
def jewel(frame,r,palette,n=6,ratio=1,border=None):
 a=np.arange(n)*pi*2/n+pi/2
 q=r*np.stack([np.cos(a),np.sin(a)*ratio],axis=-1)
 if border:
  facet(frame,q*1.27,.13*r,[border,'fff4b5',border,'a95324'],border)
 facet(frame,q,.565*r,palette,edge=palette[0],center=(-.11*r,.18*r),base=.117*r)
def disk(frame,r,t,c,n=24):
 a=np.linspace(0,pi*2,n+1)
 positions=V([frame(np.cos(a)*r*k,np.sin(a)*r*k,z) for z,k in [(-t,.68),(-t*.41,.98),(.003,1),(.004,.001)]])
 normal=V([np.stack([np.cos(a)*k,np.sin(a)*k,a*0+z],axis=-1)@frame.axes for z,k in [(-1,.32),(.2,.9),(.83,.6),(1,0)]])
 part(positions,normal,c,grid(4,n+1))
def helmet_ring(y,r,depth,t,c):
 ring(Frame((0,y,depth),(1,0,0),(0,0,1),(0,1,0)),r,t,c,n=32,m=6)
def star(frame,r,c,points=5,ratio=1,inner=.42):
 a=np.arange(points*2)*pi/points+pi/2
 q=r*np.stack([np.cos(a),np.sin(a)*ratio],axis=-1)
 q[1::2]*=inner
 facet(frame,q,.022,[ink],edge=ink)
 facet(frame,q*.92,.022,[gold,cream,bronze,gold],base=.009)
 facet(frame,q*.74,.043,c,base=.021)
def halo_gem(frame,r,palette,core='191632'):
 disk(frame,r,.047,core)
 ring(frame,.925*r,.011,gold,depth=.004,n=16,m=5)
 jewel(frame.child(z=.006),.64*r,palette,n=6,border=gold)

ink='191632';bronze='9b4c22';gold='ffc544';cream='fff4be';white='f5fffe'
rose=['6a1041','fd4584','ffb1b7*','ff2f5f','ff9cc7*','bb155f']
sky=['09288c','42dcec','c2ffff*','16bffc','1186d3','40fbff*']
spark=['ffb830','fffcac*','fff9d6*','ffda34']
amethyst=['410b88','b77cff','faf2ff*','b14de7','6b43ba','ec9cff*']
mint=['0a6652','16d787','ccffc5*','45ffa4*','078467','32df81']

def moon(frame,r):
 # A lune with a bevelled outer edge and pointed golden horns.
 a,t=np.meshgrid(np.linspace(-pi*.694,pi*.694,19),[0,.106,.49,.883,1.])
 u=-np.cos(a)
 y=np.sin(a)
 inner=.567-.814*np.cos(a/.694*.5)
 x=r*((1-t)*u+t*inner)
 z=r*(.052+.21*np.sin(t*pi))*(1-(a/2.193)**4)
 p=frame(x,y*r,z)
 n=np.cross(np.gradient(p,axis=1),np.gradient(p,axis=0))
 if n[1,9]@frame.axes[2]<0:n*=-1
 colors=np.repeat([dye(q) for q in ['b57f3f',cream,'ffffb3*','fcca55',bronze]],19,axis=0)
 part(p,n,colors,grid(*a.shape))
 for q in [p[0],p[-1]]:arc(q,.006,gold,5,1)
 for y in [1,-1]:ball(p[0,-1 if y==1 else 0],.009,cream,6)
 star(frame.child(.455*r,.181*r,.011),r*.276,spark,4,1.28,.38)

def bat(frame,length,spread):
 # The outer ribs sweep back to three scallops.
 controls=[
 [[0,0],[.223,.341],[.517,.744],[.712,.912],[1,1]],
 [[0,0],[.171,.179],[.48,.497],[.63,.651],[.906,.556]],
 [[0,0],[.145,.107],[.31,.183],[.49,.338],[.714,.189]],
 [[0,0],[.103,.019],[.209,.061],[.325,.089],[.478,-.127]]]
 ribs=[]
 for c in controls:
  v=smooth(c,3)
  ribs.append(frame(v[:,0]*length,v[:,1]*spread,np.sin(v[:,0]*4)*.051))
 for j,(a,b) in enumerate(zip(ribs,ribs[1:])):
  u,v=np.meshgrid(np.linspace(0,1,8),np.linspace(0,1,len(a)))
  p=a[:,None,:]+u[:,:,None]*(b-a)[:,None,:]
  p+=((.044*np.sin(v*pi)*np.sin(pi*u))[:,:,None]*frame.axes[2])
  p-=((np.sin(pi*u)*v**3*.134)[:,:,None]*(length*frame.axes[0]+spread*.24*frame.axes[1]))
  p[0]=p[0]*.9+p[1]*.1
  n=np.cross(np.gradient(p,axis=1),np.gradient(p,axis=0))
  if n[4,3]@frame.axes[2]<0:n*=-1
  C=ramp(['1e163e','3e2982','654bc3','a37cf7','513daa','3c2172'],u*.82+.174*v)
  part(p,n,C.reshape(-1,4),grid(*u.shape))
  arc(p[-1],.008,'b5a1ff',6,1)
 for j,a in enumerate(ribs):
  arc(a,np.linspace(.038 if not j else .021,.001,len(a)),['191435','46368c','8979ce','fffdd8'],7,1)

def night_pip():
 # Silver rim on the navy guard helmet. A scalloped gusset clears the glass.
 a,t=np.meshgrid(np.linspace(0,2*pi,41),np.linspace(0,1,8))
 rim=.746+.184*np.maximum(np.sin(a),0)**2
 y=rim+(.988-rim)*np.sin(.5*pi*t)
 rr=.365*np.cos(.5*pi*t)*(.999-.47*np.maximum(np.sin(a),0)**2)+.002
 p=np.stack([rr*np.cos(a),y,-.042+rr*np.sin(a)],axis=-1)
 n=np.cross(np.gradient(p,axis=0),np.gradient(p,axis=1));n[:,-1]=n[:,0]
 part(p,n,ramp(['090d32','2d2c74','252254','4d449d'],t).reshape(-1,4),grid(*a.shape))
 arc(p[0],.018,'b0b9ff',7,1)
 arc(p[1],.008,gold,6,1)
 for s in (-1,1):
  h=temple(s)
  bat(h.child(-.063,.037,-.039),-.588,.514)
  arc(h([[-.142,.037,-.039],[-.175,-.074,-.01],[-.16,-.182,-.002],[-.075,-.235,-.01]]),[.103,.082,.067,.005],['998ac3','44459d','43358e',gold],9)
  f=h.child(-.028,.017,.066)
  disk(f,.149,.117,'111138')
  ring(f,.145,.014,'9c9ded',n=24)
  ring(f,.127,.007,gold,n=20)
  moon(f.child(z=.014,r=.34),.101)
  ball(h(.107,.028,.027),.019,'f7ffc4*')
  # Raised crest on the guard's rolled rear edge.
  arc([(s*.082,.778,-.35),(s*.095,.92,-.232),(s*.093,.965,-.087),(s*.05,.948,.103)],[.016,.021,.024,.011],['656dae','aaa5f2','cbe9ff','fff999'],8)
 save('1_Pip')
def barrel_ring(z,r,t,c):ring(Frame((0,0,z)),r,t,c,n=32,m=6)
def night_mortar():
 for z,r,t,c in [(.314,.267,.018,'aaaafc'),(.64,.24,.016,'b9baff'),(.751,.30,.02,'211450'),(.89,.336,.017,'474293')]:barrel_ring(z,r,t,c)
 for a in [0,pi/2,pi]:
  f=gun(a,.483,.289)
  disk(f,.15,.085,'11172d')
  ring(f,.147,.017,'adacef',n=20)
  moon(f.child(z=.012,r=.42),.114)
 for s in [-1,1]:
  f=Frame((.224*s,.136,.693),(s,0,0),(0,0,1),(0,1,0))
  bat(f,.276 if s<0 else .329,.306)
  ball(f(.053,.053,.029),.043,gold)
 for a in np.linspace(-pi*.75,pi*1.25,9)[:-1]:
  f=gun(a,.839,.328)
  star(f,.054,spark,4,1.23)
 save('1_Mortar')
night_pip();night_mortar()

def leaf(frame,x,y,length,w,ang=0,colors=None):
 f=frame.child(x,y,0,ang)
 v,u=np.meshgrid(np.linspace(-1,1,5),np.linspace(0,1,8))
 width=(.041+.959*np.sin(u*pi)**.71)*(1.25-.53*u)
 p=f(u*length,w*v*width,w*(.47*np.sin(u*pi)+.345*width*(1-np.abs(v))+.46*u**3))
 n=np.cross(np.gradient(p,axis=0),np.gradient(p,axis=1))
 c=ramp(colors or ['094935','17843a','82be2e','d8fd7c'],np.clip(.19+.64*u-.23*v+.19*(v==0),0,1))
 part(p,n,c.reshape(-1,4),grid(*u.shape))
def blossom(frame,r,shade=0):
 colors=[['7f0d33','f42451','ff5870','ffaf7c'],['51134b','ab1758','ee2668','ff9874']][shade]
 # Folded petals and faceted pollen.
 for i in range(5):
  a=i*2*pi/5
  leaf(frame,i*0.,0,r,.39*r,a,colors)
  f=frame.child(.0,.0,r*.113,a)
  leaf(f,0,0,r*.691,.307*r,pi*.2,colors)
 disk(frame.child(z=.017),r*.33,.021,'b83820',10)
 jewel(frame.child(z=.032),r*.288,spark,n=7)
def briar_pip():
 bark=['49251e','924328','ca6b26','f8a234','ffe166']
 helmet_ring(.826,.284,-.05,.036,'1a6643')
 for s in [-1,1]:
  f=temple(s)
  # Two rising forked timber antlers emerge from leafy temple guards.
  branches=[([(0,0,-.102),(-.081,.173,-.054),(-.277,.309,.016),(-.334,.495,.087),(-.275,.668,.176)],[.073,.059,.044,.027,.001]),
            ([(-.099,.181,-.046),(-.18,.285,-.025),(-.156,.437,.018),(-.054,.567,.044)],[.042,.036,.024,.001]),
            ([(-.285,.335,.029),(-.436,.404,.073),(-.53,.542,.136)],[.036,.026,.001]),
            ([(-.323,.47,.081),(-.392,.565,.098),(-.361,.637,.122)],[.023,.016,.001])]
  for path,r in branches:arc(f(path),r,bark,n=9,steps=4)
  for x,y,z,a in [(-.188,.29,-.002,.60),(-.423,.411,.066,2.64),(-.31,.527,.096,.538)]:
   leaf(f.child(z=z),x,y,.157,.05,a)
  for x,y,z,a in [(-.05,.052,.046,1.02),(-.061,-.019,.033,-2.76),(-.067,-.008,.03,2.36),(-.09,-.021,.033,-2.17),(0,-.017,.031,-1.21)]:
   leaf(f.child(z=z),x,y,.224,.083,a)
  disk(f.child(-.074,.036,.042),.117,.116,'173827',16)
  blossom(f.child(-.074,.036,.052,r=.24),.137)
  blossom(f.child(-.238,.132,.067,r=1.32),.081,1)
  # Pendant berries beneath the foliage.
  for j in [0,1]:
   arc(f([[-.018,.044,.045],[-.083+j*.049,-.092,.074],[-.128+j*.068,-.184+j*.041,.079]]),[.012,.009,.006],'dfa934',6,3)
   ball(f(-.128+j*.068,-.184+j*.041,.079),.034,'ff5064' if j else 'ffe075*',8)
 save('2_Pip')
def briar_mortar():
 # Vines braid around the barrel over the bore bands.
 z=np.linspace(.172,.925,49)
 r=np.interp(z,[.172,.221,.29,.369,.446,.577,.65,.712,.8,.825,.925],[.306,.29,.289,.289,.269,.257,.249,.307,.334,.339,.334])
 for j in range(2):
  a=z*7.71+pi*j
  for k in [0,1]:
   b=a+.116*k+.049*sin(k+1)*np.cos(z*29)
   path=np.stack([r*np.cos(b),r*np.sin(b),z],axis=1)
   arc(path,.027 if not k else .012,['224137','357428','75b731','337c42'] if not k else ['ad6026','ffce59','ffed8e'],n=7,steps=1)
  for i in range(5):
   b=a[i*9]
   f=gun(b,z[i*9],r[i*9]+.014)
   leaf(f,0,0,.189,.06,.24+.72*(i%2))
 for i in [0,1,2]:
  f=gun(i*pi/2,.497,.279)
  disk(f,.127,.065,'164737',16)
  for a in [.721,-.921,2.667,-2.47]:
   leaf(f.child(z=.011),0,0,.218,.062,a)
  blossom(f.child(z=.042,r=.39),.149,i%2)
 for i in range(6):
  f=gun(i*pi/3,.823,.332)
  jewel(f,.039,rose,border=gold)
 for s in [1,-1]:
  f=Frame((s*.238,.136,.67),(s,0,0),(0,0,1),(0,1,0))
  leaf(f,0,0,.342,.081,1.08)
  leaf(f,0,0,.282,.092,.659)
 save('2_Mortar')
briar_pip();briar_mortar()

def featherwing(frame,w,h):
 # Five overlapping feather barbs catch a rim light along their vanes.
 for j in range(5):
  t=j/4;dest=np.array([w*(1-.338*t),h*(1-.991*t)])
  u,v=np.meshgrid(np.linspace(0,1,13),np.linspace(-1,1,9))
  x=dest[0]*u+.116*w*np.sin(u*pi)
  y=dest[1]*u-.158*h*np.sin(u*pi)
  breadth=.012+.982*np.sin(pi*u)**.773*(1.114-.19*u)
  phase=np.arctan2(dest[1],dest[0])
  z=.054*np.sin(pi*u)+.016*j+.041*breadth*(1-abs(v))-.007*v
  x-=sin(phase)*.192*h*breadth*v
  y+=cos(phase)*.192*h*breadth*v
  p=frame(x,y,z)
  n=np.cross(np.gradient(p,axis=1),np.gradient(p,axis=0))
  c=ramp(['442873','7752b5','6c9bfb','c0f8ff','ecfaff','fff4e0'],np.clip(.243+.75*u+.071*v-.21*abs(v)**3+.055*np.cos(27*u+abs(v)*4),0,1))
  part(p,n,c.reshape(-1,4),grid(*v.shape))
  arc(p[4,1:],np.linspace(.011,.0007,12),['aaa8ff','ffeeb6*','fffadd'],5,1)
 for i in range(3):
  leaf(frame.child(z=.059),.039,.023,w*.491,.091*h,.12+.292*i,['613197','9d54ad','ff91d5','fff4ed'])
def astral_pip():
 for s in [-1,1]:
  f=temple(s)
  featherwing(f.child(-.041,.031,-.035),-.612,.478)
  # Faceted star guard over a sunrise-coloured rim.
  b=f.child(-.019,.027,.091)
  disk(b,.144,.149,'35226f',19)
  ring(b,.134,.014,'ffaf73',n=20)
  star(b.child(z=.018,r=.23),.176,['5277de','b8f6ff*','ffefb9*','ffe7ab'],5,1.013,.495)
  jewel(b.child(z=.068),.045,rose,6,border=gold)
  arc(f([[-.053,-.068,.049],[-.109,-.118,.081],[-.173,-.172,.081]]),[.016,.008,.005],gold,6)
  star(f.child(-.173,-.172,.084),.056,sky,4,1.28)
 # Two hovering rings sit on the same animated head joint.
 for r,k,y,t,c in [(.361,-.15,1.254,.019,'fff182*'),(.295,-.15,1.261,.011,'ffd792'),(.367,-.15,1.222,.012,'c376be')]:
  f=Frame((0,y,-.094),(1,0,0),(0,sin(k),cos(k)),(0,cos(k),-sin(k)))
  ring(f,r,t,c,n=34,m=6)
 for a in [0,pi/2,pi,3*pi/2]:
  f=Frame((.363*cos(a),1.241-.055*sin(a),-.094+.36*sin(a)),(sin(a),0,-cos(a)),(0,1,0),(cos(a),0,sin(a)))
  star(f,.068,spark,4,1.37)
 save('6_Pip')
def astral_mortar():
 for tilt,c,r in [(.387,'fff790*',.312),(-.456,'f390cc',.325)]:
  f=Frame((0,0,.498),(cos(tilt),0,sin(tilt)),(0,1,0),(-sin(tilt),0,cos(tilt)))
  ring(f,r,.014,c,n=32,m=7)
  for j in range(5):
   a=2*pi*j/5
   ball(f(r*cos(a),r*sin(a),0),.032,'fff1b1*',8)
 for i in range(3):
  f=gun(i*pi/2,.488,.341)
  disk(f,.147,.131,'341975')
  ring(f,.139,.009,'e99ac7',n=20)
  star(f.child(z=.018),.183,['5696fe','c7fdff*','fff0b3*','ffeeba'],5,1.07,.486)
  jewel(f.child(z=.064),.050,rose,border=gold)
 for s in [-1,1]:
  f=Frame((s*.202,.135,.651),(s,0,0),(0,0,1),(0,1,0))
  featherwing(f,.297 if s<0 else .356,.322)
 for i in range(7):
  f=gun(i*2*pi/7,.854,.331)
  star(f,.059,amethyst,4,1.32)
 save('6_Mortar')
astral_pip();astral_mortar()
def diadem(cannon=False):
 # Sculpt a fluted band with cusped finials and alternating stones.
 a,t=np.meshgrid(np.linspace(0,2*pi,65),np.linspace(0,1,7))
 peak=((1+np.cos(a*8))/2)**1.8
 rr=.307+.045*t+.02*peak*t-.007*np.sin(pi*t)
 h=.927+.026*np.sin(a)+(.108+.122*peak)*t
 xyz=(rr*np.cos(a),h,-.041+rr*np.sin(a))
 if cannon:
  rr=.335+.022*t+.019*peak*t-.01*np.sin(pi*t)
  h=.789+(.074+.144*peak)*t
  xyz=(rr*np.cos(a),rr*np.sin(a),h)
 p=np.stack(xyz,axis=-1)
 n=np.cross(np.gradient(p,axis=0),np.gradient(p,axis=1))
 if cannon:n=-n
 part(p,n,ramp(['7f290a','ffc446','ffed9a','ffb533','dc7415','f39514','ffdf5c'],t).reshape(-1,4),grid(*a.shape))
 for j,c,r in [(0,'8a3d1f',.025),(1,gold,.016),(-1,'ffec89',.013)]:
  arc(p[j],r,c,6,1)
 for i in range(8):
  angle=i*pi/4
  if cannon:f=gun(angle,.892,.369)
  else:f=Frame((cos(angle)*.347,1.039+.026*sin(angle),sin(angle)*.347-.041),(sin(angle),0,-cos(angle)),(0,1,0),(cos(angle),0,sin(angle)))
  jewel(f,.054,[rose,sky][i%2],6,1.404,border='9c491b')
  ball(p[-1,i*8],.038 if i%2==0 else .027,'ffde6e',8)
def fleur(f):
 # Scrolls flank the marquise stone.
 for s in (-1,1):
  h=f.child(k=s)
  for j in (-1,1):
   q=h([[.008,j*.145,-.02],[.056,j*.078,.004],[.128,j*.023,-.014],[.172,j*.062,-.055],[.133,j*.119,-.027],[.099,j*.081,-.009]])
   arc(q,[.009,.022,.019,.014,.012,.003],['bd5c0e',gold,cream],6,2)
  jewel(h.child(.118,0,-.011),.026,sky,border=gold)
 tile=f.child(z=.009)
 jewel(tile,.093,['491220','861339','430b19'],6,1.42,border=gold)
 jewel(tile.child(z=.039),.071,rose,6,1.36,border='ffdb59')
def sovereign_pip():
 ellipse((0,1.041,-.041),(.304,.222,.304),'be1846',n=20)
 for i in range(8):
  a=i*pi/4+pi/8
  u=np.linspace(.12,pi/2,9)
  r=.303*np.cos(u)
  arc(np.stack([cos(a)*r,1.041+.222*np.sin(u),-.041+sin(a)*r],axis=-1),.015,gold,6,1)
 diadem()
 ball((0,1.261,-.041),.058,gold,10)
 for s in [-1,1]:
  f=temple(s)
  fleur(f)
  jewel(f.child(0,-.18,.002),.031,sky,6,1.519,border=gold)
  jewel(Frame((s*.002,1.348,-.041),(0,0,1),(0,1,0),(s,0,0)),.076,rose,6,1.012,border=gold)
 save('7_Pip')
def sovereign_mortar():
 diadem(True)
 barrel_ring(.331,.271,.017,gold)
 barrel_ring(.649,.257,.022,gold)
 for a in [0,pi/2,pi,-pi/2]:
  f=gun(a,.49,.278)
  disk(f,.134,.092,'761134',16)
  fleur(f)
  for s in [-1,1]:
   arc(f([[s*.187,-.142,-.088],[s*.116,-.137,-.032],[0,-.155,.002],[-s*.116,-.137,-.032],[-s*.187,-.142,-.088]]) if s>0 else f([[s*.179,.135,-.097],[s*.094,.172,-.021],[0,.187,.007],[-s*.094,.172,-.021],[-s*.179,.135,-.097]]),.012,gold,6)
 save('7_Mortar')
sovereign_pip();sovereign_mortar()
