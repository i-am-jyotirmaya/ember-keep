"""Eight different bore jackets around the same firing line."""
from craft import *

def mortar(id,c):
    # At full recoil the breech nests between the trunnions. Keep it rounded.
    rows=[(-.239,.001,c.dark),(-.223,.115,c.body),(-.162,.206,c.face),(-.072,.262,c.body),
          (.02,.274,c.dark),(.141,.27,c.face)]
    if id==0: # riveted airship engine with a rolled trumpet bell
        rows+=[(.219,.28,c.body),(.342,.247,c.face),(.609,.196,c.dark),
               (.714,.21,c.face),(.809,.247,c.edge),(.884,.316,c.edge),(.925,.329,c.light),
               (.951,.321,c.edge),(.963,.298,c.light),(.965,.27,c.edge)]
    elif id==1: # bulbous observatory lantern with a narrow neck
        rows+=[(.218,.252,c.edge),(.313,.303,c.face),(.464,.348,c.body),(.532,.339,c.face),
               (.643,.287,c.body),(.694,.231,c.edge),(.781,.193,c.dark),(.843,.206,c.face),
               (.88,.234,c.body),(.938,.246,c.edge),(.961,.232,c.light)]
    elif id==2: # coopered rosewood, bound with a climbing vine
        rows+=[(.306,.29,c.body),(.474,.261,'ad5a26'),(.641,.24,'74351e'),(.712,.237,c.face),
               (.782,.223,c.body),(.881,.248,'9b4324'),(.939,.259,c.edge),(.959,.24,c.light)]
    elif id==3: # cut ice
        rows+=[(.24,.31,c.face),(.339,.319,c.body),(.423,.293,c.edge),(.667,.223,c.face),
               (.888,.209,c.edge),(.949,.227,c.gem),(.965,.208,c.light)]
    elif id==4: # capacitors enclosed by four lightning rails
        rows+=[(.234,.287,c.body),(.299,.274,c.face),(.341,.205,c.dark),(.751,.201,c.face),
               (.793,.273,c.body),(.855,.281,c.face),(.871,.239,c.dark),
               (.941,.214,c.face),(.954,.218,c.edge),(.966,.212,c.light)]
    elif id==5: # bellows throat
        rows+=[(.244,.286,c.body),(.362,.249,c.dark),(.57,.208,c.edge),(.666,.241,c.face),
               (.828,.321,c.body),(.871,.293,c.gem+'*'),(.902,.305,c.dark),(.954,.298,c.face),
               (.967,.265,c.edge)]
    elif id==6: # star telescope with two angled orbits
        rows+=[(.211,.262,c.face),(.273,.246,c.light),(.33,.237,c.dark),(.55,.222,c.body),
               (.574,.262,c.edge),(.728,.281,c.face),(.742,.224,c.light),
               (.92,.252,c.body),(.947,.272,c.edge),(.965,.264,c.light)]
    else: # fluted scepter with a coronet muzzle
        rows+=[(.244,.303,c.body),(.364,.305,c.face),(.443,.263,c.dark),(.697,.227,c.body),
               (.731,.262,c.edge),(.779,.267,c.face),(.906,.288,c.body),(.941,.294,c.edge),
               (.963,.278,c.light)]
    rows+=[(.967,.191,c.edge),(.958,.178,c.body),(.922,.174,c.dark),
           (.793,.174,'130f22'),(.467,.168,'090614'),(.454,.001,'060410')]
    turn(rows,12 if id==3 else 56,14 if id==2 else 8,.023 if id in (2,7) else 0)
    band(-.039,.284,.061,c)
    band(.148,.291,.045,c)
    circle(.961,.194,.008,c.light,40)
    if id==0:
        for z,r,w in [(.234,.292,.073),(.38,.253,.044),(.63,.217,.047),(.849,.303,.037),(.907,.332,.028)]:
            band(z,r,w,c)
        for a in angles(12):
            d=radial(a)
            bead(.33*d+.92*Z,.014,c.light,9)
            tube([.242*d+.388*Z,.235*d+.49*Z,.198*d+.646*Z],.011,c.edge)
        for a in angles(4,.72):
            with frame(.228*radial(a)+.48*Z,radial(a+pi/2),Z,radial(a)):
                for s in sides:
                    for j in range(3):
                        leaf([0,-.055+j*.019,.026],[s*(.162-.021*j),.024+.054*j,-.003],
                             .028,c.edge,c.light)
                bead((0,0,.016),(.083,.09,.033),c.body,14)
                circle(.036,.071,.011,c.edge,20)
                crest(id,.054,c)
    elif id==1:
        for z,r in [(.261,.292),(.68,.27),(.776,.212),(.887,.259)]:
            band(z,r,.033,c)
        for a in angles(6,.19):
            d=radial(a)
            tube([d*r+z*Z for z,r in [(.261,.281),(.335,.328),(.442,.355),(.514,.355),(.623,.321),(.695,.248)]],
                 [.024,.018,.016,.017,.016,.027],[c.body,c.edge,c.light,c.edge,c.face,c.edge])
            b=a+pi/6
            with frame(.337*radial(b)+.481*Z,radial(b+pi/2),Z,radial(b)):
                moon((0,0,.018),.118,c.gem+'*',c.light)
            with frame(x=radial(a+pi/2),y=Z,z=radial(a)):
                plate([(-.064,.883),(-.147,.742),(-.057,.769),(0,.697),(.054,.768),(.147,.742),(.065,.881)],
                      .209,.038,c.face,c.edge)
                star((0,.864,.245),.044,4,c.gem,c.light)
    elif id==2:
        band(.318,.308,.05,c)
        band(.641,.26,.051,c)
        for a in angles(14):
            d=radial(a)
            tube([.293*d+.311*Z,.266*d+.467*Z,.239*d+.66*Z],[.009,.006,.012],'51251d',6)
        t=np.linspace(0,1,52)
        for a in (0,pi):
            angle=a+4.34*t
            r=.306-.059*t
            tube(np.c_[r*np.cos(angle),r*np.sin(angle),.226+.54*t],.022,'428029')
        for a in angles(9):
            with frame(x=radial(a+pi/2),y=Z,z=radial(a)):
                leaf([0,.577,.229],[.093,.924,.311],.093,c.face,'bcde58',.049)
                leaf([0,.772,.241],[.017,.982,.356],.108,'cd204a','ff937d',.035)
                bead((0,.963,.331),(.074,.031,.04),c.gem,10)
        for a in angles(4,.78):
            with frame(x=radial(a+pi/2),y=Z,z=radial(a)):
                for s in sides:
                    leaf([0,.435,.274],[s*.169,.583,.231],.067,'278244','b9df65')
                blossom(np.array([0,.459,.305]),.112,'ff6775')
    elif id==3:
        band(.306,.341,.055,c,12)
        band(.681,.255,.06,c,12)
        for j,a in enumerate(angles(12)):
            d=radial(a)
            shard(.309*d+.361*Z,(.27+.051*(j%2))*d+(.806-.199*(j%2))*Z,.065,c.body,c.edge,c.gem)
            shard(.232*d+.692*Z,(.32+.045*(j%2))*d+(.941+.059*(j%2))*Z,.068,c.face,c.light,c.gem+'*')
            if j%2:
                with frame(.312*d+.317*Z,radial(a+pi/2),Z,d):
                    star([0,0,.038],.078,4,c.light,c.gem)
    elif id==4:
        for z,r,w in [(.228,.306,.078),(.322,.291,.041),(.786,.315,.047),(.846,.292,.03)]:
            band(z,r,w,c,32)
        for k in range(6):
            circle(.367+.071*k,.227,.026,c.edge if k%2 else c.gem+'*',32)
        for a in angles(4,.725):
            with frame(x=radial(a+pi/2),y=Z,z=radial(a)):
                plate([(-.106,.253),(-.071,.541),(-.113,.826),(-.077,.944),(.076,.944),
                       (.113,.826),(.071,.54),(.109,.253)],.284,.064,c.body,c.face,.015)
                for s in sides:
                    tube([(s*.104,.287,.307),(s*.067,.526,.311),(s*.107,.813,.312),
                          (s*.072,.933,.314)],.015,c.edge)
                block((0,.873,.326),(.148,.062,.034),c.gem+'*')
                bolt((0,.538,.335),.176,c.gem+'*',c.light)
    elif id==5:
        for z,r in [(.291,.288),(.383,.256),(.469,.239),(.567,.229),(.638,.241)]:
            circle(z,r,.019,c.edge if z==.469 else c.dark)
        for j,a in enumerate(angles(8)):
            d=radial(a)
            tube([.301*d+.817*Z,.349*d+.844*Z,.373*d+.913*Z,.373*d+.969*Z,.353*d+1.012*Z],
                 [.06,.063,.047,.027,.001],[c.dark,c.body,c.face,c.edge,c.light])
            if j%2: continue
            with frame(x=radial(a+pi/2),y=Z,z=radial(a)):
                leaf([0,.795,.323],[.068,.403,.262],.073,c.body,c.edge,.011,-.032)
                leaf([0,.781,.34],[.042,.541,.301],.032,c.edge,c.gem+'*',.01,-.024)
        for a in angles(4,.79):
            with frame(x=radial(a+pi/2),y=Z,z=radial(a)):
                # Slit pupils under raised brows on the dragon's snout.
                for s in sides:
                    bead([s*.079,.759,.33],[.066,.036,.018],c.gem+'*',10,s*.41)
                    bead([s*.079,.757,.349],[.011,.031,.007],c.dark,8)
                    tube([(0,.763,.346),(s*.065,.719,.348),(s*.159,.638,.283)],
                         [.011,.029,.002],[c.dark,c.face,c.edge])
    elif id==6:
        for z,r in [(.243,.277),(.551,.259),(.728,.29),(.921,.272)]:
            band(z,r,.034,c)
        for s in sides:
            k=s*.58
            with frame(.478*Z,X,cos(k)*Y+sin(k)*Z,-sin(k)*Y+cos(k)*Z):
                circle(0,.369,.014,c.edge if s==1 else c.light,48)
                for a in angles(3,.77+s):
                    bead(.369*radial(a),.051,c.gem+'*' if s==1 else c.edge,12)
        for a in angles(7):
            with frame(x=radial(a+pi/2),y=Z,z=radial(a)):
                star((0,.642,.282),.067,5,c.light,c.edge)
                for s in sides:
                    leaf([0,.795,.24],[s*.118,.971,.337],.062,'9592e1',c.light)
                star((0,.894,.299),.066,4,c.gem+'*',c.light,.42)
        for j,a in enumerate(angles(18)):
            bead(.231*radial(a)+(.382+.087*sin(5*a))*Z,.012 if j%2 else .022,c.light,8)
    else:
        for z,r,w in [(.238,.327,.051),(.39,.319,.062),(.469,.28,.047),(.715,.282,.031),(.79,.298,.042)]:
            band(z,r,w,c)
        for a in angles(12):
            d=radial(a)
            tube([.268*d+.451*Z,.234*d+.578*Z,.244*d+.722*Z],[.029,.017,.028],
                 [c.edge,c.light,c.edge])
            bead(.317*d+.319*Z,[.015,.014,.024],c.light,8)
        for a in angles(8):
            with frame(x=radial(a+pi/2),y=Z,z=radial(a)):
                plate([(-.125,.788),(-.119,.919),(-.06,.87),(0,.995),(.06,.87),(.119,.919),(.125,.788)],
                      .293,.046,c.edge,c.light)
                bead((0,.989,.302),.028,c.light)
                star((0,.858,.322),.067,4,c.gem+'*',c.light,.61)
                star((0,.315,.324),.082,4,c.gem,c.light,.6)
