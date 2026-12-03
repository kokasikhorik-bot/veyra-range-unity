import bpy
from pathlib import Path
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
project = Path(__file__).resolve().parents[1]
bpy.ops.import_scene.gltf(filepath=str(project/'ThirdPartySources/CesiumMan.glb'))
out=project/'Assets/Resources'
for image in bpy.data.images:
 if image.type=='IMAGE' and image.size[0]>0:
  image.filepath_raw=str(out/'Textures'/(image.name+'.png'))
  image.file_format='PNG'
  image.save()
print('ANIMATIONS',[(a.name,a.frame_range[:]) for a in bpy.data.actions])
print('BONES',[(o.name,[b.name for b in o.data.bones]) for o in bpy.data.objects if o.type=='ARMATURE'])
bpy.ops.export_scene.fbx(filepath=str(out/'Models/CesiumMan.fbx'),use_selection=False,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_simplify_factor=0.0,path_mode='COPY',embed_textures=True)
