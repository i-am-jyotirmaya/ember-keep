"""Carving and casting tools in Unity joint coordinates, +Y up, +Z down the bore."""
from contextlib import contextmanager
from math import pi, sin, cos, tau
from collections import namedtuple
import numpy as np
from mathutils import Vector
from mathutils.geometry import tessellate_polygon

Swatch = namedtuple('Swatch', 'dark body face edge light gem cloth')
kits = [Swatch(*row.split()) for row in (
    '2e1820 743620 17476b e69231 ffde8b 08c9dc 085572', # flight leather, verdigris
    '100e29 21194d 4a367e 9497dc e5e8ff ffc455 352865', # moonstone
    '291c1d 814027 09634c e99735 ffe799 ff5469 258448', # rosewood
    '11224c 21458d 207fcc 81ddff e7fcff 35fafa e0efff', # glacial glass
    '19122e 382156 68288f e78321 ffef72 ffe209 622baa', # induction motor
    '200e1d 4c1422 a31731 ed4a15 ffa529 ff9914 761229', # volcanic basalt
    '1c1447 342368 7244ae ec87bb ffe2fc 39e7eb d14784', # pearlescent porcelain
    '310c24 751538 58207e de8220 ffe879 ff184b a11349', # parade gilt
)]
X,Y,Z=np.eye(3)
sides=(-1,1)
parts=[]
basis=np.eye(3)
offset=np.zeros(3)

def unit(v):
    return v/np.maximum(1.e-10,np.linalg.norm(v,axis=-1,keepdims=True))

def color(c):
    return np.array([*bytes.fromhex(c[:6]),240 if c.endswith('*') else 255],float)

def angles(count, phase=0):
    return [phase+i*tau/count for i in range(count)]

def radial(a):
    return np.array((cos(a),sin(a),0.))

@contextmanager
def frame(origin=(0,0,0), x=X, y=Y, z=Z):
    """Place the local drawing plane in a joint, including reflected parts."""
    global basis,offset
    previous=basis,offset
    offset=basis@origin+offset
    basis=basis@np.column_stack((x,y,z))
    try:
        yield
    finally:
        basis,offset=previous

def put(p,n,c,f):
    p=np.reshape(p,(-1,3))@basis.T+offset
    n=unit(np.reshape(n,(-1,3))@np.linalg.inv(basis))
    c=color(c) if isinstance(c,str) else np.asarray(c).reshape(-1,4)
    parts.append((p,n,np.broadcast_to(c,(len(p),4)).copy(),np.asarray(f).reshape(-1,3)))

def surface(p,c,n=None):
    rows,cols=p.shape[:2]
    ids=np.arange(rows*cols).reshape(rows,cols)[:-1,:-1].flatten()[:,None]
    if n is None:
        n=np.cross(np.gradient(p,axis=1),np.gradient(p,axis=0))
    if isinstance(c,(tuple,list)):
        c=np.repeat([color(s) for s in c],cols,axis=0)
    put(p,n,c,ids+[0,cols,cols+1,0,cols+1,1])

def turn(rows,steps=36,flutes=0,relief=0):
    """Lathe a closed or open profile. Rows give axial position, radius, pigment."""
    z,r=np.array([s[:2] for s in rows]).T
    a=np.linspace(0,tau,steps+1)
    d=np.stack([np.cos(a),np.sin(a),a*0],1)
    p=z[:,None,None]*Z+r[:,None,None]*d*(1+relief*np.cos(flutes*a)[:,None])
    n=np.cross(np.gradient(p,axis=1),np.gradient(p,axis=0))
    n[:,0]=n[:,-1]=(n[:,0]+n[:,-1])*.5
    c=np.repeat(np.array([color(s[2]) for s in rows])[:,None,:],len(a),axis=1)
    c[:,:,:3]*=(1+.043*np.sin(5*a)+.033*np.cos(11*a+9*p[:,:,1]))[:,:,None]
    surface(p,c,n)

def band(z,r,w,c,steps=36):
    bevel=min(.012,w*.23)
    turn([(z-w/2,r-.04,c.dark),(z-w/2,r-bevel,c.edge),(z-w/2+bevel,r,c.light),
          (z+w/4,r,c.edge),(z+w/2,r-bevel,c.light),(z+w/2,r-.043,c.body)],steps)

def tube(points,radii,c,n=8,wide=None,depth=1):
    v=np.asarray(points,float)
    normals=unit(np.gradient(v,axis=0))
    u=np.eye(3)[np.argmin(abs(normals[0]))] if wide is None else np.array(wide)
    a=np.linspace(0,tau,n+1)
    cross=[]
    for normal in normals:
        b=unit(np.cross(normal,u))
        u=unit(np.cross(b,normal))
        cross.append(np.outer(np.cos(a),u)+depth*np.outer(np.sin(a),b))
    p=v[:,None,:]+np.broadcast_to(radii,(len(v),))[:,None,None]*cross
    tangent=np.gradient(p,axis=1)
    tangent[:,0]=tangent[:,-1]=(p[:,1]-p[:,-2])*.5
    surface(p,c,np.cross(tangent,np.gradient(p,axis=0)))

def circle(z,r,t,c,n=32,ry=None):
    a=np.linspace(0,tau,n+1)
    tube(np.stack([r*np.cos(a),(r if ry is None else ry)*np.sin(a),a*0+z],1),t,c,6,Z)

def bead(o,size,c,n=10,angle=0):
    a,b=np.mgrid[-pi/2:pi/2:complex(n//2+1),0:tau:complex(n+1)]
    d=np.stack([np.cos(a)*np.cos(b),np.sin(a),np.cos(a)*np.sin(b)],-1)
    rot=np.array([radial(angle),radial(angle+pi/2),Z])
    surface((d*size)@rot+o,c,(d/size)@rot)

def plate(poly,z,h,c,lip=None,b=.008):
    """Beveled prism, including concave outlines. Z is the center plane."""
    q=np.array(poly,float)
    ctr=q.mean(axis=0)
    b=min(b,h*.4)
    inset=min(.24,b/np.max(np.abs(q-ctr)))
    p=np.c_[q,np.zeros(len(q))]
    v=np.vstack((p,p[0]))
    side=unit(np.cross(np.diff(v,axis=0),Z))
    if np.sum(side*(p-p.mean(0)))<0:
        side=-side
    nn=unit(side+np.roll(side,1,axis=0))
    nn=np.vstack((nn,nn[0]))
    f=tessellate_polygon([[Vector(row) for row in p]])
    edge=lip or c
    k=np.array([*ctr,0])
    rim=k+(v-k)*(1-inset)
    for s in sides:
        level=z+s*h*.5
        face=rim[:-1]+Z*level
        put(face,np.tile(s*Z,(len(q),1)),c,f)
        surface(np.stack([v+z*Z,v+(level-s*b)*Z,rim+level*Z]),
                [c,c,edge],np.stack([nn,nn+s*.35*Z,.28*nn+s*Z]))

def block(o,size,c,lip=None):
    x,y,z=np.array(size)*.5
    cut=min(x*.34,y*.34,.023)
    corners=[(-x+cut,-y),(x-cut,-y),(x,cut-y),(x,y-cut),(x-cut,y),(cut-x,y),(-x,y-cut),(-x,cut-y)]
    with frame(o):
        plate(corners,0,z*2,c,lip)

def star(o,r,k,c,edge,inner=.47,phase=pi/2,h=.025):
    points=[radial(a)[:2]*r*(inner if j%2 else 1) for j,a in enumerate(angles(2*k,phase))]
    with frame(o):
        plate(points,0,h,c,edge)

def shard(root,tip,w,c,light,gem):
    d=np.array(tip)-root
    z=unit(d)
    x=unit(np.cross(z,np.eye(3)[np.argmin(abs(z))]))
    y=np.cross(z,x)
    for j,a in enumerate(angles(6)):
        e=x*cos(a)+y*sin(a)
        f=x*cos(a+pi/3)+y*sin(a+pi/3)
        v=np.array([root+.72*w*e,root+.72*w*f,root+.66*d+w*f,root+.66*d+w*e,tip])
        b=unit(e+f)
        put(v,[b,b,b,b,b+.55*z],[color(i) for i in (c,c,gem if j%2 else light,light,light)],
            [(0,1,2),(2,3,0),(3,2,4)])

def leaf(root,tip,width,c,shine,bow=.016,sway=0):
    """Curved, folded lanceolate leaf, feather or tongue of fire."""
    t=np.linspace(0,1,10)
    d=np.array(tip)-root
    side=unit(np.cross(d,Z))
    mid=root+t[:,None]*d+np.sin(pi*t[:,None])*(bow*Z+sway*side)
    w=width*(.008+np.sin(pi*t)**.72)*(1.27-.64*t)
    rib=mid+.36*w[:,None]*Z
    for s in sides:
        p=np.stack([mid+s*w[:,None]*side,rib],1)
        n=np.cross(np.gradient(p,axis=1),np.gradient(p,axis=0))
        surface(p,np.tile([color(c),color(shine)],(len(t),1)),n*np.sign(np.mean(n[:,:,2])))

def blossom(o,r,c):
    for a in angles(5,pi/2):
        bead(o+radial(a)*r*.52,(r*.52,r*.35,r*.26),c,8,a)
    bead(o+Z*r*.24,r*.39,'ffbf31*',10)

def moon(o,r,c,edge):
    a=np.linspace(1.15,tau-1.15,20)
    q=np.linspace(tau-1.68,1.68,16)
    outline=[(r*cos(t),r*sin(t)) for t in a]+[(r*(.5+.89*cos(t)),r*.904*sin(t)) for t in q]
    with frame(o):
        plate(outline,0,.026,c,edge)
        star((r*.46,0,.009),r*.43,4,edge,c,.39)

def bolt(o,r,c,edge):
    with frame(o):
        plate(np.array([(-.06,1),(.56,1),(.12,.18),(.55,.18),(-.43,-1),(-.13,-.16),(-.58,-.16)])*r,0,.021,c,edge)

def crest(id,r,c):
    """Insignia on the outward (+Z) face of a buckle or axle bearing."""
    if id==0:
        star((0,0,.017),r,8,c.edge,c.light,.59)
        bead((0,0,.035),(.44*r,.44*r,.023),c.gem+'*',12)
    elif id==1:
        moon((0,0,.02),r,c.gem,c.light)
    elif id==2:
        blossom(np.array([0,0,.015]),r,c.gem)
    elif id==3:
        for a in angles(6):
            d=radial(a)
            tube([.04*r*d+.019*Z,.94*r*d+.019*Z],.12*r,c.light,6)
            for s in sides:
                tube([.45*r*d+.019*Z,.82*r*radial(a+.36*s)+.019*Z],.08*r,c.edge,5)
        bead((0,0,.03),r*.31,c.gem+'*',8)
    elif id==4:
        bolt((0,0,.025),r,c.gem+'*',c.light)
    elif id==5:
        for s in sides:
            leaf([0,-.8*r,.016],[s*.76*r,.59*r,.033],.43*r,c.edge,c.light,sway=-s*.15*r)
        leaf([0,-.79*r,.035],[.13*r,r,.043],.45*r,c.gem,c.light,sway=.13*r)
    elif id==6:
        star((0,0,.014),r,5,c.light,c.edge)
        bead((0,0,.039),r*.32,c.gem+'*',8)
    else:
        plate(np.array([(-.82,-.55),(-.99,.45),(-.4,.04),(0,.89),(.4,.04),(.99,.45),(.82,-.55)])*r,.02,.028,c.edge,c.light)
        block((0,-.73*r,.017),(1.54*r,.15*r,.029),c.light)
        bead((0,0,.044),(.18*r,.26*r,.014),c.gem+'*',10)
