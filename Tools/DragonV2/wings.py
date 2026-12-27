from sculpt import *
import hide

def wings(name):
    for s,label in [(-1,'Left'),(1,'Right')]:
        cx={'Cinder':761,'Glacia':729,'Vesper':739,'Volta':718}[name]
        def W(x,y,d=0):
            if s<0:
                t=max(0,min(1,(x-cx)/(1520-cx)))
                if name=='Vesper': y+=21*t+17*sin(pi*t)
                if name=='Glacia': y+=22*t
                if name=='Volta': y+=13*t
                x=cx-(x-cx)*(cx-32)/(1520-cx)
            return P(x,y,d+32)
        def arc(*p): return [W(*v) for v in p]
        root={'Cinder':(850,468,-4),'Vesper':(808,524,0),'Glacia':(774,517,-5),'Volta':(775,470,-5)}[name]
        part("Wing "+label,W(*root))
        if name in ('Cinder','Vesper'):
            red=name=='Cinder'
            if red:
                shoulder=arc(root,(957,360,42),(1072,298,39),(1140,217,7))
                ribs=[
                    [(1140,212,3),(1252,94,42),(1356,56,53),(1460,50,70)],
                    [(1144,222,3),(1284,148,43),(1413,175,66),(1509,240,89)],
                    [(1144,229,3),(1299,228,55),(1400,287,80),(1498,480,110)],
                    [(1138,236,3),(1222,315,60),(1260,428,96),(1279,537,115)],
                    [(1132,241,3),(1132,329,69),(1110,428,109),(1070,494,135)],
                    [(1126,242,3),(1067,342,69),(961,448,109),(846,545,80)]]
                bone=['500b25','be1727','a81727','63101f']
                webc=['7c0c24','d52a18','ff7416','ffbe33']
                notch=[64,92,98,71,64]
            else:
                shoulder=arc(root,(904,448,50),(949,320,44),(971,188,-2))
                ribs=[
                    [(969,186,0),(1101,92,25),(1302,47,48),(1510,109,81)],
                    [(972,194,0),(1130,170,35),(1335,210,86),(1476,371,119)],
                    [(974,201,0),(1118,263,46),(1230,360,78),(1325,525,123)],
                    [(975,209,0),(1030,335,51),(1081,449,80),(1110,580,110)],
                    [(969,213,0),(956,335,57),(892,465,98),(852,559,94)]]
                bone=['200b3c','752580','551867','2a0a47']
                webc=['450d46','9c145d','ee237a','ff5e99']
                notch=[92,112,118,92]
            paths=[arc(*rib) for rib in ribs]
            for k,(a,b) in enumerate(zip(paths,paths[1:])):
                grid=[]
                chord=14 if LIGHT else 28 if red else 26
                span=9 if LIGHT else 14
                for i in range(span+1):
                    t=.03+.97*i/span
                    A,B=curve(a,t),curve(b,t)
                    strip=[]
                    for j in range(chord+1):
                        f=j/chord
                        q=lerp(A,B,f)
                        cut=sin(pi*f)**(.75 if red else .64)*notch[k]
                        cut+=sin(pi*f)*(sin(56*f+5*k)+.75*sin(147*f+2*k))*(6.5 if red else 3.2)
                        q+=unit(shoulder[-1]-q)*cut*t**3
                        q.y+=(sin(pi*f)*46+3*sin(16*f)*sin(pi*f))*sin(t*pi*.86)
                        strip.append(q)
                    grid.append(strip)
                def membrane(t,f):
                    light=.53+.54*sin(pi*f)**.43
                    pigment=ramp(webc,min(1,t**1.6*.95+(.07*k if red else .0)))
                    return tint(pigment,light*(1.03+.035*t+.08*sin(f*16+t*4)))
                web(grid,membrane,1.1,region=k)
            for k,p in enumerate(paths):
                w=22 if k==0 else (15 if red else 13)
                sweep(p,[w,w*.75,w*.38,0],bone,10,.88,4,ridge=.3)
                if red or k<=2:
                    hide.rows(p,[w,w*.75,w*.38,1],hide.HIDES[name],15 if k==0 else 12,6,
                              start=.055,end=.86,depth=.85,back=False)
                blade([p[0]+FRONT*w*.77,curve(p,.43)+FRONT*w*.86,curve(p,.8)+FRONT*w*.37,p[-1]],w*.25,
                      ['460d1f','d32e25','ff9442'] if red else ['28113c','752571','db6aa5'])
            sweep(shoulder,[44,32,23,24] if red else [28,22,16,18],bone,12,1.,2,ridge=.12)
            hide.rows(shoulder,[44,32,23,24] if red else [28,22,16,18],hide.HIDES[name],15,8,back=True)
            wrist=shoulder[-1]
            for a in [0,.5]:
                v=curve(shoulder,.76+a*.18)
                blade([v+FRONT*13,wrist+FRONT*(18+a*19),curve(paths[0],.14)+FRONT*10],
                      28 if red else 16,[bone[0],bone[1],bone[2]])
            if red:
                sweep(arc((1163,212,-4),(1139,224,-22),(1106,206,-31),(1090,167,-42),(1100,122,-37)),
                      [20,31,26,17,0],['3f1023','951421','b82d25','ffa963'],10,1,2)
            else:
                sweep(arc((992,189,0),(968,176,-12),(948,186,-22),(936,202,-28),(942,245,-32)),
                      [13,21,16,11,0],['2b0837','903284','5a124e','fa6da6'],9,1,2)
        elif name=='Glacia':
            # The longer primary feathers lie behind the shorter coverts.
            shoulder=arc(root,(900,445,43),(955,362,28),(1040,266,38))
            sweep(shoulder,[40,36,32,0],['194077','87bdee','e1fcff'],10,1,3)
            for layer,(count,fall,reach,wide) in enumerate([(12,0,1,52),(11,46,.73,43),(10,93,.48,34),(8,130,.27,26)]):
                for k in range(count):
                    t=k/(count-1)
                    angle=radians(47-105*t)
                    top=curve(arc((968,320,66),(1004,381,94),(957,450,100),(847,515,88)),t)
                    end=curve(arc((1351,48,99),(1489,211,148),(1467,358,194),(1312,548,186),(1103,622,150)),t)
                    start=top+(W(812,493,40)-top)*(.31+.082*layer)
                    end=lerp(top,end,reach)
                    end.z+=(1 if k%2 else -1)*10
                    end.x-=s*fall*.37
                    shift=FRONT*(layer*27+k*2.2)
                    start+=shift*.65
                    end+=shift
                    middle=lerp(start,end,.47)+V((s*16,-14,-28))
                    palette=[['0c2864','1c62b8','4ca1f0','a0daff','ffffff'],
                             ['0b2a66','1b60b0','3ba3e9','88e3ff','ebfbff'],
                             ['102c70','285cb2','419adf','9be8ff'],
                             ['0a2872','244ea7','498ed4','b4e1ff']][layer]
                    w=wide*(.84+.24*sin(t*pi))
                    blade([start,lerp(start,middle,.53)+UP*5,middle,lerp(middle,end,.58)-UP*13,end],
                          [.06*w,.55*w,w,.54*w,0],palette,d=.156,n=12,steps=3,plume=True)
            for i in range(6):
                t=i/7
                o=curve(shoulder,t)+FRONT*(42+7*t)
                blade([o-UP*18,o+V((s*42,-5,28)),o+V((s*89,-5,90+24*t))],
                      27,['36538d','90b8ee','ffffff'],d=.58)
        else:
            # A swept manta wing with the lightning markings laid onto the camber.
            a=arc((772,469,7),(904,364,31),(1117,159,58),(1343,127,96),(1492,48,135))
            b=arc((789,518,9),(970,555,60),(1121,418,117),(1350,228,156),(1493,53,135))
            def skin(t,f):
                q=lerp(curve(a,t),curve(b,t),f)
                q.y+=sin(f*pi)*sin(pi*t)*44
                return q
            grid=[]
            span=26 if LIGHT else 44
            for i in range(span+1):
                t=i/span
                strip=[]
                for j in range(18):
                    f=j/17
                    p=skin(t,f)
                    if j>13:
                        p+=unit(skin(t,0)-p)*(3.2*sin(t*126)+4*sin(t*33))*((j-13)/4)**3
                    strip.append(p)
                grid.append(strip)
            web(grid,lambda t,f:tint("f1eeea",.86+.16*t+.04*sin(t*47)),1.4,region=10)
            gold=hide.GOLD
            rim=[skin(t,0)+FRONT*6 for t in [0,.20,.49,.55,.76,.9,1]]
            sweep(rim,[18,25,23,19,13,8,0],gold,10,.63,2,exp=.78,ridge=.26)
            hide.rows(rim,[18,25,23,19,13,8,1],hide.GOLD,31,7,end=.94,depth=.70,back=True)
            blade(arc(root,(901,345,8),(1022,267,16),(1117,156,43)),27,gold)
