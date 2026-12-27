"""Coachwork. Outer wheel faces point toward -Z on the near axle."""
from craft import *

def wheel(id,c):
    # The outer rolling radii agree, but the tires differ in depth, tread,
    # sidewall, section and finish. Leave actual air between the spokes.
    width=(.133,.102,.114,.081,.15,.135,.072,.096)[id]
    rim=(.204,.222,.207,.232,.185,.197,.232,.212)[id]
    with frame((0,0,-.024),X,Y,-Z):
        tire=[c.body,c.dark,'6d351f',c.face,'241932',c.dark,c.body,c.body][id]
        turn([(-width,rim,c.body),(-width,.26,c.body),(-.88*width,.277,tire),
              (-.58*width,.284,c.face if id in (2,3,6) else tire),
              (.66*width,.284,tire),(.91*width,.267,tire),(width,.255,c.body),
              (width,rim+.013,c.face),(width-.01,rim,c.edge),(-width,rim,c.dark)],48)
        circle(width,.25,.009,c.edge,42)
        circle(width,rim+.006,.007,c.light,38)
        if id in (0,4,5):
            count=(22,0,0,0,12,14)[id]
            for a in angles(count):
                with frame(.273*radial(a),radial(a+pi/2),Z,radial(a)):
                    block([0,0,0],[(.05 if not id else .103),width*1.56,.029],
                          c.face if not id else c.body,c.edge if id==5 else c.face)
        if id==0: # blades of a pitch-adjustable propeller
            for a in angles(4,.2):
                with frame(x=radial(a),y=radial(a+pi/2)):
                    with frame((0,0,.04),X,Y*.94+Z*.34,Z*.94-Y*.34):
                        plate([(.042,-.017),(.135,-.055),(.221,-.062),(.235,.022),(.116,.043),(.044,.02)],
                              0,.05,'bc5e26',c.light)
                        block((.181,-.014,.03),(.022,.087,.013),c.light)
                    bead((.227,0,width),.019,c.light,8)
            circle(.089,.116,.014,c.edge)
        elif id==1: # three silver crescents around a turret lantern
            for a in angles(3):
                with frame(x=radial(a),y=radial(a+pi/2)):
                    tube([(.027,-.01,0),(.09,-.01,.019),(.148,.034,.028),(.152,.115,.047),(.12,.21,.064)],
                         [.037,.047,.046,.031,.012],[c.body,c.face,c.edge,c.light,c.light],9)
                    star((.203,-.104,width+.01),.043,4,c.gem,c.light)
            circle(width,.27,.011,c.face,36)
        elif id==2: # seed pods
            for a in angles(7):
                with frame(x=radial(a),y=radial(a+pi/2)):
                    tube([(.059,0,0),(.14,.014,.027),(.224,0,.051)],[.016,.027,.02],c.body,7)
                    leaf([.043,0,.055],[.236,.016,.06],.058,c.face,'9ac831')
                    bead((.235,.01,width),.016,c.light,8)
            circle(width,.255,.017,'b66a37')
        elif id==3:
            for a in angles(6):
                d=radial(a)
                shard(d*.031,d*.26,.039,c.body,c.light,c.gem)
                for s in sides:
                    shard(.119*d,.223*radial(a+s*.38),.021,c.face,c.light,c.gem)
                star(.249*d+Z*width,.031,4,c.gem,c.light)
            circle(width-.012,.24,.012,c.gem+'*')
        elif id==4: # thick fan with a floating stator
            for a in angles(9):
                with frame(x=radial(a),y=radial(a+pi/2)):
                    plate([(.044,-.033),(.103,-.044),(.219,.029),(.184,.102),(.076,.011)],.028,.093,c.face,c.edge)
                    tube([(.082,0,.08),(.139,.022,.08),(.19,.078,.08)],.009,c.light,6)
            for a in angles(6):
                with frame(x=radial(a),y=radial(a+pi/2)):
                    block((.219,0,width),(.042,.093,.027),c.gem+'*')
            circle(.111,.145,.011,c.edge)
        elif id==5: # molten fissures between forged chunks of the outer sprocket
            for a in angles(5):
                with frame(x=radial(a),y=radial(a+pi/2)):
                    plate([(.034,-.033),(.254,-.057),(.197,.052),(.111,.036),(.06,.078)],0,.147,c.body,c.edge)
                    leaf([.041,0,.077],[.221,.018,.08],.042,c.edge,c.gem+'*',.021,-.019)
            for a in angles(14):
                with frame(x=radial(a),y=radial(a+pi/2)):
                    plate([(.222,-.041),(.274,-.032),(.272,.015),(.207,.03)],width,.033,c.dark,c.face)
            circle(width-.007,.218,.017,c.gem+'*')
        elif id==6: # pierced five-point star with two concentric orbits
            for a in angles(5):
                with frame(x=radial(a),y=radial(a+pi/2)):
                    for s in sides:
                        tube([(.048,.054*s,0),(.127,.061*s,.03),(.24,0,.035)],[.024,.018,.016],c.edge,8)
                    bead((.246,0,width),.025,c.gem+'*')
            circle(.009,.151,.01,c.light)
            circle(width,.269,.009,c.light,42)
        else: # gilded scroll spokes
            for a in angles(8):
                with frame(x=radial(a),y=radial(a+pi/2)):
                    for s in sides:
                        tube([(.049,.002,0),(.131,.043*s,.038),(.168,.039*s,.06),(.225,0,.076)],
                             [.019,.016,.014,.015],[c.edge,c.light,c.edge,c.light])
                    bead((.231,0,width),(.016,.023,.012),c.gem)
            circle(width,.267,.011,c.light)
        r=(.072,.083,.062,.064,.079,.075,.051,.078)[id]
        turn([(-.097,.001,c.dark),(-.084,r,c.dark),(.07,r+.009,c.body),(.094,r,c.edge),
              (.113,r+.003,c.light),(.129,r,c.edge),(.135,.83*r,c.face),(.133,.001,c.dark)],28)
        circle(.136,.88*r,.007,c.light,22)
        with frame((0,0,.132)):
            crest(id,r*.81,c)

def coach(id,c):
    # Through-axles, padded saddle, seat supports and paired foot irons.
    for x in (-.47,.47):
        with frame((x,.285,0)):
            turn([(-.456,.001,c.body),(-.449,.051,c.body),(-.241,.055,c.edge),
                  (-.202,.072,c.dark),(.202,.072,c.dark),(.241,.055,c.edge),
                  (.449,.051,c.body),(.456,.001,c.body)],16)
    block((-.35,.401,0),(.47,.07,.49),c.dark,c.edge)
    block((-.356,.458,0),(.438,.095,.476),c.cloth,c.light)
    block((-.56,.493,0),(.067,.182,.46),c.body,c.edge)
    for s in sides:
        with frame((0,0,0),X,Y,s*Z):
            block((-.09,.394,.269),(.335,.034,.216),c.dark,c.edge)
            for x in np.arange(-.22,.062,.052):
                block((x,.41,.279),(.017,.016,.18),c.edge)
            for x in np.arange(-.51,-.15,.063):
                bead((x,.454,.238),.013,c.light,7)
    # Each silhouette extends all the way across the chassis and under the deck.
    profiles=[
        [(-.76,.52),(-.59,.196),(.43,.173),(.76,.28),(.82,.42),(.51,.396),(-.47,.39)],
        [(-.81,.675),(-.681,.303),(-.4,.174),(.12,.142),(.694,.244),(.834,.613),(.524,.397),(-.35,.38)],
        [(-.751,.59),(-.688,.236),(-.512,.161),(.591,.188),(.762,.327),(.83,.517),(.5,.373),(-.501,.4)],
        [(-.754,.452),(-.508,.241),(.541,.205),(.828,.363),(.871,.542),(.531,.391),(-.463,.403)],
        [(-.817,.297),(-.747,.166),(.58,.184),(.836,.264),(.762,.382),(.545,.397),(-.61,.415)],
        [(-.738,.562),(-.604,.128),(.663,.134),(.793,.473),(.542,.367),(-.376,.405)],
        [(-.844,.641),(-.608,.25),(-.137,.148),(.467,.214),(.838,.386),(.949,.603),(.52,.392),(-.487,.39)],
        [(-.759,.663),(-.699,.327),(-.546,.184),(-.251,.204),(0,.123),(.311,.216),(.642,.191),(.8,.533),(.523,.39),(-.503,.394)]]
    profile=profiles[id]
    plate(profile,0,.478,c.body,c.edge,.024)
    for s in sides:
        with frame(z=Z*s):
            rail=np.c_[profile,np.full(len(profile),.248)]
            tube(rail,.019,c.edge)
            tube(rail[-3:],.013,c.light)
            # Trunnion yoke, machined across the bore, and side furniture.
            plate([(.013,.372),(.097,.737),(.215,.847),(.34,.748),(.478,.347)],.283,.109,c.face,c.edge,.021)
            for j in sides:
                tube([(.23+j*.196,.369,.338),(.22+j*.121,.591,.335),(.222+j*.11,.744,.329)],
                     [.029,.024,.033],[c.dark,c.edge,c.light],8)
            with frame((.222,.736,0)):
                turn([(.229,.12,c.dark),(.257,.154,c.body),(.32,.174,c.edge),(.341,.17,c.light),
                      (.36,.153,c.body),(.381,.13,c.face),(.393,.102,c.edge),(.394,.001,c.dark)],36)
                circle(.389,.122,.01,c.light)
                with frame((0,0,.398)):
                    crest(id,.093,c)
            if id==0: # mail coach with a swept tailplane and luggage rack
                block((-.084,.28,.3),(.311,.163,.153),c.body,c.edge)
                for x in (-.181,.018):
                    block((x,.285,.383),(.033,.184,.019),c.edge,c.light)
                    bead((x,.32,.396),.015,c.light,8)
                for j in range(3):
                    leaf([.165,.685-.052*j,.364],[-.158+.054*j,.754-.091*j,.362],.04,c.face,c.gem)
                plate([(-.594,.362),(-.98,.672),(-.945,.73),(-.547,.567)],.258,.068,c.face,c.edge)
                tube([(-.954,.719,.3),(-.742,.644,.3),(-.574,.571,.3)],.014,c.light)
                for j in range(3):
                    block((.614+j*.064,.34,.26),(.025,.109,.029),c.edge)
            elif id==1: # batwing prow and pendant lantern
                for side in sides:
                    with frame(x=side*X):
                        plate([(.454,.48),(.664,.67),(.978,.774),(.867,.632),(.855,.482),
                               (.763,.542),(.718,.434),(.635,.526),(.525,.399)],.306,.077,c.face,c.edge)
                        tube([(.476,.451,.35),(.665,.671,.35),(.965,.759,.353)],
                             [.034,.019,.004],[c.body,c.edge,c.light])
                        for x,y in ((.854,.49),(.713,.438)):
                            tube([(.67,.652,.353),(x,y,.352)],[.012,.003],c.edge,6)
                for x in [-.135,.035]:
                    tube([(x,.407,.348),(x,.301,.392),(-.051,.164,.392)],.012,c.edge)
                bead((-.05,.281,.39),(.071,.091,.059),c.gem+'*',12)
                for y in [.196,.373]:
                    block((-.05,y,.391),(.117,.034,.119),c.body,c.edge)
            elif id==2:
                for j in range(3):
                    t=np.linspace(-.72,.721,22)
                    tube(np.c_[t,.226+.058*j+.169*(t/.72)**4,.26+.008*np.sin(t*12)],.036,
                         ('562617','a55023','d18937')[j],8)
                tube([(-.58,.398,.26),(-.22,.209,.367),(.031,.292,.406),(.363,.515,.36),(.79,.417,.303)],.023,c.face)
                for x,y,sense in [(-.12,.29,-1),(.714,.486,1),(-.681,.548,-1)]:
                    for j in range(4):
                        leaf([x,y,.362],[x+sense*(.081+.059*j),y+.244-.084*j,.389],.06,c.face,'b6df51')
                    blossom(np.array([x,y,.407]),.101,c.gem)
            elif id==3:
                # Runners curl back above the snow line and under the foot irons.
                tube([(-.783,.197,.236),(-.723,.092,.261),(-.47,.063,.262),
                      (.55,.062,.262),(.786,.093,.26),(.874,.17,.26),(.886,.328,.251)],
                     [.003,.029,.033,.035,.038,.029,.004],[c.light,c.edge,c.face,c.edge,c.light,c.edge,c.light])
                for x in (-.53,0,.52):
                    tube([(x-.08,.063,.258),(x,.248,.25)],[.025,.041],c.edge)
                for j in range(6):
                    x=-.236+j*.074
                    shard([x,.368,.31],[x,.152+.041*cos(j*3),.37],.048,c.body,c.light,c.gem)
                for j in range(3):
                    shard([.588+.068*j,.392,.25],[.694+.104*j,.556+.089*j,.287],.059,c.face,c.light,c.gem)
            elif id==4: # nacelles and hood scoops
                for j in range(2):
                    with frame((-.664,.341+.124*j,.203),Z,Y,-X):
                        turn([(-.212,.074,c.body),(.135,.086,c.face),(.216,.106,c.edge),
                              (.245,.104,c.light),(.248,.077,c.body),(.22,.061,c.dark),(.213,.001,c.gem+'*')],18)
                for j in range(5):
                    x=-.196+.072*j
                    plate([(x,.186),(x+.067,.215),(x+.114,.374),(x+.061,.365)],.34,.079,c.face,c.light)
                for j in range(2):
                    tube([(.233,.656,.313),(.466,.473,.298),(.721,.435+j*.083,.242),
                          (.823,.314+j*.083,.213)],.026,[c.edge,c.gem,c.light,c.edge])
            elif id==5:
                for j in range(3):
                    x=-.22+j*.102
                    plate([(x,.324),(x+.106,.358),(x+.11,.216),(x+.039,.154),(x-.014,.224)],
                          .319,.117,c.dark,c.edge)
                for sign in sides:
                    for j in range(3):
                        x=sign*(.534+j*.08)
                        tube([(x,.34,.257),(x,.459,.292),(x+sign*.155,.594+.063*j,.317),
                              (x+sign*.131,.648+.078*j,.295)],[.064,.073,.034,.001],
                             [c.dark,c.body,c.edge,c.light])
                tube([(-.27,.356,.366),(-.07,.401,.391),(.11,.329,.367)],.016,c.gem+'*')
            elif id==6:
                for j in range(2):
                    t=np.linspace(-1,1,26)
                    tube(np.c_[.854*t,.133+.102*j+.302*t*t,.278+.048*np.cos(5*t)],.016,[c.edge,c.light][j])
                for x,y,r in [(-.74,.5,.147),(-.573,.514,.094),(-.099,.298,.11),(.68,.416,.107),(.846,.531,.145)]:
                    for j in range(3):
                        bead([x+r*(j-1)*.72,y+.041*(j%2),.293],[r*.79,r*.681,r*.623],c.light if j==1 else 'a1a4ff',12)
                    star([x,y+.01,.398],.079,4,c.gem+'*',c.edge,.37)
            else:
                for sign in sides:
                    with frame(x=sign*X):
                        t=np.linspace(-pi/2,1.44*pi,24)
                        radius=np.linspace(.169,.019,24)
                        tube(np.c_[.698+radius*np.cos(t),.56+radius*np.sin(t),np.full(24,.299)],
                             np.linspace(.042,.019,24),c.edge)
                        bead((.698,.56,.31),.06,c.gem,10)
                        for j in range(3):
                            leaf([.68,.49,.251],[.793+.103*j,.858-.073*j,.264],.061,c.edge,c.light)
                for j in range(5):
                    x=-.205+j*.081
                    plate([(x-.049,.402),(x+.05,.402),(x+.036,.22),(x,.151-.05*cos((j-2)*1.36)),(x-.039,.22)],
                          .315,.102,c.cloth,c.light)
                    bead([x,.329,.37],.014,c.light,8)
    # Nose and tail detail is visible through the entire wardrobe rotation.
    for sign in sides:
        length=(.816,.836,.819,.846,.843,.801,.891,.802)[id] if sign==1 else (
            .728,.747,.75,.698,.797,.713,.774,.732)[id]
        with frame((sign*length,.337,0),Z,Y,sign*X):
            # Anchor the cross rail in the sloping front or rear edge.
            block((0,0,-.119),(.418,.146,.255),c.body,c.edge)
            for y in (-.071,.071):
                block((0,y,.011),(.462,.027,.038),c.edge,c.light)
            for pos in sides:
                block((pos*.176,0,.016),(.057,.171,.045),c.face,c.edge)
                bead((pos*.176,0,.047),.022,c.light,8)
            turn([(.009,.084,c.body),(.026,.095,c.edge),(.037,.094,c.light),(.041,.073,c.face),
                  (.043,.001,c.dark)],20)
            with frame((0,0,.043)):
                crest(id,.064,c)
