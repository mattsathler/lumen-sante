"""Derive scene poses and walking endpoints from the packaged MLO and decoded YNV."""
import json
import math
from collections import Counter
from shapely.ops import nearest_points
from geometry import DATA, ROOT, source, vector, vertices, origin, mlo, S, levels

entities = mlo.findall("entities/Item")
polys = source("reloaded").findall("Polygons/Item")
types = json.loads((DATA/"created.json").read_text())
domains = {}
for floor in (1,2,3):
    shapes = [S.Polygon(vertices(polys[int(i)])[:,:2]) for i,t in types.items() if t=="floor"+str(floor)]
    domains[floor] = S.union_all(shapes).buffer(-.07)

rows = {}
def add(key,zone,scene,role,floor,pose,yaw,access):
    domain = domains[floor]
    x,y,z = pose
    gate = nearest_points(S.Point(access),domain)[1]
    assert gate.distance(S.Point(x,y))<1.6, key
    # Walk in and out through the same unobstructed segment.
    options = []
    safe = domain.buffer(.001)
    for angle in range(0,360,15):
        a = math.radians(angle)
        end = S.Point(gate.x+1.05*math.cos(a),gate.y+1.05*math.sin(a))
        if safe.covers(S.LineString([gate,end])):
            options.append(end)
    assert options,key
    end = max(options,key=lambda p:p.distance(S.Point(x,y)))
    assert key not in rows
    for other,row in rows.items():
        assert math.dist(row[3:6],pose)>.68,(key,other)
    rows[key] = [zone,scene,role,x,y,z,yaw%360,gate.x,gate.y,end.x,end.y,levels[floor]+origin[2]]

def furniture(i,zone,floor,scene,role,offset=0):
    entity = entities[i]
    x,y,z = vector(entity.find("position"))+origin
    q = entity.find("rotation")
    a = -2*math.atan2(float(q.get("z")),float(q.get("w")))
    c,s = math.cos(a),math.sin(a)
    model = entity.findtext("archetypeName")
    if model=="hash_F850C65C":
        x,y = x-offset*s,y+offset*c
        yaw = math.degrees(a)-90
        access = x+.85*c,y+.85*s
    elif zone=="Clinic":
        assert model=="hash_2BEC7F6A"
        z += .48*float(entity.find("scaleZ").get("value"))
        yaw = math.degrees(a)+180
        access = x+.8*s,y-.8*c
    elif zone=="Counter":
        assert model=="hash_F97B5A55"
        x,y,z = x+2*s,y-2*c,levels[1]+origin[2]
        yaw = math.degrees(a)
        access = x,y
    elif model.endswith(("couch01","couch02")):
        # The two adjacent rooms have couches against opposite sides of a wall.
        side = min((-1,1),key=lambda d:domains[floor].distance(S.Point(x-d*s,y+d*c)))
        x,y = x-.26*side*s,y+.26*side*c
        z += .735
        yaw = math.degrees(a)+(180 if side<0 else 0)
        access = x-.75*side*s,y+.75*side*c
    elif scene=="Bed":
        # resbed headboards are along local -X. The room beds run along Y.
        assert model.endswith(("resbed01","resbed02","bed04","bed05")),model
        # Pose targets the animated pelvis. Heading points from headboard to feet.
        scale = float(entity.find("scaleZ").get("value"))
        if "resbed" in model:
            yaw = math.degrees(a)-90
            raised = model.endswith("01")
            z += (.98 if raised else .93)*scale
            if raised:
                scene = "RaisedBed"
        else:
            yaw = math.degrees(a)+180
            z += (.65 if model.endswith("04") else .57)*scale
        z += -.07 if scene == "RaisedBed" else .07  # signed pelvis offset from mattress
        # Use the foot side for the bay at the end of the third-floor room.
        access = (x+.90,y) if i==360 else ((x+.65*c,y+.65*s) if i==113 else (x,y))
    elif scene=="Eat":
        # Eating scenarios need a real chair and a clear approach outside the table.
        table = (-662.67,340.92)
        dx,dy=x-table[0],y-table[1]
        distance=math.hypot(dx,dy)
        yaw=math.degrees(math.atan2(-dx,-dy))
        z += .48 * float(entity.find("scaleZ").get("value"))
        access = x+.75*dx/distance,y+.75*dy/distance
    else:
        # Seat surface above the pivot at the feet, in metres.
        height = {"shmann_ehos_chair04":.487,"shmann_ehos_chair03":.60,"hash_F97B5A55":.49}
        z += height[model] * float(entity.find("scaleZ").get("value"))
        yaw = math.degrees(a)+180
        access = (x+.76*s,y-.76*c) if zone=="Room" else ((x+.80,y+.10) if i==808 else (x,y))
    add(f"{zone}-{i}-{offset}",zone,scene,role,floor,(x,y,z),yaw,access)

for i in [3,4,5,396,397,398,399,456,831,832,833,842]:
    for slot in [-1,0,1]:
        furniture(i,"Reception" if i<800 else "Waiting",1 if i<800 else 2,
                  "Seat","Visitor" if slot==0 else "Patient",slot*.71)
for i in [1409,1410,1411,1412]:
    furniture(i,"Office",1,"Seat","Patient")
for floor,zone,chairs in [(1,"FrontDesk",[430,431,432]),(1,"ClinicDesk",[1328,1329]),
                          (1,"HallDesk",[863,864]),(2,"WardDesk",[808,809])]:
    for i in chairs:
        furniture(i,zone,floor,"Seat","Receptionist")
for i in [82,88,94,605]:
    furniture(i,"Doctor",1,"Seat","Doctor")
# Chairs 958 and 959 have no gate within 1.6 m on the compiled mesh.
furniture(957,"Exam",2,"Seat","Doctor")
for i in [74,75,76,607]:
    furniture(i,"Couch",1,"Seat","Patient")
# Select only one entity per bed, including frames with separate bedding.
for floor,zone,beds in [(2,"Ward",[101,174,183,660,661]),
                        (2,"Recovery",[103,104,112,113,662,663,664,665]),
                        (3,"UpperWard",[1733,1727,1734]),
                        (3,"Room",[305,306,356,360,364,368,372,1085,1093,277,1089])]:
    for i in beds:
        furniture(i,zone,floor,"Bed","Patient")
for i in [295,357,361,365,369,373]:
    furniture(i,"Room",3,"Seat","Visitor")

for i,role in [(27,"Visitor"),(28,"Patient")]:
    furniture(i,"Cafe",1,"Eat",role)
for zone,center,scene in [("Lobby",(-672.461,325.245),"Talk")]:
    for side in [-1,1]:
        p = S.Point(center[0]+side*.67,center[1])
        assert domains[1].covers(p.buffer(.26))
        add(zone+str(side),zone,scene,"Visitor" if side<0 else "Patient",1,
            (p.x,p.y,82.083),90*side,(p.x,p.y))

# Opposing rows inside the first-floor examination suite.
suite = next(r for r in mlo.findall("rooms/Item") if r.findtext("name")=="untersuchung")
for i in (1076,1077,1192,1193,1194,1195,1196,1197):
    assert str(i) in suite.findtext("attachedObjects").split()
    furniture(i,"Clinic",1,"Seat","Patient")
for i in (430,431,432):
    furniture(i,"Counter",1,"Talk","Patient")

# All reception, counter, clinic and office approaches must share a walkable component.
approaches = [S.Point(*row[7:9]) for row in rows.values()
              if row[0] in ("Reception","Counter","Clinic","Office","Doctor")]
assert any(part.buffer(.002).covers(S.MultiPoint(approaches))
           for part in S.get_parts(domains[1])), "Disconnected first-floor visit route"

# Every physically distinct bed in the two third-floor rooms must have one row.
bed_positions = []
for room in mlo.findall("rooms/Item"):
    if room.findtext("name") not in ("etage3","inpatient"):
        continue
    for i in map(int,(room.findtext("attachedObjects") or "").split()):
        entity=entities[i]
        if "bed" not in entity.findtext("archetypeName").lower():
            continue
        p=vector(entity.find("position"))+origin
        if all(math.dist(p[:2],other[:2])>.12 for other in bed_positions):
            bed_positions.append(p)
bed_rows=[row for row in rows.values() if row[1]=="Bed" and row[0] in ("Room","UpperWard")]
assert len(bed_positions)==14, len(bed_positions)
assert len(bed_rows)==14, len(bed_rows)
for bed in bed_positions:
    assert any(math.dist(bed[:2],row[3:5])<.12 for row in bed_rows),tuple(bed[:2])

out = ROOT/"src/LumenSante/Runtime/Eclipse.tsv"
out.write_text("".join("\t".join([k,*[v if isinstance(v,str) else f"{v:.3f}" for v in row]])+"\n"
                       for k,row in rows.items()),encoding="ascii",newline="\n")
print(Counter(row[0] for row in rows.values()))
