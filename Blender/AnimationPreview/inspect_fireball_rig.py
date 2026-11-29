import bpy
import json

rig = bpy.data.objects['Rubin_Armature']
scene = bpy.context.scene
scene.frame_set(1)
result = {
    'file': bpy.data.filepath,
    'actions': [(a.name, list(a.frame_range), [(s.identifier, s.handle) for s in a.slots]) for a in bpy.data.actions],
    'active_action': rig.animation_data.action.name if rig.animation_data and rig.animation_data.action else None,
    'tracks': [(t.name, [(s.name, s.action.name if s.action else None, s.frame_start, s.frame_end) for s in t.strips]) for t in rig.animation_data.nla_tracks] if rig.animation_data else [],
    'bones': [{'name': b.name, 'parent': b.parent.name if b.parent else None,
               'head': list(b.head_local), 'tail': list(b.tail_local)} for b in rig.data.bones],
    'world_matrix': [list(row) for row in rig.matrix_world],
    'pose': {b.name: {'mode': b.rotation_mode, 'quat': list(b.rotation_quaternion),
                     'euler': list(b.rotation_euler), 'location': list(b.location)} for b in rig.pose.bones},
}
print(json.dumps(result))
