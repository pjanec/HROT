"""Generates DUGOUT_Geometry.svg — the dugout (CE-13020) as reconciled 2026-12-17: a roofed 2 m shelter behind a 1 m fighting hole,
joined by a ramp; steep walls under the roof. Run: python3 docs/designs/modern-front/DUGOUT_Geometry.py (prints the 1 m-grid checks)."""
import math
def ss(t): return t*t*(3-2*t)
# u = along the heading (toward the enemy, +); v = across. Shelter at the back, fighting hole in front.
SH = dict(d=2.0, u0=0.0, u1=2.5, w=2.0, back=1.0, side=1.0, front=3.0)   # shelter: back/sides steep (0.5 d), front = the ramp (1.5 d)
FH = dict(d=1.0, u0=3.5, u1=5.5, w=1.5, back=1.5, side=1.5, front=1.5)   # fighting hole = today's foxhole rule (1.5 d all round)
ROOF = dict(u0=-2.0, u1=2.5, v=3.0, base=0.0, top=0.7)                   # 1 m past the rim back and sides; front edge over the shelter floor's front
def box(p,u,v):
    n=max(max(0,p['u0']-u)/p['back'], max(0,u-p['u1'])/p['front'], max(0,abs(v)-p['w']/2)/p['side'])
    return p['d']*ss(1-n) if n<1 else 0.0
def depth(u,v): return max(box(SH,u,v), box(FH,u,v))      # the deeper wins (one union)
def z(u,v): return -depth(u,v)
import math as _m
S=40; out=[]
def T(x,y,s,anchor="start",size=12,weight="normal",fill="#222"):
    out.append(f'<text x="{x:.1f}" y="{y:.1f}" font-family="Helvetica,Arial,sans-serif" font-size="{size}" font-weight="{weight}" fill="{fill}" text-anchor="{anchor}">{s}</text>')
def line(x1,y1,x2,y2,c="#222",w=1,dash=None,extra=""):
    d=f' stroke-dasharray="{dash}"' if dash else ""
    out.append(f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="{c}" stroke-width="{w}"{d} {extra}/>')
def rect(x,y,w,h,fill,stroke="none",sw=1,extra=""):
    out.append(f'<rect x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" {extra}/>')
def poly(pts,fill,stroke="none",sw=1):
    out.append('<polygon points="'+" ".join(f"{x:.1f},{y:.1f}" for x,y in pts)+f'" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"/>')
def pline(pts,c,w=1.4,dash=None):
    d=f' stroke-dasharray="{dash}"' if dash else ""
    out.append('<polyline points="'+" ".join(f"{x:.1f},{y:.1f}" for x,y in pts)+f'" fill="none" stroke="{c}" stroke-width="{w}"{d}/>')
def dim(x1,y1,x2,y2,label,dy=-4,vertical=False):
    line(x1,y1,x2,y2,"#555",1,extra='marker-start="url(#a)" marker-end="url(#a)"')
    if vertical: T(x1+5,(y1+y2)/2+4,label,size=11,fill="#555")
    else: T((x1+x2)/2,y1+dy,label,"middle",11,fill="#555")
def man(x,yfloor,crouch=True,c="#2f6f3e"):
    h=1.1 if crouch else 1.7
    out.append(f'<circle cx="{x:.1f}" cy="{yfloor-h*S:.1f}" r="{0.13*S:.1f}" fill="{c}"/>')
    poly([(x-0.18*S,yfloor-(h-0.15)*S),(x+0.18*S,yfloor-(h-0.15)*S),(x+0.3*S,yfloor-0.45*S),(x+0.25*S,yfloor),(x-0.15*S,yfloor),(x-0.25*S,yfloor-0.45*S)],c)
def drone(x,y):
    rect(x-12,y-3,24,6,"#444"); line(x-18,y-6,x-7,y-6,"#444",2); line(x+7,y-6,x+18,y-6,"#444",2)
W_,H_=1200,880
# ---- PLAN ----
px0,py0=50,90; umin,umax,vmin,vmax=-3.2,7.6,-3.6,3.6
X=lambda u: px0+(u-umin)*S
Y=lambda v: py0+(vmax-v)*S
T(px0,py0-42,"① PLAN — from above (heading → toward the enemy)",weight="bold",size=15)
rect(X(umin),Y(vmax),(umax-umin)*S,(vmax-vmin)*S,"#e8dcc0")
st=0.1; u=umin
while u<umax:
    v=vmin
    while v<vmax:
        d=depth(u+st/2,v+st/2)
        if d>0.01:
            g=int(222-85*d/2.0); rect(X(u),Y(v+st),st*S+0.6,st*S+0.6,f"rgb({g},{int(g*0.88)},{int(g*0.68)})")
        v+=st
    u+=st
for k in range(_m.ceil(umin),_m.floor(umax)+1): line(X(k),Y(vmax),X(k),Y(vmin),"#fff",0.6,extra='opacity="0.7"')
for k in range(_m.ceil(vmin),_m.floor(vmax)+1): line(X(umin),Y(k),X(umax),Y(k),"#fff",0.6,extra='opacity="0.7"')
rect(X(SH['u0']),Y(SH['w']/2),(SH['u1']-SH['u0'])*S,SH['w']*S,"none","#3a2a10",1.5)
rect(X(FH['u0']),Y(FH['w']/2),(FH['u1']-FH['u0'])*S,FH['w']*S,"none","#3a2a10",1.5)
rect(X(ROOF['u0']),Y(ROOF['v']),(ROOF['u1']-ROOF['u0'])*S,2*ROOF['v']*S,"url(#h)","#6b3d16",2.2)
T(X(ROOF['u0'])+4,Y(ROOF['v'])+15,"ROOF 4.5 × 6 m",weight="bold",fill="#6b3d16")
T(X(1.25),Y(0)+4,"SHELTER −2 m","middle",11,"bold","#fff")
T(X(3.1),Y(-1.4),"ramp","middle",11,fill="#3a2a10")
T(X(4.5),Y(0)+4,"FIRE −1 m","middle",11,"bold","#fff")
line(X(6.2),Y(-3.2),X(7.3),Y(-3.2),"#b0302a",2,extra='marker-end="url(#b)"'); T(X(6.1),Y(-3.2)+4,"enemy",anchor="end",size=11,fill="#b0302a")
for (u_,lab) in ((1.25,"A"),(4.5,"C")):
    line(X(u_),Y(vmax)+2,X(u_),Y(vmin)-2,"#1f4fa0",1.1,"7 4"); T(X(u_)+4,Y(vmax)+13,lab,weight="bold",fill="#1f4fa0")
line(X(umin)+2,Y(0),X(umax)-2,Y(0),"#1f4fa0",1.1,"7 4"); T(X(umin)+4,Y(0)-4,"B",weight="bold",fill="#1f4fa0")
T(X(umin),Y(vmin)+15,"white lines = the 1 m height grid · darker = deeper",size=11,fill="#555")
# ---- SECTION B-B along ----
bx0,by0=50,520; bmin,bmax,zmin,zmax=-3.2,7.6,-2.6,3.4
BX=lambda u: bx0+(u-bmin)*S
BZ=lambda z_: by0+(zmax-z_)*S
T(bx0,by0-42,"② SECTION B–B — along the heading",weight="bold",size=15)
rect(BX(bmin),BZ(zmax),(bmax-bmin)*S,(zmax-zmin)*S,"#f4f8fc")
prof=[(BX(u/20),BZ(z(u/20,0))) for u in range(int(bmin*20),int(bmax*20)+1)]
poly(prof+[(BX(bmax),BZ(zmin)),(BX(bmin),BZ(zmin))],"#d2b98a","#3a2a10",1.6)
gp=[(BX(u+0.3),BZ(z(u+0.3,0))) for u in range(-4,8)]
pline(gp,"#1f4fa0",1.3,"5 3")
for x,y in gp: out.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="2.8" fill="#1f4fa0"/>')
rect(BX(ROOF['u0']),BZ(ROOF['top']),(ROOF['u1']-ROOF['u0'])*S,(ROOF['top']-ROOF['base'])*S,"url(#h)","#6b3d16",1.8)
man(BX(0.8),BZ(-2.0))
man(BX(4.6),BZ(-1.0))
drone(BX(0.8),BZ(3.0)); line(BX(0.8),BZ(2.85),BX(0.8),BZ(ROOF['top']),"#b0302a",1.5,"6 3"); T(BX(bmin)+4,BZ(zmax)+14,"red: a drone straight above — the roof blocks it",size=11,fill="#b0302a")
ang=_m.radians(30); us=ROOF['u1']+(3.0-ROOF['base'])*_m.tan(ang); uf=ROOF['u1']-2.0*_m.tan(ang)
drone(BX(us),BZ(3.0)); line(BX(us),BZ(2.85),BX(uf),BZ(-2.0),"#1f7a3a",1.5,"6 3")
rect(BX(uf),BZ(-2.0)+1,(ROOF['u1']-uf)*S,5,"#1f7a3a",extra='opacity="0.6"'); rect(BX(0),BZ(-2.0)+1,uf*S,5,"#6b3d16",extra='opacity="0.6"')
T(BX(bmin)+4,BZ(zmax)+28,"green: a drone 30° off vertical, through the ramp — sees 1.15 m of the floor, not the back",size=11,fill="#1f7a3a")
dim(BX(0),BZ(-2.3),BX(2.5),BZ(-2.3),"shelter floor 2.5 m",15)
dim(BX(3.5),BZ(-1.3),BX(5.5),BZ(-1.3),"fighting floor 2 m",15)
dim(BX(ROOF['u0']),BZ(1.05),BX(ROOF['u1']),BZ(1.05),"roof 4.5 m, 0.7 m thick")
dim(BX(-2.9),BZ(0),BX(-2.9),BZ(-2),"2 m",vertical=True)
T(BX(bmin),BZ(zmin)+15,"brown = the exact carve · blue dots = what the 1 m grid draws (one alignment) · green = men (crouched)",size=11,fill="#555")
# ---- SECTION A-A across the shelter ----
ax0,ay0=530,90; amin,amax=-3.6,3.6
AX=lambda v: ax0+(v-amin)*S
AZ=lambda z_: ay0+(zmax-z_)*S
T(ax0,ay0-42,"③ A–A — across the shelter",weight="bold",size=15)
rect(AX(amin),AZ(zmax),(amax-amin)*S,(zmax-zmin)*S,"#f4f8fc")
prof=[(AX(v/20),AZ(z(1.25,v/20))) for v in range(int(amin*20),int(amax*20)+1)]
poly(prof+[(AX(amax),AZ(zmin)),(AX(amin),AZ(zmin))],"#d2b98a","#3a2a10",1.6)
gp=[(AX(v+0.3),AZ(z(1.25,v+0.3))) for v in range(-4,4)]
pline(gp,"#1f4fa0",1.3,"5 3")
for x,y in gp: out.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="2.8" fill="#1f4fa0"/>')
rect(AX(-ROOF['v']),AZ(ROOF['top']),2*ROOF['v']*S,(ROOF['top']-ROOF['base'])*S,"url(#h)","#6b3d16",1.8)
man(AX(0),AZ(-2.0))
dim(AX(-1),AZ(-2.3),AX(1),AZ(-2.3),"2 m",15); dim(AX(1),AZ(-2.3),AX(2),AZ(-2.3),"1 m ≈63°",15)
dim(AX(3.2),AZ(0),AX(3.2),AZ(-2),"2 m",vertical=True)
# ---- SECTION C-C across the fighting hole ----
cx0,cy0=850,90; cmin,cmax=-3.0,3.0
CX=lambda v: cx0+(v-cmin)*S
CZ=lambda z_: cy0+(zmax-z_)*S
T(cx0,cy0-42,"④ C–C — across the fighting hole",weight="bold",size=15)
rect(CX(cmin),CZ(zmax),(cmax-cmin)*S,(zmax-zmin)*S,"#f4f8fc")
prof=[(CX(v/20),CZ(z(4.5,v/20))) for v in range(int(cmin*20),int(cmax*20)+1)]
poly(prof+[(CX(cmax),CZ(zmin)),(CX(cmin),CZ(zmin))],"#d2b98a","#3a2a10",1.6)
man(CX(0),CZ(-1.0))
dim(CX(-0.75),CZ(-1.3),CX(0.75),CZ(-1.3),"1.5 m",15); dim(CX(0.75),CZ(-1.3),CX(2.25),CZ(-1.3),"1.5 m ≤45°",15)
T(CX(cmin)+4,CZ(zmax)+14,"open: he fires over the lip, climbs out",size=11,fill="#555")
# ---- SPEC ----
sx,sy=530,430
T(sx,sy-24,"⑤ THE SHAPE — one pick, compiled by HROT; Unreal draws the result",weight="bold",size=15)
rows=[("part","HROT terrain part","size (local: u along the heading, v across)"),
("shelter","ground shape, Ditch","floor u 0…2.5, v ±1, 2.0 deep · back + sides skirt 1 m · front 3 m (ramp)"),
("fighting hole","ground shape, Ditch","floor u 3.5…5.5, v ±0.75, 1.0 deep · skirt 1.5 m all round (a foxhole)"),
("ground rule","the deeper of the two","each: d · smoothstep(1 − n), n = max over sides (excess ÷ skirt)"),
("roof","prism, timber, baseZ = ground","u −2…2.5, v ±3, z 0…+0.7 — 1 m past the rim back and sides"),
("to Unreal","HeightPatch (exists, U-21)","+ the roof prism as a TerrainPart (⛔ not drawn yet)"),
("checked","1 m grid, worst case","walk ≤45° · walls ≤63.4° · headroom 2.0 m · fire hole 1.0 m")]
cw=[95,150,420]; yy=sy
for i,r in enumerate(rows):
    if i==0: rect(sx-4,yy-14,sum(cw)+8,20,"#e9eef5")
    x=sx
    for j,c in enumerate(r): T(x,yy,c,size=11,weight="bold" if i==0 or j==0 else "normal"); x+=cw[j]
    yy+=22
T(sx,yy+8,"Uses: a man crouches in the fighting hole (a fighting position, fires over the lip); under a drone he goes",size=11,fill="#555")
T(sx,yy+22,"down the ramp into the shelter (2 m headroom, roofed, hidden and shielded); he leaves through the fighting hole.",size=11,fill="#555")
svg=f'''<svg xmlns="http://www.w3.org/2000/svg" width="{W_}" height="{H_}" viewBox="0 0 {W_} {H_}">
<defs>
<pattern id="h" width="7" height="7" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="7" height="7" fill="#a8743c" opacity="0.35"/><line x1="0" y1="0" x2="0" y2="7" stroke="#6b3d16" stroke-width="1.4" opacity="0.7"/></pattern>
<marker id="a" markerWidth="8" markerHeight="8" refX="4" refY="4" orient="auto-start-reverse"><path d="M0,1 L4,4 L0,7" fill="none" stroke="#555"/></marker>
<marker id="b" markerWidth="10" markerHeight="10" refX="8" refY="5" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="#b0302a"/></marker>
</defs>
<rect width="{W_}" height="{H_}" fill="#ffffff"/>
<text x="20" y="28" font-family="Helvetica,Arial,sans-serif" font-size="19" font-weight="bold" fill="#222">Dugout (CE-13020) — a fighting hole in front, a roofed shelter behind, joined by a ramp</text>
{chr(10).join(out)}
</svg>'''
open(__file__.replace('.py','.svg'),'w').write(svg)
