"""Run with Blender --background Unspoken_Effigy_Source.blend --python validate_source.py."""
import bpy
rig=bpy.data.objects['Effigy_Rig']
mesh=bpy.data.objects['Effigy_Surface']
assert len(mesh.data.vertices)<30000
assert len(mesh.vertex_groups)==10
assert all(bpy.data.images[n].packed_file for n in ['Effigy_Albedo','Effigy_Normal'])
for name,frames in [('Effigy_Idle',96),('Effigy_Walk',40)]:
    action=bpy.data.actions[name]
    assert action.use_fake_user, 'Animation must survive save/reload'
    rig.animation_data.action=action
    bpy.context.scene.frame_set(1)
    start={b.name:b.matrix.copy() for b in rig.pose.bones}
    bpy.context.scene.frame_set(frames+1)
    assert all((start[b.name].translation-b.matrix.translation).length<.001 for b in rig.pose.bones), 'Loop position seam'
    assert all(start[b.name].to_quaternion().rotation_difference(b.matrix.to_quaternion()).angle<.001 for b in rig.pose.bones), 'Loop rotation seam'
rig.animation_data.action=bpy.data.actions['Effigy_Walk']
for frame in range(1,42):
    bpy.context.scene.frame_set(frame)
    t=(frame-1)/40
    for side,offset in [('L',0),('R',.5)]:
        if (t+offset)%1<.6:
            foot=rig.pose.bones[side+'_Foot']
            rest=rig.data.bones[side+'_Foot']
            assert abs(foot.head.z-rest.head_local.z)<.003, 'Planted ankle height'
            assert abs(foot.tail.z-rest.tail_local.z)<.003, 'Planted toe height'
print('EFFIGY_SOURCE_VALIDATED: portable textures, retained actions, closed loops, planted feet')
