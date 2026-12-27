"""Raised structures that catch light independently of paint and grain."""
import sculpt
from sculpt import *
from random import Random

HIDES={
 'Cinder':('530e23','a31526','db222d','fb4830','ff9862'),
 'Glacia':('162e67','356ec0','75bbef','bff2ff','ffffff'),
 'Vesper':('290d47','542074','923bb0','cb5ec0','ff9ad0'),
 'Volta':('081853','123eaa','1769df','429dff','96e4ff')}
GOLD=('854013','df8e0a','ffcd0c','ffe53b','fffbad')
EMBER=('2c1526','4d2230','7e4130','cd793b','ffce73')

def scale(o,u,n,length,w,h,pal,key=0,flare=.52):
    """A lapped shield with a buried heel, cambered side walls and a worn apical lip."""
    g=sculpt.g
    n=unit(n)
    side=unit(n.cross(u))
    fwd=unit(side.cross(n))
    if side.length<.3: return
    roll=sin(key*7.261+o.z*.18)
    bias=.098*roll
    tone=1.04+.086*sin(key*3.66+o.x*.26)+.035*cos(o.z*.58)
    length*=1+.09*roll
    w*=1+.055*cos(o.y+key)
    center=.245+.12*sin(key*4.27+o.z)
    base=.249+.114*cos(key*9.61-o.x)
    def push(t,x,z,v):
        q=o+fwd*(length*t)+side*w*(x+bias*t*2)+n*h*z
        uv=(center+t*min(.20,length*.0025),base+x*min(.117,w*.0024))
        return g.add(q,tint(ramp(pal,v),tone),uv)
    sections=[[push(-.52,0,-.48,.07)]]
    profiles=[(-.31,.71,.51,.27),(.012,1.,1.08,.53),(.303,.545,.84+flare*.66,.63)]
    if LIGHT:
        profiles=[(.048,1.,1.11,.54)]
    for t,b,rise,dye in profiles:
        ring=[]
        for a,r,c in [(-1,-.07,.28),(-.69,.82,.09),(.02,1.17,-.104),
                      (.64,.83,.015),(.99,-.12,.24),(0,-1.24,.36)]:
            tt=t-.136*abs(a)**1.31+roll*.026*a
            ring.append(push(tt,a*b,r*rise+.48*t,max(.035,dye-c)))
        sections.append(ring)
    sections.append([push(.675,0,flare*1.68+.31,.83)])
    g.solid(sections)

def rows(axis,rr,pal,count,files,start=.025,end=.982,length=1.97,depth=1.,width=1.21,flared=.56,
         back=True,phase=0,advance=.0):
    """Set roof-like rows around a curved joint without crossing its pivot."""
    step=(end-start)/count
    for j in range(files):
        for i in range(count):
            t=start+step*(i+.29+.43*(j%2)+.04*sin(i*13+j))
            o=curve(axis,t)
            a=curve(axis,t-step*.5)
            b=curve(axis,t+step*.5)
            u=unit(b-a)
            v=unit(FRONT.cross(u))
            if v.length<.1:v=unit(UP.cross(u))
            n=unit(u.cross(v))
            theta=2*pi*j/files+.058*sin(i*3+j*8)+advance*t
            if not back and cos(theta)<-.28:continue
            norm=unit(v*sin(theta)+n*cos(theta))
            radius=max(.1,curve(rr,t))
            offset=radius*(v*sin(theta)+n*(cos(theta)*depth))
            thick=min(radius*.35,max(.15*radius,1.8*radius/files))
            size=min(radius*2.44,(a-b).length*length)
            inset=.841 if LIGHT and sculpt.g.name.startswith('Talons') else .935
            scale(o+offset*inset,u+v*.142*sin(theta),norm,size,radius*pi/files*width,thick,pal,
                  i*91+j*7+phase,flared)

def faceplates(name,H,rot,L,B,T,lip,heights,width,section,gap):
    pal=GOLD if name=='Volta' else HIDES[name]
    # Place scales along the actual head profile, with smaller ones on the lips.
    def skin(t,a):
        h=T*section(t,heights)
        x=sin(a)
        z=cos(a)
        return H(L*t,width(t)*copysign(abs(x)**.76,x),lip(t)+h*(.21+.795*copysign(abs(z)**.86,z)))
    for j in range(-6,7):
        a=j*.253
        for i in range(16):
            t=.954-(i+.47*(j%2))*.070
            if abs(j)>=3 and .19<t<.545:continue
            if abs(j)>=3 and t>.847:continue
            o=skin(t,a)
            u=skin(t-.037,a)-skin(t+.037,a)
            n=rot@V((sin(a),-.19,cos(a)))
            if j==0: n=UP
            w=min(width(t),section(t,heights)*T)*.214+1.05
            scale(o,u,n,L*.117,w,max(3.6,w*.45),pal,i+j*17,.19 if t>.52 else .61)
    for s in [-1,1]:
        N=rot@V((s,0,0))
        for lower in [False,True]:
            part('Teeth' if lower else 'Crown')
            for j in range(2):
                for k in range(15):
                    t=.962-(k+.49*j)*.059
                    x=width(t)*(.875 if lower else .99)
                    z=lip(t)-(gap(t)+6+12*j if lower else -6-11*j)
                    if not lower and j==1 and t<.54:continue
                    o=H(t*(L-8 if lower else L),s*x,z)
                    u=H((t-.07)*L,s*width(t-.07),z+drop_step(t,lip))-H(t*L,s*width(t),z)
                    scale(o,u+UP*(2.1 if not lower else -1.5),N,L*.106,9.1 if lower else 10.1,
                          5.8,pal,71*j+k+16*lower,.18)
            # A single worn rostral plate, flanked by smaller labial scales.
            if s==1:
                end=L-8 if lower else L
                z=lip(1)-(gap(1)+11 if lower else -12)
                jewel(H(end-2,0,z),rot@RIGHT*width(1)*1.18,UP*(12 if lower else 14),
                      rot@FRONT*6,[pal[0],pal[1],pal[1],pal[2]],9)
                for f in (-1,1):
                    scale(H(end+2,f*width(1)*.27,z),rot@V((f*.62,.23,.41 if not lower else -.41)),
                          rot@V((f*.24,-1.,.07)),width(1)*1.08,9,3.8,pal,29+f,.12)
            for k in range(3):
                a=.42+.46*k
                d=width(.985)*(.84 if lower else .97)
                t=.996-.046*(1-cos(a))
                z=lip(t)-(gap(t)+11 if lower else -12)
                n=rot@V((s*sin(a),-cos(a),0))
                o=H(t*(L-8 if lower else L),d*s*sin(a),z)
                scale(o,rot@V((s*cos(a),sin(a),.18)),n,max(17,d*.78),
                      11 if lower else 13,6.5,pal,28+k,.22)
        part('Crown')
        # Volumetric nostril with a recessed bowl and an irregular rolled cartilage edge.
        t=.915
        h=T*section(t,heights)
        o=H(t*L,s*width(t)*.605,lip(t)+h*.91)
        normal=unit(rot@V((s*.55,-.40,.79)))
        u=unit(normal.cross(UP))
        v=unit(normal.cross(u))
        rings=[]
        g=sculpt.g
        for r,height,dye in [(1.04,-12,pal[1]),(1.15,4,pal[2]),(.98,12,pal[3]),(.78,13,pal[3]),
                             (.70,12,pal[1]),(.65,11,'2a1515'),(.47,8,'0d0609')]:
            ring=[]
            for j in range(18):
                a=j*pi/9
                p=o+u*(r*cos(a)*(23 if name=='Cinder' else 18))+v*(r*sin(a)*(15 if name=='Cinder' else 12))+normal*(height+1.25*cos(3*a))
                ring.append(g.add(p,dye))
            rings.append(ring)
        g.solid(rings)

def drop_step(t,lip):
    return lip(t-.07)-lip(t)

def eye(name,F,N,lens,iris,rim,side):
    g=sculpt.g
    # Curved sclera and iris share the same almond outline as the lids.
    rings=[[g.add(F(0,0,1),'1b141c',(.746,.386))]]
    n=24 if LIGHT else 48
    for r,z,dye in [(1.,8,rim),(.94,14,iris),(.80,17,iris),(.57,20,iris),(.34,21,iris),(.14,21.6,iris)]:
        ring=[]
        for i in range(n):
            a=i*2*pi/n
            x=r*cos(a)
            y=r*sin(a)*(1-.21*cos(a)**2)
            p=F(x*lens,y*lens*.528+x*3.6,z)
            ink=tint(dye,1.51-.22*y)
            ring.append(g.add(p,ink,(.75+.235*x,.387+.102*y)))
        rings.append(ring)
    rings.append([g.add(F(0,0,22),iris,(.75,.387))])
    g.solid(rings)

def orbit(name,F,N,lens):
    pal=GOLD if name=='Volta' else HIDES[name]
    for s in [-1,1]:
        ps=[]
        for i in range(17):
            x=-1+2*i/16
            z=s*sqrt(1-x*x)*(1-.18*x*x)
            ps.append(F(x*lens*1.07,z*lens*.57+3*x,11))
        sweep(ps,[2+3*sin(pi*i/16) for i in range(17)],[pal[0],pal[1],pal[2],pal[0]],7,1,1,N)
        for i in range(9):
            x=-.87+i*.231
            z=s*sqrt(max(0,1-x*x))*(1-.18*x*x)
            p=F(x*lens*1.09,z*lens*.57+2*x+s*6,9)
            scale(p,F(22,s*4,0)-F(0,0,0),N,21,5.2,4,pal,i+s*29)
    # Small scutes lie on the brow arch and broaden towards the cheek fan.
    for k in range(6):
        x=-26+19*k
        p=F(x,22+.35*x,19+.093*x-.0014*x*x)
        scale(p,F(31,14,1)-F(0,0,0),N,38+4*k,8+k,7.2,pal,17+k,.55)
    for j in range(3):
        for k in range(6):
            x=39+21*k+6*j
            p=F(x,10-j*15+.06*x,12-.116*x)
            scale(p,F(42,12-j*6,0)-F(0,0,0),N,43+4*k,11,7,pal,k*3+j,.80)

def horn(p,rr,seed):
    # Coils carry uneven growth furrows around, rather than bands laid on top.
    g=sculpt.g
    last=None
    rings=[]
    turns,sides=(56,10) if LIGHT else (100,19)
    for i in range(turns):
        t=i/turns
        o=curve(p,t)
        u=unit(curve(p,t+.002)-curve(p,t-.002))
        if last is None:last=unit(u.cross(FRONT))
        n=unit(u.cross(last))
        v=unit(n.cross(u))
        last=v
        ring=[]
        for k in range(sides):
            a=k*2*pi/sides
            w=13.5*t+.064*cos(5*a+17*t)+.13*sin(a*2-8*t)+.027*sin(18*a+seed)
            ledge=(.5+.5*cos(w*2*pi))**2.66
            r=curve(rr,t)*(.94+.193*ledge+.044*sin(5*a+t*4))
            tone=.104+.46*ledge+.138*sin(4*a+12*t)+.53*t**4
            pt=o+(n*cos(a)+v*sin(a))*r+u*(ledge*r*.122)
            ring.append(g.add(pt,ramp(EMBER,tone)))
        rings.append(ring)
    rings.append([g.add(p[-1],EMBER[-1])])
    g.solid(rings)
