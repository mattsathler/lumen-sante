"""Build one Legacy world cell, preserving the indices used by neighbouring cells."""
from collections import defaultdict
import json
import numpy as np
import shapely as S
from geometry import DATA, walk, levels, world, origin, base, local, vertices, ET

CELL = "navmesh[105][126].ynv"
WALL = "16383:16383, 16383:16383"
# Exact thresholds on the two flights of the return staircase.
LEFT = (-10.95,-9.65)
RIGHT = (-7.55,-6.22)
RAMPS = ((-23.65,-18.55),(20.87,26.05))
DOORS = ((-12.05,-10.55),(-2.96,-1.44),(3.85,5.36),(12.98,14.49))
ROOF = ((4.05,5.58),(20.36,21.9))

def line(pair,y,z):
    return [(x,y,z) for x in pair]

def strip(a,b):
    return [a[0],a[1],b[1],b[0]]

def main_part(shape):
    return max(S.get_parts(shape),key=lambda p:p.area)

def apron(shape,pair,y,depth):
    x1,x2=pair
    return shape | S.box(x1,min(y,y+depth),x2,max(y,y+depth))

def surfaces():
    for i,z in enumerate(levels):
        f = S.set_precision(walk(i),0)
        if i<4:
            f -= S.box(-11.6,-9.35,-5.65,-1.3)
            if i<3:
                f = apron(f,LEFT,-1.85,1)
            if i>0:
                f = apron(f,RIGHT,-2.9 if i==3 else -2.55,2)
        if i==0:
            for a,b in RAMPS:
                f -= S.box(a-.6,-12,b+.6,3.6)
                f = apron(f,(a,b),2.8,1.4)
        if i==1:
            f -= S.box(-25,-20,25,-14.45)
            for pair in DOORS:
                f = apron(f,pair,-14.8,1)
        if i==4:
            f -= S.box(0,-6,26,-3.5)
            for pair in ROOF:
                f = apron(f,pair,-3.85,1)
        # Collapse near-collinear samples before triangulation and YNV quantisation.
        f = main_part(f).simplify(.025)
        for t in S.get_parts(S.constrained_delaunay_triangles(f)):
            yield [(x,y,z) for x,y in list(t.exterior.coords)[:-1]],"floor"+str(i)
    for i,mid in enumerate((-31.90,-26.95,-22.01)):
        a,b = line(LEFT,-5.75,mid),line(RIGHT,-6.45,mid)
        yield strip(a,line(LEFT,-1.85,levels[i])),"stairs"
        yield strip(b,line(RIGHT,-2.9 if i==2 else -2.55,levels[i+1])),"stairs"
        # The inside railing runs to y=-6.7. Turn behind it.
        left,right=line(LEFT,-7,mid),line(RIGHT,-7,mid)
        yield strip(left,a),"landing"
        yield strip(right,b),"landing"
        for pair in (LEFT,(LEFT[1],RIGHT[0]),RIGHT):
            yield strip(line(pair,-8.86,mid),line(pair,-7,mid)),"landing"
    for pair in RAMPS:
        for (y,z),(yy,zz) in zip([(-12.9,-29.46),(-11.78,-29.64),(2.27,-34.16)],
                                  [(-11.78,-29.64),(2.27,-34.16),(2.8,levels[0])]):
            yield strip(line(pair,y,z),line(pair,yy,zz)),"ramp"

def edges(poly):
    return [s.strip() for s in poly.findtext("Edges").strip().splitlines()]

def write_edges(poly,values):
    poly.find("Edges").text = "\n    "+"\n    ".join(values)+"\n   "

def link(i):
    return f"4235:{i}, 4235:{i}"

def key(a,b):
    return tuple(sorted((tuple(np.round(a,5)),tuple(np.round(b,5)))))

def cafe_sidewalk(root):
    # The Legacy sidewalk runs through the chairs beside the first cafe pillar.
    # Shorten both shared edges of 338, retaining its door and the street link.
    main, cafe, street = (vertices(root[i]) for i in (338,171,29))
    assert edges(root[338])[:3] == [link(171), WALL, link(29)]
    assert edges(root[171])[:3] == [link(2752), WALL, link(338)]
    assert edges(root[2752])[3] == link(171) and edges(root[29])[4] == link(338)
    main[1] = cafe[2] = main[0] + .47*(main[1]-main[0])
    main[2] = street[5] = main[3] + .46*(main[2]-main[3])
    # Keep the facade passage via 1602. Close the diagonal into the seating area.
    write_edges(root[171],[WALL]+edges(root[171])[2:])
    write_edges(root[2752],edges(root[2752])[:3]+[WALL])
    for idx,vs in [(171,np.delete(cafe,1,axis=0)),(338,main),(29,street)]:
        shape=S.Polygon(vs[:,:2])
        assert shape.is_valid and shape.exterior.is_ccw and shape.equals(shape.convex_hull)
        root[idx].find("Vertices").text="\n"+"\n".join(", ".join(map(str,v)) for v in vs)+"\n"

def build():
    doc=base()
    root=doc.find("Polygons")
    original=len(root)
    # The original cell contains mesh on top of the unmodified tower. Reuse
    # affected slots so that no street or adjacent cell changes its polygon IDs.
    free=[]
    for j,p in enumerate(root):
        vs=local(vertices(p)-origin)
        if abs(vs[:,2].mean()-27.65)<.1 and S.Polygon(vs[:,:2]).intersects(S.box(2,-4,24,5)):
            assert p.find("Portals") is None
            free.append(j)
    for p in root:
        write_edges(p,[WALL if any(h.startswith("4235:") and int(h[5:]) in free
                       for h in e.split(", ")) else e for e in edges(p)])
    minimum=doc.find("BBMin")
    minimum.set("z","76")
    doc.find("BBSize").set("z",str(float(doc.find("BBMax").get("z"))-76))
    created={}
    seam=defaultdict(list)
    def insert(pts,kind):
        vs=np.asarray(pts)
        shape=S.Polygon(vs[:,:2])
        assert shape.area>.00002 and shape.is_valid, (vs,kind)
        if not shape.exterior.is_ccw:
            vs=vs[::-1]
        if shape.convex_hull.area-shape.area>.00001:
            for tri in S.get_parts(S.constrained_delaunay_triangles(shape)):
                insert([vs[np.argmin(np.linalg.norm(vs[:,:2]-xy,axis=1))] for xy in list(tri.exterior.coords)[:-1]],kind)
            return
        idx=free.pop() if free else len(root)
        p=ET.Element("Item")
        if idx<len(root):
            root[idx]=p
        else:
            root.append(p)
        created[idx]=kind
        centre=vs.mean(axis=0)
        xy=np.clip(np.rint((centre[:2]-np.floor(centre[:2]/2)*2)*127),0,255).astype(int)
        ET.SubElement(p,"Flags").text=f"0 0 0 131 {xy[0]} {xy[1]}"
        ET.SubElement(p,"Vertices").text="\n"+"\n".join(", ".join(f"{k:.7f}" for k in v) for v in vs)+"\n"
        ET.SubElement(p,"Edges")
        write_edges(p,[WALL]*len(vs))
        for j,v in enumerate(vs):
            seam[key(v,vs[(j+1)%len(vs)])].append((idx,j))

    for xyz,kind in surfaces():
        insert(world(xyz),kind)
    assert not free
    cafe_sidewalk(root)
    # Stitch to actual open edges. Narrow oversized sidewalk edges at the two main doors.
    for idx,j,pair,y,z in [(338,4,DOORS[1],-14.8,levels[1]),(387,1,DOORS[2],-14.8,levels[1]),
                           (2302,3,DOORS[0],-14.8,levels[1]),(2008,3,DOORS[3],-14.8,levels[1]),
                           (2361,3,RAMPS[0],-12.9,-29.46),(2110,4,RAMPS[1],-12.9,-29.46),
                           (324,2,ROOF[0],-3.85,levels[4]),(1438,1,ROOF[1],-3.85,levels[4])]:
        p=root[idx]
        vs=vertices(p)
        a,b=vs[j],vs[(j+1)%len(vs)]
        es=edges(p)
        assert es[j]==WALL,(idx,j,es[j])
        if idx==2008:
            vs[3:5] = world(line((13.01,14.39),-15.25,levels[1]))[::-1]
            a,b=vs[3:5]
            p.find("Vertices").text="\n"+"\n".join(", ".join(map(str,t)) for t in vs)+"\n"
        if idx in (338,387):
            ax,bx=local(np.array([a,b])-origin)[:,0]
            u,v=[a+(b-a)*(x-ax)/(bx-ax) for x in pair[::-1]]
            assert 0<(pair[1]-ax)/(bx-ax)<(pair[0]-ax)/(bx-ax)<1
            p.find("Vertices").text="\n"+"\n".join(", ".join(map(str,t)) for t in [*vs[:j+1],u,v,*vs[j+1:]])+"\n"
            write_edges(p,es[:j]+[WALL]*3+es[j+1:])
            j+=1
            a,b=u,v
        seam[key(a,b)].append((idx,j))
        end=world(line(pair,y,z))
        # Original polygon traverses the shared edge in reverse.
        insert([b,a,end[1],end[0]],"access")
    for coords,sides in seam.items():
        if len(sides)==1:
            continue
        assert len(sides)==2,coords
        for (idx,j),(other,_) in (sides,sides[::-1]):
            es=edges(root[idx])
            es[j]=link(other)
            write_edges(root[idx],es)
    ET.indent(doc)
    doc.write(DATA/"Eclipse.ynv.xml",encoding="utf-8",xml_declaration=True)
    (DATA/"created.json").write_text(json.dumps(created))
    print(original,len(root),len(created))

if __name__=="__main__":
    build()
