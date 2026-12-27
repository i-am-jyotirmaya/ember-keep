from sculpt import *
from heads import pigments
import sculpt
import hide

# Station = projected spine, depth, horizontal and sagittal radii.
spines={
'Cinder':[(680,248,-126,44,52),(696,314,-104,84,102),(712,386,-47,113,112),
(737,460,0,157,126),(722,539,12,142,122),(701,617,28,104,91),(681,697,44,82,76),(695,770,55,53,50),(734,802,70,10,8)],
'Glacia':[(743,274,-153,34,45),(785,320,-115,55,62),(816,371,-72,50,58),(794,428,-41,50,54),
(750,488,-14,86,75),(710,546,13,86,79),(679,608,35,70,64),(652,663,54,52,50),(611,696,70,16,17)],
'Vesper':[(736,336,-138,41,42),(759,393,-98,67,64),(752,454,-60,61,60),(731,517,-13,103,85),
(702,568,5,111,94),(674,635,23,76,71),(655,696,42,51,53),(656,749,53,39,42),(664,788,67,12,12)],
'Volta':[(710,270,-129,42,40),(719,338,-85,81,67),(749,402,-51,77,63),(738,463,-4,124,81),
(726,519,13,96,75),(700,576,39,60,54),(693,633,51,37,39),(709,677,72,15,12)]}
plates={'Cinder':['551426','b54419','f28b28','ffc669'],'Glacia':['244e94','6b9cda','b8e3ff','ffffff'],
        'Vesper':['301039','772359','bb437f','ff83b8'],'Volta':['733311','cf7307','fbc118','fff065']}

def body(name):
    c1,c2,c3,c4,c5,*_=pigments[name]
    red,ice,bat,bolt=[name==k for k in spines]
    # Add volume around the ribs and neck, tapering back to the same pivots.
    gain={'Cinder':.075,'Glacia':.115,'Vesper':.10,'Volta':.105}[name]
    fullness=(.16,.62,1.,1.,1.,.91,.64,.28,0.)
    stations=[(x,y,z,w*(1+gain*f),d*(1+.74*gain*f))
              for (x,y,z,w,d),f in zip(spines[name],fullness)]
    core=path(*(a[:3] for a in stations))
    part('Scales',P(*stations[4][:3]),None)
    def skin(k,a,r=1):
        t=k/(len(stations)-1)
        w,d=[curve([q[j] for q in stations],t) for j in [3,4]]
        return curve(core,t)+V((r*w*sin(a),-r*d*cos(a),0))
    rings=[]
    pal=[c1,c2,c3] if not bolt else hide.HIDES[name][:3]
    for i in range(3*(len(stations)-1)+1):
        rings.append([sculpt.g.add(skin(i/3,j*pi/9),tint(ramp(pal,.46+.32*cos(j*pi/9)),1+.07*sin(j*2+i))) for j in range(18)])
    sculpt.g.solid(rings)
    # Rippling scale rows follow the change in width from neck to haunches.
    count=19 if red else 17
    dk=(len(stations)-1.8)/count
    for s in (-1,1):
        for j in range(9):
            for i in range(count):
                k=.27+(i+.37*(j%2))*dk
                a=(.53+j*.302+.055*sin(i*2.67+j*6))*s
                r=curve([q[3] for q in stations],k/(len(stations)-1))
                u=skin(k+.22,a+s*.047)-skin(k-.22,a-s*.038)
                v=skin(k,a+.13)-skin(k,a-.13)
                normal=unit(u.cross(v))
                o=skin(k,a,.966)
                hide.scale(o,u,normal,min(u.length*dk*4.36,r*1.52),v.length*.82,r*.118,
                           hide.HIDES[name],j*9+i*29+s,.91)
    # A series of interleaved chevrons keeps the belly narrow and the shoulders high.
    step=.58 if red else .65 if ice else .69
    for j in range(round((len(stations)-2.0)/step)):
        k=.74+step*j
        def scute(delta,a,r): return skin(k+delta*step,a,r)
        # Continuous ridged keel with a narrow bevel along each V.
        rows=[]
        for y,depth,m in [(-.61,.98,.03),(-.15,1.13,.25),(.69,1.30,.90),(.83,1.28,1.),(.93,1.13,.23),(.80,.82,.05)]:
            row=[]
            for a in (-1,-.87,-.29,-.055,0,.055,.29,.87,1):
                span=.69 if red or ice else .73
                pos=scute(y-abs(a)**1.41*(1.29 if red else 1.07),a*span,1.02+(depth-1.02)*(1-.86*abs(a)))
                pos.y-=max(0,.29-abs(a))*49
                if a==0: pos.z-=2.2
                row.append(sculpt.g.add(pos,tint(ramp(plates[name],m),.86+.18*(a<=0)+.09*(a==0))))
            rows.append(row)
        for a,b in zip(rows,rows[1:]+rows[:1]):
            for u in range(len(a)-1):sculpt.g.f.append((a[u],a[u+1],b[u+1],b[u]))
        for end in (0,-1): sculpt.g.f.append(tuple(r[end] for r in rows))
        for s in [-1,1]:
            if k<3.0:
                o=skin(k,1.95*s)
                blade([o+UP*6+V((-s*22,-10,0)),o+V((s*18,10,9)),o+V((s*56,45,-42))],27,
                      [c1,c3,c4] if not bolt else pal)
    for j in range(7):
        o=skin(.75+j*.75,pi,.81)
        blade([o-UP*12,o+V((0,28,13)),o+V((0,66,51))],24 if red else 13,
              [c1,c2,c3] if not bolt else pal,RIGHT,.7)
    if red:
        # Spurred haunches are attached to the Scales object as in the original rig.
        for s in (-1,1):
            x=685+98*s
            p=path((681+43*s,649,43),(x,710,28),(x+32*s,749,-1),(x+12*s,782,54),
                   (x-15,810+48*(s>0),42),(x-41,829+42*(s>0),-5))
            sweep(p,[43,59,47,28,22,24],[c1,c3,c2,c1,c3,c2],12,1.08,2)
            hide.rows(p,[43,59,47,28,22,24],hide.HIDES[name],10,9)
            for j in range(3):
                o=p[1]+V((s*28,-44,-16*j))
                blade([o+UP*34,o+RIGHT*s*11,o+V((s*18,-11,-50))],32,[c2,c3,c4])
                digit(p[-1]+RIGHT*(j-1)*17,9,(j-1)*4-6,40+6*(j==1),[c1,c3,c2])
    tail(name)

def digit(o,r,bend,length,pal,gold=False,ice=False):
    p=o+V((bend*.54,-r*1.21,-r*1.18))
    sweep([o+V((0,16,11)),o,p,lerp(p,p+V((0,-1,-1)),4)],[r*.81,r*1.14,r*.89,r*.52],pal,9,.98)
    sweep([p+UP*5,p+V((bend*.48,-.24*length,-.32*length)),p+V((bend*.4,-.36*length,-.71*length)),
           p+V((-bend*.54,-.35*length,-length))],[r*.92,r*.77,r*.44,0],
           ['b46007','ffbf0a','fff784'] if gold else ['24416a','9cc1ec','ffffff'] if ice else ['9a6956','f4cb97','fff1d3'],9,.93,2)

def arms(name):
    c1,c2,c3,c4,c5,*_=pigments[name]
    red,ice,bat,bolt=[name==k for k in spines]
    for s,label in [(-1,'Left'),(1,'Right')]:
        if red:
            coords=([(613,466,-13),(544,511,-46),(472,554,-70),(417,595,-142),(372,635,-211),(341,667,-270)]
                if s<0 else [(848,457,-15),(940,511,-32),(1036,558,-21),(1054,602,-95),(1020,613,-166),(996,616,-208)])
            rr=[57,50,39,42,28,44] if s<0 else [55,49,35,35,26,36]
        elif ice:
            coords=([(666,524,-12),(631,541,-11),(582,579,5),(609,596,-36),(620,620,-79),(632,632,-104)]
                if s<0 else [(794,512,-13),(830,537,-8),(867,578,9),(853,606,-33),(825,621,-81),(803,640,-102)])
            rr=[29,26,19,18,12,21]
        elif bat:
            coords=([(659,553,-20),(602,593,-7),(552,617,16),(510,575,-58),(453,608,-146),(422,631,-197)]
                if s<0 else [(783,536,-28),(863,558,-11),(970,607,-8),(925,641,-75),(875,657,-115),(846,679,-157)])
            rr=[32,28,24,24,14,29]
        else:
            coords=([(643,462,-13),(599,481,-5),(542,486,21),(504,514,-14),(471,543,-54),(459,566,-97)]
                if s<0 else [(806,460,-10),(861,482,10),(932,527,21),(955,551,-18),(968,580,-64),(957,598,-110)])
            rr=[34,29,22,24,16,26]
        rr=[r*f for r,f in zip(rr,(1.085,1.09,1.07,1.065,1.045,1.02))]
        p=path(*coords)
        part('Talons '+label,p[0])
        pal=[c1,c2,c3,c2,c3,c2] if not bolt else ['0a1b61','123fad','175fd2','0f3293','1d73e7','15399d']
        sweep(p,rr,pal,12,1,2,exp=.9,ridge=.10)
        hide.rows(p,rr,hide.HIDES[name],15,9,flared=.93)
        light=[c2,c3,c4]
        for j in range(4):
            t=.072+j*.071
            o=curve(p,t)
            r=curve(rr,t)
            u=unit(curve(p,t+.04)-curve(p,t-.04))
            n=unit(UP-u*UP.dot(u)+FRONT*.5)
            hide.scale(o+n*r*.96,u,n,r*1.99,r*.62,r*.45,hide.GOLD if bolt else hide.HIDES[name],j,1.63)
        if bolt:
            hide.rows(p,rr,hide.GOLD,6,5,back=False,end=.35,depth=1.13,width=.71)
        palm=p[-1]
        if red:
            fingers=[(-55,17,-25,58),(-6,24,-14,72),(55,4,24,61)] if s<0 else [(-45,11,-16,49),(1,19,19,60),(39,10,23,51)]
        elif ice:
            fingers=[(-26,4,-9,39),(0,9,-1,44),(24,2,14,34)]
        elif bat:
            fingers=[(-58,8,-24,48),(-10,19,-17,60),(52,11,20,43)]
        else:
            fingers=[(-19,12,-31,68),(32,4,29,56)]
        for j,(dx,dy,angle,len_) in enumerate(fingers):
            r=(19 if s<0 else 16) if red else 9 if ice else 13 if bat else 14
            o=palm+V((dx,-r*1.2,-dy))
            mid=lerp(palm,o,.62)+UP*r*.5
            sweep([palm+UP*3,mid,o],[r*1.34,r*1.23,r],pal,10,1.12,2)
            blade([palm+FRONT*r,mid+FRONT*r,o+FRONT*r+UP*4],r*.72,light if not bolt else pal[:3],d=.67)
            if red:
                blade([mid+FRONT*r,o+FRONT*r,o+V((angle*.42,-r*1.7,-r*1.1))],r*.94,[c2,c3,c4],d=.55)
            tip=o+V((angle*.54,-r*1.21,-r*1.18))
            hide.rows([palm,mid,o,tip],[r*1.37,r*1.25,r,r*.97],hide.HIDES[name],5,6,
                      length=1.86,back=False,flared=.11)
            digit(o,r,angle,len_,pal,bolt,ice)

def tail(name):
    c1,c2,c3,c4,c5,*_=pigments[name]
    red,ice,bat,bolt=[name==k for k in spines]
    if red:
        axis=path((683,702,55),(759,762,101),(889,836,143),(1032,858,166),(1163,822,149),(1266,733,72),(1324,655,-6))
        rr=[59,74,59,45,33,23,22]
    elif ice:
        axis=path((676,631,48),(583,694,94),(489,760,150),(482,843,176),(588,899,142),
                  (737,870,80),(866,810,41),(993,787,6))
        rr=[47,58,51,46,37,27,18,10]
    elif bat:
        axis=path((654,704,49),(685,815,90),(779,893,145),(907,911,192),(1037,873,178),
                  (1121,744,108),(1189,612,58),(1283,551,13),(1357,567,-24))
        rr=[44,52,47,44,37,30,24,22,17]
    else:
        axis=path((694,606,54),(724,669,90),(791,724,118))
        rr=[39,32,19]
    rr=[r*(1+.06*max(0,1-i/3)) for i,r in enumerate(rr)]
    part('Spade',axis[0])
    sweep(axis,rr,[c2,c3,c2,c1] if not bolt else hide.HIDES[name][:3],12,.98,4)
    hide.rows(axis,rr,hide.HIDES[name],7 if bolt else 31,9,advance=.7,flared=.73)
    if bolt:
        for k in range(2):
            line=path(*([(744,692,92),(808,734,126),(971,779,146),(1174,752,128),(1323,648,48),(1330,564,-2),(1274,514,-44)]
                        if k==0 else [(744,692,94),(809,750,112),(862,839,123),(801,898,90),(643,899,54),(481,837,-2),(360,800,-52)]))
            sweep(line,[22,16,12,11,10,8,7],['0a2272','1445b3','1865d3','0d3291'],10,.94,5)
            hide.rows(line,[22,16,12,11,10,8,7],hide.HIDES[name],38,6,back=False)
            sweep([o+FRONT*j for o,j in zip(line,[19,14,11,10,9,7,5])],[.8,1.5,2,2,1.6,1.5,2],['d5830b','ffe91e','fff460'],6,.85,5)
            u=unit(line[-1]-line[-2])
            v=unit(u.cross(FRONT))
            gold=hide.GOLD
            tip=line[-1]+u*92
            blade([lerp(line[-2],line[-1],.47),line[-1],tip],[7,20,0],gold,d=.79)
            for s in (-1,1):
                blade([tip-u*29,line[-1]+v*s*19,line[-1]-u*60+v*s*40],15,gold,d=.74)
        return
    # Ridges flow with the tail in 3D. The exposed edge tips follow the bend.
    def frame(t):
        q=curve(axis,t)
        u=unit(curve(axis,t+.003)-curve(axis,t-.003))
        v=unit(FRONT.cross(u))
        n=unit(u.cross(v))
        return q,u,v,n,curve(rr,t)
    if ice:
        for j in range(12):
            t=j/13
            a,u,v,n,r=frame(t)
            for s in [-1,1]:
                b,_,v2,n2,r2=frame(t+.096)
                d,_,v3,n3,r3=frame(t+.173)
                blade([a+n*r*.55,b+v2*r2*.61*s+n2*r2*.62,d+v3*r3*1.57*s+n3*r3*.85],
                      r*.65,[c2,'6ec1fc','fcffff'] if s>0 else ['142c68','3468bb','cbefff'],d=.43,steps=2)
        for j in range(7):
            t=j/8.3
            a,u,v,n,r=frame(t)
            b,_,v2,n2,r2=frame(t+.082)
            d,_,v3,n3,r3=frame(t+.175)
            blade([a+n*r*.82,b+v2*r2*.09+n2*r2*1.13,d+v3*r3*.60+n3*r3*1.21],
                  r*.63,['29599e','6db5ef','d2eeff'],d=.37,steps=2)
        for j,(x,y) in enumerate([(1307,728),(1331,834),(1254,889),(1105,881)]):
            blade([P(912,799,22),P(1006,784,6-j*4),P(1138-j*20,718+j*39,12-j*14),P(x,y,72-j*25)],
                  [8,17,29 if j<3 else 18,0],['184591','47a0e7','adf1ff','fbffff'],steps=3,plume=True)
        return
    count=12 if red else 16
    for j in range(count):
        t=(j+.32)/count
        o,u,v,n,r=frame(t)
        size=(1.46 if red else 2.28)*r
        blade([o+v*.45*r,o+v*r,o+u*size+v*(r+size*(.68 if red else .44))],r*.71,
              ['4b0e25','aa1827','f04933'] if red else [c1,c3,c4],d=.77)
        for side in [-1,1]:
            blade([o-u*.85*r+v*side*.27*r+n*r*.64,o+v*.41*r*side+n*r*.9,
                   o+u*size+v*side*r*.93+n*r*.7],r*.6,
                  [c1,c3,c4] if side==1 else [c1,c2,c3],d=.50)
    if red:
        o=axis[-1]
        jewel(o,RIGHT*68,UP*66,FRONT*65,['c33714','ff5b1a','ffaf47'],10)
        for j in range(7):
            a=2*pi*j/7
            v=RIGHT*cos(a)+UP*sin(a)
            blade([o+v*13,o+v*54+FRONT*16,o+v*(93+12*sin(8*j))],37,['221921','533934','956b51'],d=.95,n=6)
        for j in range(3):
            v=RIGHT*cos(2*pi*j/3)+UP*sin(2*pi*j/3)
            o1=o+v*36+FRONT*51
            jewel(o1,RIGHT*32,UP*31,FRONT*35,['331f1a','5b3a33','805644'],5)
    else:
        sweep(path((1311,559,3),(1369,591,-34),(1400,651,-57),(1391,714,-77),(1320,787,-82)),
              [13,32,32,20,0],['250e3d','681882','af38da','fe81f3'],10,.48,3,ridge=.6)
        for i in range(3):
            blade(path((1230+i*42,579,-i*19),(1293+i*40,536+i*26,-i*18),(1367+i*44,504+i*49,-i*15)),24,[c1,c3,c4])
