"""hrot_scatter.py - the two instance scatters every look script shares (HrotTerrain.ScatterInstances over 24-byte records x, y, z cm, yaw,
width scale, field 5): hrot_look.py (grass, trees, lone trees, burnt woods) and hrot_add_burnt.py (a burnt wood re-laid in an existing level)."""
import struct
import unreal


def scatter_split(bin_path, meshes, label, cull_cm, scale):
    """Records split round-robin over the meshes (<label>_<i> actors); scale = {name fragment: uniform scale} for a mesh whose path holds it."""
    data = open(bin_path, "rb").read(); rec = 24; n = len(data) // rec; k = len(meshes)
    total = 0
    for i, path in enumerate(meshes):
        part = b"".join(data[j * rec:(j + 1) * rec] for j in range(i, n, k))
        if not part: continue
        fn = bin_path[:-4] + f".v{i}.bin"; open(fn, "wb").write(part)
        k_ = next((v for key, v in scale.items() if key in path), 1.0)
        a = unreal.HrotTerrainLibrary.scatter_instances(fn, unreal.load_asset(path), None, f"{label}_{i}", cull_cm, unreal.Vector(k_, k_, k_), 0.0)
        if not a: raise RuntimeError("ScatterInstances failed: " + path)
        total += len(part) // rec
    return total


def scatter_to_height(bin_path, meshes, label, cull_cm):
    """Records whose field 5 is a target HEIGHT in metres (lone trees, shrubs, burnt trees): split round-robin over the meshes, each record's
    scale = its height over the mesh's own height (its bounds), the width scale kept as a ratio of that."""
    data = open(bin_path, "rb").read(); rec = 24; n = len(data) // rec; k = len(meshes); total = 0
    for i, path in enumerate(meshes):
        mesh = unreal.load_asset(path)
        native = max(1.0, mesh.get_bounds().box_extent.z * 2.0 / 100.0)
        out = bytearray()
        for j in range(i, n, k):
            x, y, z, yaw, w, h = struct.unpack_from("<6f", data, j * rec)
            sc = h / native
            out += struct.pack("<6f", x, y, z, yaw, w * sc, sc)
        if not out: continue
        fn = bin_path[:-4] + f".v{i}.bin"; open(fn, "wb").write(bytes(out))
        if not unreal.HrotTerrainLibrary.scatter_instances(fn, mesh, None, f"{label}_{i}", cull_cm, unreal.Vector(1, 1, 1), 0.0):
            raise RuntimeError("ScatterInstances failed: " + path)
        total += len(out) // rec
    return total
