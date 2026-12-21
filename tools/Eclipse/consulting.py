"""Edit only the eight CEntityDef transforms in the pinned Story DLC."""
import math
import struct
import zlib

# Desk pivot, yaw, original staff and visitor chair pivots in MLO space.
DESKS = [
    (-4.045349,20.79401,85,(-2.922302,20.77658),(-5.759094,21.11108)),
    (-12.54907,21.02512,-95,(-13.93811,21.84528),(-10.83252,21.58322)),
    (-18.53674,14.33954,-5,(-19.37311,13.0448),(-19.13495,15.98587)),
    (-19.08728,8.103454,-5,(-19.91559,6.81677),(-19.62921,9.795135)),
]

def reposition(data):
    # Fixed sector layout guarded by STORY_SHA. Preserve the RPF directory,
    # RSC7 header and allocated length, padding after the deflate end marker.
    start = 1536 + 37991*512
    assert data[start:start+4] == b'RSC7'
    end = start+52930
    start += 16
    body = bytearray(zlib.decompress(data[start:end],-15))
    for x,y,yaw,staff,visitor in DESKS:
        angle = math.radians(yaw)
        for old,depth,rotation in [(staff,-.68,yaw+180),(visitor,1.39,yaw)]:
            matches = [i for i in range(0,len(body)-32,4)
                       if math.dist(struct.unpack_from('<ff',body,i),old)<.0001]
            i, = matches
            assert abs(struct.unpack_from('<f',body,i+8)[0]+29.42)<.01
            c,s = math.cos(angle),math.sin(angle)
            struct.pack_into('<ff',body,i,x-.35*c-depth*s,y-.35*s+depth*c)
            half = math.radians(-rotation/2)
            struct.pack_into('<ffff',body,i+16,0,0,math.sin(half),math.cos(half))
    packed = zlib.compress(body,9)[2:-4]
    if len(packed)>end-start:
        raise ValueError("YTYP exceeds original allocation")
    data[start:end] = packed.ljust(end-start,b'\0')
    assert zlib.decompress(data[start:end],-15)==body
