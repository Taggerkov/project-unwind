"""Project evaluated Redeemer geometry onto the combat plane, in metres."""
import bpy
import numpy as np
import struct


def project(p):
    return np.array([-p.y, p.z])


def mesh(name):
    obj = bpy.data.objects[name].evaluated_get(bpy.context.evaluated_depsgraph_get())
    data = obj.data
    xyz = np.empty(3 * len(data.vertices), np.float32)
    data.vertices.foreach_get('co', xyz)
    m = np.array(obj.matrix_world)
    return (xyz.reshape(-1, 3) @ m[1:3, :3].T + m[1:3, 3]) * [-1, 1]


def bounds(points, pad=0):
    return (*np.min(points, axis=0)-pad, *np.max(points, axis=0)+pad)


def shield_profile():
    # Include edge crossings so even long triangles contribute to each band.
    v = mesh('Shield')
    obj = bpy.data.objects['Shield'].evaluated_get(bpy.context.evaluated_depsgraph_get())
    edges = obj.data.edges
    ids = np.empty(2*len(edges), np.int32)
    edges.foreach_get('vertices', ids)
    a, b = v[ids.reshape(-1, 2)].transpose(1, 0, 2)
    cuts = np.linspace(v[:, 1].min(), v[:, 1].max(), 9)
    for y in cuts[1:-1]:
        cross = (a[:, 1] < y) != (b[:, 1] < y)
        p, q = a[cross], b[cross]
        x = p[:, 0] + (q[:, 0]-p[:, 0])*(y-p[:, 1])/(q[:, 1]-p[:, 1])
        v = np.vstack((v, np.column_stack((x, np.full_like(x, y)))))
    for lo, hi in zip(cuts, cuts[1:]):
        yield bounds(v[(lo <= v[:, 1]) & (v[:, 1] <= hi)])


def sample(rig, move):
    def joint(name, along=0):
        m = rig.matrix_world @ rig.pose.bones[name].matrix
        return project(m.translation + m.col[1].xyz.normalized()*along)

    hurt, guard, strike = [], list(shield_profile()), []

    def limb(a, b, radius):
        mid = (a+b)/2
        hurt.extend([bounds([a, mid], radius), bounds([mid, b], radius)])

    # Sizes follow the armour rings in Reliquary. Exclude crest and loose cloth.
    hurt.append(bounds([joint('Head', .08), joint('Head', .15)], .134))
    limb(joint('Hips'), joint('Neck')*.68 + joint('Hips')*.32, .156)
    for side in ['.L', '.R']:
        arm = joint('Arm'+side)
        elbow = joint('Elbow'+side)
        wrist = joint('Wrist'+side)
        knee = joint('Knee'+side)
        ankle = joint('Ankle'+side)
        hurt.append(bounds([arm, joint('Arm'+side, .07)], .129))
        limb(arm, elbow, .08)
        limb(elbow, wrist, .074)
        hurt.append(bounds([wrist, joint('Middle'+side)], .066))
        limb(joint('Leg'+side), knee, .101)
        limb(knee, ankle, .082)
        hurt.append(bounds([ankle, joint('Foot'+side, .044)], [.068, .046]))

    if move in (11, 24, 33, 40):
        strike.append(bounds([joint('Wrist.R'), joint('Middle.R'), joint('Index.R')], .082))
    elif move in (21, 27, 29, 38):
        strike.extend(guard)
    elif move in (13, 14, 15, 19, 20, 23, 25, 26, 28, 30, 32):
        strike.append(bounds(mesh('Morning_Star')))
        chain = [joint('DEF_Chain'+s) for s in ['', '.001', '.002', '.003']]
        chain.append(joint('DEF_Morning_Star'))
        for a, b in zip(chain, chain[1:]):
            strike.append(bounds([a, b], .032))
        # The haft can connect inside chain range.
        strike.append(bounds([joint('WEAP_ROOT'), chain[0]], .042))
    return (struct.pack('<BBB', len(hurt), len(guard), len(strike)) +
            np.asarray(hurt+guard+strike, dtype='<f4').tobytes())
