"""Author in-place River Ford actions against each kit's actual bind pose."""

import math

import bpy
from mathutils import Euler, Matrix, Quaternion, Vector


FPS = 30
WALK_DISTANCE = 1.10
WADE_DISTANCE = 0.88
WALK_STANCE = 0.60
WADE_STANCE = 0.64
SOLE = Vector((0.0, -0.053, -0.105))
FORWARD = Vector((0.0, -1.0, 0.0))


def ease(value):
    value = min(1.0, max(0.0, value))
    return value * value * (3 - 2 * value)


def mix(start, end, amount):
    return start + (end - start) * amount


def rotate(bone, pitch=0.0, bank=0.0, yaw=0.0):
    rest = bone.bone.matrix_local.to_quaternion()
    angle = Euler(tuple(math.radians(v) for v in (pitch, bank, yaw))).to_quaternion()
    bone.rotation_quaternion = rest.inverted() @ angle @ rest


def place_segment(bone, center, orientation, parent_pose):
    pose = orientation.to_matrix().to_4x4()
    pose.translation = center
    bone.matrix_basis = bone.bone.convert_local_to_pose(
        pose, bone.bone.matrix_local,
        parent_matrix=parent_pose, parent_matrix_local=bone.parent.bone.matrix_local, invert=True,
    )
    return pose


def place_leg(bones, hips, prefix, step):
    thigh = bones[prefix + "Thigh"]
    shin = bones[prefix + "Shin"]
    foot = bones[prefix + "Foot"]
    side = -1 if prefix == "L" else 1
    forward, lift, roll, width, toe_out = step
    hip = hips @ thigh.parent.bone.matrix_local.inverted() @ thigh.bone.head_local
    toe_rotation = Euler((math.radians(roll), 0.0, math.radians(side * toe_out))).to_quaternion()
    ankle_rest = foot.bone.head_local
    heel_clearance = abs(math.radians(roll)) * 0.082
    sole = ankle_rest + SOLE + Vector((side * width, -forward, lift + heel_clearance))
    ankle = sole - toe_rotation @ SOLE

    upper_length = thigh.bone.length
    lower_length = shin.bone.length
    axis = (ankle - hip).normalized()
    distance = min((ankle - hip).length, upper_length + lower_length - 0.0015)
    reach = (upper_length ** 2 + distance ** 2 - lower_length ** 2) / (2 * distance)
    bend = (FORWARD - axis * axis.dot(FORWARD)).normalized()
    knee = hip + axis * reach + bend * math.sqrt(max(0.0, upper_length ** 2 - reach ** 2))
    ankle = hip + axis * distance

    thigh_direction = thigh.bone.tail_local - thigh.bone.head_local
    thigh_rotation = thigh_direction.rotation_difference(knee - hip) @ thigh.bone.matrix_local.to_quaternion()
    thigh_pose = place_segment(thigh, hip, thigh_rotation, hips)
    shin_direction = shin.bone.tail_local - shin.bone.head_local
    shin_rotation = shin_direction.rotation_difference(ankle - knee) @ shin.bone.matrix_local.to_quaternion()
    shin_pose = place_segment(shin, knee, shin_rotation, thigh_pose)
    place_segment(foot, ankle, toe_rotation @ foot.bone.matrix_local.to_quaternion(), shin_pose)


def pose(rig, teal, feet, *, lower, shift, lean, twist, swing, drift, lookout=0.0, carry=None):
    bones = rig.pose.bones
    hips = bones["Hips"]
    rotate(hips, pitch=lean * 0.31, bank=shift * 42, yaw=twist * 0.37)
    hips.location = hips.bone.matrix_local.to_3x3().inverted() @ Vector((shift, -lean * 0.002, -lower))
    hip_pose = hips.bone.matrix_local @ hips.matrix_basis
    for prefix, step in zip(("L", "R"), feet):
        place_leg(bones, hip_pose, prefix, step)

    rotate(bones["Chest"], pitch=lean * 0.69, bank=-shift * 54, yaw=-twist)
    rotate(bones["Head"], pitch=-lean * 0.44, bank=shift * 29, yaw=lookout + twist * 0.36)
    rotate(bones["LArm"], pitch=0.8 - swing * 0.38, yaw=drift * 0.42)
    rotate(bones["LForearm"], pitch=swing * 0.23 + lean * 0.21, yaw=-drift * 0.28)
    if carry is None:
        carry = ((swing * (0.38 if teal else 0.78), drift * 0.42, 0),
                 (-swing * (0.81 if teal else 0.32), 0, 0),
                 (drift * (-0.24 if teal else 0.36), 0, -drift * 0.14))
    for name, (pitch, bank, yaw) in zip(("RArm", "RForearm", "RHand"), carry):
        rotate(bones[name], pitch=pitch, bank=bank, yaw=yaw)
    rotate(bones["CloakFold"], pitch=0.64 * drift - lean * 0.20, bank=twist * 0.61, yaw=drift * 0.56)
    rotate(bones["CloakHem"], pitch=drift * 1.26 - lean * 0.35, bank=twist * 1.1, yaw=drift)
    rotate(bones["Crest"], pitch=drift * (-0.66 if teal else -0.45), bank=-twist * 0.62)


def ready_feet():
    return ((0.09, 0.0, 0.0, 0.021, 8.0), (-0.12, 0.0, 0.0, 0.016, 11.0))


def ready(rig, teal, time):
    pulse = math.tau * time
    weight_shift = math.sin(pulse)
    pose(rig, teal, ready_feet(), lower=0.047 + 0.010 * weight_shift, shift=0.018 * weight_shift,
         lean=1.9 + math.cos(pulse) * 1.5, twist=1.9 * math.sin(pulse - 0.2),
         swing=math.sin(pulse) * 1.5, drift=2.2 * math.sin(pulse - 0.61), lookout=math.sin(pulse) * 2.8)


def stride_foot(phase, water):
    length = WADE_DISTANCE if water else WALK_DISTANCE
    stance = WADE_STANCE if water else WALK_STANCE
    leading = length * stance / 2
    width = 0.029 if water else 0.007
    heel_angle = -5.0 if water else -7.0
    toe_angle = 19.0 if water else 17.0
    toe_out = 7.0 if water else 4.0
    if phase <= stance:
        heel = (1 - ease(phase / 0.12)) * heel_angle
        toe = ease((phase - stance + 0.15) / 0.15) * toe_angle
        return (leading - phase * length, 0.0, heel + toe, width, toe_out)

    swing = (phase - stance) / (1 - stance)
    forward = mix(-leading, leading, ease(swing))
    forward -= length * (1 - stance) * swing * (1 - swing) * (1 - 2 * swing)
    arc = math.sin(math.pi * swing) ** 2
    lift = (0.162 if water else 0.087) * arc
    roll = mix(toe_angle, heel_angle, ease(swing * 1.37))
    return (forward, lift, roll, width + arc * 0.010, toe_out)


def stride(rig, teal, time, water=False):
    phase = time * math.tau
    step = math.sin(phase)
    # The boot moves back at the same speed as the soldier moves forward during stance.
    # Pelvis height drops near each contact and rises over the supporting boot.
    lower = (0.067 if water else 0.050) + (0.017 if water else 0.014) * math.cos(2 * phase - 0.44)
    shift = math.sin(phase - 0.73) * (0.028 if water else 0.018)
    lean = (4.2 if water else 2.6) + math.sin(2 * phase - 0.6) * 0.85
    pose(rig, teal, (stride_foot(time % 1, water), stride_foot((time + 0.5) % 1, water)),
         lower=lower, shift=shift, lean=lean, twist=step * (3.2 if water else 2.4),
         swing=-math.cos(phase) * (8.2 if water else 9.6),
         drift=math.sin(2 * phase - 1.16) * (3.0 if water else 2.0),
         carry=stride_carry(phase, teal, 0.84 if water else 1))


def stride_carry(phase, spear, weight):
    # The arm leads opposite its leg. The elbow and wrist reverse later in the step.
    reach = math.cos(phase - 0.16)
    elbow = math.cos(phase - 0.52)
    wrist = math.cos(phase - 0.83)
    landing = math.sin(2 * phase - 0.66)
    side = math.sin(phase - 0.35)
    if spear:
        # Counter the shoulder at the wrist so the long shaft stays near its carry angle.
        joints = ((-6.8 * reach, 0.80 * side, 0.45 * side),
                  (3.6 * elbow, -0.4 * side, 0.0),
                  (2.8 * wrist + 0.22 * landing, -0.30 * side, -0.45 * side))
    else:
        joints = ((-10.0 * reach, 1.5 * side, 0.8 * side),
                  (4.0 * elbow + 0.3 * landing, -0.5 * side, 0.0),
                  (-2.2 * wrist + 0.4 * landing, -0.55 * side, 0.85 * side))
    return tuple(tuple(angle * weight for angle in joint) for joint in joints)


def turn(rig, teal, time, direction):
    signal = math.sin(math.pi * time)
    planting = 1 - ease((time - 0.67) / 0.33)
    left, right = ready_feet()
    inside, outside = (left, right) if direction > 0 else (right, left)
    outside = (outside[0] + signal * 0.19, 0.142 * signal ** 1.14, 7.0 * signal,
               0.016 + signal * 0.106, 11.0 + signal * 23)
    inside = (inside[0] - signal * 0.033, 0.0, -4.0 * signal, 0.021, 8 + signal * 15)
    feet = (inside, outside) if direction > 0 else (outside, inside)
    pose(rig, teal, feet, lower=0.047 + 0.034 * signal, shift=-0.039 * direction * signal,
         lean=2.5 + 2.5 * signal, twist=8.5 * direction * signal, swing=3.0 * direction * signal,
         drift=-6.1 * direction * signal * planting, lookout=9.0 * direction * signal)


def settle(rig, teal, time):
    weight = 1 - ease(time)
    change = math.sin(math.pi * time)
    front, back = ready_feet()
    front = (front[0] + 0.117 * weight, change * 0.042, -7.0 * weight, 0.021, 8.0)
    back = (back[0] - 0.070 * weight, 0.0, 2.5 * weight, 0.016, 11.0)
    pose(rig, teal, (front, back), lower=0.047 + 0.064 * weight, shift=0.023 * weight,
         lean=1.9 + 5.0 * weight, twist=3.1 * weight, swing=3.6 * weight, drift=6.9 * weight * math.cos(time * 4))


def make_actions(rig, teal):
    animation = rig.animation_data_create()
    track = animation.nla_tracks.new()
    track.name = "River Ford movement library"
    for bone in rig.pose.bones:
        bone.rotation_mode = "QUATERNION"
    timeline = 1
    clips = (
        ("Ready", 120, 4, ready),
        ("Walk", 30, 1, stride),
        ("Wade", 36, 1, lambda rig, teal, time: stride(rig, teal, time, water=True)),
        ("TurnLeft", 20, 1, lambda rig, teal, time: turn(rig, teal, time, direction=1)),
        ("TurnRight", 20, 1, lambda rig, teal, time: turn(rig, teal, time, direction=-1)),
        ("Stop", 16, 1, settle),
    )
    for name, frames, interval, sample in clips:
        action = bpy.data.actions.new(rig.name.split()[0] + " " + name)
        slot = action.slots.new(id_type="OBJECT", name=rig.name)
        animation.action = action
        animation.action_slot = slot
        for frame in range(0, frames + 1, interval):
            sample(rig, teal, frame / frames)
            for bone in rig.pose.bones:
                bone.keyframe_insert("rotation_quaternion", frame=1 + frame, group=bone.name)
            rig.pose.bones["Hips"].keyframe_insert("location", frame=1 + frame, group="Hips")
        animation.action = None
        strip = track.strips.new(name, timeline, action)
        strip.name = name
        strip.action_slot = slot
        strip.extrapolation = "NOTHING"
        timeline += frames + 8
    return timeline
