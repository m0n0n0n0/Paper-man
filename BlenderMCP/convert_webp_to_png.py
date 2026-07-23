"""Convert WebP files disguised as .png to actual PNG format."""
import os
import struct

def is_webp(filepath):
    """Check if a file is actually WebP format."""
    try:
        with open(filepath, 'rb') as f:
            header = f.read(12)
            if len(header) >= 12:
                return header[8:12] == b'WEBP'
    except Exception:
        pass
    return False

def convert_webp_to_png(filepath):
    """Convert a WebP file to PNG format in-place."""
    from PIL import Image
    try:
        img = Image.open(filepath)
        # Save as PNG, overwriting the original
        img.save(filepath, 'PNG')
        return True
    except Exception as e:
        print(f"  ERROR converting {filepath}: {e}")
        return False

def main():
    textures_dir = r"g:\Paper-man-main\Assets\PaperScene\Dev\textures"
    
    webp_files = []
    for f in os.listdir(textures_dir):
        if f.lower().endswith('.png'):
            fpath = os.path.join(textures_dir, f)
            if is_webp(fpath):
                webp_files.append(f)
    
    print(f"Found {len(webp_files)} WebP files disguised as PNG")
    
    converted = 0
    failed = 0
    for f in sorted(webp_files):
        fpath = os.path.join(textures_dir, f)
        print(f"  Converting: {f} ... ", end="", flush=True)
        if convert_webp_to_png(fpath):
            print("OK")
            converted += 1
            # Delete .meta file so Unity regenerates it
            meta_path = fpath + ".meta"
            if os.path.exists(meta_path):
                os.remove(meta_path)
                print(f"    Deleted .meta for regeneration")
        else:
            print("FAILED")
            failed += 1
    
    print(f"\nDone: {converted} converted, {failed} failed")

if __name__ == "__main__":
    main()
