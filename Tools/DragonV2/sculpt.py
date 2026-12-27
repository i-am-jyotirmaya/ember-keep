"""Geometry helpers. Author in a front-view design grid with depth in the same units."""
import bpy, bmesh, sys
LIGHT = '--light' in sys.argv
from mathutils import Vector as V, Matrix
from math import sin, cos, pi, sqrt, radians, copysign
from functools import lru_cache

FRONT, UP, RIGHT = V((0,-1,0)), V((0,0,1)), V((1,0,0))
SCALE=150.
def P(x,y,d=0): return V((x-768,d,512-y))
def path(*points): return [P(*p) for p in points]
def unit(a): return a.normalized()
def lerp(a,b,t): return a*(1-t)+b*t
@lru_cache(None)
def rgb(h): return V(bytes.fromhex(h))
def color(c): return rgb(c) if isinstance(c,str) else c
def tint(c,v): return color(c)*v
def ramp(p,t):
    if isinstance(p,(str,V)): return color(p)
    u=max(0.,min(1.,t))*(len(p)-1)
    i=min(int(u),len(p)-2)
    return lerp(color(p[i]),color(p[i+1]),u-i)

def curve(p,t):
    u=max(0,min(1,t))*(len(p)-1)
    i=min(int(u),len(p)-2)
    f=u-i
    a,b,c,d=p[max(i-1,0)],p[i],p[i+1],p[min(i+2,len(p)-1)]
    return b+((c-a)+(a*2-b*5+c*4-d+(b*3-a-c*3+d)*f)*f)*(.5*f)
def sample(p,n): return [curve(p,k/n) for k in range(n+1)]

class Part:
    def __init__(self,name,pivot,parent,angle):
        self.name,self.pivot,self.parent,self.angle=name,pivot,parent,angle
        self.p=[]; self.c=[]; self.f=[]; self.uv=[]
    def add(self,pos,c,uv=None):
        self.uv.append(uv)
        self.p.append(pos)
        self.c.append(color(c))
        return len(self.p)-1
    def join(self,a,b):
        for i in range(max(len(a),len(b))):
            j=(i+1)%len(a); k=(i+1)%len(b)
            if len(a)==1: self.f.append((a[0],b[k],b[i]))
            elif len(b)==1: self.f.append((a[i],a[j],b[0]))
            else: self.f.append((a[i],a[j],b[k],b[i]))
    def solid(self,rings):
        for a,b in zip(rings,rings[1:]): self.join(a,b)
        for r,rev in [(rings[0],True),(rings[-1],False)]:
            if len(r)>1:
                m=self.add(sum((self.p[i] for i in r),V())/len(r),
                           sum((self.c[i] for i in r),V())/len(r))
                self.join([m],r) if rev else self.join(r,[m])

def start():
    global parts
    parts={}
    return parts
def part(name,pivot=None,parent='Scales',angle=0):
    global g
    if name not in parts: parts[name]=Part(name,pivot,parent,angle)
    g=parts[name]

def sweep(p,r,c,n=10,depth=1.,steps=1,face=FRONT,exp=1.,ridge=.0,paint=None,plume=False):
    """Transport an elliptical or ridged section along a spatial spine."""
    if isinstance(r,(float,int)): r=[r]*len(p)
    if LIGHT:
        n=min(n,8 if plume else 7)
        steps=2 if plume else max(1,steps-1)
    length=(len(p)-1)*steps
    q=sample(p,length)
    rings=[]
    last=None
    for i,o in enumerate(q):
        t=i/length
        w=max(.04,curve(r,t))
        if (i==0 and r[0]==0) or (i==length and r[-1]==0):
            rings.append([g.add(o,ramp(c,t),(.506+.485*t,.138) if plume else None)])
            continue
        tangent=unit(q[min(i+1,length)]-q[max(i-1,0)])
        u=face.cross(tangent)
        if u.length<.08: u=last if last is not None else RIGHT
        if last is not None and u.dot(last)<0: u=-u
        if last is not None and u.length<.35: u=last
        v=unit(tangent.cross(u))
        u=unit(v.cross(tangent))
        last=u
        ring=[]
        d=curve(depth,t) if isinstance(depth,list) else depth
        for j in range(n):
            a=2*pi*j/n
            x,y=cos(a),sin(a)
            dx=copysign(abs(x)**exp,x)
            dy=copysign(abs(y)**exp,y)*(1+ridge*abs(y)**8)
            co=o+(u*dx+v*(d*dy))*w
            pigment=paint(t,x,y) if paint else tint(ramp(c,t),(.88+.13*y+.10*x+ridge*(.69*abs(y)**8-.24*abs(x))))
            ring.append(g.add(co,pigment,(.506+.485*t,.138+.128*x) if plume else None))
        rings.append(ring)
    g.solid(rings)

def blade(p,w,c,face=FRONT,d=.38,n=8,steps=1,plume=False):
    radii={3:[.30,1,0],4:[.27,.92,.72,0],5:[.23,.84,1,.55,0],6:[.2,.69,1,.8,.42,0]}
    widths=[r*w for r in radii[len(p)]] if isinstance(w,(int,float)) else w
    sweep(p,widths,c,n,d,steps,face,1.29,.42,plume=plume)

def jewel(o,u,v,b,c,n=10):
    """Convex closed lentil with a point at each pole."""
    rings=[[g.add(o-b,ramp(c,0))]]
    for k,(f,l) in enumerate([(1,0),(.84,.47),(.52,.83)]):
        rings.append([g.add(o+b*l+f*(u*cos(j*2*pi/n)+v*sin(j*2*pi/n)),
                            tint(ramp(c,k*.37),1+.12*sin(j*2*pi/n))) for j in range(n)])
    rings.append([g.add(o+b,ramp(c,1))])
    g.solid(rings)

def plate(poly,center,normal,h,c,bevel=.16,base=.18):
    """Thick scute with a bevel around a raised ridge."""
    n=unit(normal)
    rings=[[g.add(center-n*h*base,ramp(c,0))]]
    for s,r,f in [(.89,-base*.85,.05),(1,0,.35),(1-bevel,.46,.86)]:
        ring=[]
        for j,p in enumerate(poly):
            q=lerp(center,p,s)+n*(h*r)
            ring.append(g.add(q,tint(ramp(c,f),1+.07*sin(7*j))))
        rings.append(ring)
    rings.append([g.add(center+n*h,ramp(c,1))])
    g.solid(rings)

def web(grid,col,thick=2.,region=None):
    """Thin closed airfoil with a rolled leading edge. Grid runs span then chord."""
    rows=len(grid); cols=len(grid[0])
    def at(i,j): return grid[max(0,min(rows-1,i))][max(0,min(cols-1,j))]
    layers=[]
    for side in (1,-1):
        ids=[]
        for i,row in enumerate(grid):
            strip=[]
            for j,p in enumerate(row):
                a,b=i/(rows-1),j/(cols-1)
                normal=unit((at(i+1,j)-at(i-1,j)).cross(at(i,j+1)-at(i,j-1)))
                if normal.dot(FRONT)<0: normal=-normal
                uv=None
                if region is not None:
                    u=1-b if region%2 else b
                    uv=((.505 if region==10 else .005)+.49*a,.505+.49*u)
                strip.append(g.add(p+normal*(side*thick*(.58+.42*sin(pi*b))),tint(col(a,b),1 if side==1 else .84),uv))
            ids.append(strip)
        for a,b in zip(ids,ids[1:]):
            for j in range(cols-1): g.f.append((a[j],a[j+1],b[j+1],b[j]))
        layers.append(ids[0]+[row[-1] for row in ids[1:]]+ids[-1][-2::-1]+[row[0] for row in ids[-2:0:-1]])
    g.join(*layers)
