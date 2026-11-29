"""Preview-only fireball choreography. Never writes source .blend or game FBX files."""
import bpy
import math
import json
from mathutils import Vector, Matrix, Quaternion

VARIANT = 'short'
OUT = 'E:/UnityProject/game_vs/Blender/AnimationPreview/FireballChargePreview'
scene = bpy.context.scene
rig = bpy.data.objects['Rubin_Armature']
scene.frame_set(1)
baseline = {p.name: p.matrix_basis.copy() for p in rig.pose.bones}
for obj in list(bpy.data.objects):
    if not obj.name.startswith('Rubin'):
        bpy.data.objects.remove(obj, do_unlink=True)
bpy.data.objects['Rubin'].location = (0, 0, 0)
rig.animation_data_clear()
for name, mat in baseline.items():
    rig.pose.bones[name].matrix_basis = mat
bpy.context.view_layer.update()

def emission(name, color, strength):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nodes = m.node_tree.nodes
    nodes.clear()
    out = nodes.new('ShaderNodeOutputMaterial')
    em = nodes.new('ShaderNodeEmission')
    em.inputs['Color'].default_value = (*color, 1)
    em.inputs['Strength'].default_value = strength
    m.node_tree.links.new(em.outputs[0], out.inputs['Surface'])
    return m

gold = emission('PREVIEW_FlameGold', (1, .34, .018), 2.2)
hot = emission('PREVIEW_FlameHot', (1, .8, .25), 3)
orange = emission('PREVIEW_FlameOrange', (1, .055, .003), 1.4)
noise = gold.node_tree.nodes.new('ShaderNodeTexNoise')
noise.inputs['Scale'].default_value = 6
noise.inputs['Detail'].default_value = 3
ramp = gold.node_tree.nodes.new('ShaderNodeValToRGB')
ramp.color_ramp.elements[0].position = .2
ramp.color_ramp.elements[0].color = (.6, .012, .001, 1)
ramp.color_ramp.elements[1].position = .8
ramp.color_ramp.elements[1].color = (1, .8, .18, 1)
middle = ramp.color_ramp.elements.new(.5)
middle.color = (1, .15, .003, 1)
gold.node_tree.links.new(noise.outputs['Fac'], ramp.inputs[0])
gold.node_tree.links.new(ramp.outputs[0], next(n for n in gold.node_tree.nodes if n.type == 'EMISSION').inputs['Color'])

def sphere(name, material, subdivisions=2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivisions, radius=1)
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(material)
    for p in obj.data.polygons:
        p.use_smooth = True
    return obj

ball = sphere('PREVIEW_Fireball', gold, 3)
lobes = [sphere('PREVIEW_Flame_%02d' % i, orange if i % 2 else hot) for i in range(8)]
sparks = [sphere('PREVIEW_Spark_%02d' % i, hot, 1) for i in range(10)]

floor_mat = bpy.data.materials.new('PREVIEW_Ground')
floor_mat.use_nodes = True
bsdf = next(n for n in floor_mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
checker = floor_mat.node_tree.nodes.new('ShaderNodeTexChecker')
checker.inputs['Color1'].default_value = (.045, .064, .085, 1)
checker.inputs['Color2'].default_value = (.07, .09, .115, 1)
checker.inputs['Scale'].default_value = 18
bsdf.inputs['Roughness'].default_value = .85
floor_mat.node_tree.links.new(checker.outputs['Color'], bsdf.inputs['Base Color'])
bpy.ops.mesh.primitive_plane_add(size=16, location=(0, 0, -.014))
floor = bpy.context.object
floor.name = 'PREVIEW_Ground'
floor.data.materials.append(floor_mat)

def area(name, loc, energy, size, color):
    data = bpy.data.lights.new(name, 'AREA')
    data.energy, data.shape, data.size, data.color = energy, 'DISK', size, color
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.location = loc
    obj.rotation_euler = (Vector((0, 0, 1)) - obj.location).to_track_quat('-Z', 'Y').to_euler()

area('PREVIEW_Key', (2, 4, 4), 400, 4, (1, .9, .85))
area('PREVIEW_Fill', (-3, 2, 2.7), 200, 3, (.75, .85, 1))
area('PREVIEW_Rim', (0, -3, 3), 350, 3, (1, .7, .45))
scene.world = bpy.data.worlds.new('PREVIEW_World')
scene.world.use_nodes = True
bg = next(n for n in scene.world.node_tree.nodes if n.type == 'BACKGROUND')
bg.inputs[0].default_value = (.10, .14, .20, 1)
bg.inputs[1].default_value = .35

def camera(name, location, target, scale):
    data = bpy.data.cameras.new(name)
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()
    data.type, data.ortho_scale = 'ORTHO', scale
    return obj

cameras = {
    'front': camera('PREVIEW_Camera_Front', (.7, 6.0, 2.0), (0, .18, .86), 2.25),
    'side': camera('PREVIEW_Camera_Side', (5, .1, 1.8), (0, .36, .86), 2.25),
}
scene.camera = cameras['front']
scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = 640
scene.render.resolution_y = 720
scene.render.resolution_percentage = 100
scene.render.fps = 30
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGB'
scene.render.film_transparent = False
scene.view_settings.view_transform = 'AgX'
scene.view_settings.exposure = -.25
if hasattr(scene, 'eevee'):
    scene.eevee.taa_render_samples = 16

def reset_pose():
    for name, mat in baseline.items():
        rig.pose.bones[name].matrix_basis = mat
    bpy.context.view_layer.update()

def align_to_child(bone, child, target):
    current = child.head - bone.head
    desired = Vector(target) - bone.head
    rot = current.rotation_difference(desired)
    matrix = bone.matrix.copy()
    orient = rot.to_matrix() @ matrix.to_3x3()
    new = orient.to_4x4()
    new.translation = matrix.translation
    bone.matrix = new
    bpy.context.view_layer.update()

def aim_hand():
    hand = rig.pose.bones['J_Bip_R_Hand']
    middle = rig.pose.bones['J_Bip_R_Middle3_end']
    index = rig.pose.bones['J_Bip_R_Index1']
    little = rig.pose.bones['J_Bip_R_Little1']
    direction = (middle.head - hand.head).normalized()
    across = index.head - little.head
    across = (across - direction * across.dot(direction)).normalized()
    normal = direction.cross(across).normalized()
    source = Matrix((direction, across, normal)).transposed()
    dst_direction = Vector((0, .08, 1)).normalized()
    dst_across = Vector((-1, 0, 0))
    destination = Matrix((dst_direction, dst_across, dst_direction.cross(dst_across))).transposed()
    rot = destination @ source.transposed()
    new = (rot @ hand.matrix.to_3x3()).to_4x4()
    new.translation = hand.head
    hand.matrix = new
    bpy.context.view_layer.update()

def cast_pose(extension=0, breath=0, recoil=0):
    reset_pose()
    chest = rig.pose.bones['J_Bip_C_Chest']
    mat = chest.matrix.copy()
    rot = Quaternion(Vector((0, 0, 1)), math.radians(-4 + extension * 7))
    rot = Quaternion(Vector((1, 0, 0)), math.radians(breath + recoil)) @ rot
    new = (rot.to_matrix() @ mat.to_3x3()).to_4x4()
    new.translation = mat.translation
    chest.matrix = new
    bpy.context.view_layer.update()
    for p in rig.pose.bones:
        if p.name.startswith('J_Bip_R_') and any(s in p.name for s in ('Index', 'Middle', 'Ring', 'Little', 'Thumb')):
            p.rotation_mode = 'QUATERNION'
            p.rotation_quaternion = Quaternion()
    bpy.context.view_layer.update()
    upper = rig.pose.bones['J_Bip_R_UpperArm']
    lower = rig.pose.bones['J_Bip_R_LowerArm']
    hand = rig.pose.bones['J_Bip_R_Hand']
    shoulder = upper.head.copy()
    wrist = Vector((.33 - .15 * extension, .19 + .17 * extension, 1.29 + .015 * extension))
    a = (lower.head - upper.head).length
    b = (hand.head - lower.head).length
    delta = wrist - shoulder
    distance = min(delta.length, a + b - .008)
    direction = delta.normalized()
    wrist = shoulder + direction * distance
    projected = (a * a - b * b + distance * distance) / (2 * distance)
    height = math.sqrt(max(0, a * a - projected * projected))
    pole = Vector((1, -.1, -.8))
    pole = (pole - direction * pole.dot(direction)).normalized()
    elbow = shoulder + direction * projected + pole * height
    align_to_child(upper, lower, elbow)
    align_to_child(lower, hand, wrist)
    aim_hand()
    return {p.name: p.matrix_basis.copy() for p in rig.pose.bones}

charge_pose = cast_pose()
release_pose = cast_pose(1)
reset_pose()
animated_names = [n for n in baseline if n.startswith('J_Bip_R_') and any(k in n for k in ('Arm', 'Hand', 'Index', 'Middle', 'Ring', 'Little', 'Thumb'))]
animated_names += ['J_Bip_C_Chest']

def blend_pose(a, b, t):
    for name in baseline:
        la, qa, sa = a[name].decompose()
        lb, qb, sb = b[name].decompose()
        rig.pose.bones[name].matrix_basis = Matrix.LocRotScale(la.lerp(lb, t), qa.slerp(qb, t), sa.lerp(sb, t))
    bpy.context.view_layer.update()

def smooth(t):
    t = max(0, min(1, t))
    return t * t * (3 - 2 * t)

manifest = {'fps': 30, 'source': bpy.data.filepath, 'preview_only': True, 'variants': {}}
for variant, charge_frames in [(VARIANT, 15 if VARIANT == 'short' else 75)]:
    rig.animation_data_clear()
    for obj in [ball, *lobes, *sparks]:
        obj.animation_data_clear()
    reset_pose()
    idle_frames, start_frames, release_frames, end_frames = 15, 11, 22, 18
    charge_start = idle_frames + start_frames
    release_start = charge_start + charge_frames
    launch = release_start + 5
    total = release_start + release_frames + end_frames
    launch_position = None
    for frame in range(1, total + 1):
        scene.frame_set(frame)
        if frame <= idle_frames:
            blend_pose(baseline, baseline, 0)
            phase = 'ready'
        elif frame <= charge_start:
            blend_pose(baseline, charge_pose, smooth((frame - idle_frames) / start_frames))
            phase = 'raise'
        elif frame <= release_start:
            cycle = (frame - charge_start) / 30
            breathing = .28 * math.sin(2 * math.pi * cycle)
            cast_pose(0, breathing)
            phase = 'charge'
        elif frame <= release_start + 5:
            blend_pose(charge_pose, release_pose, smooth((frame - release_start) / 5))
            phase = 'release'
        elif frame <= release_start + 9:
            cast_pose(1, 0, .7 * math.sin((frame - release_start - 5) / 4 * math.pi))
            phase = 'release'
        elif frame <= release_start + release_frames:
            blend_pose(release_pose, baseline, smooth((frame - release_start - 9) / (release_frames - 9)))
            phase = 'recover'
        else:
            blend_pose(baseline, baseline, 0)
            phase = 'ready'
        for name in animated_names:
            p = rig.pose.bones[name]
            p.rotation_mode = 'QUATERNION'
            p.keyframe_insert(data_path='rotation_quaternion', frame=frame, group=name)
            p.keyframe_insert(data_path='location', frame=frame, group=name)
            p.keyframe_insert(data_path='scale', frame=frame, group=name)
        bpy.context.view_layer.update()
        palm = rig.matrix_world @ rig.pose.bones['J_Bip_R_Hand'].head
        center = palm + Vector((0, .16, .075))
        strength = max(0, min(1, (frame - charge_start + 3) / max(charge_frames, 1)))
        radius = (.06 + .045 * strength) if variant == 'short' else (.06 + .085 * strength)
        visible = frame >= charge_start - 3
        if frame == launch:
            launch_position = center.copy()
        if frame > launch:
            center = launch_position + Vector((0, (frame - launch) * .13, 0))
            visible = frame <= launch + 22
            radius = .105 if variant == 'short' else .145
        if not visible:
            radius = .00001
        ball.location = center
        pulse = 1 + .025 * math.sin(frame * .8)
        ball.scale = (radius * pulse,) * 3
        ball.keyframe_insert(data_path='location', frame=frame)
        ball.keyframe_insert(data_path='scale', frame=frame)
        for i, obj in enumerate(lobes):
            angle = i * math.tau / len(lobes) + frame * .17
            offset = Vector((math.cos(angle) * radius * .68, math.sin(angle * 1.7) * radius * .48, math.sin(angle) * radius * .65))
            obj.location = center + offset
            scale = radius * (.32 + .1 * math.sin(frame * .23 + i))
            obj.scale = (scale, scale * .75, scale * 1.4)
            obj.keyframe_insert(data_path='location', frame=frame)
            obj.keyframe_insert(data_path='scale', frame=frame)
        for i, obj in enumerate(sparks):
            angle = i * math.tau / len(sparks) + frame * .09
            distance = radius * (1.5 + ((frame * .07 + i * .31) % 1))
            obj.location = center + Vector((math.cos(angle) * distance, math.sin(angle) * distance * .55, math.sin(angle * 1.6) * distance))
            scale = radius * .065
            obj.scale = (scale, scale, scale * 2)
            obj.keyframe_insert(data_path='location', frame=frame)
            obj.keyframe_insert(data_path='scale', frame=frame)
    if rig.animation_data and rig.animation_data.action:
        rig.animation_data.action.name = 'PREVIEW_ONLY_Fireball_' + variant
    scene.frame_start, scene.frame_end = 1, total
    scene.frame_set(charge_start + charge_frames // 2)
    scene.camera = cameras['front']
    blend_path = OUT + '/Fireball_' + variant + '_PREVIEW.blend'
    manifest['variants'][variant] = {
        'blend': str(blend_path), 'frames': total,
        'idle_end': idle_frames, 'raise_end': charge_start,
        'charge_end': release_start, 'launch_frame': launch,
        'release_end': release_start + release_frames,
    }
result = manifest
