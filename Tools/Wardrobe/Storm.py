"""Emberkeep, Frostfall, Thunderbolt and Wildfire. Coordinates are the Pip or Sun mortar bind poses.
Run with Python and NumPy or from a Blender text block. Saves eight local meshes under baked/.
"""
import numpy as np
from math import sin, cos, pi
import struct
from pathlib import Path
out=Path("baked"); out.mkdir(exist_ok=True)
X,Y,Z=np.eye(3)
def unit(x):return x/np.maximum(1.e-9,np.linalg.norm(x,axis=-1,keepdims=True))
def rgb(c):return np.array(list(bytes.fromhex(c[:6]))+[240 if len(c)>6 else 255],float) if isinstance(c,str) else np.array(c,float)
def grid(m,n):
 a=np.arange(m*n).reshape((m,n))[:-1,:-1].flatten()[:,None]
 return (a+np.array([0,n,n+1,0,n+1,1])).reshape(-1,3)
pieces=[]
def add(p,n,c,t):
 p=np.array(p).reshape(-1,3);n=unit(np.array(n).reshape(-1,3))
 c=np.broadcast_to(rgb(c),(len(p),4))
 pieces.append((p,n,c,np.array(t).reshape(-1,3)))
def finish(name):
 p,n,c=[np.concatenate(i) for i in list(zip(*pieces))[:3]]
 k=0; ts=[]
 for xyz,_,_,i in pieces:ts.append(i+k);k+=len(xyz)
 t=np.vstack(ts)
 pieces.clear()
 assert np.isfinite(p).all() and np.isfinite(n).all() and len(p)<65535
 assert (abs(np.linalg.norm(n,axis=1)-1)<.001).all(), name
 assert t.max()<len(p) and t.min()>=0
 a,b,d=p[t].transpose(1,0,2)
 norm=np.cross(b-a,d-a)
 flip=(norm*n[t].mean(1)).sum(1)<0
 t[flip]=t[flip,::-1]
 t=t[np.linalg.norm(norm,axis=1)>1e-11]
 assert len(t)<18000,(name,len(t))
 print(name,len(p),'vertices',len(t),'triangles',np.sum(c[:,3]==240),'glowing')
 with (out/(name+'.bin')).open('wb') as f:
  f.write(struct.pack('<ii',len(p),t.size))
  f.write(np.concatenate([p,n],axis=1).astype('f').tobytes())
  f.write(c.clip(0,255).astype('B').tobytes());f.write(t.astype('i').tobytes())
def radial(a):return X*cos(a)+Y*sin(a)
def tangent(a):return Y*cos(a)-X*sin(a)
def tube(path,r,paint,n=8,oval=1,orient=None):
 p=np.array(path)
 T=unit(np.gradient(p,axis=0)); A=np.eye(3)[np.argmin(np.abs(T[0]))] if orient is None else np.array(orient)
 a=np.linspace(0,2*pi,n+1)
 S=[]
 for t in T:
  B=unit(np.cross(t,A));A=unit(np.cross(B,t))
  S.append(np.outer(np.cos(a),A)*oval+np.outer(np.sin(a),B))
 S=np.array(S)
 P=p[:,None,:]+S*np.broadcast_to(r,(len(T),))[:,None,None]
 U=np.gradient(P,axis=1)
 U[:,0]=U[:,-1]=P[:,1]-P[:,-2]
 normal=unit(np.cross(U,np.gradient(P,axis=0)))
 if abs(T[0]@T[-1])>.5 and np.linalg.norm(p[-1]-p[0])<1e-6:
  normal[0]=normal[-1]=unit(normal[0]+normal[-1])
 cols=np.repeat([rgb(c) for c in paint],n+1,axis=0) if type(paint)==list else paint
 add(P,normal,cols,grid(*P.shape[:2]))
def torus(o,A,B,r,t,c,N=24,n=6):
 a=np.linspace(0,2*pi,N+1)
 ring=np.outer(np.cos(a),A)+np.outer(np.sin(a),B)
 tube(o+r*ring,t,c,n,orient=np.cross(A,B))
def bead(o,r,c,N=9):
 u,v=np.mgrid[-pi/2:pi/2:complex(N//2+1),0:2*pi:complex(N+1)]
 S=np.stack((np.cos(u)*np.cos(v),np.sin(u),np.cos(u)*np.sin(v)),axis=2)
 add(o+S*r,S/r,c,grid(*S.shape[:2]))
def facet(points,c,facing):
 points=np.array(points,dtype=float)
 n=unit(np.cross(points[1]-points[0],points[-1]-points[0]))
 if np.linalg.norm(n)<.1:return
 if n@facing<0:n=-n
 add(points,[n]*len(points),[rgb(z) for z in c] if isinstance(c,list) else c,[[0,i,i+1] for i in range(1,len(points)-1)])
def band(o,A,B,F,profile,segments=32):
 a=np.linspace(0,2*pi,segments+1)
 U=np.outer(np.cos(a),A)+np.outer(np.sin(a),B)
 for (z,r,c),(w,s,_) in zip(profile,profile[1:]):
  p=o+z*F+U*r;q=o+w*F+U*s
  normal=unit(U*(w-z)-F*(s-r))
  add(np.array([p,q]),np.array([normal,normal]),c,grid(2,segments+1))
def cuff(z,r,w,c,N=28):
 # Enameled metal with a rolled lip on each side.
 band(np.zeros(3),X,Y,Z,[(z-w,r-.036,c[0]),(z-w*.73,r-.002,c[1]),(z-w*.52,r+.005,c[2]),(z+w*.61,r+.005,c[3]),(z+w*.87,r,c[0]),(z+w,r-.036,c[0])],N)
def disk(o,A,B,F,r,c,N=16):
 band(o,A,B,F,[(-.2*r,0,c[0]),(-.2*r,r*.82,c[0]),(-.12*r,r,c[1]),(.037*r,r,c[2]),(.139*r,r*.86,c[3]),(.156*r,.761*r,c[0]),(.165*r,0,c[0])],N)
def crystal(o,d,r,pal,n=6,wide=1,angle=0):
 # Prismatic section with a raised, asymmetrical pyramidal cut.
 o=np.array(o);d=np.array(d);D=unit(d)
 A=unit(np.cross(D,X if abs(D[0])<.9 else Z))
 B=unit(np.cross(D,A))
 u=np.linspace(angle,angle+pi*2,n+1)
 h=r*(np.outer(np.cos(u),A)*wide+np.outer(np.sin(u),B))
 q=o+h*.65
 p=o+d*.67+h
 tip=o+d+A*r*.23
 for j in range(n):
  c=pal[j%(len(pal)-1)]
  facet([q[j],q[j+1],p[j+1],p[j]],[pal[0],pal[0],c,c],h[j]+h[j+1])
  facet([tip,p[j],p[j+1]],[pal[-1],pal[(j+2)%(len(pal)-1)],pal[(j+2)%(len(pal)-1)]],h[j]+h[j+1]+D*r)
  facet([o,q[j+1],q[j]],pal[0],-D)
def bezel(o,A,B,F,r,c):
 disk(o,A,B,F,r,c,20)
 torus(o+.133*r*F,A,B,.823*r,.057*r,c[2],20,5)
def hatband(c):
 # Arch over the cap, set back behind the pilot goggles.
 a=np.linspace(-pi*.447,pi*.447,21)
 path=(X*.342*np.sin(a)[:,None]+Y*(.702+.239*np.cos(a))[:,None]+Z*.004)
 tube(path,.047,c[0],7,oval=1.28,orient=Z)
 tube(path+Z*.043,.024,c[2],6)
 tube(path-Z*.04,.019,c[1],6)
def onside(s):
 return np.array([.394*s,.711,.014]),s*X
def baseCannon(c):
 cuff(.321,.294,.054,c)
 cuff(.737,.323,.048,c)
def emblem(a,z,r,c):
 A=tangent(a);F=radial(a)
 o=F*.292+z*Z
 bezel(o,A,Z,F,r,c)
 return o+F*(.168*r),A,Z,F
ice=['102347','3676ba','aff7ff','3296cd']
shard=['17458d','39a1d9','8aecff','269ada','75e4fe','efffff*','d9ffff*']
white='e9ffff*'
def snowflake(o,A,B,F,r):
 for i in range(6):
  th=i*pi/3
  a=A*cos(th)+B*sin(th);b=-A*sin(th)+B*cos(th)
  p=o+r*.03*F
  tube([p,p+r*.66*a,p+r*.89*a],[r*.111,r*.083,r*.015],['62d4fe',white,white],5)
  for s in [1,-1]:
   tube([p+r*.456*a,p+r*(.696*a+.223*s*b)],[.069*r,.036*r],white,5)
 crystal(o,F*.387*r,r*.286,['2179b2','47cfea','d5faff','2ea2d2','55f4ff*'],6)
def frost():
 hatband(ice)
 # Curved blue-steel backrail fastens the tiara to the ear plates.
 for s in (-1,1):
  path=np.array([[.37*s,.732,.023],[.305*s,.842,-.036],[.196*s,.947,-.05],[.073*s,.974,-.049],[0,.977,-.051]])
  tube(path,[.031,.046,.058,.056,.055],ice[0],9)
  tube(path+.043*Y,.021,ice[2],7)
  crystal(path[2],Y*.136-Z*.173+X*.062*s,.049,shard,5)
 for s in [-1,1]:
  o,F=onside(s)
  # Paired crystal florets grow toward the nape, leaving the eyes clear.
  for i in range(5):
   a=.71-.254*i
   d=F*(.059+.023*i)-Z*cos(a)*(.432-.036*i)+Y*sin(a)*.36
   crystal(o-.054*Z-.025*F,d,.062+.017*sin(i*1.6),shard,5,angle=.44*i)
  bezel(o,Z,Y,F,.141,ice)
  snowflake(o+F*.026,Z,Y,F,.128)
 # Seven glacier spires sweep over a dark platinum diadem.
 for i in range(-3,4):
  t=i/3; y=.912-.052*t*t
  p=np.array([t*.235,y,.069-.035*t*t])
  d=np.array([.16*t,.444-.147*abs(t)-.061*(i%2),-.127-.088*t*t])
  crystal(p,d,.092-.016*abs(t),shard,7,angle=.42*i)
  crystal(p+.011*Z+.035*Y,d*.69+.121*Z,.063,shard,6,angle=.76*i)
  bead(p+np.array([0,.031,.054]),.021,white,7)
 for s in [-1,1]:
  tube([[.3*s,.786,.115],[.243*s,.927,.149],[.125*s,.982,.16],[0,.929,.173]],[.018,.042,.036,.055],ice,8)
 crystal([0,.917,.161],[0,.232,.089],.078,shard,6)
 finish('3_Pip')
 baseCannon(ice)
 # Twin collars of shards and icicles wrapped round a faceted royal-blue core.
 for i in range(12):
  a=2*pi*i/12
  F=radial(a)
  o=.302*F+.787*Z
  crystal(o,(.127+.042*(i%2))*F+.013*tangent(a)+(.239-.093*(i%2))*Z,.083,shard,6,angle=a)
  crystal(o-.024*Z,(.092+.026*(i%2))*F-.142*Z,.056,shard,5,angle=a)
 for i in range(8):
  a=i*pi*.25
  crystal(radial(a)*.262+.293*Z,.097*radial(a)-.174*Z,.051,shard,5)
  tube([.272*radial(a)+.329*Z,.258*radial(a)+.492*Z,.25*radial(a)+.725*Z],[.029,.018,.021],['58bfff','c8ffff*',ice[1]],6)
 for i in range(4):
  o,A,B,F=emblem(i*pi*.5,.505,.182,ice)
  snowflake(o,A,B,F,.168)
 finish('3_Mortar')
frost()

# Thunderbolt. Gilded flight feathers overlap dark enamel. A halo of
# copper and lilac coils runs over the cap towards a pair of anodes.
electric=['28133f','6627b5','ffcf32','fff8bf']
bronze=['3a1836','cc6116','ffffa5','e9961c']
arc=['331569','7733ea','dc7aff*','6e39db']
def lightning(o,A,B,F,r):
 # Two spearheads share a step in the middle. Inset the glowing
 # center lines over a second silhouette of contrasting indigo.
 def flash(offset,w,color):
  p=o+F*r*offset
  shape=np.array([[.084,.878],[.519,.822],[.049,.147],[.574,.178],[-.445,-.924],[-.078,-.15],[-.586,-.17]])
  # Triangulate explicitly at the two reentrant corners.
  q=p+np.outer(shape[:,0]*r*w,A)+np.outer(shape[:,1]*r*w,B)
  for k,inds in enumerate([[0,1,2],[0,2,6],[2,5,6],[2,3,5],[3,4,5]]):
   facet(q[inds],color[k%len(color)],F)
  for j in range(len(q)):
   i=(j+1)%len(q)
   facet([q[j],q[i],q[i]-F*r*.09,q[j]-F*r*.09],color[-1],q[j]-p)
 flash(.073,1.244,['170f35'])
 flash(.16,1.0,['fff996*','ffcb08*','ffae03','ffef48*','ffcb08*'])
def feather(o,A,B,F,dx,dy,w,color):
 # Thin raised spine and curved edges of a metal feather.
 t=np.array([0,.274,.61,.83,1])
 width=w*np.array([.39,.81,.943,.58,.006])
 center=o+np.outer(t*dx,A)+np.outer(dy*(.46*t+.54*t*t),B)+np.outer(np.sin(t*pi)*w*.28,F)
 S=unit(B*dx-A*dy)
 L=center+np.outer(width,S);R=center-np.outer(width,S)
 M=center+np.outer(width*.686+.002,F)
 for j in range(4):
  for k,edge in enumerate([L,R]):
   facet([edge[j],edge[j+1],M[j+1],M[j]],color[1+k],F)
   facet([edge[j],edge[j+1],center[j+1]-F*w*.33,center[j]-F*w*.33],color[0],-F)
 for edge in [L,R]:
  tube(edge,np.array([.156,.149,.133,.089,.021])*w,color[0],5)
 tube(M,np.array([.113,.124,.129,.089,.011])*w,color[-1],5)
def lightningWing(o,A,B,F,scale):
 for j in range(4):
  colors=[['351655','f8900a','ffd449','fff596*'],['361252','6741c9','b878ff','f1b4ff*'],['351655','fb980c','ffe462','fff698*'],['30134a','e4790c','ffd524','fff184*']][j]
  feather(o+scale*(A*.021+B*(.045-.052*j))+F*j*.012,A,B,F,scale*(.565-.047*j),scale*(.313-.070*j),scale*(.071-.007*j),colors)
def thunder():
 hatband(electric)
 for s in [-1,1]:
  o,F=onside(s);o+=F*.023+Y*.009
  lightningWing(o-F*.066,-Z,Y,F,1.03)
  # A pair of polished annular resonators at the ear.
  disk(o-F*.022,Z,Y,F,.151,arc)
  bezel(o+F*.003,Z,Y,F,.134,bronze)
  torus(o+F*.032,Z,Y,.083,.008,'bf72ff*',18)
  lightning(o+F*.037,Z,Y,F,.116)
  # Curved horn conductors on the cap.
  p0=X*.108*s+Y*.914-Z*.034
  d=unit(X*s*.29+Y*.89-Z*.36)
  tube([p0,p0+d*.049,p0+d*.181,p0+d*.21,p0+d*.243],[.088,.082,.041,.041,.026],['24133f','591b73','6732aa','331457','ab5aff*'],12)
  A=unit(np.cross(Z,d));B=unit(np.cross(d,A))
  t=np.linspace(0,1,41);a=t*2*pi*4
  coil=p0+np.outer(d*.209,t).T+(.085-.044*t[:,None])*(np.outer(np.cos(a),A)+np.outer(np.sin(a),B))
  tube(coil,.014,'ffbf16',6)
  bead(p0+d*.24,.056,'db9dff*')
  torus(p0+d*.24,A,B,.053,.008,'802de8',12,5)
 # A bolt of lightning passes between the two terminals.
 pts=[[-.177,1.126,-.122],[-.083,1.207,-.128],[.0,1.181,-.148],[.064,1.309,-.149],[.091,1.166,-.133],[.177,1.126,-.122]]
 tube(pts,.032,'6327cd',7);tube(np.array(pts)+Z*.023,.017,'fff440*',6)
 finish('4_Pip')
 baseCannon(electric)
 # Copper solenoid, surrounding plasma, gold wing guards.
 band(np.zeros(3),X,Y,Z,[(.365,.237,'301244'),(.4,.267,'6024a7'),(.641,.267,'321232'),(.673,.237,'301042')],24)
 t=np.linspace(0,1,139)
 helix=np.stack([.278*np.cos(t*pi*11),.278*np.sin(t*pi*11),.38+.28*t],axis=1)
 tube(helix,.027,'dea428',8)
 heli=helix.copy();heli[:,2]+=.029
 tube(heli,.013,'b14cfe*',6)
 cuff(.843,.341,.032,arc,26)
 cuff(.918,.336,.032,bronze,26)
 for i in range(4):
  a=i*pi*.5
  o,A,B,F=emblem(a,.521,.169,electric)
  lightning(o,A,B,F,.144)
  # Spark gaps spear outwards from the muzzle.
  D=radial(a+pi/4)
  u=D*.312+Z*.72
  tube([u,u+D*.069+Z*.073,u+D*.084+Z*.189],[.058,.053,.031],['43164c','ffd741','b97019'],9)
  bead(u+D*.084+Z*.189,.043,'e2b0ff*',8)
 for s in [-1,1]:
  # Three broad winglets braced against each side of the chamber.
  for j in range(3):
   u=s*X*(.285+.015*j)+Z*(.322-.063*j)-Y*.114
   feather(u,s*X,Z,Y,.311-.05*j,.259-.048*j,.063,['38103d','f3950f','ffdf36','ffffaf*'] if j!=1 else ['200a44','7b28d2','b34aff','ffcfff*'])
 finish('4_Mortar')
thunder()

# Wildfire. Forged channels of red-hot magma between charcoal scales,
# a plume of curling flames with a lighter core, two drake horns.
charcoal=['1d111d','461223','ff9213','b52c07']
hot=['6a0711','f72c04','ff8b00*','fff073*']
def flame(o,A,B,F,size):
 def tongue(offset,shape,colors):
  path=[o+size*(F*offset+A*x+B*y) for x,y,w in shape]
  tube(path,size*np.array([w for x,y,w in shape]),colors,8,oval=.39,orient=F)
 tongue(0,[(0,-.63,.16),(0,-.48,.401),(.02,-.195,.55),(.101,.04,.417),(.11,.27,.29),(-.088,.55,.17),(.052,.89,.005)],['9c1805','f94003','ff7600','ff8500','ff5c0a','ff5215','ff3504'])
 tongue(.039,[(-.19,-.45,.197),(-.335,-.207,.204),(-.42,.09,.144),(-.362,.388,.002)],'ff7300')
 tongue(.21,[(0,-.53,.126),(.015,-.278,.295),(-.07,-.005,.151),(.015,.351,.004)],['ffe25c*','fffeac*','ffda03*','ffb007*'])
def fire():
 hatband(charcoal)
 for s in (-1,1):
  o,F=onside(s)
  tube([o-F*.061-Z*.044,o-Z*.202,o+F*.061-Z*.342+Y*.071,o+F*.052-Z*.395+Y*.201,o-Z*.309+Y*.358],[.104,.083,.047,.036,.001],['291322','420f21','611326','fd5306','ffe13e*'],11)
  bezel(o+F*.011,Z,Y,F,.146,charcoal)
  flame(o+F*.042,Z,Y,F,.134)
 # Swept crest of overlapping tongues with a gold-hot heart.
 for i in [-1,1,0]:
  for j in range(3):
   o=Y*(.892-.037*abs(i))+X*i*.101+Z*(.116-.112*j)
   k=.96-.21*abs(i)-j*.048
   path=np.array([[0,0,0],[.023*i,.083,-.005],[.079*i,.183,-.079],[.11*i,.222,-.202],[.096*i,.321,-.314],[.113*i,.47,-.277],[.155*i,.565,-.42]])
   path[:,1]*=1-j*.209;path[:,2]-=np.linspace(0,.071*j,7)
   R=np.array([.07,.103,.125,.097,.061,.033,.002])*k
   tube(o+path*k,R,['5d1118','b10910','fc2101','ff6608','f93100','ffb303','ffdd18*'],9,oval=.624,orient=X)
   if i:
    tube(o+path*k+np.outer(R*.578,i*X),R*.56,['e4310c','ff761a','fff678*','ffdf19*','ff9f05*','ff7806','ff961a'],7,oval=.38,orient=X)
 finish('5_Pip')
 baseCannon(charcoal)
 band(np.zeros(3),X,Y,Z,[(.331,.24,hot[1]),(.37,.272,hot[2]),(.69,.272,hot[1]),(.71,.24,hot[1])],24)
 for i in range(12):
  a=i*pi/6
  # Meandering seams through blackened basalt lamellae.
  angle=a+np.array([0,.114,-.052,.05,.141,-.044,.061])*(-1 if i%3 else 1)
  zvals=np.array([.338,.378,.426,.514,.563,.633,.701])
  point=lambda angle,z,d:Z*z+radial(angle)*d
  def arc(angle,z):
   return [point(angle+w,z,r) for w,r in [(-.246,.268),(-.191,.285),(0,.303),(.19,.285),(.246,.268)]]
  cols=['fb4304','601827','290f1f','8c1b0c']
  for j in range(len(angle)-1):
   P=arc(angle[j],zvals[j]);Q=arc(angle[j+1],zvals[j+1])
   for m in range(4):
    facet([P[m],Q[m],Q[m+1],P[m+1]],cols[m],radial(a))
  o=.302*radial(a)+.73*Z
  D=radial(a);T=tangent(a)
  path=[o,o+D*.066+Z*.046,o+D*.128+Z*.098+T*.016,o+D*.153+Z*.155+T*.047,o+D*.114+Z*.274+T*.071]
  tube(path,[.076,.068,.045,.029,.002],['301129','5c1023','e52b0b','ff8009*','fff679*'],8)
 cuff(.89,.344,.043,hot)
 for i in range(4):
  o,A,B,F=emblem(i*pi*.5,.522,.166,charcoal)
  flame(o+F*.012,A,B,F,.149)
 finish('5_Mortar')
fire()

# Emberkeep. The original flight jacket, cap, brass fittings and paintwork
# remain visible. A pair of plume pins and little gilded wing badges.
brass=['482814','b0712c','ffdf87','e8ac52']
teal=['0c4159','188c9e','76f2ea','45ded3']
oyster=['543838','e3b871','ffecbc','fff7dc']
def rivet(o,A,B,F,r):
 bezel(o,A,B,F,r,brass)
 disk(o+F*r*.19,A,B,F,r*.661,teal,12)
 crystal(o+F*r*.24,F*r*.346,r*.481,['065461','19bfb9','90ffff','108ba1','22ddda','b6fffd'],8)
def aviator():
 for s in [-1,1]:
  o,F=onside(s);o-=F*.013
  # The shafts are secured behind a lapis and brass pin on the helmet strap.
  tube([o-F*.053+Z*.119,o-F*.044,o-F*.073-Z*.126],.022,brass[1],7)
  feather(o-F*.007,-Z,Y,F,.42,.399,.071,teal)
  feather(o+.008*F-Y*.018,-Z,Y,F,.399,.216,.053,oyster)
  rivet(o+F*.019,Z,Y,F,.092)
 finish('0_Pip')
 for i in range(4):
  a=i*pi*.5;F=radial(a);A=tangent(a);B=Z
  o=F*.264+Z*.562
  # Overlapping vanes arc around the barrel in both directions.
  for s in [-1,1]:
   for k in range(3):
    feather(o-B*k*.041,A*s*.948-F*.333,B,F*.948+A*s*.333,.197-.034*k,.09-.024*k,.032,brass if k!=1 else oyster)
  rivet(o-B*.032+F*.008,A,B,F,.085)
 torus(Z*.381,X,Y,.252,.01,teal[1],28,5)
 torus(Z*.659,X,Y,.251,.01,teal[1],28,5)
 finish('0_Mortar')
aviator()
