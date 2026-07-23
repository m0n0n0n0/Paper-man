import socket, json, os

HOST = "localhost"
PORT = 9876

def send_cmd(cmd):
    s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    s.settimeout(60)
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

# Export textures: save packed images from Blender to Unity project
output_dir = "g:/Paper-man-main/Assets/PaperScene/Dev/Textures"

code = f"""
import bpy
import os
import shutil

output = r'{output_dir}'
os.makedirs(output, exist_ok=True)

# Save packed images from Male Employee material
obj = bpy.data.objects.get('Male Employee')
saved = []
if obj:
    for slot in obj.material_slots:
        if slot.material and slot.material.use_nodes:
            for node in slot.material.node_tree.nodes:
                if node.type == 'TEX_IMAGE' and node.image and node.image.packed_file:
                    img = node.image
                    fname = img.name
                    # Use original filename if available
                    if img.filepath:
                        fname = bpy.path.basename(img.filepath)
                    outpath = os.path.join(output, fname)
                    # Unpack to temporary then save
                    img.unpack(method='WRITE_LOCAL')
                    # After unpack, image.filepath_raw points to blend file location
                    # Save with proper extension
                    if not outpath.lower().endswith(('.png', '.jpg', '.jpeg', '.exr', '.tga')):
                        outpath += '.png'
                    img.save(filepath=outpath)
                    saved.append(fname)
                    print(f"Saved: {{fname}} -> {{outpath}}")

# Also save 14e048e7b690dd7e412e830e6c5f6f4.png for 材质.009
mat009 = bpy.data.materials.get('材质.009')
if mat009 and mat009.use_nodes:
    for node in mat009.node_tree.nodes:
        if node.type == 'TEX_IMAGE' and node.image and node.image.name == '14e048e7b690dd7e412e830e6c5f6f4.png':
            img = node.image
            outpath = os.path.join(output, node.image.name)
            if img.packed_file:
                img.unpack(method='WRITE_LOCAL')
            img.save(filepath=outpath)
            saved.append(node.image.name)
            print(f"Saved: {{node.image.name}}")

# Also save from mat_28.002 textures if needed
mat28 = bpy.data.materials.get('mat_28.002')
if mat28 and mat28.use_nodes:
    for node in mat28.node_tree.nodes:
        if node.type == 'TEX_IMAGE' and node.image:
            img = node.image
            fname = img.name
            outpath = os.path.join(output, fname)
            if not outpath.lower().endswith(('.png', '.jpg', '.jpeg', '.exr', '.tga')):
                outpath += '.png'
            if img.packed_file:
                img.unpack(method='WRITE_LOCAL')
            img.save(filepath=outpath)
            saved.append(fname)
            print(f"Saved mat28 tex: {{fname}}")

print(f"Total saved: {{len(saved)}} textures")
"""

print("Exporting textures from Blender...")
r = send_cmd({"type": "execute_code", "params": {"code": code}})
print(r.get("result", r).get("result", str(r)))
