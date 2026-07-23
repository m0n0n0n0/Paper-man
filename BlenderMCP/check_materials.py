import socket, json

HOST = "localhost"
PORT = 9876

def send_cmd(cmd):
    s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    s.settimeout(30)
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

code = """
import bpy

def safe_val(v):
    try:
        if hasattr(v, '__len__') and not isinstance(v, str):
            return str(list(v)[:4])
        return str(v)
    except:
        return str(v)

print("=== 材质.009 ===")
mat = bpy.data.materials.get('材质.009')
if mat:
    print(f"Users: {mat.users}")
    if mat.use_nodes:
        for node in mat.node_tree.nodes:
            print(f"  {node.name} ({node.type})")
            if node.type == 'BSDF_PRINCIPLED':
                for inp_name in ['Base Color', 'Metallic', 'Roughness']:
                    inp = node.inputs.get(inp_name)
                    if inp:
                        if inp.is_linked:
                            print(f"    {inp_name}: linked -> {inp.links[0].from_node.name}")
                        else:
                            print(f"    {inp_name}: {safe_val(inp.default_value)}")
            elif node.type == 'TEX_IMAGE' and node.image:
                print(f"    image: {node.image.name}, packed={node.image.packed_file is not None}, colorspace={node.image.colorspace_settings.name}")
"""

r = send_cmd({"type": "execute_code", "params": {"code": code}})
print(r.get("result", r).get("result", str(r)))
