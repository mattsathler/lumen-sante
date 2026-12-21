"""Check the decoded binary before packaging it. Run from Build.ps1."""
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED
from xml.dom import minidom
import hashlib
from story import STORY
from geometry import origin, ROOT, rooms, triangles, flats, room_ids, union, placed_objects, local
from navigation import DATA, CELL, base, edges, vertices, levels, world, ET, json, np, S, link

out = DATA / "Eclipse"
doc = ET.parse(DATA/"reloaded.xml")
ps = doc.findall("Polygons/Item")
before = base()
types = {int(k):v for k,v in json.loads((DATA/"created.json").read_text()).items()}
assert doc.find("AreaID").get("value")=="4235"
assert [edges(p) for p in ps]==[edges(p) for p in ET.parse(DATA/"Eclipse.ynv.xml").findall("Polygons/Item")]
for section in ("Portals","Points"):
    assert len(doc.find(section))==len(before.find(section))
def external(root):
    return [(i,e) for i,p in enumerate(root.find("Polygons")) for e in edges(p)
            if any(h.split(":")[0] not in ("4235","16383") for h in e.split(", "))]
assert external(doc)==external(before)
vs=[vertices(p) for p in ps]
# Check the edited street polygons after binary quantization, independently of
# the generated interior graph. The route 205 stall must be off the sidewalk.
for i in (29,338,171,2752):
    shape=S.Polygon(vs[i][:,:2])
    assert shape.is_valid and len(vs[i])==len(edges(ps[i]))
    assert shape.distance(S.Point(-682.2128,310.0524))>.60
    for j,e in enumerate(edges(ps[i])):
        if not e.startswith("4235:"):
            continue
        other=int(e.split(",")[0][5:])
        # Legacy 29 -> 1267 has no reverse link. Preserve its original edge.
        if (i,other)==(29,1267):
            original=before.find("Polygons")
            assert edges(original[i])[j]==e and edges(original[other])==edges(ps[other])
            assert np.max(abs(vs[i][j:j+2]-vertices(original[i])[j:j+2]))<.004
            continue
        k=edges(ps[other]).index(link(i))
        a,b=vs[i],vs[other]
        assert np.max(abs(a[[j,(j+1)%len(a)]]-b[[(k+1)%len(b),k]]))<.004
assert link(2752) not in edges(ps[171]) and link(171) not in edges(ps[2752])
for i,j in [(450,338),(338,171),(171,1602),(1602,2302),(2302,1959),(1959,2090),(2090,2605)]:
    assert link(j) in edges(ps[i]) and link(i) in edges(ps[j])
graph={}
for i in types:
    a=vs[i]
    assert len(a)==len(edges(ps[i])) and S.Polygon(a).is_valid and S.Polygon(a).exterior.is_ccw
    graph.setdefault(i,set())
    for j,e in enumerate(edges(ps[i])):
        if not e.startswith("4235:"):
            continue
        other=int(e.split(",")[0][5:])
        assert e==link(other) and link(i) in edges(ps[other])
        k=edges(ps[other]).index(link(i))
        b=vs[other]
        assert np.max(abs(a[[j,(j+1)%len(a)]]-b[[(k+1)%len(b),k]]))<.004,(i,other)
        graph[i].add(other)
        graph.setdefault(other,set()).add(i)

def flood(start):
    found=set()
    todo=[start]
    while todo:
        i=todo.pop()
        if i not in found:
            found.add(i)
            todo.extend(graph[i]-found)
    return found
main=flood(338)
roof=flood(324)
assert main.isdisjoint(roof) and main|roof==set(graph)
assert main-types.keys()=={338,387,2302,2008,2361,2110}
assert roof-types.keys()=={324,1438}
assert all((i in roof)==(vs[i][:,2].mean()>130) for i in types)

points={}
def add(name,xyz,group):
    pos=np.round(xyz,3)
    assert name not in points
    assert any(abs(vs[i][:,2].mean()-pos[2])<.06 and S.Polygon(vs[i]).covers(S.Point(pos[:2])) for i in group),name
    points[name]=pos
for name,i in zip(["Principal","PrincipalB","CafeRua","FarmaciaRua","RampaOeste","RampaLeste","TerracoOeste","TerracoLeste"],
                  [338,387,2302,2008,2361,2110,324,1438]):
    # Preserve the original entrance probe after trimming the cafe sidewalk.
    add(name,(-681.366,312.385,82.086) if i==338 else vs[i].mean(0),[i])
for i,z in enumerate(levels):
    group=[j for j,k in types.items() if k=="floor"+str(i)]
    domain=S.union_all([S.Polygon(vs[j][:,:2]) for j in group])
    floor=S.union_all([S.Polygon(local(vs[j]-origin)[:,:2]) for j in group])
    objects=S.union_all([g for low,high,g in placed_objects() if high>z+.22 and low<z+1.6])
    clearance=floor.distance(objects)
    if not np.isfinite(clearance) or clearance<.20:
        raise ValueError(f"Floor {i}: insufficient clearance ({clearance:.3f} m)")
    print(f"Floor {i}: minimum furniture clearance {clearance:.3f} m")
    def place(name,area):
        region=domain.intersection(area)
        assert region.area>.3,name
        # Keep the original probe target between the shelves for comparable retests.
        if name in ("untersuchung","P1_1","P1_2","P1_3","P1_4"):
            pt=next(tuple(map(float,row[5:7])) for row in
                    (line.split() for line in (ROOT/"tools/Eclipse/routes.tsv").read_text().splitlines())
                    if row[4]==name)
            assert region.contains(S.Point(pt)), name
        elif name == "pharma":
            pt=(-662.477,317.613)
            assert region.contains(S.Point(pt)), "Pharmacy probe target outside the aisle"
        else:
            pt=S.maximum_inscribed_circle(region,tolerance=.04).coords[0]
        add(name,(*pt,z+origin[2]),group)
    for index,room in enumerate(rooms):
        if room in ("limbo","elevator","stairs") or (room=="TG" and i!=0):
            continue
        faces=triangles[flats(triangles,z)&(room_ids==index)]
        if len(faces):
            place(room,union(S.polygons(world(faces)[:,:,:2])))
    if i<4:
        place("Escada"+str(i),S.Polygon(world([[-11,-1,z],[-6,-1,z],[-6,.15,z],[-11,.15,z]])[:,:2]))
    for n,(x,y) in enumerate([
        [(-21,9),(23,9),(-17,33),(21,33)],
        [(-18,8),(-18,14),(-13,19),(-6,19),(16,11)],
        [(-3,-1),(-3,-4),(-3,-9),(1,-13),(6,-13),(10,-13),(6,7),(14,7),(20,7),(27,-7),(27,1)],
        [(25,3),(30,3),(35,3),(40,3),(27,-7),(34,-7),(39,-7),(-4,-16),(5,-16),(15,-16),(10,-6),(18,-6)],
        [(5,1),(21,1)]][i]):
        place(f"P{i}_{n+1}",S.Point(world([x,y,z])[:2]).buffer(1.9))
for i,z in enumerate([-31.9,-26.95,-22.01]):
    add("Patamar"+str(i),world([-8.6,-7.9,z]),main)
assert set(rooms)-{"limbo","elevator","stairs"}<=points.keys()
routes=[]
def pair(a,b):
    routes.extend([(a,b),(b,a)])
for i in range(3):
    pair(f"Escada{i}",f"Patamar{i}")
    pair(f"Patamar{i}",f"Escada{i+1}")
pair("RampaOeste","P0_1")
pair("RampaLeste","P0_2")
pair("Principal","inpatient")
pair("TerracoOeste","roof")
pair("TerracoLeste","roof")
for a in list(points)[:6]+["P0_3","P0_4","reception"]:
    for b in points:
        if points[b][2]<130 and b!=a and (a,b) not in routes:
            routes.append((a,b))
for b in ("P4_1","P4_2"):
    pair("roof",b)
with (out/"routes.tsv").open("w",encoding="ascii") as f:
    for a,b in routes:
        f.write("\t".join(map(str,[a,*points[a],b,*points[b]]))+"\n")
if (out/"routes.tsv").read_bytes() != (ROOT/"tools/Eclipse/routes.tsv").read_bytes():
    raise ValueError("Generated route matrix differs from the validated source")
print(len(points),"points",len(routes),"routes",len(main),len(roof))

for full in [False,True]:
    title="EclipseLegacy" if full else "EclipseNavLegacy"
    description = ("Instala ou restaura o hospital do modo história com navegação."
                   if full else "Somente navegação. Requer o hospital Eclipse já instalado.")
    ident="a80fd04c-c0bc-4199-b714-842144c2000"+str(int(full))
    files={"icon.png":ROOT/"assets/logo.png","content/"+CELL:DATA/CELL}
    extra=""
    if full:
        if hashlib.sha256(STORY.read_bytes()).hexdigest()!=STORY.with_suffix(".sha256").read_text():
            raise ValueError("Invalid Story Mode DLC")
        files["content/dlc.rpf"]=STORY
        extra=r"""<add source="dlc.rpf">update\x64\dlcpacks\eclipse_hosptial\dlc.rpf</add>
        <archive path="update\update.rpf" createIfNotExist="False" type="RPF7">
          <xml path="common\data\dlclist.xml">
            <remove xpath="/SMandatoryPacksData/Paths/Item[.='dlcpacks:/eclipse_hosptial/']" />
            <add xpath="/SMandatoryPacksData/Paths" append="Last"><Item>dlcpacks:/eclipse_hosptial/</Item></add>
          </xml>
        </archive>"""
    xml=rf"""<?xml version="1.0" encoding="UTF-8"?>
<package version="2.2" id="{{{ident}}}" target="Five">
<metadata><name>{title}</name><version><major>1</major><minor>6</minor><tag>Legacy</tag></version>
<author><displayName>Lumen Santé</displayName></author>
<description><![CDATA[{description} GTA V Legacy, modo história. Instale na pasta mods.]]></description></metadata>
<colors><headerBackground useBlackTextColor="False">$FF174354</headerBackground><iconBackground>$FFFFFFFF</iconBackground></colors>
<content>{extra}
<archive path="x64f.rpf" createIfNotExist="False" type="RPF7">
<archive path="levels\gta5\navmeshes0.rpf" createIfNotExist="False" type="RPF7">
<add source="{CELL}">{CELL}</add></archive></archive></content></package>"""
    path=out/(title+".oiv")
    with ZipFile(path,"w") as archive:
        archive.writestr(ZipInfo("assembly.xml"),xml.encode())
        for name,file in files.items():
            archive.writestr(ZipInfo(name),file.read_bytes(),compress_type=ZIP_DEFLATED)
    with ZipFile(path) as archive:
        raw=archive.read("assembly.xml")
        manifest=ET.fromstring(raw)
        # ElementTree converts CDATA to text, but OpenIV checks the node type.
        with minidom.parseString(raw) as dom:
            node=dom.getElementsByTagName("description")[0].firstChild
            if not node or node.nodeType != node.CDATA_SECTION_NODE or not node.data.startswith(description):
                raise ValueError(f"{title}: OpenIV requires a CDATA description")
        assert archive.testzip() is None
        assert {"content/"+a.get("source") for a in manifest.findall(".//add[@source]")}==files.keys()-{"icon.png"}
        for name,file in files.items():
            assert archive.read(name)==file.read_bytes()
        print(path)
