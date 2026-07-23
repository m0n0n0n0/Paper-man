"""
Blender MCP Bridge Server
Bridges MCP stdio protocol to Blender's TCP MCP server (port 9876).
"""
import json
import socket
import sys
import time

BLENDER_HOST = "localhost"
BLENDER_PORT = 9876
TIMEOUT = 30.0
BUFFER_SIZE = 65536

def send_to_blender(command: dict) -> dict:
    """Send a command to Blender's MCP server and return the response."""
    try:
        sock = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        sock.settimeout(TIMEOUT)
        sock.connect((BLENDER_HOST, BLENDER_PORT))
        sock.sendall(json.dumps(command).encode("utf-8"))
        
        chunks = []
        while True:
            try:
                data = sock.recv(8192)
                if not data:
                    break
                chunks.append(data)
                # Try to parse to check if we have complete JSON
                try:
                    result = json.loads(b"".join(chunks).decode("utf-8"))
                    sock.close()
                    return result
                except json.JSONDecodeError:
                    continue
            except socket.timeout:
                break
        
        sock.close()
        raw = b"".join(chunks).decode("utf-8")
        if raw:
            return json.loads(raw)
        return {"status": "error", "message": "No response from Blender"}
    except Exception as e:
        return {"status": "error", "message": str(e)}


def handle_request(request: dict) -> dict:
    """Process an MCP JSON-RPC request."""
    req_id = request.get("id")
    method = request.get("method")
    params = request.get("params", {})

    if method == "initialize":
        return {
            "jsonrpc": "2.0",
            "id": req_id,
            "result": {
                "protocolVersion": "2024-11-05",
                "capabilities": {"tools": {}},
                "serverInfo": {"name": "blenderMCP", "version": "1.0"},
            },
        }

    if method == "tools/list":
        return {
            "jsonrpc": "2.0",
            "id": req_id,
            "result": {
                "tools": [
                    {
                        "name": "get_scene_info",
                        "description": "Get detailed information about the current Blender scene.",
                        "inputSchema": {"type": "object", "properties": {}, "required": []},
                    },
                    {
                        "name": "get_object_info",
                        "description": "Get detailed information about a specific object in the Blender scene.",
                        "inputSchema": {
                            "type": "object",
                            "properties": {"object_name": {"type": "string"}},
                            "required": ["object_name"],
                        },
                    },
                    {
                        "name": "execute_blender_code",
                        "description": "Execute arbitrary Python code in Blender.",
                        "inputSchema": {
                            "type": "object",
                            "properties": {"code": {"type": "string"}},
                            "required": ["code"],
                        },
                    },
                    {
                        "name": "create_object",
                        "description": "Create a new object in the Blender scene.",
                        "inputSchema": {
                            "type": "object",
                            "properties": {
                                "type": {"type": "string", "default": "CUBE"},
                                "name": {"type": "string", "default": ""},
                                "location": {"type": "array", "items": {"type": "number"}},
                                "rotation": {"type": "array", "items": {"type": "number"}},
                                "scale": {"type": "array", "items": {"type": "number"}},
                            },
                        },
                    },
                    {
                        "name": "set_material",
                        "description": "Set or create a material on an object.",
                        "inputSchema": {
                            "type": "object",
                            "properties": {
                                "object_name": {"type": "string"},
                                "material_name": {"type": "string", "default": ""},
                                "color": {"type": "array", "items": {"type": "number"}},
                                "metallic": {"type": "number"},
                                "roughness": {"type": "number"},
                            },
                            "required": ["object_name"],
                        },
                    },
                ]
            },
        }

    if method == "tools/call":
        tool_name = params.get("name", "")
        tool_args = params.get("arguments", {})

        if tool_name == "get_scene_info":
            cmd = {"type": "get_scene_info", "params": {}}
        elif tool_name == "get_object_info":
            cmd = {"type": "get_object_info", "params": {"object_name": tool_args.get("object_name", "")}}
        elif tool_name == "execute_blender_code":
            cmd = {"type": "execute_code", "params": {"code": tool_args.get("code", "")}}
        elif tool_name == "create_object":
            cmd = {
                "type": "create_object",
                "params": {k: v for k, v in tool_args.items() if v is not None},
            }
        elif tool_name == "set_material":
            cmd = {
                "type": "set_material",
                "params": {k: v for k, v in tool_args.items() if v is not None},
            }
        else:
            return {
                "jsonrpc": "2.0",
                "id": req_id,
                "error": {"code": -32601, "message": f"Unknown tool: {tool_name}"},
            }

        result = send_to_blender(cmd)
        return {
            "jsonrpc": "2.0",
            "id": req_id,
            "result": {"content": [{"type": "text", "text": json.dumps(result, ensure_ascii=False)}]},
        }

    return {
        "jsonrpc": "2.0",
        "id": req_id,
        "error": {"code": -32601, "message": f"Unknown method: {method}"},
    }


def main():
    while True:
        try:
            line = sys.stdin.readline()
            if not line:
                break

            request = json.loads(line.strip())
            response = handle_request(request)
            sys.stdout.write(json.dumps(response, ensure_ascii=False) + "\n")
            sys.stdout.flush()
        except json.JSONDecodeError:
            continue
        except BrokenPipeError:
            break
        except Exception as e:
            err = {
                "jsonrpc": "2.0",
                "id": None,
                "error": {"code": -32603, "message": str(e)},
            }
            sys.stdout.write(json.dumps(err) + "\n")
            sys.stdout.flush()


if __name__ == "__main__":
    main()
