import socket, json

HOST = "localhost"
PORT = 9876

def send_cmd(cmd):
    s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    s.settimeout(120)
    s.connect((HOST, PORT))
    s.sendall(json.dumps(cmd).encode("utf-8"))
    chunks = []
    while True:
        try:
            data = s.recv(65536)
            if not data: break
            chunks.append(data)
            try:
                json.loads(b"".join(chunks).decode("utf-8"))
                break
            except: continue
        except socket.timeout: break
    s.close()
    return json.loads(b"".join(chunks).decode("utf-8"))

export_code = """
import bpy
import os

target = 'g:/Paper-man-main/Assets/PaperScene/Dev/室内工作室公寓场景1blend.fbx'

bpy.ops.object.select_all(action='DESELECT')
arm_set = set()

for obj in bpy.data.objects:
    if obj.type == 'ARMATURE':
        obj.select_set(True)
        arm_set.add(obj.name)

for obj in bpy.data.objects:
    if obj.type == 'MESH' and not obj.name.startswith('WGT-'):
        for mod in obj.modifiers:
            if mod.type == 'ARMATURE' and mod.object and mod.object.name not in arm_set:
                mod.object.select_set(True)
                arm_set.add(mod.object.name)
        obj.select_set(True)

count = len(bpy.context.selected_objects)
print(f"Selected {count} objects")

bpy.ops.export_scene.fbx(
    filepath=target,
    use_selection=True,
    use_mesh_modifiers=True,
    mesh_smooth_type='FACE',
    add_leaf_bones=False,
    bake_anim=False,
    global_scale=1.0,
    embed_textures=True,
    path_mode='COPY',
)

size_mb = os.path.getsize(target) / (1024*1024) if os.path.exists(target) else 0
print(f"Exported {count} objects with embedded textures ({size_mb:.1f} MB)")
"""

print("Exporting with embedded textures...")
r = send_cmd({"type": "execute_code", "params": {"code": export_code}})
print(r.get("result", r).get("result", str(r)))
