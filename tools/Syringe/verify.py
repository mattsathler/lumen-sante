"""Check the decoded rebuilt models against the original vertex by vertex."""
import xml.etree.ElementTree as ET
from pathlib import Path
from collections import Counter
import sys
import json
import struct
import numpy as np

folder = Path(sys.argv[1])

def load(name):
    root = ET.parse(folder / name).getroot()
    triangles = Counter()
    for geom in root.find(".//Geometries"):
        shader = int(geom.find("ShaderIndex").get("value"))
        v = np.fromstring(geom.findtext("VertexBuffer/Data"),sep=" ",dtype="<f4").reshape(-1,12)
        idx = np.fromstring(geom.findtext("IndexBuffer/Data"),sep=" ",dtype=int)
        for tri in v[idx].reshape(-1,3,12):
            triangles[shader,tri.tobytes()] += 1
    return triangles, ET.tostring(root.find("ShaderGroup"))

original, shaders = load("original.ydr.xml")
barrel, a = load("ls_syringe.check.xml")
piston, b = load("ls_piston.check.xml")
assert a == b == shaders, "Shader or texture mismatch"
assert barrel + piston == original, "Rebuilt model changed triangle data"
print(sum(original.values()), "triangles identical, including positions, UVs, vertex colors, normals and material indices")

glb = (folder.parent/"Syringe"/"Syringe.glb").read_bytes()
magic,version,size,length,tag = struct.unpack_from("<4sIII4s",glb)
assert (magic,version,size,tag)==(b"glTF",2,len(glb),b"JSON")
doc=json.loads(glb[20:20+length])
def read(index):
    a=doc["accessors"][index]
    view=doc["bufferViews"][a["bufferView"]]
    return np.frombuffer(glb,dtype="<f4",offset=28+length+view["byteOffset"],
                         count=view["byteLength"]//4).reshape(a["count"],-1)

animation=doc["animations"][0]
assert [c["target"]["node"] for c in animation["channels"]]==[2,8]
piston,fluid=animation["samplers"]
primitive=doc["meshes"][5]["primitives"][0]
full=read(primitive["attributes"]["POSITION"])
targets=np.array([read(t["POSITION"]) for t in primitive["targets"]])
weights=read(fluid["output"]).reshape(-1,2)
for time in np.linspace(0,1,101):
    z=np.interp(time,read(piston["input"]).ravel(),read(piston["output"])[:,2])
    w=[np.interp(time,read(fluid["input"]).ravel(),col) for col in weights.T]
    points=full+np.tensordot(w,targets,axes=1)
    assert np.allclose(points[2::2,2],-.06445)
    assert np.allclose(points[3::2,2],-.04638672+z,atol=1e-7)
    assert abs(points[1,2]-(-.05029297+z))<1e-7
    assert np.max(np.linalg.norm(points[:,:2],axis=1)) < .0083
print("GLB liquid inside barrel and against seal at 101 animation samples")
