"""A single packed 1K relief atlas. Four distinct UV regions share one mobile material."""
import bpy
import numpy as np
from math import sin, cos, pi
from random import Random

def pigment():
    rng=np.random.default_rng(186)
    rand=Random(268)
    Y,X=np.mgrid[0:1024,0:1024].astype(np.float32)
    def field(dx,dy):
        x=X/dx
        y=Y/dy
        p=x.astype(int)
        q=y.astype(int)
        grid=rng.normal(0,1,(q.max()+2,p.max()+2))
        tx=x-p;ty=y-q
        tx=tx*tx*(3-2*tx)
        ty=ty*ty*(3-2*ty)
        return ((grid[q,p]*(1-tx)+grid[q,p+1]*tx)*(1-ty)+
                (grid[q+1,p]*(1-tx)+grid[q+1,p+1]*tx)*ty).astype('f')
    broad=field(29,21)
    mid=field(8,9)
    pore=field(2.1,2.4)
    speck=field(1,1)
    ridge=field(2.1,14)
    wash=field(72,52)
    # Warp the narrow striations through longer pigment clouds.
    w=(X+Y*.29+4*broad+mid).astype(int)%1024
    fiber=ridge[Y.astype(int),w]
    mottling=(.059*broad+.052*mid+.049*pore+.034*speck+.021*wash)
    ink=.847+mottling+.059*fiber+.023*np.sin((X+.29*Y+2*broad)*1.26)
    # Membranes and fins. Record the vein elevations in texture space so they
    # remain registered to the wing web as its articulated mesh moves.
    vein=np.zeros((512,1024),'f')
    def stroke(a,b,r,light):
        x0,y0=a;x1,y1=b
        left=max(0,int(min(x0,x1)-r*3-1))
        right=min(1024,int(max(x0,x1)+r*3+2))
        low=max(0,int(min(y0,y1)-r*3-1))
        high=min(512,int(max(y0,y1)+r*3+2))
        if min(high-low,right-left)<=0:return
        yy,xx=np.mgrid[low:high,left:right]
        u,v=x1-x0,y1-y0
        t=np.clip(((xx-x0)*u+(yy-y0)*v)/max(.001,u*u+v*v),0,1)
        d=((xx-x0-u*t)**2+(yy-y0-v*t)**2)/(r*r)
        piece=vein[low:high,left:right]
        np.maximum(piece,light*np.exp(-d),out=piece)
    def branch(x,y,theta,size,r,steps,level=2):
        for i in range(steps):
            theta+=rand.uniform(-.206,.206)
            f=1-i/steps
            a=(x,y)
            x+=size*cos(theta)/steps
            y+=size*sin(theta)/steps
            if x<3 or x>1020 or y<2 or y>509:break
            stroke(a,(x,y),r*(.33+.67*f),.48+.44*f)
            if level and i%4==2:
                direction=1 if (i//4)%2 else -1
                branch(x,y,theta+direction*rand.uniform(.58,1.03),size*f*.42,r*.58,8,level-1)
    for i in range(10):
        branch(30,52*i+.1,rand.uniform(-.32,.25),rand.randint(378,518),rand.uniform(1.2,2.8),26)
    for j in range(29):
        branch(172+j*12,(j%2)*511,(-1)**j*rand.uniform(.5,1.2),rand.uniform(62,171),1.1,10,1)
    for i in range(9):
        branch(64,34+57*i,rand.uniform(-.42,.42),rand.randint(336,469),rand.uniform(1.9,3.4),28)
    for y in (123,350):
        for j in range(31):
            branch(559+j*14,y+rand.uniform(-25,25),(-1)**j*rand.uniform(.66,1.4),rand.uniform(77,188),1.8,11,1)
    relief=vein*.45-np.roll(vein,3,axis=0)*.24
    ink[512:,:]=.81+mottling[512:,:]*.68+.024*fiber[512:,:]+relief
    # Feather shaft, short broken barbs, narrow trailing notches.
    y=(Y[:280,512:]-141)
    x=X[:280,512:]-512
    bend=np.abs(y)
    grain=mid[:280,512:]+.64*pore[:280,512:]
    phase=x-.61*bend-.0017*bend*bend+1.13*grain
    vanes=.037*np.sin(phase*1.37)+.048*np.cos(phase*.368)
    barbs=.29*np.exp(-((phase%32-16)/2.54)**2)
    ink[:280,512:]=(.79+mottling[:280,512:]*.69+vanes+barbs+.49*np.exp(-.014*y*y)
                     -.085*np.exp(-.08*(y-6)**2))
    # Tight radial iris fibers, limbal ring, dark lid shadow and a vertical pupil.
    x=(X[280:512,512:]-768)/250
    y=(Y[280:512,512:]-396)/110
    r=np.sqrt((x*1.94)**2+y*y)
    a=np.arctan2(y,x*1.94)
    rays=.086*np.sin(62*a+3*r)+.105*np.cos(39*a-4*r)+.053*np.sin(93*a+3*r)
    iris=(.956+1.65*rays+.128*np.cos(18*r+np.sin(23*a))-.26*y)*np.clip((1.13-r)*5.2,.082,1)
    iris*=np.clip((np.abs(x)+.111*y*y-.087)*93,.032,1)
    iris+=1.12*np.exp(-((x+.108)**2+(y-.29)**2*.34)/.0018)
    iris+=.84*np.exp(-((x-.06)**2+(y+.41)**2*.31)/.00067)
    ink[280:512,512:]=iris
    colors=np.repeat(ink[:,:,None],4,axis=2)
    # The other half of the membrane chart holds Volta's two capillary
    # networks. Paint these on the web to avoid extra geometry and seams.
    w=colors[512:,512:,:3]
    f=(Y[512:,512:]-512)/512
    t=(X[512:,512:]-512)/512
    striation=np.sin(157*t-12*f+1.4*mid[512:,512:]+.6*pore[512:,512:])
    navy=np.array([.051,.192,.535])
    w[:]=navy*(w+.27*f[:,:,None]+.47*np.maximum(striation[:,:,None],0)**10*f[:,:,None]**2)
    w[:,:,1]+=.115*f*f
    for cold in (True,False):
        vein.fill(0)
        last=None
        for j in range(83):
            x=523+6*j
            y=(332 if cold else 151)+23*sin(.185*j)+15*sin(.41*j+2)+rand.uniform(-6,6)
            if last is not None:
                stroke(last,(x,y),3.9-j*.026,.97)
            if j%3==1:
                sign=1 if (j//3)%2 else -1
                branch(x,y,sign*rand.uniform(.70,1.7),rand.uniform(72,179),rand.uniform(1.36,2.5),13)
            last=x,y
        hue=np.array([.27,.95,1.] if cold else [1.,.85,.08])
        mask=vein[:,512:,None]*np.clip(.85+.38*broad[512:,512:,None]+.16*pore[512:,512:,None],.49,1.33)
        w[:]=w*(1-.89*mask)+hue*mask
    colors[:,:,3]=1.
    return np.clip(colors,0.011,1.).astype('f')

def material(light=False):
    pixels=pigment()
    if light:
        pixels=pixels.reshape(512,2,512,2,4).mean(axis=(1,3))
    res=pixels.shape[0]
    image=bpy.data.images.new("Scutes | fiber, coiling veins, flight barbs and iris",res,res,alpha=False)
    image.pixels.foreach_set(pixels.ravel())
    image.update()
    image.pack()
    m=bpy.data.materials.new('Drakes | Weathered horn and hide')
    m.use_nodes=True
    m.use_backface_culling=True
    nodes=m.node_tree.nodes
    connect=m.node_tree.links.new
    def node(kind,x,y):
        n=nodes.new(kind);n.location=(x,y)
        return n
    surface=nodes.get('Principled BSDF')
    surface.inputs['Roughness'].default_value=.73
    surface.inputs['Specular IOR Level'].default_value=.18
    vertex=node('ShaderNodeVertexColor',-870,450)
    vertex.layer_name='Finish'
    tex=node('ShaderNodeTexImage',-890,175)
    tex.image=image
    tex.interpolation='Linear'
    mix=node('ShaderNodeMixRGB',-420,402)
    mix.blend_type='MULTIPLY'
    mix.inputs[0].default_value=1.
    connect(vertex.outputs[0],mix.inputs[1])
    connect(tex.outputs[0],mix.inputs[2])
    connect(mix.outputs[0],surface.inputs['Base Color'])
    bump=node('ShaderNodeBump',-320,-83)
    bump.inputs['Strength'].default_value=.40
    bump.inputs['Distance'].default_value=.035
    connect(tex.outputs[0],bump.inputs['Height'])
    connect(bump.outputs[0],surface.inputs['Normal'])
    return m,tex,mix,surface

def coordinates(mesh,part):
    # Fold the triplanar grain into the lower left quadrant. Custom charts
    # on irises, plumes, individual scutes and wing panels take precedence.
    xyz=np.asarray(part.p)
    u=xyz[:,0]*.73+xyz[:,1]*.55+xyz[:,2]*.17
    v=xyz[:,2]*.87-xyz[:,1]*.54-xyz[:,0]*.10
    def fold(t):return .009+.482*np.abs(np.remainder(t/276.,2)-1)
    uv=np.stack([fold(u),fold(v)],axis=1).astype('f')
    for j,xy in enumerate(part.uv):
        if xy is not None:uv[j]=xy
    layer=mesh.uv_layers.new(name='Patina')
    ids=np.empty(len(mesh.loops),'i')
    mesh.loops.foreach_get("vertex_index",ids)
    layer.data.foreach_set('uv',uv[ids].ravel())
