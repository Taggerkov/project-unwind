"""Run with Redeemer_Duels.blend open to export manual action edits without regenerating the poses."""
import bpy,struct,os
rig=bpy.data.objects['Rig']
scene=bpy.context.scene
output=os.path.abspath(os.path.join(bpy.path.abspath('//'),'../../../../Assets/Resources/Vespers'))
base=rig['duel_bones'].split('|')
actions=[bpy.data.actions[n] for n in rig['duel_actions'].split('|')]
clips=[(a.name,int(a.frame_range[1])) for a in actions[::2]]
loops={0,1,2,4,12}
original=rig.animation_data.action
frame=scene.frame_current
from runpy import run_path
collision_sample=run_path(bpy.path.abspath('//collision.py'))['sample']
with open(os.path.join(output,'Contacts.bytes'),'wb') as contacts, open(os.path.join(output,'Duels.bytes'),'wb') as out:
    contacts.write(struct.pack('<ii',1,len(actions)))
    out.write(struct.pack('<iii',1,len(base),len(actions)))
    for n in base:out.write(bytes([len(n)])+n.encode())
    for k,action in enumerate(actions):
        rig.animation_data.action=action
        i=k//2;count=clips[i][1]
        contacts.write(struct.pack('<ii',count,int(i in loops)))
        out.write(struct.pack('<ii',count,int(i in loops)))
        for t in range(count):
            scene.frame_set(t+1)
            contacts.write(collision_sample(rig,i))
            for n in base:
                b=rig.pose.bones[n];mat=b.matrix.copy()
                if b.parent:mat=b.parent.matrix.inverted()@mat
                p,q,s=mat.decompose()
                out.write(struct.pack('<10f',-p.x*.01,p.y*.01,p.z*.01,q.x,-q.y,-q.z,q.w,*s))

rig.animation_data.action=original
scene.frame_set(frame)
