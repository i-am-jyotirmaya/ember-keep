"""Report disconnected surfaces by overlapping each closed shell with the base assembly."""
import bpy
from mathutils import Vector
from pathlib import Path
from mathutils.bvhtree import BVHTree
from collections import Counter

def measure(col):
    verts=[]; tris=[]; names=[]; edge=[]
    meshes=[o for o in col.objects if o.type=="MESH"]
    root=next(o for o in col.objects if not o.parent)
    for obj in meshes:
        m=obj.data
        st=len(verts)
        verts.extend([obj.matrix_world@v.co for v in m.vertices])
        tris.extend([tuple(st+i for i in f.vertices) for f in m.loop_triangles])
        edge.extend([(st+e.vertices[0],st+e.vertices[1]) for e in m.edges])
        names.extend([obj.name.split(" - ")[1]]*len(m.vertices))
    ids=list(range(len(verts)))
    def rep(x):
        while ids[x]!=x:
            ids[x]=ids[ids[x]]
            x=ids[x]
        return x
    def join(x,y): ids[rep(y)]=rep(x)
    for x,y in edge: join(x,y)
    tree=BVHTree.FromPolygons(verts,tris,all_triangles=True)
    for i,j in tree.overlap(tree):
        if i<j: join(tris[i][0],tris[j][0])
    counts=Counter(rep(i) for i in ids)
    main=counts.most_common(1)[0][0]
    base=BVHTree.FromPolygons(verts,[f for f in tris if rep(f[0])==main],all_triangles=True)
    issues=[]
    for group,size in counts.items():
        if group==main: continue
        vs=[verts[i] for i in range(len(ids)) if rep(i)==group]
        near=min([base.find_nearest(v)[3] for v in vs])
        cen=(sum(vs,Vector())/size-root.location)*150
        issues.append((round(near*150,1),size,names[group],(round(768+cen.x),round(512-cen.z),round(cen.y))))
    print(col.name,len(issues),'isolated groups',sum(t[1] for t in issues),'points',sorted(issues,reverse=True)[:28])
    assert not issues, col.name

# Record geometry before loading each GLB in an empty scene. All changes are in memory.
def bounds(objects,root):
    result={}
    for obj in objects:
        if obj.type!='MESH': continue
        mesh=obj.data
        assert len(mesh.materials)==1
        assert len(mesh.uv_layers)==1 and len(mesh.uv_layers.active.data)==len(mesh.loops)
        images=[n.image for n in mesh.materials[0].node_tree.nodes if n.type=='TEX_IMAGE']
        assert len(images)==1 and images[0] and tuple(images[0].size)==(resolution,resolution)
        assert images[0].packed_file, obj.name
        assert mesh.color_attributes and all(t.area>1e-10 for t in mesh.loop_triangles)
        p=[obj.matrix_world@v.co-root.location for v in mesh.vertices]
        result[obj.name]=(len(mesh.loop_triangles),[x for a in zip(*p) for x in (min(a),max(a))],obj.parent.name)
    return result

if __name__=='__main__':
    if not bpy.app.background:
        raise RuntimeError("Run this import check in background Blender.")
    path=Path(bpy.data.filepath)
    light=path.name=='DrakesV2-Light.blend'
    resolution=512 if light else 1024
    rigs={}
    for col in bpy.context.scene.collection.children:
        if not col.name.endswith('V2'): continue
        measure(col)
        assert len({obj.active_material for obj in col.objects if obj.type=="MESH"})==1
        rigs[col.name]=bounds(col.objects,bpy.data.objects[col.name])
    assert len(rigs)==4
    for name,original in rigs.items():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        src=path.parent/'DrakesV2-Mobile'/('Light' if light else '')/(name.replace(" ","")+".glb")
        bpy.ops.import_scene.gltf(filepath=str(src))
        bpy.context.view_layer.update()
        copy=bounds(bpy.context.scene.objects,bpy.data.objects[name])
        assert len(copy)==9 and set(copy)==set(original),name
        assert bpy.data.objects[name+' - Breath'].parent.name==name+' - Crown'
        for part,(tris,box,parent) in copy.items():
            count,ref,refparent=original[part]
            assert tris==count and parent==refparent,part
            assert max(abs(a-b) for a,b in zip(box,ref))<.0001,part
        print(name,'GLB round trip verified')
