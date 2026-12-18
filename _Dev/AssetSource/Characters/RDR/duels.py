"""From repository root: blender -b --disable-autoexec _Dev/AssetSource/Characters/RDR/RDR_EXP.blend -P _Dev/AssetSource/Characters/RDR/duels.py"""
import bpy,re,glob,struct,os
from math import sin,cos,pi,radians,sqrt
from mathutils import Matrix,Vector as V,Quaternion
rig=bpy.data.objects['Rig']
scene=bpy.context.scene
scene.render.fps=60
bpy.context.preferences.filepaths.save_version=0
rig.animation_data_clear()
rig.animation_data_create()
for b in rig.pose.bones:
    for constraint in list(b.constraints): b.constraints.remove(constraint)
    b.matrix_basis=Matrix.Identity(4)
    b.rotation_mode='QUATERNION'
# Reconstruct the exported neutral grip in armature space (FBX centimetres, reflected X).
base={}
parents={}
s=open(glob.glob('Assets/Characters/RDR/Poses/000/*.asset')[0]).read().split('    - Key: ')[1]
def val(x):return [float(t) for t in re.findall(': ([^,}]+)',x)]
for path,p,q,scale in re.findall(r'Name: (Rig/.*)\n +LocalPosition: (.*)\n +LocalRotation: (.*)\n +LocalScale: (.*)',s):
    x,y,z=val(p);a,b,c,d=val(q);name=path.split('/')[-1]
    parent=parents[name]=path.split('/')[-2]
    base[name]=base.get(parent,Matrix.Identity(4))@Matrix.LocRotScale(V((-x*100,y*100,z*100)),Quaternion((d,a,-b,-c)),V(val(scale)))
    assert name in rig.pose.bones
for b in rig.data.bones:b.hide=b.name not in base
for o in bpy.context.view_layer.objects:
    if o.type=='MESH' and o.name not in ['Alpha_Surface','Alpha_Joints','Shield','Flail_Handle','Morning_Star','Chains']:
        o.hide_set(True)
def rot(axis,angle):return Matrix.Rotation(radians(angle),4,axis)
def pivot(p,r):return Matrix.Translation(p)@r@Matrix.Translation(-p)
def ease(t):
    t=max(0,min(1,t));return t*t*(3-2*t)
def curve(t,*keys):
    for (a,x),(b,y) in zip(keys,keys[1:]):
        if t<=b:return x+(y-x)*ease((t-a)/(b-a))
    return keys[-1][1]
def point(n):return base[n].translation
def orient(n,p,q,child):
    d=point(child)-point(n)
    return Matrix.Translation(p)@d.rotation_difference(q-p).to_matrix().to_4x4()@Matrix.Translation(-point(n))@base[n]
def limb(m,first,second,end,root,goal,pole,rotation):
    a=(point(first)-point(second)).length;b=(point(second)-point(end)).length
    v=goal-root;axis=v.normalized()
    d=min(v.length,a+b-.0001); goal=root+axis*d
    h=(a*a-b*b+d*d)/(2*d)
    bend=(pole-axis*pole.dot(axis)).normalized()
    joint=root+axis*h+bend*sqrt(max(0,a*a-h*h))
    m[first]=orient(first,root,joint,second)
    m[second]=orient(second,joint,goal,end)
    m[end]=Matrix.Translation(goal)@rotation@Matrix.Translation(-point(end))@base[end]
    return m[end]@base[end].inverted()
# Move order follows CommonMove, then Redeemer. One sample per combat tick.
clips=[('Stand',96),('Advance',26),('Retreat',32),('Sink',6),('Crouch',72),('Rise',6),
 ('JumpLoad',3),('Jump',80),('Land',5),('Recoil',20),('Deflect',10),('Jab',15),
 ('Run',18),('ChainI',31),('ChainII',31),('ChainIII',15),('Backstep',26),
 ('AirRetreat',10),('AirAdvance',20),('Sweep',22),('IronBell',36),('ShieldBash',22),
 ('Swap',10),('FallingStrike',20),
 ('KneeTap',17),('AnkleReap',31),('CrownBreaker',36),('AirShield',20),
 ('Plummet',29),('Bulwark',26),('WideHook',28),('Parry',22),('Riposte',21),
 ('Clinch',24),('Break',14),('Knockdown',26),('StandUp',14),('RollBack',20),
 ('RisingShield',26),('Caught',10),('ShoulderToss',26)]
loops={0,1,2,4,12}
# Strike, preparation, follow-through: hand reach, lift, shaft pitch, chain pitch and lateral arc.
swings={
 25:(11,6,(.03,.15,4,125,-110),(.47,-.17,113,99,-6),(.27,-.11,122,95,84)),
 26:(16,10,(-.08,.57,-39,-65,15),(.44,.19,80,103,0),(.38,-.16,129,130,-8)),
 28:(12,7,(.03,.43,-25,-57,-30),(.38,.01,110,122,7),(.16,-.31,149,150,22)),
 30:(10,6,(.07,.23,18,80,-103),(.48,.08,83,81,-14),(.23,.09,89,102,95)),
 32:(5,2,(.15,-.04,52,124,-35),(.46,.13,74,89,0),(.28,.11,92,101,43)),
 13:(6,4,(.02,.16,-30,-90,-10),(.45,.02,74,96,-6),(.27,-.13,112,135,25)),
 14:(6,3,(.18,-.16,120,145,30),(.49,.08,77,85,6),(.26,.26,30,30,-15)),
 15:(6,3,(.14,-.27,98,174,-24),(.48,.04,86,90,0),(.29,.31,28,21,6)),
 19:(8,5,(.00,.01,12,91,-112),(.46,.02,86,90,-9),(.33,-.03,115,98,70)),
 20:(14,9,(-.08,.54,-32,-82,-14),(.48,.16,69,90,0),(.38,-.16,121,133,4)),
 23:(6,3,(.03,.32,-12,-51,-25),(.38,-.04,99,112,0),(.22,-.19,140,132,22))}
def pose(i,t,N,g):
    f=t/(N-1);phase=2*pi*t/N
    if i==22:g=curve(f,(0,1-g),(.86,g))
    breath=sin(phase) if i in (0,4) else 0
    drop=.094+.112*g-.013*breath;lean=6+10*g;twist=-9+16*g
    drive=0;air=0;stride=0;speed=0;push=0;cover=g;stagger=0
    reach=.16-.06*g;lift=.035+.11*g+.016*breath
    shaft=-18-14*g+breath*3;pitch=155+10*g+4*breath;yaw=-15
    if i in (1,2,12):
        speed={1:3.92,2:-2.92,12:6.92}[i]
        stride=speed*N/240*(1-.25*g)
        drop+=.052+.035*cos(phase*2)
        lean+=14 if i==12 else (4 if i==1 else -5)
        twist+=sin(phase)*10;reach+=.085*sin(phase);pitch+=9*sin(phase-.65)
    if i in (3,4,5,6,8):
        amount={3:ease(f),4:1,5:ease(1-f),6:sin(f*2.35),8:sin((.27+.73*f)*pi)}[i]
        drop+=amount*((.39-.08*g) if i in (3,4,5) else .16)
        lean+=amount*17;reach+=.1*amount;lift+=amount*.09;pitch-=amount*24;shaft-=amount*16
    if i in (7,16,17,18,23,27,28):
        air=sin(pi*f)**.55 if i==7 else 1
        if i==16:air=curve(t,(0,0),(3,0),(7,1),(24,0))
        if i==17:
            air=curve(t,(0,.46),(3,1),(6,.88),(9,.6))
            drive=curve(t,(0,.04),(3,-.13),(9,0))
            shaft+=curve(t,(0,0),(4,32),(9,5))
            pitch+=curve(t,(0,0),(5,-28),(9,-8))
        drop+=.06*air;lean+=air*{7:4,16:-19,17:-24,18:22,23:18,27:14,28:24}[i]
        twist+=air*(12 if i in (18,23) else -14)
        pitch+=air*(35 if i==18 else -26);lift+=.09*air
        if i==18:drive=curve(t,(0,-.08),(11,-.1),(14,.18),(19,.05))
        if i==16:drop+=.13*max(0,1-abs(t-2)/2)
    if i in (9,10):
        stagger=curve(t,(0,.6),(2,1),(N-1,0))
        drive-=stagger*(.16 if i==9 else .08);drop+=.12*stagger
        lean-=stagger*(31 if i==9 else 8);twist+=stagger*16
        cover+=stagger*((1 if i==10 else 0)-cover);shaft-=stagger*24
    if i==11:
        # A short thrust with the weapon fist, shield kept at the ribs.
        jab=curve(t,(0,0),(2,-.18),(6,1),(8,.98),(14,0))
        drive=.17*jab;twist+=41*jab;lean+=15*jab;drop+=.05*abs(jab)
        reach+=.53*jab;lift+=.11*jab;shaft+=25*jab;pitch+=17*jab
    if i==21:
        push=curve(t,(0,0),(3,-.24),(6,1),(8 if i==11 else 10,.94),(N-1,0))
        drive=.175*push;lean+=13*push;twist-=30*push;drop+=.048*abs(push)
        reach-=.16*push;shaft-=24*push;pitch+=17*push
    if i in (24,25):
        low=curve(t,(0,.77),(4,1),(N-5,1),(N-1,.88))
        drop+=(.36-.08*g)*low;lean+=18*low;cover=max(.66,cover)
        if i==24:
            jab=curve(t,(0,0),(2,-.12),(5,1),(7,.95),(16,0))
            drive=.18*jab;twist+=41*jab;lean+=11*jab
            reach+=.57*jab;lift-=.23*jab;shaft+=62*jab;pitch+=20*jab
    if i in (27,29,38):
        impact={27:5,29:9,38:9}[i]
        push=curve(t,(0,0),(impact-3,-.17),(impact,1),(impact+3,.97),(N-1,0))
        cover=max(cover,.67);twist-=34*push
        drive=.19*push;lean+=push*(25 if i==27 else 11)
        reach-=.16*push;shaft-=27*push;pitch+=20*push
        if i==29:drop+=.12*abs(push)
    if i==31:
        brace=curve(t,(0,0),(2,1),(6,.98),(12,.52),(21,0))
        cover+=(1-cover)*brace;push=.45*brace;drive=-.105*brace
        drop+=.07*brace;twist-=25*brace;lean-=10*brace
        reach+=.11*brace;shaft+=47*brace;pitch-=39*brace
    if i in (33,40):
        grip=curve(t,(0,0),(5,1),(8,1),(23,0)) if i==33 else curve(t,(0,1),(6,.83),(9,1.08),(13,.72),(25,0))
        haul=0 if i==33 else curve(t,(0,0),(6,.43),(9,1),(25,0))
        reach+=.56*grip;lift+=.08*grip-.29*haul
        drive=.19*grip;twist+=43*grip-31*haul;lean+=16*grip+22*haul
        drop+=.09*grip+.1*haul;shaft+=11*grip;pitch+=23*grip
        cover*=1-.8*grip
    if i in (34,39):
        recoil=curve(t,(0,.45),(3,1),(N-1,0)) if i==34 else curve(t,(0,.42),(5,.85),(9,1))
        drive+=(-.17 if i==34 else .09)*recoil;drop+=.14*recoil
        lean+=(-28 if i==34 else 22)*recoil;twist-=18*recoil
        reach+=.19*recoil;lift+=.13*recoil;pitch-=38*recoil;push=.43*recoil
    # Fall back onto hip and shoulder, brace on the shield, then rise or slide away.
    fallen=0
    if i in (35,36,37,38):
        fallen=curve(t,(0,.05),(4,.28),(11,1),(14,.93),(21,1)) if i==35 else 1-ease(t/{36:13,37:17,38:9}[i])
        drop+=(.82-drop)*fallen;lean+=(-79-lean)*fallen;twist+=28*fallen
        drive-=.16*fallen;reach+=(-.21-reach)*fallen;lift+=.21*fallen
        shaft+=99*fallen;pitch+=(244-pitch)*fallen;cover+=(1-cover)*fallen
        if i==37:twist+=48*sin(pi*f);lean+=28*sin(pi*f)
    if i in swings:
        hit,prep,load,contact,follow=swings[i]
        end=hit+(8 if i==20 else 6)
        weight=curve(t,(0,0),(prep,-.5),(hit,1),(end,.8),(N-1,0))
        drive=.17*weight;twist+=weight*42;lean+=weight*14
        drop+=.075*abs(weight)+(.16*max(0,-weight*2) if i==15 else 0)
        reach,lift,shaft,pitch,yaw=[curve(t,(0,x),(prep,y),(hit,z),(hit+(3 if i==20 else 2),z*.89+w*.11),(end,w),(N-1,x)) for x,y,z,w in zip((reach,lift,shaft,pitch,yaw),load,contact,follow)]
        cover*=1-.8*max(0,weight)
    m={}
    delta=V((0,-drive,-drop))
    m['Hips']=Matrix.Translation(delta)@base['Hips']
    torso=Matrix.Translation(delta)@pivot(point('Spine'),rot('X',lean)@rot('Z',twist))
    for n in ('Spine','Spine.001','Spine.002','Spine.003','Shoulder.L','Shoulder.R','Neck'):
        m[n]=torso@base[n]
    m['Head']=pivot(torso@point('Head'),rot('Z',-twist*.72)@rot('X',-lean*.65+g*6))@torso@base['Head']
    for side,sign in [('L',1),('R',-1)]:
        u=(t/N+(0 if sign==1 else .5))%1
        step=stride*(1-4*u if u<.5 else -1+2*ease((u-.5)*2))
        up=max(0,-sin(u*2*pi))*(.16 if i==12 else .092) if speed else 0
        foot=point('Ankle.'+side)+V((sign*.025,-step-sign*(.095+g*.055 if not speed else .015),up))
        foot+=V((0,-sign*air*(.21 if i!=17 else .32),air*(.29 if sign==1 else .12)))
        if i in (23,28):foot.y+=.23
        foot.y-=fallen*(.57-.14*sign)
        foot.z+=fallen*(.13 if sign==1 else .04)
        limb(m,'Leg.'+side,'Knee.'+side,'Ankle.'+side,point('Leg.'+side)+delta,foot,V((sign*.43,-1,.1)),rot('X',-air*17-up*75))
    chest=torso@point('Arm.L')
    shield=chest+V((.15-.18*cover,-.255-.205*cover,-.435+.346*cover))
    shield.y-=.35*push;shield.z+=push*(.29-.30*cover)
    if i in (3,4,5):shield.z+=amount*.24*(1-g)
    if i in (24,25):shield.z+=.24
    if i==40:shield.z+=.16*haul
    if i==27:shield.z-=.21*push
    if i==38:shield.z+=.17*push
    if fallen:shield.z+=fallen*.84
    if i==10:shield.y+=.12*stagger
    left=limb(m,'Arm.L','Elbow.L','Wrist.L',chest,shield,V((.35,.25,-1)),rot('Z',cover*25+push*12)@rot('X',-14*(1-cover)))
    m['SHIELD_ROOT']=left@base['SHIELD_ROOT']
    shoulder=torso@point('Arm.R')
    hand=V((-.36+.16*max(0,drive/.17),-reach-drive,1.19+lift-drop))
    right=limb(m,'Arm.R','Elbow.R','Wrist.R',shoulder,hand,V((-.74,.45,-1)),rot('X',shaft+29))
    m['WEAP_ROOT']=right@base['WEAP_ROOT']
    m['DEF_WEAP_Handle']=right@base['DEF_WEAP_Handle']
    p=right@point('DEF_Chain')
    for j,n in enumerate(['DEF_Chain','DEF_Chain.001','DEF_Chain.002','DEF_Chain.003']):
        angle=radians(pitch+(j-1.5)*5);az=radians(yaw)
        d=V((sin(az)*sin(angle),-cos(az)*sin(angle),cos(angle)))
        length=rig.data.bones[n].length
        if p.z+length*d.z<.20:
            # Let the loose links trail along the ground without stretching.
            slope=max(-1,min(1,(.20-p.z)/length))
            flat=V((d.x,d.y,0))
            if flat.length < .01:flat=V((0,1,0))
            d=flat.normalized()*sqrt(1-slope*slope)+V((0,0,slope))
        q=p+d*length
        r=base[n].to_quaternion()
        m[n]=Matrix.LocRotScale(p,(r@V((0,1,0))).rotation_difference(d)@r,V((1,1,1)))
        p=q
    m['DEF_Morning_Star']=Matrix.LocRotScale(p,m[n].to_quaternion(),V((1,1,1)))
    for n in base:
        if n not in m:
            parent=parents[n]
            m[n]=m[parent]@base[parent].inverted()@base[n] if parent in base else base[n]
    return m
# Save editable local keyframes and sample the evaluated Blender actions for Unity.
root=os.path.dirname(os.path.abspath(__file__))
actions=[]
for i,(label,count) in enumerate(clips):
    for guard in (0,1):
        action=bpy.data.actions.new(('Guarded.' if guard else 'Open.')+label)
        rig.animation_data.action=action
        action.use_fake_user=True
        actions.append(action)
        previous={}
        for tick in range(count):
            matrices=pose(i,tick,count,guard)
            for name,mat in matrices.items():
                bone=rig.pose.bones[name]
                parent=parents[name]
                rest=bone.bone.matrix_local
                local=rest.inverted()@mat
                if parent in matrices:
                    local=rest.inverted()@rig.data.bones[parent].matrix_local@matrices[parent].inverted()@mat
                bone.matrix_basis=local
                q=bone.rotation_quaternion
                if name in previous and previous[name].dot(q)<0:q.negate()
                previous[name]=q.copy()
                for prop in ['location','rotation_quaternion','scale']:
                    if tick==0 or name in ('Hips','SHIELD_ROOT','WEAP_ROOT','DEF_Morning_Star') or prop=='rotation_quaternion':
                        bone.keyframe_insert(data_path=prop,frame=tick+1,group=name)
        print(action.name,flush=True)
scene.frame_start=1
scene.frame_end=96
rig.animation_data.action=actions[0]
scene.frame_set(1)
rig['duel_bones']='|'.join(base)
rig['duel_actions']='|'.join(a.name for a in actions)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root,'Redeemer_Duels.blend'))
exec(open(os.path.join(root,'export_actions.py')).read())
