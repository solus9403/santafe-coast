"""Build the driving map from a local OSM XML extract.

Source bbox longitude/latitude 126.615,37.348,126.690,37.405.
Map data © OpenStreetMap contributors, ODbL 1.0.
https://www.openstreetmap.org/copyright
Usage: python3 songdo.py path/to/songdo.osm
Packages: shapely >= 2, numpy, mapbox-earcut.
"""
import base64
import collections
from pathlib import Path
import re
import struct
import sys
import xml.etree.ElementTree as ET

import mapbox_earcut
import numpy as np
from shapely.geometry import Polygon, LineString, Point, box
from shapely.geometry.polygon import orient
from shapely.ops import polygonize, unary_union

data = ET.parse(sys.argv[1])
bounds = box(-1500, -2850, 825, 1525)
out = bytearray()
counts = collections.Counter()

def local(node):
    # Approximate local tangent plane with +Z along the parking aisles.
    east = 88560 * (float(node.get("lon")) - 126.6446) - 106
    north = 111000 * (float(node.get("lat")) - 37.38806) + 147
    return (.61 * east + .7924 * north, -.7924 * east + .61 * north)

def tags(obj):
    return {x.get("k"): x.get("v") for x in obj.findall("tag")}

nodes = {n.get("id"): local(n) for n in data.iter("node")}
ways = {w.get("id"): [nodes[n.get("ref")] for n in w.findall("nd")] for w in data.iter("way")}
roads = []
signs = ["컨벤시아대로", "센트럴로", "테크노파크로", "하모니로", "인천타워대로", "해돋이로", "아트센터대로", "송도국제대로", "송도바이오대로"]
def pack(fmt, *values):
    out.extend(struct.pack("<" + fmt, *values))

def emit(kind, coords, info=0, geom_id=0):
    pts = np.rint(np.asarray(coords, dtype=float)[:, :2] * 10).astype("<i2")
    if kind not in ("r", "f"):
        pts = pts[:-1]
    if np.max(np.abs(np.asarray(coords))) > 3276: raise ValueError("outside decimetre grid")
    if len(pts) < (2 if kind in ("r", "f") else 3):
        return
    counts[kind] += 1
    pack("cHHB", kind.encode(), len(pts), info, geom_id)
    out.extend(pts.tobytes())
    if kind not in ("r", "f"):
        tri = mapbox_earcut.triangulate_float64(pts.astype(float), np.array([len(pts)], dtype=np.uint32))
        pack("H", len(tri))
        out.extend(tri.astype("<u2").tobytes())

def parts(g, name):
    if g.is_empty: return
    if g.geom_type == name: yield g
    for item in getattr(g, "geoms", []): yield from parts(item, name)

def area(obj, shape):
    t = tags(obj)
    if t.get("natural") == "water": kind = "w"
    elif t.get("leisure") in {"park", "garden", "pitch"} or t.get("natural") in {"scrub", "wood"}: kind = "g"
    else: return
    for p in parts(shape.buffer(0).intersection(bounds), "Polygon"):
        if p.area > 160:
            emit(kind, orient(p.simplify(1.1)).exterior.coords)

def number(s):
    match = re.search(r"[0-9.]+", s or "")
    return float(match.group()) if match else 0

landmarks = {"228781845": 1, "700679282": 2, "312895052": 3, "313555557": 4, "314752454": 5}
widths = {"secondary": 12, "primary": 13, "trunk": 13, "tertiary": 10, "residential": 8, "service": 7,
          "secondary_link": 7, "primary_link": 7, "tertiary_link": 7}
# Use mapped sites to identify the traditional courtyard buildings.
heritage = [Polygon(ways[k]).buffer(0) for k in ("384282248", "1035501454") if k in ways]
landmarks.update({"1035289826":6, "314426413":7, "1037031097":7})
for w in data.iter("way"):
    i = w.get("id")
    pts, t = ways[i], tags(w)
    if len(pts) < 2: continue
    hw = t.get("highway")
    if hw in widths or hw in {"footway", "pedestrian", "cycleway"}:
        if t.get("access") in {"private", "no"} or t.get("tunnel") == "yes": continue
        road = hw in widths
        width = max(widths.get(hw, 2), min(20, number(t.get("lanes"))*3.25))
        style = 0
        if hw in {"primary", "secondary", "trunk", "tertiary", "residential"}:
            style = 1 if t.get("oneway")=="yes" else 2
            if t.get("name") in signs: style += 4*(8+signs.index(t["name"]))
        for line in parts(LineString(pts).intersection(bounds), "LineString"):
            if line.length < (1 if road else 8): continue
            if road:
                roads.append((line.simplify(.32).segmentize(220),width,style))
            elif not t.get("bridge") and t.get("footway")!="crossing" and line.distance(Polygon([(-12,220),(180,300),(600,1350),(-170,1450)])) < 85:
                emit("f",line.simplify(.8).coords, 25)
    if len(pts)<4 or pts[0]!=pts[-1]: continue
    poly = Polygon(pts).buffer(0)
    if poly.is_empty or not poly.intersects(bounds): continue
    if t.get("building") and t["building"] not in {"construction", "no"}:
        height = number(t.get("height")) or number(t.get("building:levels")) * 3.3
        if not height: height = 64 if t["building"]=="apartments" else 11 + int(i)%6*3.1
        if landmarks.get(i)==2:height=21
        if any(site.contains(poly.representative_point()) for site in heritage) and poly.area<5500:
            landmarks[i]=8
            height=number(t.get("height")) or 5.2
        if landmarks.get(i)==6:height=14
        use=t["building"]
        if i not in landmarks:
            if use in ("industrial","warehouse"): landmarks[i]=10
            elif use in ("apartments","residential","dormitory"): landmarks[i]=11
            elif use in ("retail","supermarket"): landmarks[i]=12
            elif use in ("office","commercial"): landmarks[i]=13
            elif use in ("school","university","college"): landmarks[i]=14
        if landmarks.get(i)==10: height=max(9,height*1.65)
        for shape in parts(poly if bounds.covers(poly) else poly.intersection(bounds),"Polygon"):
            if shape.area>20:
                emit("b",orient(shape.simplify(.55)).exterior.coords,round(height*10),landmarks.get(i,0))
    else: area(w,poly)

# Hyundai Premium Outlet (OSM relation 10147599). Split across the open
# courtyard so collision and the map can both use simple, hole-free rings.
mall=Polygon(ways["317191822"],[ways["733889868"]]).buffer(0)
for half in (box(0,-1195,400,-950),box(0,-1400,400,-1195)):
    for wing in parts(mall.intersection(half),"Polygon"):
        assert not wing.interiors
        emit("b",orient(wing).exterior.coords,221,9)
for r in data.iter("relation"):
    t=tags(r)
    if t.get("natural")!="water" and t.get("leisure")!="park": continue
    borders=[LineString(ways[n.get("ref")]) for n in r.findall("member") if n.get("role")=="outer" and n.get("ref") in ways]
    for p in polygonize(borders): area(r,p)

# Only roads connected to the exhibition centre may be driven. OSM centre
# lines sometimes terminate just short of a neighbouring carriageway.
paving = unary_union([line.buffer(width*.5,quad_segs=3) for line,width,_ in roads])
main = max(parts(paving, "Polygon"),key=lambda p:p.area)
for line,width,style in roads:
    if main.intersects(line):
        emit("r",line.coords,round(width*10),style)

# Compact point list of bus platforms. The renderer places the shelter
# on the nearest matching kerb to allow for estimated carriageway widths.
platforms = [nodes[n.get("id")] for n in data.iter("node")
             if tags(n).get("highway") == "bus_stop" and bounds.contains(Point(nodes[n.get("id")]))]
if platforms:
    pack("cHHB", b"s", len(platforms), 0, 0)
    out.extend(np.rint(np.asarray(platforms)*10).astype("<i2").tobytes())
    pack("H", 0)
    counts["platforms"] = len(platforms)

signals=[nodes[n.get("id")] for n in data.iter("node")
         if tags(n).get("highway")=="traffic_signals" and bounds.contains(Point(nodes[n.get("id")]))]
if signals:
    pack("cHHB", b"l",len(signals),0,0)
    out.extend(np.rint(np.asarray(signals)*10).astype("<i2").tobytes())
    pack("H",0)
    counts["signals"]=len(signals)
# Road crossings and decks use the same local axes as the runtime. Store
# open lines with zero roof indices, also readable by the JS map decoder.
def feature(kind, points, width, style=0):
    pack("cHHB",kind.encode(),len(points),round(width*10),style)
    out.extend(np.rint(np.asarray(points)*10).astype("<i2").tobytes())
    pack("H",0)
    counts[kind]+=1

from shapely import STRtree
# Require a shared carriageway node. Intersecting paths may be grade-separated.
roadNodes=set()
walkNodes=set()
for way in data.iter("way"):
    t=tags(way)
    if t.get("tunnel")=="yes" or t.get("bridge")=="yes":continue
    refs=[q.get("ref") for q in way.findall("nd")]
    if t.get("highway") in ("primary","secondary","tertiary","trunk","residential"):
        roadNodes.update(refs)
    if t.get("footway")=="crossing" and t.get("crossing") not in ("no","unmarked","informal"):
        walkNodes.update(refs)
traffic=[(l,w,s) for l,w,s in roads if s and main.intersects(l)]
roadIndex=STRtree([l for l,_,_ in traffic])
def crossing(pt):
    i=roadIndex.nearest(pt)
    line,width,style=traffic[i]
    if pt.distance(line)>.45 or not bounds.contains(pt):return
    u=line.project(pt)
    mid=line.interpolate(u)
    if any(mid.distance(prior)<6 for prior in marked):return
    a=line.interpolate(max(0,u-2));b=line.interpolate(min(line.length,u+2))
    v=np.array([b.x-a.x,b.y-a.y]);v=v/max(.001,np.linalg.norm(v))
    origin=np.array([mid.x,mid.y])
    marked.append(mid)
    feature("x",[origin-v,origin+v],width,style)
marked=[]
for node in data.iter("node"):
    t=tags(node)
    if node.get("id") not in roadNodes or t.get("crossing:markings")=="no":continue
    if (node.get("id") in walkNodes or t.get("highway")=="crossing") and t.get("crossing") not in ("no","unmarked","informal"):
        crossing(Point(nodes[node.get("id")]))
for w in data.iter("way"):
    t=tags(w);i=w.get("id");hw=t.get("highway")
    if hw and t.get("bridge") not in (None,"no") and hw in {*widths,"footway","pedestrian","steps"}:
        for part in parts(LineString(ways[i]).intersection(bounds),"LineString"):
            if part.length<1:continue
            road=hw in widths
            wide=max(widths[hw],min(20,number(t.get("lanes"))*3.25)) if road else 3.6
            # Elevated pedestrian links over motor streets leave clearance below.
            high=not road and part.centroid.y<0
            feature("j",part.coords,wide,1 if road else 2 if high else 3 if i in ("1035975692","1037060064") else 0)

text = ("Songdo street and footprint data © OpenStreetMap contributors, ODbL 1.0\n"
        "https://www.openstreetmap.org/copyright\n"
        "https://opendatacommons.org/licenses/odbl/1-0/\n"
        "Local XZ decimetres, regenerate with songdo.py\n" +
        base64.encodebytes(out).decode())
Path("Assets/Resources/Songdo.txt").write_text(text)
print(counts,len(out),len(text))
