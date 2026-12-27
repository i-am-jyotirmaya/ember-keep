"""Cut the coats at the waist. Head pieces rotate separately about the skull."""
from craft import *

def crown(id,c):
    # Head local frame. Eyes look along +Z. Keep clear of the moving brows.
    if id==0:
        for s in sides:
            with frame((.353*s,.726,-.04),-s*Z,Y,s*X):
                for j in range(3):
                    leaf([0,.007,.027],[-.312+.053*j,.381-.126*j,.107],.059,c.face,c.gem)
                circle(.057,.093,.016,c.light,24)
                bead([0,0,.053],(.086,.086,.031),c.body,14)
                with frame((0,0,.072)):
                    crest(0,.061,c)
        for j in range(3):
            leaf([-.074+.036*j,.933,.04],[-.195+.076*j,1.062+.077*j,-.194],
                 .057,c.face,c.gem,.008,.044)
    elif id==1:
        # Swept night watch hat, bent peak and a crescent hanging off the point.
        t,a=np.mgrid[0:1:8j,0:tau:49j]
        # Draw the brim in around both ear roots. Roll the front edge out
        # beyond the brow line and pitch the back down toward the nape.
        r=.221+.27*t-.147*t*np.cos(a)**6
        p=np.stack([r*np.cos(a),.861+.043*t*np.sin(2*a+.68)+.051*t**3-.128*t*np.cos(a)**4,r*.95*np.sin(a)-.066],2)
        n=unit(np.cross(np.gradient(p,axis=1),np.gradient(p,axis=0)))
        surface(p,[c.dark,c.face,c.body,c.body,c.face,c.body,c.edge,c.light],n)
        surface(p-.015*Y,[c.dark,c.face,c.body,c.body,c.face,c.body,c.edge,c.light],-n)
        tube(p[-1],.013,c.edge)
        tube([(0,.882,-.052),(-.013,.971,-.061),(-.053,1.096,-.096),
              (-.136,1.226,-.133),(-.246,1.287,-.122),(-.399,1.346,-.151),(-.573,1.25,-.068)],
             [.287,.277,.211,.156,.105,.049,.003],
             [c.body,c.dark,c.face,c.body,c.face,c.edge,c.light],32,X)
        with frame((-.014,0,-.061),X,Z,Y):
            band(.985,.286,.073,c)
        moon((0,1.075,.23),.119,c.gem+'*',c.light)
        star((-.576,1.211,-.066),.043,4,c.light,c.gem)
        for j,(x,y,z) in enumerate([(-.188,1.164,.058),(.126,1.125,.07),(-.265,1.28,-.011)]):
            star([x,y,z],.035 if j else .046,4,c.gem,c.light)
    elif id==2:
        for s in sides:
            with frame(x=s*X):
                tube([(.096,.838,.076),(.134,1.064,.069),(.267,1.172,.119),(.358,1.246,.124),
                      (.391,1.355,.104),(.378,1.461,.06)],
                     [.057,.047,.039,.036,.022,.002],
                     [c.dark,c.body,'b45d28','d78232',c.edge,c.light],12)
                for x,y,d in [(.177,1.082,-1),(.34,1.232,1)]:
                    tube([(x,y,.086),(x+.095*d,y+.088,.094),(x+.11*d,y+.18,.031)],
                         [.034,.027,.001],[c.body,c.edge,c.light])
                for j in range(5):
                    a=.34+j*.239
                    x,z=.355*cos(a),.304*sin(a)
                    leaf([x*.86,.815,z*.74],[x+.172*cos(a),.931+.142*sin(j*2),z],.058,c.face,'aecf32')
                for x,y,z,r in [(.3,.835,.141,.076),(.16,.901,.257,.086),(.431,1.278,.163,.054)]:
                    blossom(np.array([x,y,z]),r,c.gem)
                leaf([.32,1.239,.134],[.567,1.349,.13],.048,c.face,'b9e560')
        for j in (0,1):
            a=np.linspace(0,tau,44)
            tube(np.c_[.329*np.cos(a),.755+.103*np.sin(a)+.019*np.sin(a*5+pi*j),
                       .358*np.sin(a)],.022,'719021' if j else c.body)
        for a in np.linspace(3.56,5.88,7):
            with frame([.348*cos(a),.755+.105*sin(a),.366*sin(a)],X,Y,-Z):
                if cos(a*8)<0: blossom(np.zeros(3),.052,c.gem)
                else: leaf([0,0,0],[.084,.115,.044],.044,c.face,'9dcf47')
        blossom(np.array([0,.883,.297]),.115,'fff3c0')
    elif id==3:
        # Quilted winter bonnet with a scalloped ermine roll and crystal comb.
        bead((0,.912,-.037),(.302,.226,.32),c.face,24)
        for a in angles(24):
            bead([.32*cos(a),.811+.044*sin(a),.315*sin(a)-.011],(.073,.071,.068),
                 c.light if cos(3*a)>.25 else 'bfdbf4',10)
        for s in sides:
            bead([s*.359,.723,-.02],[.086,.136,.129],c.cloth,14)
            with frame([s*.43,.724,-.009],-s*Z,Y,s*X):
                circle(0,.083,.014,c.face,18)
                crest(3,.072,c)
        for j in range(-2,3):
            shard([.077*j,.928,.233],[j*.129,1.362-.081*abs(j),.139],
                  .083-.009*abs(j),c.body,c.light,c.gem+'*')
        with frame([0,.903,.366]):
            crest(3,.082,c)
    elif id==4:
        # Insulated helmet and twin conductors with winglike yellow vanes.
        with frame([0,0,-.033],X,Z,Y):
            turn([(.821,.288,c.dark),(.858,.324,c.face),(.893,.329,c.edge),(.911,.316,c.body),
                  (1.021,.267,c.face),(1.09,.164,c.body),(1.109,.001,c.dark)],24)
            circle(.868,.319,.014,c.gem+'*')
        for s in sides:
            with frame(x=s*X):
                tube([(.155,1.031,0),(.163,1.153,-.049),(.199,1.264,-.15)],
                     [.028,.024,.017],[c.body,c.edge,c.light])
                bead([.199,1.264,-.15],.054,c.gem+'*')
                with frame([.345,.754,-.009],-Z,Y,X):
                    turn([(-.094,.08,c.dark),(-.02,.153,c.face),(.041,.146,c.body),
                          (.079,.133,c.edge),(.084,.12,c.light),(.091,.109,c.dark),(.093,.001,c.body)],22)
                    with frame([0,0,.092]):
                        crest(4,.09,c)
                for j in range(2):
                    tube([(.295,.891+j*.041,.121),(.393,.894+j*.046,.125),(.46,.951+j*.051,.137)],
                         [.012,.009,.002],c.light)
                plate([(.333,.755),(.354,.918),(.618,1.162),(.543,.954),(.619,.984),(.418,.73)],.079,.065,c.gem,c.light)
        bolt([0,.969,.319],.138,c.gem+'*',c.light)
    elif id==5:
        bead((0,.827,-.028),(.326,.204,.319),c.body,24)
        for s in sides:
            with frame(x=s*X):
                tube([(.193,.888,.071),(.323,.947,.131),(.433,1.032,.119),(.508,1.185,.009),
                      (.499,1.312,-.104),(.436,1.395,-.157)],
                     [.097,.11,.081,.069,.036,.001],
                     [c.dark,c.face,c.edge,c.gem,c.light,'ffe394'],14)
                for j in range(3):
                    with frame([.313,.8-.064*j,-.012],-Z,Y,X):
                        bead([.076,.0,.057+.013*j],.014,c.light,8)
                        plate([(-.162,.057),(.118,.041),(.146,-.058),(-.198,-.081)],.013*j+.027,.047,c.face,c.edge)
                tube([(.003,.821,.324),(.141,.881,.294),(.295,.997,.217),(.469,1.225,.137)],
                     [.026,.043,.04,.001],[c.edge,c.light,c.edge,c.gem])
        for j in range(5):
            leaf([.046*(j-2),.942,.136],[.143*(j-2),1.346-.109*abs(j-2),.051],.074,c.face,c.gem,.079,.061)
        with frame([0,.935,.304]):
            crest(5,.101,c)
    elif id==6:
        with frame([0,1.268,-.04],X,.4*Y+.916*Z,.916*Y-.4*Z):
            circle(0,.419,.019,c.light,52)
            circle(.041,.335,.008,c.edge,42)
            for a in angles(8):
                bead(.421*radial(a),.024,c.gem+'*')
        for s in sides:
            with frame(x=s*X):
                for j in range(4):
                    leaf([.227,.84,.125],[.554+.066*sin(j),1.176-.111*j,.055],.076,'9d98e6',c.light,.064)
                tube([(0,.829,.319),(.136,.848,.288),(.29,.857,.159),(.368,.782,.018)],
                     [.032,.018,.027,.017],[c.edge,c.light,c.edge,c.gem])
                star([.32,.818,.169],.077,4,c.light,c.edge)
        star([0,.946,.309],.157,5,c.light,c.edge,.48,.5*pi,.046)
        bead([0,.946,.346],(.054,.054,.027),c.gem+'*',12)
    else:
        bead([0,1.015,-.012],(.28,.199,.267),c.cloth,24)
        with frame([0,0,-.012],X,Z,Y):
            band(.918,.322,.116,c)
            for h in (.866,.972):
                circle(h,.316,.018,c.light)
        for a in angles(8,pi/2):
            d=cos(a)*X+sin(a)*Z
            with frame(x=sin(a)*X-cos(a)*Z,y=Y,z=d):
                plate([(-.129,.953),(-.088,1.022),(0,1.216),(.088,1.022),(.129,.953)],
                      .297,.046,c.edge,c.light)
                tube([(0,1.191,.3),(0,1.243,.19),(0,1.255,0)],[.024,.018,.021],c.edge)
                bead((0,1.208,.308),.036,c.light)
                star((0,1.038,.322),.084,4,c.gem+'*',c.light,.62)
                bead((0,.907,.323),(.036,.031,.023),c.gem if sin(a)>.96 else c.light)
        star([0,1.316,0],.093,4,c.light,c.edge,.55,.5*pi,.076)
        bead([0,1.32,.046],.034,c.gem+'*')

def suit(id,c):
    # Sleeve roots and boots stay on the moving body, the mantle falls over them.
    if id:
        bead([0,.017,-.009],[.274,.27,.218],c.cloth,24)
        bead([0,-.125,.019],[.251,.106,.191],c.dark,16)
        with frame(x=X,y=Z,z=Y):
            circle(-.067,.276,.027,c.body,28,.216)
            circle(-.045,.278,.009,c.edge,28,.219)
            circle(-.087,.274,.008,c.light,28,.216)
            circle(.247,.259,.073,c.cloth,36,.25)
            circle(.213,.308,.017,c.edge,36,.275)
        for s in sides:
            tube([[s*.21,.178,.13],[s*.129,.107,.191],[s*.042,-.04,.224]],
                 [.026,.019,.017],[c.edge,c.light,c.edge])
        for y in (-.058,.009,.08):
            bead((0,y,.232),.022,c.edge)
    # Pauldrons on the outside of each arm.
    for s in sides:
        with frame([s*.296,.131,.012 if s==1 else -.23],-s*Z,Y,s*X):
            if id==0:
                plate([(-.156,.041),(-.117,-.067),(.015,-.127),(.141,-.071),(.153,.05),(.015,.117)],
                      .094,.076,c.face,c.edge,.014)
                for j in range(2):
                    tube([(-.092,.031-.045*j,.137),(0,-.008-.045*j,.14),(.088,.039-.045*j,.137)],.014,c.light)
                for j in range(3):
                    leaf([.016,.007,.083],[-.269,.205-.075*j,.106],.036,c.edge,c.light)
            elif id==1:
                plate([(-.06,.127),(-.364,.233),(-.275,.01),(-.325,-.173),(-.141,-.098),
                       (-.035,-.215),(.039,-.086),(.121,-.169),(.152,.048)],.091,.071,c.body,c.edge,.017)
                for x,y in [(-.32,-.14),(-.044,-.183),(.12,-.151)]:
                    tube([(-.232,.157,.123),(x,y,.128)],[.015,.004],c.face)
                moon([0,.015,.146],.086,c.gem,c.light)
            elif id==2:
                for j in range(6):
                    leaf([0,.138,.109],[-.334+.081*j,.023-.221*sin(j*.56),.14],.079,
                         c.face,'9bd23d' if j%2 else '6ca43b',.037)
                blossom(np.array([.017,.057,.171]),.09,c.gem)
            elif id==3:
                bead([0,0,.057],[.17,.154,.111],c.body,14)
                for j in range(5):
                    bead([.164-.088*j,.086-.023*cos(j*2),.119],.067,c.light,9)
                for j in range(4):
                    shard([.106-.084*j,.054,.14],[.107-.1*j,-.125-.074*sin(j),.161],
                          .052,c.face,c.light,c.gem)
            elif id==4:
                for j in range(3):
                    plate([(-.191,.091-j*.068),(-.118,.007-j*.068),(.099,-.018-j*.068),(.136,.093-j*.068)],
                          .143-.026*j,.061,c.face if j!=1 else c.dark,c.edge)
                bolt([-.018,.025,.191],.105,c.gem+'*',c.light)
                for j in range(2):
                    block([-.25,.079*j,.018],(.136,.057,.15),c.dark,c.edge)
            elif id==5:
                for j in range(3):
                    z=.128-.019*j
                    plate([(-.175,.113-j*.076),(-.098,.015-j*.076),(.006,-.021-j*.076),(.132,.014-j*.076),
                           (.154,.079-j*.076)],z,.064,c.face if j%2 else c.dark,c.edge)
                    for x in (-.089,.083):
                        bead([x,.059-j*.076,z+.033],.015,c.light,7)
                for j in range(3):
                    leaf([-.023,.028,.136],[-.163-.069*j,.22-.06*j,.17],.048,c.edge,c.light)
            elif id==6:
                for j in range(5):
                    leaf([.064,.076,.132],[-.369+.055*j,.147-.095*j,.155],.066,
                         c.light if j%2 else '9481e9','fff1fa',.02)
                star([.04,.045,.179],.095,5,c.light,c.edge)
                bead([.04,.045,.196],.031,c.gem+'*')
            else:
                for j in range(10):
                    x=-.171+j*.034
                    tube([(x,.083,.09),(x,.016,.142),(x,-.109+.03*cos(j*.65),.157)],
                         [.021,.018,.012],[c.body,c.edge,c.light],6)
                bead([0,.084,.097],[.197,.062,.117],c.edge,16)
                bead([0,.087,.199],[.06,.044,.024],c.gem,12)
    if id in (1,2,3,6,7):
        # Flared rear cloak, two weighted hems and scalloped lower edge.
        a,t=np.meshgrid(np.linspace(-2.59,2.59,37),np.linspace(0,1,9))
        r=.295+.088*t+.033*t*np.cos(9*a)
        p=np.stack([r*np.sin(a),.227-(.34+.045*np.cos((id+5)*a))*t,
                    -r*np.cos(a)-.101*t],2)
        surface(p,[c.body,c.face,c.cloth,c.cloth,c.cloth,c.face,c.body,c.edge,c.light])
        tube(p[-1],.012,c.edge,6)
    if id in (3,7):
        for a in angles(24):
            bead([.291*cos(a),.199+.023*cos(2*a),.28*sin(a)],.064,c.light if id==3 else 'ffebcc')
    if id==1:
        for a in angles(14):
            bead([.291*cos(a),.239+.025*sin(3*a),.271*sin(a)],(.061,.055,.063),c.body)
    if id==4:
        for h in [.187,.231,.274]:
            with frame(x=X,y=Z,z=Y):
                circle(h,.311,.026,c.body,36,.3)
        for s in sides:
            tube([[s*.297,.27,.103],[s*.197,.231,.257],[s*.051,.198,.334]],.022,c.gem)
    with frame([.04,.203,.337]):
        bead([0,0,0],[.087,.086,.031],c.dark,14)
        circle(.011,.084,.011,c.edge,24)
        with frame([0,0,.019]):
            crest(id,.069,c)


def silk(id,c):
    """Two independently fluttering ends with woven edges. -X trails Pip."""
    main=('04999e','463488','ed4051','1885ec','571b8f','00968b','c43792','9d063b')[id]
    trim=('2af3da','ffe560','ffb25b','cdffff','ffc714','66fff0','ffc8f7','fed548')[id]
    for j in range(2):
        t,u=np.meshgrid(np.linspace(0,1,41),np.linspace(-1,1,21),indexing='ij')
        base=len(parts)
        cut=[
            .103*(1-abs(u))-.038*u,                   # swallowtail
            .123*np.sqrt(np.maximum(0,1-(2*abs(u)-1)**2)), # bat wing
            .155*u*u,                                 # pointed petal
            .019*u+.018*np.sin(6*pi*u),               # fringe
            .145*(1-abs(u))-.073*u,                   # bolt
            .114*(.55+.55*np.cos(3*pi*u))+.046*u,    # flame tongues
            .124*(1-abs(u))+.054*np.sin(u*3*pi),      # comet
            .159*abs(u),                              # gonfalon
        ][id]
        w=(.091,.102,.113,.094,.069,.102,.088,.112)[id]
        width=(.58+.42*np.sin(2.26*t))*w*(1-.33*j)
        if id==2: width*=.85+.25*np.sin(tau*t-.32)
        if id==4: width*=1+.29*np.sin(4*pi*t)
        x=.066-(1-.21*j)*t+cut*t**8
        y=.012+(.244-.174*j)*t+.033*np.sin(7*t+j*.77)
        if id==5: y+=.039*np.sin(12*t+t*u*3)
        twist=.51*np.sin(6*t+j*1.21)+.24*np.cos(14*t)
        curl=.019*u**2+.011*np.sin(7*t+4*u)+.007*np.sin(u*8+9*t)
        z=.025-.134*np.sin(2.89*t)+j*.161*t
        p=np.stack((x,y+u*width*np.cos(twist)-curl*np.sin(twist),
                    z+u*width*np.sin(twist)+curl*np.cos(twist)),2)
        n=unit(np.cross(np.gradient(p,axis=1),np.gradient(p,axis=0)))
        cols=np.broadcast_to(color(main),(*t.shape,4)).copy()
        edge=(abs(u)>.82)&(abs(u)<.99)
        if id in (0,3,7):
            edge|=(abs(t-.9)<.01)|(abs(t-.825)<.01)
        if id==1:
            edge|=(abs(np.cos(8*t+u*2))>.982)&(t>.49)
        if id==2:
            edge|=abs(u)<.07
        if id==4:
            edge|=(abs(t-.7-.088*u)<.031)|(abs(t-.6-.088*u)<.015)
        if id==5:
            edge|=np.sin(u*10+3*t)*t>.69
        if id==6:
            edge|=(abs(t-.81)+.09*abs(u)<.036)|(abs(t-.61)+.09*abs(u)<.025)
        cols[edge]=color(trim)
        cols[:,:,:3]*=(.88+.105*np.sin(6*t+u*3)-.1*j+.12*t)[:,:,None]
        surface(p-.003*n,cols,-n)
        surface(p+.003*n,cols,n)
        for line in (p[:,0],p[:,-1],p[-1]):
            tube(line,.0045,trim,5)
        if j:
            # Alpha below .992 selects the lower hem's wave in Glaze.
            for _,_,colors,_ in parts[base:]:
                colors[:,3]=240
