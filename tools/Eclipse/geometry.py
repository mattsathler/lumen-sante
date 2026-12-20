"""Collision coordinates in metres relative to the Eclipse MLO."""
from pathlib import Path
import xml.etree.ElementTree as ET
from itertools import product
from functools import lru_cache
import numpy as np
import shapely as S

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / "artifacts"
def source(name):
    return ET.parse(DATA / (name + ".xml"))

def vector(node):
    return np.array([float(node.get(k)) for k in "xyz"])

instance = source("shmann_ehos_mlo.ymap").find("entities/Item[@type='CMloInstanceDef']")
origin = vector(instance.find("position"))
mlo = source("shmann_ehos_props.ytyp").find("archetypes/Item[@type='CMloArchetypeDef']")
rooms = [item.findtext("name") for item in mlo.findall("rooms/Item")]

def collision(name):
    for part in source(name+".ybn").findall("Bounds/Children/Item"):
        center = vector(part.find("GeometryCenter"))
        transform = np.fromstring(part.findtext("CompositeTransform"),sep=" ").reshape(4,4)
        v = np.fromstring(part.findtext("Vertices").replace(",", " "),sep=" ").reshape(-1,3)
        v = (v+center) @ transform[:3,:3] + transform[3,:3]
        if name != "shmann_ehos_col":
            v -= origin
        ids = [int(i.get("value")) for i in part.findall("Materials/Item/RoomID")]
        faces = part.findall("Polygons/Triangle")
        yield v[[[int(t.get(k)) for k in ("v1","v2","v3")] for t in faces]], np.array([ids[int(t.get("m"))] for t in faces])

# Building axes are rotated -5 degrees from world axes.
c, s = np.cos(np.deg2rad(5)), np.sin(np.deg2rad(5))
basis = np.array([[c,s,0],[-s,c,0],[0,0,1]])
def local(p):
    return np.asarray(p) @ basis
def world(p):
    return np.asarray(p) @ basis.T + origin

def boxes(name):
    for part in source(name+".ybn").findall("Bounds/Children/Item"):
        center = vector(part.find("GeometryCenter"))
        transform = np.fromstring(part.findtext("CompositeTransform"),sep=" ").reshape(4,4)
        v = np.fromstring(part.findtext("Vertices").replace(",", " "),sep=" ").reshape(-1,3)
        v = (v+center) @ transform[:3,:3] + transform[3,:3]
        for b in part.findall('Polygons/Box'):
            a = v[[int(b.get(k)) for k in ("v1","v2","v3","v4")]]
            yield local(np.vstack((a, 2*a.mean(0)-a)) - (0 if name=="shmann_ehos_col" else origin))

parts = list(collision("shmann_ehos_col"))
triangles = local(np.vstack([v for v,r in parts if len(v)]))
room_ids = np.concatenate([r for v,r in parts if len(v)])
levels = [-34.38,-29.416,-24.48,-19.755,27.621]
def flats(tris,z):
    a,b,d=tris.transpose(1,0,2)
    return (np.abs(tris[:,:,2]-z).max(1)<.055) & (np.cross(b-a,d-a)[:,2]>.0001)

def union(items):
    return S.union_all(items,grid_size=.005).buffer(.018,join_style=2).buffer(-.018,join_style=2)

def floors(z):
    return union(S.polygons(triangles[flats(triangles,z),:,:2]))

def obstacles(z):
    low,high=z+.21,z+1.82
    obs=[]
    for face in [*triangles,*boxes("shmann_ehos_col")]:
        if face[:,2].max() <= low or face[:,2].min() >= high:
            continue
        obs.append(S.MultiPoint(face[:,:2]).convex_hull.buffer(.26,quad_segs=2))
    return union(obs)

def base():
    return source('navmesh[105][126].ynv')

def vertices(item):
    return np.fromstring(item.findtext("Vertices").replace(",", " "),sep=" ").reshape(-1,3)

@lru_cache(maxsize=1)
def placed_objects():
    dependencies = {e.text for e in source("_manifest.ymf").findall(".//itypDepArray/Item")}
    catalog = {}
    for name in sorted(dependencies):
        folder = DATA if name.startswith("shmann_") else DATA/"EclipseCatalog"
        for a in ET.parse(folder/(name+".ytyp.xml")).findall("archetypes/Item"):
            catalog[a.findtext("name")] = a
    objects = []
    for entity in mlo.findall("entities/Item"):
        name = entity.findtext("archetypeName")
        a = catalog[name]
        if a.find("specialAttribute").get("value")=="7":
            continue
        if name.startswith("shmann_ehos_") and name[12:].startswith(("door","gdoor","ele","sign","poster","pic","lamp","tv","surlamp")):
            continue
        lo,hi = vector(a.find("bbMin")),vector(a.find("bbMax"))
        if name == "shmann_ehos_pharma3":
            # Drawable.Bound from the Legacy YDR. The 4 x 4 m YTYP box fills the aisles.
            lo = np.array([-1.4, -.2671841, .0042454])
            hi = np.array([1.4, .3328159, 1.804245])
        if not (.22 < max((hi-lo)[:2]) < 6):
            continue
        # MLO placements store the inverse rotation. Include tilt and non-unit scales.
        q = entity.find("rotation")
        axis = -vector(q)
        xy = float(entity.find("scaleXY").get("value"))
        corners = np.array(list(product(*zip(lo,hi)))) * [xy,xy,float(entity.find("scaleZ").get("value"))]
        v = corners + 2*np.cross(axis,np.cross(axis,corners)+float(q.get("w"))*corners)
        v = local(v+vector(entity.find("position")))
        objects.append((v[:,2].min(),v[:,2].max(),S.MultiPoint(v[:,:2]).convex_hull))
    return objects

def furniture(z):
    return S.union_all([shape.buffer(.32,join_style=2) for low,high,shape in placed_objects()
                        if high>z+.22 and low<z+1.6])

def walk(i):
    z = levels[i]
    blocked = furniture(z)
    shape = floors(z) - obstacles(z) - blocked
    # Keep moving lift cabins and unconnected recesses out of the static mesh.
    shape -= S.box(8.18,-3.75,16.9,-.56)
    shape = max(S.get_parts(shape),key=lambda p:p.area)
    shape = shape.buffer(-.12,join_style=2).buffer(.12,join_style=2)
    # Mitred corners can grow back into the clearance when closing slivers.
    shape = max(S.get_parts(shape - blocked),key=lambda p:p.area)
    return S.set_precision(shape.simplify(.055),.025)
