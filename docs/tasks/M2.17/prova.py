import re,math,random
random.seed(7)
P='/home/claude/proto/thepalestitch_project/levels/prologue/rooftops_visual.tscn'
s=open(P).read()
D=.38;N=3
roofs={'G0':(12,17,-17,-12,4.4),'G1':(5,15,-11,-3,5),'G2':(-7,3,-11,-3,6),'G3':(-19,-10,-11,-3,5),'G4':(-19,-14,-22,-15,5),'G5':(-35,-26,-23,-15,5)}
E={k:[] for k in roofs}
for m in re.finditer(r'name="(G\d)\w+" [^\n]*Edges"[^\n]*\]\n(?:[^\[\n]*\n)*?transform = Transform3D\(([^)]*)\)\n(?:[^\[\n]*\n)*?size = Vector3\(([^)]*)\)',s):
    t=[float(v) for v in m[2].split(',')];z=[float(v) for v in m[3].split(',')]
    E[m[1]].append((t[9]-z[0]/2,t[9]+z[0]/2,t[11]-z[2]/2,t[11]+z[2]/2))
print({k:len(v) for k,v in E.items()})
def ine(g,x,z):return any(a-1e-4<=x<=b+1e-4 and c-1e-4<=z<=d+1e-4 for a,b,c,d in E[g])
V=[];F={}
def box(c,s,m,ax=None,ang=0,yaw=0):
    b=len(V)
    for i in range(8):
        x,y,z=[(1 if i>>k&1 else -1)*s[k]/2 for k in range(3)]
        x,z=x*math.cos(yaw)+z*math.sin(yaw),-x*math.sin(yaw)+z*math.cos(yaw)
        if ax=='x':y,z=y*math.cos(ang)-z*math.sin(ang),y*math.sin(ang)+z*math.cos(ang)
        if ax=='z':x,y=x*math.cos(ang)-y*math.sin(ang),x*math.sin(ang)+y*math.cos(ang)
        V.append((c[0]+x,c[1]+y,c[2]+z))
    for q in((0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)):F.setdefault(m,[]).append([b+i+1 for i in q])
tn=lambda n,k:f'{n}{random.randrange(k)}'
A=math.atan2(D,.8)
for g,(x0,x1,z0,z1,h) in roofs.items():
    # nucleo piano, senza le fasce
    st=.2;nx=round((x1-x0)/st);nz=round((z1-z0)/st)
    for j in range(nz):
        i=0
        while i<nx:
            f=lambda i:not ine(g,x0+(i+.5)*st,z0+(j+.5)*st)
            if f(i):
                k=i
                while k<nx and f(k):k+=1
                box((x0+(i+k)/2*st,h-.25,z0+(j+.5)*st),((k-i)*st,.46,st),'core');i=k
            else:i+=1
    x=x0+.8
    while x<x1-.81:
        z=z0+.8+random.uniform(-.0,.0)
        while z<z1-.81:
            l=min(random.uniform(.8,1.3),z1-.8-z);l=z1-.8-z if z1-.8-z-l<.25 else l
            box((x+.3,h-.012,z+l/2),(.575,.03,l-.03),tn('slate',3));z+=l
        x+=.6
    for side in'nswe':
        lo0,hi0=(x0,x1) if side in'ns' else(z0,z1)
        for k in range(N):
            d=(k+.5)*.8/N;y=h+.015-D*(k+.5)/N;o=.8-d   # o: distanza dal bordo
            t=lo0+o-(.18 if k%2 else 0)
            while t<hi0-o:
                a=max(t,lo0+o-.06);b=min(t+.36,hi0-o+.06);t+=.36
                if b-a<.06:continue
                c=(a+b)/2;w=b-a-.018;q=random.uniform(-.04,.04)
                px,pz={'n':(c,z0+o),'s':(c,z1-o),'w':(x0+o,c),'e':(x1-o,c)}[side]
                if not ine(g,px,pz):continue
                if side in'ns':box((px,y,pz),(w,.05,.32),tn('tile',5),'x',(A-.06)*(1 if side=='s' else -1),q)
                else:box((px,y,pz),(.32,.05,w),tn('tile',5),'z',-(A-.06)*(1 if side=='e' else -1),q)
    # gronda e graticcio
    for side in'nswe':
        lo,hi=(x0,x1) if side in'ns' else(z0,z1);L=hi-lo
        fx={'n':z0-.03,'s':z1+.03,'w':x0-.03,'e':x1+.03}[side]
        def beam(c,y,l,hh):
            box((c,y,fx),(l,hh,.09),'timber') if side in'ns' else box((fx,y,c),(.09,hh,l),'timber')
        beam((lo+hi)/2,h-.50,L,.16);beam((lo+hi)/2,h*.5,L,.14)
        n=max(3,round(L/2))
        for i in range(n+1):beam(lo+.08+(L-.16)*i/n,(h-.43)/2,.16,h-.43)
# camini a corsi, colombaia, colmo
def courses(c,s):
    y=c[1]-s[1]/2;n=round(s[1]/.2)
    for r in range(n):
        e=.05 if r%2 else 0;box((c[0],y+(r+.5)*s[1]/n,c[2]),(s[0]-e,s[1]/n-.015,s[2]-e),tn('stone',3))
    box((c[0],c[1]+s[1]/2-.05,c[2]),(s[0]+.1,.1,s[2]+.1),'stone2')
for m in re.finditer(r'name="(\w+)" [^\n]*Roofs/Cover"[^\n]*\]\ntransform = Transform3D\(([^)]*)\)\nmesh = SubResource\("(\w+)"\)',s):
    t=[float(v) for v in m[2].split(',')];mm=re.search(r'id="'+m[3]+r'"\]\n(?:[^\[\n]*\n)*?size = Vector3\(([^)]*)\)',s)
    z=[float(v) for v in mm[1].split(',')];print(m[1],z)
    if m[1]=='FallenRidge':
        for k in range(10):box((t[9]-z[0]/2+(k+.5)*z[0]/10,t[10]-.04,t[11]),(z[0]/10-.02,z[1]-random.uniform(0,.12),z[2]),tn('tile',5))
    else:courses(t[9:],z)
col={'core':(.13,.125,.12),'timber':(.095,.07,.052)}
for i in range(3):col[f'slate{i}']=[v*(.92+.07*i) for v in(.165,.16,.155)];col[f'stone{i}']=[v*(.85+.16*i) for v in(.27,.255,.24)]
for i in range(5):col[f'tile{i}']=[v*(.72+.14*i) for v in(.62,.40,.32)]
o=P.replace('rooftops_visual.tscn','')
open(o+'proto.mtl','w').write(''.join(f'newmtl {k}\nKd {v[0]:.3f} {v[1]:.3f} {v[2]:.3f}\nNs 1\nKs 0 0 0\n\n' for k,v in col.items()))
with open(o+'proto.obj','w') as f:
    f.write('mtllib proto.mtl\n');[f.write('v %.4f %.4f %.4f\n'%v) for v in V]
    for m,q in F.items():
        f.write(f'usemtl {m}\n');[f.write('f %d %d %d %d\n'%tuple(a)) for a in q]
print('box',len(V)//8)
# scena
def drop(name,parent,s):
    return re.sub(r'(\[node name="%s" [^\n]*parent="%s"[^\n]*\]\ntransform = Transform3D\((?:[^,]*,){10})\s*([-\d.]+)'%(name,parent),lambda m:m[1]+' %g'%(float(m[2])-.46),s)
for n,p in(('HouseWest','World'),('HouseMid','World'),('HouseEast','World'),('BaleShed','Roofs'),('TitheBarn','Roofs'),('Chandlery','Roofs')):s=drop(n,p,s)
s=re.sub(r'(\[node name="(?:Edges|Cover)" [^\n]*parent="Roofs"[^\n]*\]\n)',r'\1visible = false\n',s)
s=s.replace('[sub_resource','[ext_resource type="ArrayMesh" path="res://levels/prologue/proto.obj" id="proto"]\n\n[sub_resource',1)
s+='\n[node name="Proto" type="MeshInstance3D" parent="."]\nmesh = ExtResource("proto")\n'
open(P,'w').write(s)
