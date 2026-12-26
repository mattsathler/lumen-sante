"""Split the supplied CodeWalker drawable at existing mesh islands, preserving source vertices."""
import copy
import io
import json
import struct
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

import numpy as np
from PIL import Image

source = Path(sys.argv[1])
out = Path(sys.argv[2])
out.mkdir(exist_ok=True, parents=True)
original = ET.parse(source / "original.ydr.xml").getroot()
geos = original.find(".//Geometries")
parts = []
for geo in geos:
    shader = int(geo.find("ShaderIndex").get("value"))
    lines = [s.strip() for s in geo.findtext("VertexBuffer/Data").splitlines() if s.strip()]
    vertices = np.array([list(map(float, s.split())) for s in lines], dtype="<f4")
    triangles = np.fromstring(geo.findtext("IndexBuffer/Data"), sep=" ", dtype=int).reshape(-1,3)
    links = {}
    for i, tri in enumerate(triangles):
        for j in tri:
            links.setdefault(tuple(vertices[j,:3]), set()).add(i)
    remaining = set(range(len(triangles)))
    while remaining:
        stack = [min(remaining)]
        used = set()
        while stack:
            i = stack.pop()
            if i in used:
                continue
            used.add(i)
            for j in triangles[i]:
                stack.extend(links[tuple(vertices[j,:3])] - used)
        remaining -= used
        ids, indices = np.unique(triangles[sorted(used)].ravel(), return_inverse=True)
        v = vertices[ids]
        assert np.array_equal(v[indices], vertices[triangles[sorted(used)].ravel()])
        parts.append((shader, geo, [lines[i] for i in ids], v, indices))

labels = ["Seal", "Plunger", "Barrel", "Hub", "Needle"]
assert [(p[0],len(p[4])//3) for p in parts] == [(0,46),(1,260),(1,464),(1,84),(2,44)]
groups = {"ls_syringe": [2,3,4], "ls_piston":[0,1]}

# Preserve the actual articulated geometry for sessions without streamed archetypes.
# The native path retains full shaders; the embedded path samples the diffuse maps.
textures = [np.array(Image.open(source/(name+".dds")).convert("RGBA"))
            for name in ["prop_black_rub_01","p_syringe_2p_syringe_2_a","prop_chrome_64"]]
with (out/"Syringe.mesh").open("wb") as mesh:
    for i in [4,3,0,1,2]:
        shader,_,_,v,idx=parts[i]
        pos,remap=np.unique(v[:,:3],axis=0,return_inverse=True)
        mesh.write(struct.pack("<?HH",i in groups["ls_piston"],len(pos),len(idx)//3))
        mesh.write(pos.astype("<f4").tobytes())
        image=textures[shader]
        for tri in idx.reshape(-1,3):
            u,w=v[tri,10:12].mean(0)%1
            rgba=image[int(w*image.shape[0]),int(u*image.shape[1])]
            mesh.write(struct.pack("<3H4B",*remap.ravel()[tri],*rgba))

def xyz(el, vec):
    for key, n in zip("xyz",vec):
        el.set(key, str(float(n)))

def bounds(element, vertices):
    low, high = vertices[:,:3].min(0), vertices[:,:3].max(0)
    xyz(element.find("BoundingBoxMin"),low)
    xyz(element.find("BoundingBoxMax"),high)
    return low,high

for name, group in groups.items():
    root = copy.deepcopy(original)
    root.find("Name").text = name + ".#dr"
    dest = root.find(".//Geometries")
    dest.clear()
    for i in group:
        shader, geo, lines, v, indices = parts[i]
        item = copy.deepcopy(geo)
        item.find("VertexBuffer/Data").text = "\n"+"\n".join(lines)+"\n"
        item.find("IndexBuffer/Data").text = "\n"+" ".join(map(str,indices))+"\n"
        bounds(item,v)
        dest.append(item)
    low,high = bounds(root,np.concatenate([parts[i][3] for i in group]))
    xyz(root.find("BoundingSphereCenter"),(low+high)*.5)
    root.find("BoundingSphereRadius").set("value",str(float(np.linalg.norm(high-low)*.5)))
    root.remove(root.find("Bounds"))  # visual-only entities, no physics
    ET.indent(root)
    ET.ElementTree(root).write(source/(name+".ydr.xml"),encoding="utf-8",xml_declaration=True)

# glTF uses +Y up. Keep original local coordinates and rotate the common parent.
doc = dict(asset={"version":"2.0"}, scene=0, scenes=[{"nodes":[0]}],
           nodes=[dict(name="Syringe",rotation=[-2**-.5,0,0,2**-.5],children=[1,2]),
                  dict(name="Body",children=[5,6,7]),dict(name="Piston",children=[3,4])],
           meshes=[],materials=[],textures=[],images=[],accessors=[],bufferViews=[])
buf = bytearray()
def view(b):
    buf.extend(bytes(-len(buf)%4))
    doc["bufferViews"].append(dict(buffer=0,byteOffset=len(buf),byteLength=len(b)))
    buf.extend(b)
    return len(doc["bufferViews"])-1

def accessor(arr, typ, index=False):
    a = np.ascontiguousarray(arr, dtype="<u2" if index else "<f4")
    item = dict(bufferView=view(a.tobytes()),componentType=5123 if index else 5126,
                count=len(a),type=typ)
    if typ=="VEC3":
        item.update(min=a.min(0).tolist(),max=a.max(0).tolist())
    doc["accessors"].append(item)
    return len(doc["accessors"])-1

for i,name in enumerate(["prop_black_rub_01","p_syringe_2p_syringe_2_a","prop_chrome_64"]):
    image = Image.open(source/(name+".dds"))
    data = io.BytesIO()
    image.save(data, format="PNG")
    doc["images"].append(dict(bufferView=view(data.getvalue()),mimeType="image/png",name=name))
    doc["textures"].append(dict(source=i))
    doc["materials"].append(dict(name=name,alphaMode="BLEND" if i==1 else "OPAQUE",
        pbrMetallicRoughness=dict(baseColorTexture=dict(index=i),metallicFactor=1 if i==2 else 0,
                                 roughnessFactor=[.8,.27,.22][i])))
for i,(shader,geo,lines,v,idx) in enumerate(parts):
    normals=v[:,3:6]
    normals=normals/np.linalg.norm(normals,axis=1,keepdims=True)
    assert np.isfinite(normals).all()
    attrs=dict(POSITION=accessor(v[:,:3],"VEC3"),NORMAL=accessor(normals,"VEC3"),
               TEXCOORD_0=accessor(v[:,10:12],"VEC2"))
    doc["meshes"].append(dict(name=labels[i],primitives=[dict(attributes=attrs,
        material=shader,indices=accessor(idx,"SCALAR",True))]))
    doc["nodes"].append(dict(name=labels[i],mesh=i))
doc["animations"]=[dict(name="Aspiration",channels=[dict(sampler=0,target=dict(node=2,path="translation"))],
    samplers=[dict(input=accessor([0,1],"SCALAR"),output=accessor([[0,0,0],[0,0,.055]],"VEC3"))])]
doc["accessors"][-2].update(min=[0],max=[1])
# The liquid occupies the bore up to the moving conical rubber seal.
def liquid(stroke):
    r=.00715*min(1.,stroke/.003)
    points=[[0,0,-.06445],[0,0,-.05029297+stroke]]
    for i in range(24):
        a=i*np.pi/12
        for z in [-.06445,-.04638672+stroke]:
            points.append([r*np.cos(a),r*np.sin(a),z])
    return np.array(points)

faces=[]
for i in range(24):
    a,b=2+i*2,2+(i+1)%24*2
    faces.extend([a,b,b+1,a,b+1,a+1,0,b,a,1,a+1,b+1])
full=liquid(.055)
doc["materials"].append(dict(name="Blood",pbrMetallicRoughness=dict(
    baseColorFactor=[.17,.003,.009,1],metallicFactor=0,roughnessFactor=.38)))
doc["meshes"].append(dict(name="Blood",weights=[1,0],primitives=[dict(
    attributes=dict(POSITION=accessor(full,"VEC3")),material=3,indices=accessor(faces,"SCALAR",True),
    targets=[dict(POSITION=accessor(liquid(s)-full,"VEC3")) for s in [0,.003]])]))
doc["nodes"].append(dict(name="Blood",mesh=5))
doc["nodes"][1]["children"].append(8)
anim=doc["animations"][0]
times=accessor([0,.003/.055,1],"SCALAR")
doc["accessors"][times].update(min=[0],max=[1])
anim["samplers"].append(dict(input=times,output=accessor([1,0,0,1,0,0],"SCALAR")))
anim["channels"].append(dict(sampler=1,target=dict(node=8,path="weights")))
doc["buffers"]=[dict(byteLength=len(buf))]
j=json.dumps(doc,separators=(",",":"),allow_nan=False).encode()
j+=b" "*(-len(j)%4)
buf.extend(bytes(-len(buf)%4))
(out/"Syringe.glb").write_bytes(struct.pack("<4sIII4s",b"glTF",2,28+len(j)+len(buf),len(j),b"JSON")+
    j+struct.pack("<I4s",len(buf),b"BIN\0")+buf)
print([(name,sum(len(parts[i][4])//3 for i in group)) for name,group in groups.items()])
