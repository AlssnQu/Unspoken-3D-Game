"""Original Unspoken stone effigy. Blender 4.5 LTS, no third party assets.
Run: blender --background --python Tools/Creature/build_creature.py
Exports a self-contained skinned FBX and baked texture maps; Blender is not
required to open or build the Unity project.
"""
import bpy, math, os, random
from mathutils import Vector
random.seed(17)
bpy.context.preferences.filepaths.save_version=0
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../..'))
OUT = os.path.join(ROOT, 'Assets/Marco/Creature')
PREVIEW = os.path.join(ROOT, '../output/Criatura')
os.makedirs(OUT, exist_ok=True)
os.makedirs(PREVIEW, exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
parts=[]
def ell(name, pos, scale, rotation=(0,0,0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=20, location=pos)
    o=bpy.context.object; o.name=name; o.scale=scale; o.rotation_euler=rotation
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    parts.append(o)
    return o
def limb(name,a,b,width,depth):
    a,b=Vector(a),Vector(b)
    o=ell(name,(a+b)/2,(width,depth,(b-a).length/2+width*.45))
    o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler()
    return o
# Continuous, armless sculpture. Coordinates: Z up, front -Y, feet at zero.
ell('pelvis', (0,.018,1.045), (.185,.115,.175))
ell('waist', (-.014,.015,1.235), (.119,.103,.19))
ell('ribcage', (0,.013,1.48), (.235,.137,.245), (0,.06,-.04))
ell('shoulders', (.003,.025,1.64), (.294,.129,.116), (0,.07,0))
ell('left_broken_shoulder', (-.258,.021,1.61), (.071,.103,.095))
ell('right_broken_shoulder', (.254,.04,1.65), (.071,.102,.092))
limb('neck',(.012,.018,1.67),(-.03,.015,1.82),.061,.061)
ell('faceless_head',(-.064,-.002,1.944),(.102,.099,.179),(0,.28,-.035))
ell('brow_stone',(-.087,-.052,1.99),(.083,.068,.112),(0,.28,0))
# Long limbs, slightly uneven stance and inward knees, matching the reference.
for side,hip,knee,ankle in [('L',(-.108,.015,1.05),(-.083,-.025,.57),(-.225,.025,.135)),
                           ('R',(.108,.015,1.05),(.135,-.045,.58),(.241,.02,.13))]:
    limb(side+'_thigh',hip,knee,.087,.09)
    ell(side+'_knee',knee,(.069,.077,.085))
    limb(side+'_calf',knee,ankle,.053,.064)
    limb(side+'_ankle',ankle,(ankle[0],-.025,.065),.045,.05)
    ell(side+'_foot',(ankle[0],-.065,.053),(.064,.146,.051),(0,.035,-.12 if side=='L' else .13))
# Uneven mineral accretions; subordinate to the human silhouette.
for pos,scale in [((-.15,-.102,1.57),(.09,.02,.07)),((.12,-.098,1.48),(.085,.019,.095)),
                  ((-.067,-.09,1.32),(.055,.017,.09)),((.063,.102,1.53),(.08,.018,.15))]:
    ell('mineral_ridge',pos,scale,(.08,.2,.1))
bpy.ops.object.select_all(action='DESELECT')
for o in parts: o.select_set(True)
bpy.context.view_layer.objects.active=parts[0]
bpy.ops.object.join(); body=bpy.context.object; body.name='Effigy_Surface'
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
# Set geometry origin to world feet before rigging.
bpy.context.scene.cursor.location=(0,0,0)
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
rem=body.modifiers.new('Continuous sculpt', 'REMESH'); rem.mode='VOXEL'; rem.voxel_size=.009
bpy.ops.object.modifier_apply(modifier=rem.name)
sm=body.modifiers.new('Sculpt transitions','SMOOTH'); sm.factor=.8; sm.iterations=5
bpy.ops.object.modifier_apply(modifier=sm.name)
# Blind cavities in stone, no exposed anatomy.
for i,(pos,scale) in enumerate([((.02,-.10,1.39),(.067,.09,.061)),
                               ((-.155,-.12,1.61),(.023,.041,.063)),
                               ((.245,.015,1.729),(.07,.075,.047))]):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=16,location=pos)
    cutter=bpy.context.object; cutter.scale=scale
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    bpy.context.view_layer.objects.active=body
    mod=body.modifiers.new('Stone erosion '+str(i),'BOOLEAN'); mod.operation='DIFFERENCE'; mod.object=cutter
    bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.data.objects.remove(cutter,do_unlink=True)
tex=bpy.data.textures.new('Sculpt grain',type='CLOUDS');tex.noise_scale=.051;tex.noise_depth=2
mod=body.modifiers.new('Weathered stone','DISPLACE');mod.texture=tex;mod.strength=.015;mod.mid_level=.5
bpy.context.view_layer.objects.active=body
bpy.ops.object.modifier_apply(modifier=mod.name)
dec=body.modifiers.new('Game mesh','DECIMATE');dec.ratio=min(1,12500/len(body.data.polygons))
bpy.ops.object.modifier_apply(modifier=dec.name)
for p in body.data.polygons:p.use_smooth=True
bpy.ops.object.select_all(action='DESELECT');body.select_set(True)
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(70),island_margin=.008)
bpy.ops.object.mode_set(mode='OBJECT')
# Physically rough mineral: broad staining, fine grain and branching fissures.
mat=bpy.data.materials.new('Weathered Limestone'); mat.use_nodes=True
body.data.materials.clear();body.data.materials.append(mat)
n=mat.node_tree.nodes; l=mat.node_tree.links;n.clear()
out=n.new('ShaderNodeOutputMaterial');p=n.new('ShaderNodeBsdfPrincipled');l.new(p.outputs['BSDF'],out.inputs['Surface'])
p.inputs['Roughness'].default_value=.91
coord=n.new('ShaderNodeTexCoord')
noise=n.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=4.8;noise.inputs['Detail'].default_value=5
l.new(coord.outputs['Object'],noise.inputs['Vector'])
ramp=n.new('ShaderNodeValToRGB');l.new(noise.outputs['Fac'],ramp.inputs[0])
colors=[(.30,(.025,.029,.024,1)),(.44,(.085,.09,.074,1)),(.55,(.28,.29,.243,1)),(.68,(.57,.55,.455,1))]
for e in list(ramp.color_ramp.elements)[2:]:ramp.color_ramp.elements.remove(e)
ramp.color_ramp.elements[0].position=colors[0][0];ramp.color_ramp.elements[0].color=colors[0][1]
ramp.color_ramp.elements[1].position=colors[-1][0];ramp.color_ramp.elements[1].color=colors[-1][1]
for pos,col in colors[1:-1]:ramp.color_ramp.elements.new(pos).color=col
warp=n.new('ShaderNodeTexNoise');warp.inputs['Scale'].default_value=17;warp.inputs['Detail'].default_value=4
l.new(coord.outputs['Object'],warp.inputs['Vector'])
wm=n.new('ShaderNodeVectorMath');wm.operation='SCALE';wm.inputs['Scale'].default_value=.1;l.new(warp.outputs['Color'],wm.inputs[0])
va=n.new('ShaderNodeVectorMath');va.operation='ADD';l.new(coord.outputs['Object'],va.inputs[0]);l.new(wm.outputs[0],va.inputs[1])
vor=n.new('ShaderNodeTexVoronoi');vor.feature='DISTANCE_TO_EDGE';vor.inputs['Scale'].default_value=7.6
l.new(va.outputs[0],vor.inputs['Vector'])
cr=n.new('ShaderNodeValToRGB');cr.color_ramp.elements[0].position=.002;cr.color_ramp.elements[0].color=(.08,.075,.066,1)
cr.color_ramp.elements[1].position=.011;cr.color_ramp.elements[1].color=(1,1,1,1);l.new(vor.outputs['Distance'],cr.inputs[0])
mix=n.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.58
l.new(ramp.outputs['Color'],mix.inputs[1]);l.new(cr.outputs['Color'],mix.inputs[2])
stain=n.new('ShaderNodeTexNoise');stain.inputs['Scale'].default_value=32;stain.inputs['Detail'].default_value=6;l.new(coord.outputs['Object'],stain.inputs['Vector'])
sr=n.new('ShaderNodeValToRGB');sr.color_ramp.elements[0].position=.36;sr.color_ramp.elements[0].color=(.025,.029,.024,1)
sr.color_ramp.elements[1].position=.64;sr.color_ramp.elements[1].color=(1,1,1,1);l.new(stain.outputs['Fac'],sr.inputs[0])
dirty=n.new('ShaderNodeMixRGB');dirty.blend_type='MULTIPLY';dirty.inputs[0].default_value=.75
l.new(mix.outputs[0],dirty.inputs[1]);l.new(sr.outputs[0],dirty.inputs[2]);l.new(dirty.outputs[0],p.inputs['Base Color'])
fine=n.new('ShaderNodeTexNoise');fine.inputs['Scale'].default_value=145;fine.inputs['Detail'].default_value=3
l.new(coord.outputs['Object'],fine.inputs['Vector'])
bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.29;bump.inputs['Distance'].default_value=.012
l.new(fine.outputs['Fac'],bump.inputs['Height'])
crackb=n.new('ShaderNodeBump');crackb.inputs['Strength'].default_value=.7;crackb.inputs['Distance'].default_value=.012
l.new(cr.outputs[0],crackb.inputs['Height']);l.new(bump.outputs[0],crackb.inputs['Normal']);l.new(crackb.outputs[0],p.inputs['Normal'])
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=8
scene.render.bake.margin=12;scene.render.bake.use_clear=True
target=n.new('ShaderNodeTexImage');n.active=target
def bake(name,kind):
    im=bpy.data.images.new(name,width=2048,height=2048,alpha=False)
    if kind=='NORMAL':im.colorspace_settings.name='Non-Color'
    target.image=im;n.active=target
    scene.render.bake.use_pass_direct=False;scene.render.bake.use_pass_indirect=False;scene.render.bake.use_pass_color=True
    bpy.ops.object.bake(type=kind)
    im.filepath_raw=os.path.join(OUT,name+'.png');im.file_format='PNG';im.save()
    return im
albedo=bake('Effigy_Albedo','DIFFUSE');normal=bake('Effigy_Normal','NORMAL')
# Replace procedural material with portable baked maps for FBX and preview.
al=n.new('ShaderNodeTexImage');al.image=albedo; nm=n.new('ShaderNodeTexImage');nm.image=normal
normalnode=n.new('ShaderNodeNormalMap');l.new(nm.outputs[0],normalnode.inputs['Color'])
l.new(al.outputs[0],p.inputs['Base Color']);l.new(normalnode.outputs[0],p.inputs['Normal'])
# Lightweight deforming rig; generic skeleton preserves the intentionally armless silhouette.
bpy.ops.object.select_all(action='DESELECT')
armdata=bpy.data.armatures.new('Effigy_Rig');rig=bpy.data.objects.new('Effigy_Rig',armdata);scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig;rig.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
def bone(name,head,tail,parent=None):
    b=armdata.edit_bones.new(name);b.head=head;b.tail=tail
    if parent:b.parent=armdata.edit_bones[parent]
bone('Pelvis',(0,0,1.01),(0,0,1.2))
bone('Spine',(0,0,1.2),(0,.02,1.48),'Pelvis')
bone('Chest',(0,.02,1.48),(0,.02,1.69),'Spine')
bone('Head',(0,.02,1.69),(-.08,0,2.1),'Chest')
for side,hip,knee,ankle in [('L',(-.108,.015,1.05),(-.083,-.025,.57),(-.225,.025,.135)),('R',(.108,.015,1.05),(.135,-.045,.58),(.241,.02,.13))]:
    bone(side+'_Thigh',hip,knee,'Pelvis');bone(side+'_Shin',knee,ankle,side+'_Thigh');bone(side+'_Foot',ankle,(ankle[0],-.18,.07),side+'_Shin')
bpy.ops.object.mode_set(mode='OBJECT')
groups={b.name:body.vertex_groups.new(name=b.name) for b in armdata.bones}
def smooth(a,b,x):
    t=max(0,min(1,(x-a)/(b-a)));return t*t*(3-2*t)
for v in body.data.vertices:
    x,y,z=v.co
    if z<1.1:
        side='L' if x<0 else 'R'
        pelvis=smooth(.94,1.1,z);knee=smooth(.47,.66,z);foot=1-smooth(.13,.23,z)
        weights={'Pelvis':pelvis,side+'_Thigh':(1-pelvis)*knee,side+'_Shin':(1-pelvis)*(1-knee)*(1-foot),side+'_Foot':(1-pelvis)*(1-knee)*foot}
    elif z<1.33:
        t=smooth(1.15,1.33,z);weights={'Pelvis':1-t,'Spine':t}
    elif z<1.6:
        t=smooth(1.37,1.57,z);weights={'Spine':1-t,'Chest':t}
    else:
        t=smooth(1.69,1.8,z);weights={'Chest':1-t,'Head':t}
    for name,w in weights.items():
        if w>.00001:groups[name].add([v.index],w,'REPLACE')
body.parent=rig;mod=body.modifiers.new('Effigy skin','ARMATURE');mod.object=rig
# Closed looping actions; motion stays in place, AI owns the root transform.
rig.animation_data_create()
def aim_pose(name,head,tail):
    pb=rig.pose.bones[name]
    rest=pb.bone.matrix_local.to_3x3()
    q=(rest@Vector((0,1,0))).rotation_difference((tail-head).normalized())
    matrix=(q.to_matrix()@rest).to_4x4();matrix.translation=head
    pb.matrix=matrix
    bpy.context.view_layer.update()
for name,length in [('Effigy_Idle',96),('Effigy_Walk',40)]:
    action=bpy.data.actions.new(name);action.use_fake_user=True;rig.animation_data.action=action
    for f in range(1,length+2):
        t=(f-1)/length;phase=2*math.pi*t
        for b in rig.pose.bones:b.rotation_mode='XYZ';b.rotation_euler=(0,0,0);b.location=(0,0,0)
        rig.pose.bones['Chest'].rotation_euler[1]=.017*math.sin(phase)
        rig.pose.bones['Head'].rotation_euler[2]=.035*math.sin(phase+.7)
        if name=='Effigy_Idle':
            rig.pose.bones['Spine'].rotation_euler[0]=.013*math.sin(phase)
            rig.pose.bones['Pelvis'].location[1]=.003*math.sin(phase)
        else:
            rig.pose.bones['Pelvis'].location[1]=-.065+.008*math.cos(phase*2)
            rig.pose.bones['Pelvis'].rotation_euler[2]=.025*math.sin(phase)
            rig.pose.bones['Chest'].rotation_euler[2]=-.035*math.sin(phase)
            bpy.context.view_layer.update()
            for side,off in [('L',0),('R',.5)]:
                step=(t+off)%1
                if step<.6:
                    y=-.30+.60*(step/.6); lift=0
                else:
                    u=(step-.6)/.4
                    y=.30-.60*(u*u*(3-2*u));lift=.12*math.sin(math.pi*u)
                upper=rig.pose.bones[side+'_Thigh']; lower=rig.pose.bones[side+'_Shin'];foot=rig.pose.bones[side+'_Foot']
                hip=upper.head.copy(); ankle=foot.bone.head_local.copy();ankle.y+=y;ankle.z+=lift
                vector=ankle-hip;d=min(vector.length,upper.length+lower.length-.002);direction=vector.normalized();ankle=hip+direction*d
                along=(upper.length**2-lower.length**2+d*d)/(2*d)
                bend=Vector((0,-1,0));bend=(bend-direction*bend.dot(direction)).normalized()
                knee=hip+direction*along+bend*math.sqrt(max(0,upper.length**2-along**2))
                aim_pose(side+'_Thigh',hip,knee);aim_pose(side+'_Shin',knee,ankle)
                # Keep the sole flat in stance; lift the toe subtly during recovery.
                footmatrix=foot.bone.matrix_local.copy();footmatrix.translation=ankle
                foot.matrix=footmatrix;bpy.context.view_layer.update()
        for b in rig.pose.bones:
            b.keyframe_insert(data_path='rotation_euler',frame=f,group=b.name)
            if b.name=='Pelvis':b.keyframe_insert(data_path='location',frame=f,group=b.name)
    # FBX exporter finds all named actions.
rig.animation_data.action=None
for b in rig.pose.bones:b.rotation_euler=(0,0,0);b.location=(0,0,0)
scene.render.fps=40
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);body.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,'Unspoken_Effigy.fbx'),use_selection=True,
    object_types={'MESH','ARMATURE'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
    add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,
    bake_anim_simplify_factor=0,mesh_smooth_type='FACE',path_mode='STRIP')
for im in (albedo,normal): im.pack()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT,'Tools/Creature/Unspoken_Effigy_Source.blend'))
# Honest neutral studio preview of the exported model, including silhouette and texture.
scene.render.engine='CYCLES';scene.cycles.samples=48
scene.world.color=(.035,.035,.035)
def area(name,pos,power,size,color):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.name=name;o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.data.color=color
    o.rotation_euler=(Vector((0,0,1.1))-o.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-2,-3,4),360,3,(.83,.9,1));area('Rim',(2,1,3),460,2,(.65,.77,1));area('Fill',(2,-3,1.5),90,2,(1,.82,.64))
bpy.ops.object.camera_add(location=(2.7,-5,2.5));cam=bpy.context.object;scene.camera=cam
cam.data.type='ORTHO';cam.data.ortho_scale=2.6
scene.render.resolution_x=960;scene.render.resolution_y=1100;scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
for name,pos in [('front',(.35,-5,2.15)),('threequarter',(2.7,-5,2.3)),('back',(-2,5,2.1))]:
    cam.location=pos;cam.rotation_euler=(Vector((0,0,1.08))-cam.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=os.path.join(PREVIEW,'Effigy_'+name+'.png');bpy.ops.render.render(write_still=True)
print('EFFIGY_EXPORT_OK vertices='+str(len(body.data.vertices))+' polygons='+str(len(body.data.polygons)),flush=True)
