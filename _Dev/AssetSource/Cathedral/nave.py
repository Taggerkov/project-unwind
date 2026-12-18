"""Run from project root with blender -b -P _Dev/AssetSource/Cathedral/nave.py."""
import bpy, math, random, os
from math import sin,cos,pi,sqrt
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(47)
R=random.uniform
parts={}
def prism(m,p,d):
    v,f=parts.setdefault(m,([],[]))
    n=len(p); k=len(v)
    v.extend(p); v.extend([(x+d[0],y+d[1],z+d[2]) for x,y,z in p])
    f.extend([tuple(range(k+n-1,k-1,-1)),tuple(range(k+n,k+n*2))])
    for i in range(n):
        a,b=k+i,k+(i+1)%n
        f.append((a,b,b+n,a+n))
def box(m,x,y,z,w,l,h):
    prism(m,[(x+i*w/2,y+j*l/2,z) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]],(0,0,h))
def pillar(m,x,y,z,r,h,n=12):
    prism(m,[(x+r*cos(i*2*pi/n),y+r*sin(i*2*pi/n),z) for i in range(n)],(0,0,h))
def line(m,x,y,z,X,Z,r,d):
    a=math.atan2(Z-z,X-x); u=-sin(a)*r; v=cos(a)*r
    prism(m,[(x+u,y,z+v),(X+u,y,Z+v),(X-u,y,Z-v),(x-u,y,z-v)],(0,d,0))
def ring(m,x,y,z,r,t,n=48):
    for i in range(n):
        a=i*2*pi/n;b=(i+1)*2*pi/n
        line(m,x+r*cos(a),y,z+r*sin(a),x+r*cos(b),z+r*sin(b),t,t*2)
def lancet(x,y,z,w,h,m):
    for s in [-1,1]:
        last=(x+s*w,z)
        for i in range(1,13):
            t=i/12
            nxt=(x+s*w*(1-t*t),z+h*t)
            line(m,last[0],y,last[1],*nxt,.09,.26)
            last=nxt
# The combat surface and its brass inlay
box('Basalt',0,-4,1.58,50,14,.36)
for j in range(12):
    for i in range(-16,17):
        x=i*1.6+j%2*.8;y=-10+j
        box(random.choice(['Slate','Slate','Ash']),x,y,1.90,1.591,.991,.10)
for y in [-6.25,-3.75]:
    for s in [0,.072]:box('Brass',0,y+s,2,48,.025,.004)
    for i in range(-22,23):pillar('Brass',i,y+.036,2,.084,.006,4)
for r in [1.01,1.09,1.19]:
    for i in range(96):
        a=2*pi*i/96;b=2*pi*(i+1)/96
        prism('Brass',[(q*cos(t),-5+q*sin(t),2.005) for q,t in [(r,a),(r+.019,a),(r+.019,b),(r,b)]],(0,0,.002))
# Deep arcade
box('Basalt',0,8,-1,96,1,25)
for x in range(-40,41,8):
    for z,r,h in [(2,.95,.27),(2.27,.8,.24),(2.51,.7,.18),(2.69,.55,2.52),(5.21,.66,.16),(5.37,.78,.28)]:
        pillar('Ash' if h<.3 else 'Slate',x+4,0,z,r,h,8)
    for i in range(8):
        a=i*pi/4
        pillar('Limestone',x+4+.54*cos(a),.54*sin(a),2.65,.105,2.68)
    for j in range(3):lancet(x,-.3+j*.18,5.55,3.8-j*.26,4.7-j*.25,'Limestone' if j==0 else 'Ash')
    # rose tracery, jewel panes
    z=6.15
    if (x//8)%2:
        # A collapsed gallery. Tall mullions and missing panes frame the surviving roses.
        for j in range(-2,3):
            u=x+.93*j; h=4.8-.61*abs(j)
            box('Basalt',u,4.0,2,.96,.47,12)
            box('Wine' if j==0 else 'Azure',u,3.7,3.4,.74,.15,h)
            for k in range(7):
                box('Basalt',u,3.52,3.4+k*h/7,.83,.16,.053)
                if (x+3*j+k*11)%4==0:
                    box('Basalt',u,3.5,3.4+k*h/7,.84,.21,h/7)
            lancet(u,3.4,3.4+h,.45,1.22,'Limestone')
            box('Basalt',u,3.37,3.4,.05,.1,h+.39)
        for j in range(13):
            u=x+R(-2.5,2.5)
            pillar('Basalt',u,2,2,R(.33,.9),R(1.3,2.31),6)
    for i in range(16):
        a=i*pi/8
        for j in range(4):
            r=.34+.59*j
            pts=[(x+q*cos(t),5,z+q*sin(t)) for q,t in [(r,a),(r,a+pi/8),(r+.58,a+pi/8),(r+.58,a)]]
            prism(['Azure','Wine','Ice','Azure'][(j+i%2)%4],pts,(0,.07,0))
        line('Basalt',x,4.72,z,x+2.7*cos(a),z+2.7*sin(a),.035,.25)
        ring('Brass',x+1.93*cos(a),4.68,z+1.93*sin(a),.36,.026,16)
    for r in [.36,.93,1.52,2.7,2.89]:ring('Limestone',x,4.58,z,r,.067)
    ring('Brass',x,4.44,z,.52,.056)
    for s in [-1,1]:
        for i in range(2):
            u=x+s*(2.83+i*.67)
            box('Azure',u,5,2,.51,.1,3.6)
            lancet(u,4.7,5.55,.31,.93,'Brass')
            for j in range(6):box('Basalt',u,4.8,2+j*.64,.6,.16,.05)
        # forked pennants
        if (x//8)%2 and s>0:continue
        u=x+s*3.23
        prism('Velvet',[(u-.37,-.65,7),(u+.37,-.65,7),(u+.37,-.65,3.19),(u,-.65,3.6),(u-.37,-.65,3.19)],(0,.05,0))
        box('Brass',u,-.675,3.9,.05,.03,1.6)
        box('Brass',u,-.675,4.93,.48,.03,.065)
        ring('Brass',u,-.7,4.96,.21,.019,20)
    box('Slate',x,1,2,8,.6,.53)
    box('Limestone',x,1,2.53,8,.84,.12)
    for j in range(17):pillar('Ash',x-4+j*.48,1,2.65,.106,.65,6)
    box('Slate',x,1,3.3,8,.54,.11)
    for j in range(32):
        u=x+R(-4,4); y=R(-2.6,-.52)
        pillar(random.choice(['Slate','Basalt','Ash']),u,y,2,R(.1,.45),R(.06,.32),5)
    for u in [x-2.28,x+2.28]:
        pillar('Brass',u,-1.7,2,.105,1.19)
        for k in [-1,0,1]:
            v=u+k*.19; h=3.12-.19*abs(k)
            line('Brass',u,-1.7,2.65,v,h,.034,.05)
            pillar('Wax',v,-1.7,h,.05,.26)
            pillar('Flame',v,-1.7,h+.26,.035,.116,6)
for i in range(54):
    u=R(-22,22); v=R(-6.9,-3.15)
    for j in range(5):
        d=R(.025,.19); e=R(-.12,.12)
        prism('Basalt',[(u,v,2.001),(u+d,v+e,2.001),(u+d,v+e+.009,2.001),(u,v+.009,2.001)],(0,0,.001))
        u+=d;v+=e
for name,(v,f) in parts.items():
    mesh=bpy.data.meshes.new(name); mesh.from_pydata(v,[],f);mesh.update()
    obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
    uv=mesh.uv_layers.new()
    for face in mesh.polygons:
        axes=sorted(range(3),key=lambda j:abs(face.normal[j]))[:2]
        for i in face.loop_indices:
            p=mesh.vertices[mesh.loops[i].vertex_index].co
            uv.data[i].uv=(p[axes[0]]*.68,p[axes[1]]*.68)
    if name in ['Slate','Ash','Limestone','Basalt']:
        b=obj.modifiers.new('Worn arrises','BEVEL'); b.width=.014;b.segments=1
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('_Dev/AssetSource/Cathedral/Vespers.blend'))
bpy.ops.export_scene.fbx(filepath=os.path.abspath('Assets/Stages/RuinedCathedral/Vespers.fbx'),bake_anim=False,add_leaf_bones=False)
