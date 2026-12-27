"""Blender background bake. Run from the root as documented in Documentation/PipV2.md."""
import sys
import struct
from pathlib import Path
from mathutils.bvhtree import BVHTree

here=Path(__file__).resolve().parent
sys.path[:0]=[str(here),str(here.parents[1]/'Wardrobe')]
sys.dont_write_bytecode=True
from craft import *
from Rebuild import validate
from carriages import coach,wheel
from ordnance import mortar
from tailor import crown,suit,silk

def shade(p,n,c,f):
    # Short contact shadows in the creases. Ambient light stays independent
    # of the camera and the wheels can turn without turning a baked sun.
    tree=BVHTree.FromPolygons(p.tolist(),f.tolist(),all_triangles=True)
    rays=[Vector((cos(i*2.4)*(1-z*z)**.5,sin(i*2.4)*(1-z*z)**.5,z))
          for i in range(28) for z in [(i+.5)/14-1]]
    dark=[]
    for pt,normal in zip(p,n):
        base=Vector(pt+normal*.002)
        v=Vector(normal)
        occlusion=0.
        for ray in rays:
            d=ray.dot(v)
            if d<.05: continue
            h=tree.ray_cast(base,ray,.143)[3]
            if h is not None: occlusion+=d*(1-h/.143)
        dark.append(occlusion/7)
    dark=np.array(dark)
    means=np.bincount(f.ravel(),weights=dark[f[:,[1,2,0]].ravel()],minlength=len(p))
    dark=.54*dark+.46*means/np.maximum(1,np.bincount(f.ravel(),minlength=len(p)))
    c[:,:3]*=1-dark[:,None]*[.48,.55,.47]

def write(name):
    offsets=np.cumsum([0]+[len(p[0]) for p in parts])
    p,n,c=[np.vstack(rows) for rows in list(zip(*parts))[:3]]
    f=np.vstack([obj[3]+d for d,obj in zip(offsets,parts)])
    parts.clear()
    a,b,d=p[f].transpose(1,0,2)
    normal=np.cross(b-a,d-a)
    flip=(normal*n[f].mean(axis=1)).sum(axis=1)<0
    f[flip]=f[flip,::-1]
    f=f[np.linalg.norm(normal,axis=1)>1.e-11]
    shade(p,n,c,f)
    data=struct.pack('<ii',len(p),f.size)+np.c_[p,n].astype('<f4').tobytes()
    data+=c.clip(0,255).round().astype('u1').tobytes()+f.astype('<i4').tobytes()
    validate(name,data)
    print(name,len(p),'vertices',len(f),'triangles',flush=True)
    path=dest/(name+'.regalia')
    if not path.exists() or path.read_bytes()!=data:
        path.write_bytes(data)

dest=Path('Temp/OutfitsV2')
dest.mkdir(parents=True,exist_ok=True)
options=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
builders={'Wheel':wheel,'Carriage':coach,'Mortar':mortar,'Hat':crown,'Suit':suit,'Silk':silk}
for key,build in builders.items():
    if options and key not in options: continue
    for id,palette in enumerate(kits):
        build(id,palette)
        write(str(id)+'_'+key)
