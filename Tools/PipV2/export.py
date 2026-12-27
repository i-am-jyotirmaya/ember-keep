"""Run in PipV2.blend. The parent empties are the Unity joint frames.
Local component edits, paint, groom coordinates and shape keys are exported.
"""
import bpy
import numpy as np
from pathlib import Path
import struct

dest = Path(bpy.data.filepath).parents[2] / 'Temp/PipV2'
dest.mkdir(parents=True, exist_ok=True)


def read(data, field, width):
    buf = np.empty(len(data)*width, np.float32)
    data.foreach_get(field, buf)
    return buf.reshape(-1, width)


def collect(obj, start):
    m = obj.data
    mat = np.array(obj.matrix_local)
    # Blender Z up to game Y up. Reflect winding as well as positions.
    rot = mat[[0, 2, 1], :3]
    vertices = read(m.vertices, 'co', 3) @ rot.T + mat[[0, 2, 1], 3]
    normals = read(m.attributes['Direction'].data, 'vector', 3) @ np.linalg.inv(rot)
    normals /= np.linalg.norm(normals, axis=1, keepdims=True)
    paint = read(m.color_attributes['Paint'].data, 'color_srgb', 4)
    groom = read(m.attributes['Groom'].data, 'vector', 3)
    # Negative dye marks entire detachable pieces. Preserve the original
    # aviator in the prefab and detach these faces once on the dyed copy.
    if obj.name.startswith(('09 Aviator cap', '10 Jacket', '10 Straps', '14 Cravat')):
        groom[:, 2] = -1
    elif obj.name.startswith(('11 Boot', '12 Sleeve')):
        # Preserve the metal edging, cream cuffs and black soles.
        cloth = (groom[:, 2] == 0) & (paint[:, 0] > .15) & (paint[:, 1] < .59)
        groom[cloth, 2] = 5 if obj.name.startswith('11') else 6
    bend = read(m.attributes['Bend'].data, 'value', 1)
    part = read(m.attributes['FacePart'].data, 'value', 1)
    delta = np.zeros_like(vertices)
    if m.shape_keys:
        keys = m.shape_keys.key_blocks
        delta = (read(keys['Close mouth'].data,'co',3) - read(keys[0].data,'co',3)) @ rot.T
    faces = np.empty(3*len(m.loop_triangles), np.int32)
    m.loop_triangles.foreach_get('vertices', faces)
    faces = faces.reshape(-1,3) + start
    if np.linalg.det(rot) < 0:
        faces = faces[:, ::-1]
    return (np.column_stack((vertices, normals, part, delta, groom, bend)),
            np.rint(255*paint).clip(0,255).astype('u1'), faces)


for bone in sorted(bpy.context.scene.objects, key=lambda o:o.name):
    if not bone.get('export'):
        continue
    parts, offset = [], 0
    for obj in sorted(bone.children, key=lambda o:o.name):
        part = collect(obj, offset)
        parts.append(part)
        offset += len(part[0])
    block, colors, faces = map(np.vstack, zip(*parts))
    assert offset < 65535 and np.isfinite(block).all()
    with (dest / (bone.name+'.bin')).open('wb') as stream:
        stream.write(struct.pack('<ii', offset, faces.size))
        block.astype('<f4').tofile(stream)
        colors.tofile(stream)
        faces.astype('<i4').tofile(stream)
    print(bone.name, offset, 'vertices,', len(faces), 'triangles')

# Periodic combed fur data. V follows the length of each lock. The channels
# encode variation in pigment, the slope across strands and a silky glint.
rng = np.random.default_rng(321)
y, x = np.mgrid[0:512, 0:512] / 512.
def field(w, h, u, v):
    a = rng.normal(size=(h, w))
    u, v = u*w, v*h
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    f, g = u-i, v-j
    f, g = f*f*(3-2*f), g*g*(3-2*g)
    return sum(a[(j+dy)%h,(i+dx)%w]*(f if dx else 1-f)*(g if dy else 1-g)
               for dy in (0,1) for dx in (0,1))

warp = x+.018*field(6,3,x,y)+.004*field(28,8,x,y)
knots = field(30,6,warp,y)
fur = .38*knots+.61*field(123,8,warp,y)+.48*field(220,14,warp,y)
slope = np.roll(fur,1,1)-np.roll(fur,-1,1)
np.clip(128+np.stack((69*fur,64*slope,47*knots),2),0,255).astype('u1').tofile(dest/'Velvet.rgb')
