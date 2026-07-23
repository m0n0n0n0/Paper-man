import socket, json

def send_cmd(cmd):
    s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    s.settimeout(30)
    s.connect(('localhost', 9876))
    s.sendall(json.dumps(cmd).encode('utf-8'))
    chunks = []
    while True:
        try:
            data = s.recv(8192)
            if not data: break
            chunks.append(data)
            try:
                json.loads(b''.join(chunks).decode('utf-8'))
                break
            except: continue
        except socket.timeout: break
    s.close()
    return json.loads(b''.join(chunks).decode('utf-8'))

code = """
import bpy

# Check Male Employee mesh
mesh = bpy.data.objects.get('Male Employee')
if mesh:
    print('Male Employee mesh found')
    print('  Location:', mesh.location[:])
    print('  Visible viewport:', not mesh.hide_viewport)
    print('  Visible render:', not mesh.hide_render)
    print('  Parent:', mesh.parent.name if mesh.parent else 'None')
    print('  Modifiers:')
    for mod in mesh.modifiers:
        print(f'    {mod.name} ({mod.type}) - viewport: {mod.show_viewport}, render: {mod.show_render}')
    print('  Vertex groups:', len(mesh.vertex_groups))
    print('  Material slots:')
    for i, slot in enumerate(mesh.material_slots):
        mat = slot.material
        print(f'    [{i}] {mat.name if mat else "None"}')
else:
    print('Male Employee mesh NOT found (searched by exact name)')
    for obj in bpy.data.objects:
        low = obj.name.lower()
        if 'employee' in low or 'male' in low:
            print(f'  Found (case-insensitive): {obj.name} ({obj.type})')
"""

r = send_cmd({"type": "execute_code", "params": {"code": code}})
print(r['result']['result'])
