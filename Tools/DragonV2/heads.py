from sculpt import *
import hide

# Upper lip at the hinge, nasal reach, tip drop, half-breadth, crown height, yaw.
forms={
'Cinder':((694,314,-192),346,24,92,109,43),
'Glacia':((747,305,-181),309,58,66,78,53),
'Vesper':((746,380,-171),302,70,68,81,42),
'Volta':((708,328,-173),346,50,78,84,49)}
# Deep shade, mid, sun side, edge, horn light, iris, iris rim
pigments={
'Cinder':('460c1e','961427','cf222a','f73c2d','ff9453','b65dff','480e67'),
'Glacia':('132e66','3773bc','85c0f7','cbefff','f9ffff','45ffff','176cac'),
'Vesper':('200d38','4d155f','822b96','b74caf','ed86d8','ff59a5','7c124f'),
'Volta':('232052','8b4a13','dc8c09','ffcf0a','ffec58','54fbff','0963aa')}

def skull(name):
    O,L,drop,B,T,degrees=forms[name]
    c1,c2,c3,c4,c5,iris,rim=pigments[name]
    origin=P(*O)
    yaw=-radians(degrees)
    rot=Matrix.Rotation(yaw,3,'Z')
    red,ice,bat,bolt=[name==n for n in forms]
    def H(l,w,z): return origin+rot@V((w,-l,z))
    def lip(t): return -drop*t+5*sin(pi*t)
    def gap(t): return (7+16*t if red else 5+10*t if ice else 5+13*t if bat else 5+14*t)
    levels=[-.32,-.21,0,.22,.39,.52,.69,.85,.94,1.]
    widths=[.14,.76,1.,.97,.87,.72,.55,.49,.48,.34] if red else [.14,.76,1,.95,.86,.68,.49,.415,.403,.249]
    if bat: widths[-2:]=[.45,.285]
    if bolt: widths[-2:]=[.47,.29]
    heights=[.23,.86,1.05,.99,.79,.57,.44,.42,.43,.32]
    def section(t,values):
        for i,b in enumerate(levels[1:]):
            if t<=b: return lerp(values[i],values[i+1],(t-levels[i])/(b-levels[i]))
        return values[-1]
    def width(t): return B*section(t,widths)
    # Polygonal cheeks, a flatter palate and a separate narrow movable mandible.
    part('Crown',origin,angle=yaw)
    import sculpt
    for lower in [False,True]:
        if lower: part('Teeth',H(25,0,-5),'Crown',yaw)
        rings=[]
        for t,w,h in zip(levels,widths,heights):
            x=w*B
            z=lip(t)
            if lower:
                x*=.89
                z-=gap(t)
                h=(.32 if red else .373)*T*(.88+.47*max(0,.5-t))
            else: h*=T
            ring=[]
            profile=[(0,-.055),(.63,-.041),(.9,0),(1,.16),(.99,.44),(.82,.76),(.5,.94),(0,1)]
            for k,(a,v) in enumerate(profile+ [(-a,v) for a,v in profile[-2:0:-1]]):
                co=H((t*(L-8) if lower else t*L)+max(0,t-.86)*(1-v)*17,x*a,z+(-1 if lower else 1)*h*v)
                shade=ramp(['260f1a','451b22',c2,c3,c3,c4],min(1,max(0,v+.17)))
                if bolt and v>.1: shade=tint(ramp(hide.GOLD,v),.85 if lower else 1)
                ring.append(sculpt.g.add(co,shade))
            rings.append(ring)
        sculpt.g.solid(rings)
        for s in [-1,1]:
            # Lip rim and dark gum
            line=[.09,.27,.45,.64,.82,.94,.995]
            edge=[H(t*(L-8 if lower else L),s*width(t)*(.79 if lower else .90),
                    lip(t)-gap(t)-3 if lower else lip(t)+3) for t in line]
            sweep(edge,[4,7,7,6,5,5,2], [c1,c2,c3,c4],8,.87)
            gum=[H(t*(L-8 if lower else L),s*width(t)*(.63 if lower else .75),lip(t)-gap(t) if lower else lip(t)) for t in line]
            sweep(gum,[3,5,5,5,5,4,1],['2b0c17','50172b','36132a'],7)
            # Interlocking teeth. Vesper's canines stand outside the closed jaw.
            count=12 if red else 13
            for k in range(count):
                t=.245+.706*(k+(.43 if lower else 0))/count
                big=bat and not lower and k==12
                h=(74 if big else gap(t)*(.75+.24*(k%3==0)+.19*sin(17*k)))
                if lower: h*=.83
                w=width(t)*(.807 if lower else .926)
                if big: w+=12
                l=t*(L-8 if lower else L)
                z=lip(t)-(gap(t)+3 if lower else -3)
                a=1 if lower else -1
                sweep([H(l,s*(w-6 if big else w),z-(13 if big else 4)*a),H(l+.035*h,s*(w+.05*h),z+.37*a*h),H(l-h*.19,s*(w+.12*h),z+a*h)],
                      [13 if big else (9.2 if red else 7.8),11 if big else 6,0],
                      ['854445','e7b888','fff2d1'] if not ice else ['67709b','c8deff','ffffff'],7,1,2 if big else 1)
        # The front incisors bridge the corner teeth across the end of the snout.
        count=5 if red else 3
        for j in range(count):
            t=.985 if red else .981
            w=width(t)*.69*(2*j/(count-1)-1)
            l=(L-8 if lower else L)*t
            z=lip(t)-gap(t)-3 if lower else lip(t)+3
            dy=(1 if lower else -1)*gap(t)*(.55+.15*(j%2==lower))
            sweep([H(l,w,z+(-4 if lower else 4)),H(l-1,w,z+dy*.5),H(l-6,w*.92,z+dy)],
                  [9 if red else 6,5 if red else 4,0],['7188bb','c7ddff','ffffff'] if ice else ['9a655f','f6dba7','fff3df'],7)
        if lower:
            sweep([H(-8,0,-22),H(.21*L,0,lip(.21)-gap(.21)),H(.52*L,0,lip(.52)-gap(.52)),
                   H(.81*L,0,lip(.81)-gap(.81)-1),H(.91*L,0,lip(.91)-gap(.91)-2)],
                  [.35*B,.59*B,.39*B,.25*B,0],['3e0b23','982840','cf5054'],12,.20,2,UP)
            for k in [-1,0,1]:
                blade([H(12,18*k,-10),H(50,24*k,-32),H(110,14*k,-57)],15,[c1,c2,c3],d=.58)
    part('Crown')
    sweep([H(-50,0,-22),H(21,0,-22),H(65,0,-15),H(124,0,lip(.41)-8)],
          [18,54,39,0],['2d1020','481324','1e0c1d'],12,.67,face=UP)
    hide.faceplates(name,H,rot,L,B,T,lip,heights,width,section,gap)
    # Central nasal ridge and nested forehead scales
    for j,(a,b) in enumerate([(.97,.55),(.68,.26),(.48,-.13),(.26,-.29)]):
        def bridge(f):
            t=lerp(a,b,f)
            return H(t*L,0,lip(t)+section(t,heights)*T-4+f*12)
        blade([bridge(f) for f in (0,.33,.7,1)], [3,8+j*3,10+j*4,0],
              [c2,c4,c5 if not bat else c3],UP,.34)
    for s in [-1,1]:
        def A(*p): return [H(l,w*s,z) for l,w,z in p]
        out=rot@unit(V((s,-.18,.05)))
        side=rot@V((s,0,0))
        # Long zygomatic plane protects the eye.
        eye=H(.39*L,.91*B*s,lip(.39)+T*.49)
        E=rot@unit(V((s*.56,1,.20)))
        N=unit(E.cross(UP))*s
        Z=unit(N.cross(E))*s
        def F(x,z,d=0): return eye+E*x+Z*z+N*d
        lens=35 if red or bolt else 32
        part('Crown')
        for j in range(3):
            base=lip(.36)+T*.29-j*15
            blade(A((.56*L,.56*B,base-6),(.30*L,B*.96,base+2),(.0,B*1.16,base+14),
                    (-.32*L-j*9,B*(1.47-.13*j),base+58-27*j)),
                  [4,16,19,0],[c1,c3,c4,c5] if not bolt else hide.GOLD,side,.58)
        def lens_shape(size,depth,palette):
            pts=[(-1,-.19),(-.57,-.39),(-.05,-.4),(.52,-.22),(1,.27),(.43,.38),(-.12,.35),(-.6,.18)]
            rings=[[sculpt.g.add(F(0,0,depth-8),palette[0])]]
            for scale,h,k in [(1,0,0),(.77,4,1),(.36,6,2)]:
                rings.append([sculpt.g.add(F(x*size*scale,z*size*scale,depth+h),tint(palette[k],.86-.32*z)) for x,z in pts])
            rings.append([sculpt.g.add(F(0,0,depth+7),palette[2])])
            sculpt.g.solid(rings)
        lens_shape(lens*1.35,4,['1b0d26','0f0c22','0c0a19'])
        part('Eyes',H(.39*L,0,lip(.39)+T*.49),'Crown',yaw)
        hide.eye(name,F,N,lens,iris,rim,s)
        jewel(F(-7,6,21.3),E*3.15,Z*2.6,N*2.4,['ecf7ff','ffffff','ffffff'],10)
        jewel(F(7,-7,21),E*1.6,Z*1.1,N*1.6,['8896af','b2bed2','edffff'],8)
        part('Crown')
        hide.orbit(name,F,N,lens)
        blade([F(-50,-3,5),F(-17,21,16),F(25,26,17),F(85,50,9),F(132,72,7)],
              [5,11,16,18,0],[c2,c3,c4,c5],N,.75)
        blade([F(-39,-10),F(-4,-22,9),F(34,-10,9),F(79,17,16)],
              [1,5,7,0],[c2,c3,c4],N,.64)
        if red:
            # Ram horn changes section along a faceted open coil. Ridges are growth rings.
            supply=A((-6,49,55),(-33,127,130),(-35,217,155),(-15,293,140),
                     (0,331,84),(6,313,21),(12,271,-2),(18,213,4),(13,187,47))
            radii=[54,49,44,40,37,30,24,15,0]
            hide.horn(supply,radii,s)
            for j in range(3):
                blade(A((99-j*34,20,66),(50-j*28,42,82),(-7-j*32,57,123-j*9)),20,
                      ['490f20','bc2223','f95633'],d=.7)
        if ice:
            # Irregular prismatic antler with a fork at each change of direction.
            stem=A((0,31,41),(-10,86,84),(-50,129,125),(-70,157,183),
                   (-121,190,204),(-152,217,234),(-166,242,272))
            glass=['173b88','2364db','54bcff','cfffff']
            sweep(stem,[20,17,13,11,8,5,0],glass,7,1.,2,ridge=.38)
            for j,branch in enumerate([[(16,107,119),(39,132,151),(42,143,174)],
                     [(-111,156,134),(-158,182,151),(-180,195,183)],
                     [(-47,165,211),(-14,165,222),(6,175,260)],
                     [(-112,193,239),(-82,201,260)]]):
                sweep([stem[[1,2,3,4][j]]]+A(*branch),([15,10,6,0] if j!=3 else [9,6,0]),glass,7,.95,2,ridge=.46)
            for j in range(3):
                blade(A((104,39,38-j*20),(4,69,55-j*21),(-67,94,62-j*28),(-155+j*12,105,99-j*54)),
                      [8,23,19,0],['2e58b6','90c6ff','ffffff'],out,.52)
            sweep(A((265,22,-25),(288,52,-35),(302,116,-55),(284 if s>0 else 292,202,-87),(243 if s>0 else 269,261,-77 if s>0 else -120),(208 if s>0 else 245,283,-39 if s>0 else -155)),
                  [5,5,4,3,2,0],['8394c9','fffce6','ffffff'],7,1,5)
        if bat:
            # A folded external ear. The pocket is sculpted between the outer rails.
            outside=A((28,26,57),(20,81,44),(0,159,141),(-15,189,248),(-46,204,348),
                      (9,140,267),(32,42,159))
            center=H(12,91*s,154)
            normal=unit(rot@V((s*.25,-.95,.07)))
            plate(outside,center,normal,23,['1b092e','531769','882380','8a1c55'],base=1.1)
            plate([lerp(center,p,.80)+normal*14 for p in outside],center+normal*23,normal,5,
                 ['350e39','8d184f','ed3579','760e57'],bevel=.35)
            for edge in [outside[1:5],[outside[0],outside[6],outside[5],outside[4]]]:
                sweep([p+normal*(10 if i<3 else 0) for i,p in enumerate(edge)],[19,16,10,0],['280e44','6d2284','dc77c7'],8,.85,2)
                hide.rows(edge,[18,14,11,2],hide.HIDES[name],13,5,end=.83,back=False)
            # Subcutaneous struts fork through each ear from its inner keel.
            for j in range(4):
                t=.21+.161*j
                end=lerp(outside[2],outside[3],t) if j<2 else lerp(outside[3],outside[4],t-.36)
                tip=lerp(center,end,.72)+normal*23
                base=lerp(center,outside[5],t*.92)+normal*27
                sweep([base-normal*7,lerp(base,tip,.36)+UP*6,lerp(base,tip,.68)-UP*6,tip-normal*7],
                      [2.8,2.5,1.5,0],['7a1046','f55088','9e1a65'],5,1,2)
            blade(A((2,58,30),(-39,122,69),(-102,143,151)),22,[c1,c3,c5])
        if bolt:
            for j,(l,w,z) in enumerate([(-147,148,215),(-215,201,122),(-119,210,36)]):
                blade(A((99,46,55-j*25),(33,71,70-j*17),(-33,w*.64,z*.71),
                        (l*.68,w*.78,z*.81),(l,w,z)),[10,23,25,16,0],
                      hide.GOLD,out,.60)
            blade(A((120,35,18),(0,89,1),(-56,136,1),(-108,182,31)),19,
                  hide.GOLD,out,.6)
    if bat or bolt:
        fw=unit(rot@V((0,-1,.41)))
        side=rot@RIGHT
        base=H(.35*L,0,T*.78+lip(.35))
        if bolt:
            blade([H(97,0,53),H(49,0,117),H(-3,0,173),H(-61,0,277)],
                  [23,31,21,0],hide.GOLD,side,.69)
        o=base+UP*(26 if bolt else 30)+fw*3
        Z=unit(side.cross(fw))*(-1)
        jewel(o,side*27,Z*46,fw*17,['552225','ec8d12','ffdd54'] if bat else ['9e6111','fcc529','fdda44'],6)
        jewel(o+fw*15,side*17,Z*33,fw*14,['cc5b1c','ffb930','fff689'] if bat else ['036a83','05cede','acffff'],4 if bat else 10)
    return H(L+5,0,lip(1)-gap(1)*.5)
