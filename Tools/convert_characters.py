# Quaternius の人物モデル（poly.pizza で配布されている GLB、CC0）を Unity 用の FBX に変換する。
# 使い方: blender --background --python convert_characters.py -- <出力フォルダ> <名前>=<glbのパス> ...
# 名前が "Anims" のものは骨と動きだけ、それ以外は骨とメッシュだけを書き出す（動きは全員で共有する）。
import bpy, sys, os

KEEP = ['Idle', 'Idle_Neutral', 'Walk', 'Run', 'Death', 'HitRecieve', 'HitRecieve_2', 'Wave', 'Interact', 'Roll']

args = sys.argv[sys.argv.index('--') + 1:]
out_dir, jobs = args[0], [a.split('=', 1) for a in args[1:]]

for name, path in jobs:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=path)
    armature = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    original = armature.name
    armature.name = 'CharacterArmature'
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    anims_only = name == 'Anims'

    # 動きの名前から "CharacterArmature|" を外し、使うものだけ残す
    for action in list(bpy.data.actions):
        # Blender は読み込んだ動きを「骨組み名|動き名_骨組み名」と名づける
        short = action.name.split('|')[-1]
        if short.endswith('_' + original):
            short = short[:-len(original) - 1]
        if anims_only and short in KEEP:
            action.name = short
            action.use_fake_user = True
        else:
            bpy.data.actions.remove(action)
    if armature.animation_data:
        for track in list(armature.animation_data.nla_tracks):
            armature.animation_data.nla_tracks.remove(track)
        armature.animation_data.action = None

    bpy.ops.object.select_all(action='DESELECT')
    if anims_only:
        for m in meshes:
            bpy.data.objects.remove(m, do_unlink=True)
    else:
        # 武器などの付属物は外し、体のメッシュを1つにまとめる
        body = [m for m in meshes if any(mod.type == 'ARMATURE' for mod in m.modifiers) and not m.name.lower().startswith(('pistol', 'sword', 'gun'))]
        for m in meshes:
            if m not in body:
                bpy.data.objects.remove(m, do_unlink=True)
        for m in body:
            m.select_set(True)
        bpy.context.view_layer.objects.active = body[0]
        if len(body) > 1:
            bpy.ops.object.join()
        bpy.context.view_layer.objects.active.name = 'Body'
        bpy.context.view_layer.objects.active.data.name = name

    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(out_dir, name + '.fbx'),
        use_selection=True,
        object_types={'ARMATURE', 'MESH'},
        add_leaf_bones=False,
        bake_anim=anims_only,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True,
        bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.0,
        mesh_smooth_type='FACE',
        path_mode='AUTO')
    mesh = next((o for o in bpy.data.objects if o.type == 'MESH'), None)
    print('CONVERTED', name, 'bones', len(armature.data.bones), 'actions', sorted(a.name for a in bpy.data.actions),
          'verts', len(mesh.data.vertices) if mesh else 0, 'mats', [s.name for s in mesh.material_slots] if mesh else [],
          'height', round(mesh.dimensions.z if mesh else 0, 3), 'armature scale', tuple(round(v, 3) for v in armature.scale))
    if anims_only:
        print('BONES', [b.name for b in armature.data.bones])
