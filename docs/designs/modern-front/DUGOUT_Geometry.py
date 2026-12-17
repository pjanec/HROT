"""Generates DUGOUT_Geometry.svg from the proposed per-side carve rule (CE-13020). Run: python3 docs/designs/modern-front/DUGOUT_Geometry.py"""
import math
D=2.0; L=2.5; W=2.0; SF=3.0; SB=1.0; SS=1.0   # depth, floor length (along heading), floor width, skirts front(open)/back/sides
def ss(t): return t*t*(3-2*t)
def euclid_max(u,v):   # my earlier wording: per-edge skirt, take the max of the edges' weights
    if 0<=u<=L and abs(v)<=W/2: return 1
    def segd(px,py,ax,ay,bx,by):
        abx,aby=bx-ax,by-ay; l2=abx*abx+aby*aby; t=max(0,min(1,((px-ax)*abx+(py-ay)*aby)/l2)); return math.hypot(px-ax-abx*t,py-ay-aby*t)
    edges=[((0,-1,0,1),SF),((L,-1,L,1),SB),((0,1,L,1),SS),((0,-1,L,-1),SS)]
    w=0
    for (ax,ay,bx,by),s in edges:
        d=segd(u,v,ax,ay,bx,by); 
        if d<s: w=max(w,ss(1-d/s))
    return w
def box(u,v):   # per-side normalised excess, max over sides (rectangular contours)
    n=max(max(0,-u)/SF, max(0,u-L)/SB, max(0,abs(v)-W/2)/SS)
    return ss(1-n) if n<1 else 0
import math
RB=1.0  # roof overhang beyond the rim on the three steep sides
RU0,RU1,RV=0.0,L+SB+RB,W/2+SS+RB   # roof: u 0..4.5, v -3..3
RT=0.3
S=42
out=[]
def T(x,y,s,anchor="start",size=13,weight="normal",fill="#222"):
    out.append(f'<text x="{x:.1f}" y="{y:.1f}" font-family="Helvetica,Arial,sans-serif" font-size="{size}" font-weight="{weight}" fill="{fill}" text-anchor="{anchor}">{s}</text>')
def line(x1,y1,x2,y2,c="#222",w=1,dash=None,extra=""):
    d=f' stroke-dasharray="{dash}"' if dash else ""
    out.append(f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="{c}" stroke-width="{w}"{d} {extra}/>')
def rect(x,y,w,h,fill,stroke="none",sw=1,extra=""):
    out.append(f'<rect x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" {extra}/>')
def poly(pts,fill,stroke="none",sw=1,extra=""):
    p=" ".join(f"{x:.1f},{y:.1f}" for x,y in pts)
    out.append(f'<polygon points="{p}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" {extra}/>')
def pline(pts,c,w=1.5,dash=None):
    p=" ".join(f"{x:.1f},{y:.1f}" for x,y in pts); d=f' stroke-dasharray="{dash}"' if dash else ""
    out.append(f'<polyline points="{p}" fill="none" stroke="{c}" stroke-width="{w}"{d}/>')
def dim(x1,y1,x2,y2,label,off=0,vertical=False):
    line(x1,y1,x2,y2,"#555",1,extra='marker-start="url(#a)" marker-end="url(#a)"')
    if vertical: T(x1+5,(y1+y2)/2+4,label,size=11,fill="#555")
    else: T((x1+x2)/2,y1-4+off,label,"middle",11,fill="#555")
def man(x,zfloor,ux):  # crouched man, x px, floor y px
    y=zfloor
    out.append(f'<circle cx="{x:.1f}" cy="{y-1.1*S:.1f}" r="{0.13*S:.1f}" fill="#2f6f3e"/>')
    poly([(x-0.18*S,y-0.95*S),(x+0.18*S,y-0.95*S),(x+0.3*S,y-0.45*S),(x+0.25*S,y),(x-0.15*S,y),(x-0.25*S,y-0.45*S)],"#2f6f3e")
def drone(x,y):
    rect(x-14,y-3,28,6,"#444"); line(x-20,y-6,x-8,y-6,"#444",2); line(x+8,y-6,x+20,y-6,"#444",2)
W_,H_=1170,860
# ---------------- PLAN ----------------
px0,py0=60,95; umin,umax,vmin,vmax=-4.2,5.6,-3.8,3.8
X=lambda u: px0+(u-umin)*S
Y=lambda v: py0+(vmax-v)*S
T(px0,py0-45,"① PLAN — looking down (heading → toward the open side)",weight="bold",size=15)
rect(X(umin),Y(vmax),(umax-umin)*S,(vmax-vmin)*S,"#e8dcc0")
# depth shading: fine cells
st=0.1
u=umin
while u<umax:
    v=vmin
    while v<vmax:
        d=D*box(u+st/2,v+st/2)
        if d>0.01:
            g=int(222-80*d/D); rect(X(u),Y(v+st),st*S+0.6,st*S+0.6,f"rgb({g},{int(g*0.88)},{int(g*0.68)})")
        v+=st
    u+=st
# 1 m grid
for k in range(math.ceil(umin),math.floor(umax)+1): line(X(k),Y(vmax),X(k),Y(vmin),"#ffffff",0.6,extra='opacity="0.7"')
for k in range(math.ceil(vmin),math.floor(vmax)+1): line(X(umin),Y(k),X(umax),Y(k),"#ffffff",0.6,extra='opacity="0.7"')
# contours
rect(X(0),Y(W/2),L*S,W*S,"none","#3a2a10",1.5)
rect(X(-SF),Y(W/2+SS),(L+SB+SF)*S,(W+2*SS)*S,"none","#7a6030",1.2,'stroke-dasharray="5 3"')
# roof
rect(X(RU0),Y(RV),(RU1-RU0)*S,2*RV*S,"url(#h)","#6b3d16",2.2)
T(X(RU1)-6,Y(RV)+16,"ROOF 4.5 × 6 m",anchor="end",weight="bold",fill="#6b3d16")
T(X(1.25),Y(0)+4,"floor 2.5 × 2 m, −2 m","middle",12,"bold","#fff")
T(X(-1.5),Y(0)-6,"open side:","middle",12,"bold")
T(X(-1.5),Y(0)+9,"ramp 3 m,","middle",12)
T(X(-1.5),Y(0)+24,"≤ 45°","middle",12)
T(X(3.0),Y(-1.5)+4,"steep 1 m","middle",11,fill="#fff")
T(X(1.25),Y(1.5)+4,"steep 1 m, ≈ 63°","middle",11,fill="#fff")
T(X(umin),Y(vmin)+16,"dashed = rim (natural ground)   ·   white lines = the 1 m height grid",size=11,fill="#555")
# heading arrow
line(X(-2.2),Y(-3.2),X(-3.6),Y(-3.2),"#1f4fa0",2,extra='marker-end="url(#b)"'); T(X(-2.1),Y(-3.2)+4,"heading (enemy side by default: opposite)",size=11,fill="#1f4fa0")
# section marks
line(X(1.25),Y(vmax)+2,X(1.25),Y(vmin)-2,"#b0302a",1.2,"8 4"); T(X(1.25)+4,Y(vmax)+14,"A",weight="bold",fill="#b0302a"); T(X(1.25)+4,Y(vmin)-4,"A",weight="bold",fill="#b0302a")
line(X(umin)+2,Y(0),X(umax)-2,Y(0),"#b0302a",1.2,"8 4"); T(X(umin)+4,Y(0)-4,"B",weight="bold",fill="#b0302a"); T(X(umax)-14,Y(0)-4,"B",weight="bold",fill="#b0302a")
# ---------------- SECTION A-A ----------------
ax0,ay0=620,95; amin,amax,zmin,zmax=-4,4,-2.6,3.4
AX=lambda v: ax0+(v-amin)*S
AZ=lambda z: ay0+(zmax-z)*S
T(ax0,ay0-45,"② SECTION A–A — across the floor (both sides steep)",weight="bold",size=15)
rect(AX(amin),AZ(zmax),(amax-amin)*S,(zmax-zmin)*S,"#f4f8fc")
prof=[(AX(v/20),AZ(-D*box(1.25,v/20))) for v in range(-80,81)]
poly(prof+[(AX(amax),AZ(zmin)),(AX(amin),AZ(zmin))],"#d2b98a","#3a2a10",1.6)
o=0.3; gp=[(AX(v+o),AZ(-D*box(1.25,v+o))) for v in range(-4,4)]
pline(gp,"#1f4fa0",1.4,"5 3")
for x,y in gp: out.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="3" fill="#1f4fa0"/>')
rect(AX(-RV),AZ(RT),2*RV*S,RT*S,"url(#h)","#6b3d16",1.8)
man(AX(0),AZ(-D),0)
drone(AX(0),AZ(3.0)); line(AX(0),AZ(2.85),AX(0),AZ(RT),"#b0302a",1.6,"6 3")
T(AX(0)+8,AZ(1.6),"drone straight above:",size=11,fill="#b0302a"); T(AX(0)+8,AZ(1.6)+14,"the roof blocks it ✗",size=11,fill="#b0302a")
dim(AX(-1),AZ(-2.3),AX(1),AZ(-2.3),"floor 2 m",16)
dim(AX(1),AZ(-2.3),AX(2),AZ(-2.3),"1 m",16)
dim(AX(3.4),AZ(0),AX(3.4),AZ(-2),"2 m",vertical=True)
T(AX(amin),AZ(zmin)+16,"brown = the carve's exact shape · blue = what the 1 m grid draws (one alignment)",size=11,fill="#555")
T(AX(-RV),AZ(RT)-6,"roof rests on untouched ground 1 m past the rim",size=11,fill="#6b3d16")
# ---------------- SECTION B-B ----------------
bx0,by0=60,520; bmin,bmax=-4.6,5.6
BX=lambda u: bx0+(u-bmin)*S
BZ=lambda z: by0+(zmax-z)*S
T(bx0,by0-45,"③ SECTION B–B — along the heading (open side left)",weight="bold",size=15)
rect(BX(bmin),BZ(zmax),(bmax-bmin)*S,(zmax-zmin)*S,"#f4f8fc")
prof=[(BX(u/20),BZ(-D*box(u/20,0))) for u in range(int(bmin*20),int(bmax*20)+1)]
poly(prof+[(BX(bmax),BZ(zmin)),(BX(bmin),BZ(zmin))],"#d2b98a","#3a2a10",1.6)
gp=[(BX(u+o),BZ(-D*box(u+o,0))) for u in range(-5,6)]
pline(gp,"#1f4fa0",1.4,"5 3")
for x,y in gp: out.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="3" fill="#1f4fa0"/>')
rect(BX(RU0),BZ(RT),(RU1-RU0)*S,RT*S,"url(#h)","#6b3d16",1.8)
# angled drone through the opening, 30 deg from vertical, grazing the roof's front edge underside
ang=math.radians(30); zs=3.0; us=0-(zs-0)*math.tan(ang)
uf=0+2.0*math.tan(ang)
drone(BX(us),BZ(zs))
line(BX(us),BZ(zs-0.15),BX(uf),BZ(-D),"#1f7a3a",1.6,"6 3")
rect(BX(0),BZ(-D)+1,(uf-0)*S,5,"#1f7a3a",extra='opacity="0.6"')
rect(BX(uf),BZ(-D)+1,(L-uf)*S,5,"#6b3d16",extra='opacity="0.6"')
T(BX(bmin)+4,BZ(zs)-14,"drone at 30°",size=11,fill="#1f7a3a"); T(BX(bmin)+4,BZ(zs),"through the opening",size=11,fill="#1f7a3a")
T(BX(0.55),BZ(-D)-8,"seen",anchor="middle",size=11,fill="#1f7a3a")
T(BX(3.2),BZ(-1.5),"← hidden",size=11,fill="#6b3d16")
man(BX(2.0),BZ(-D),0)
drone(BX(2.0),BZ(3.0)); T(BX(2.0)+24,BZ(3.0)+4,"straight above: blocked ✗",size=11,fill="#b0302a"); line(BX(2.0),BZ(2.85),BX(2.0),BZ(RT),"#b0302a",1.6,"6 3")
dim(BX(-3),BZ(0.45),BX(0),BZ(0.45),"ramp 3 m (≤ 45°)")
dim(BX(0),BZ(-2.35),BX(L),BZ(-2.35),"floor 2.5 m (seen 1.15 m of it)",16)
dim(BX(RU0),BZ(0.75),BX(RU1),BZ(0.75),"roof 4.5 m")
T(BX(-3.0),BZ(-0.4),"way in / out,",size=11); T(BX(-3.0),BZ(-0.4)+13,"place to watch from",size=11)
T(BX(bmin),BZ(zmin)+16,"roof top = ground + 0.3 m; headroom over the floor 2 m+ (infantry agent 1.8 m)",size=11,fill="#555")
# ---------------- SPEC ----------------
sx,sy=620,520
T(sx,sy-30,"④ WHAT THE ENGINE BUILDS FROM ONE PICK",weight="bold",size=15)
rows=[("piece","as","value"),
("hole","ground shape, Ditch mode","floor 2.5 × 2 m, depth 2 m"),
("  banks","per-side skirt (NEW)","sides + back 0.5 × d = 1 m · open 1.5 × d = 3 m"),
("  rule","depth = d · smoothstep(1 − n)","n = max over sides of (excess ÷ that side's skirt)"),
("roof","slab, zRef ground (like a bridge deck)","4.5 × 6 m, top at ground + 0.3 m"),
("  where","floor + back and side walls","+ 1 m past the rim; front edge at the floor's front"),
("open side","nothing — just no roof","faces the heading; author turns it"),
("measured","1 m grid, worst alignment","steep ≤ 63.4° · open ≤ 43.9° · floor 2–3 full rows")]
cw=[95,200,250]
yy=sy
for i,r in enumerate(rows):
    if i==0: rect(sx-4,yy-14,sum(cw)+8,20,"#e9eef5")
    x=sx
    for j,c in enumerate(r):
        T(x,yy,c,size=11.5,weight="bold" if i==0 or j==0 else "normal"); x+=cw[j]
    yy+=24
T(sx,yy+6,"⛔ the earlier wording — 'the larger of the two edges' weights' — lets the 3 m open",size=11,fill="#b0302a")
T(sx,yy+20,"   slope fan into the side walls (1.72 m deep where the wall should be 1.0 m)",size=11,fill="#b0302a")
T(sx,yy+40,"to verify by scenario: floor under the roof is navmesh-walkable;",size=11,fill="#555")
T(sx,yy+54,"overhead drone sees the man in an open foxhole, not the man under the roof",size=11,fill="#555")
svg=f'''<svg xmlns="http://www.w3.org/2000/svg" width="{W_}" height="{H_}" viewBox="0 0 {W_} {H_}">
<defs>
<pattern id="h" width="7" height="7" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="7" height="7" fill="#a8743c" opacity="0.18"/><line x1="0" y1="0" x2="0" y2="7" stroke="#6b3d16" stroke-width="1.4" opacity="0.6"/></pattern>
<marker id="a" markerWidth="8" markerHeight="8" refX="4" refY="4" orient="auto-start-reverse"><path d="M0,1 L4,4 L0,7" fill="none" stroke="#555"/></marker>
<marker id="b" markerWidth="10" markerHeight="10" refX="8" refY="5" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="#1f4fa0"/></marker>
</defs>
<rect width="{W_}" height="{H_}" fill="#ffffff"/>
<text x="20" y="28" font-family="Helvetica,Arial,sans-serif" font-size="19" font-weight="bold" fill="#222">Dugout (CE-13020) — a roofed hole, steep on three sides, a ramp out on the fourth</text>
{chr(10).join(out)}
</svg>'''
open(__file__.replace('.py','.svg'),'w').write(svg)
