"""Bake short-range ambient visibility into B of the existing linear skin relief maps.

Run after fitting the portraits and exporting their relief textures:
    blender -b -t 1 --python Tools/Art/GalileeAtelier/bake_face_cavity.py
The games already sample the two tangent-space slope channels. The third
channel records the hemispherical visibility of the actual neutral sculpt.
"""
from pathlib import Path
import math
import re

import numpy as np
from PIL import Image
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from scipy.ndimage import distance_transform_edt, gaussian_filter


ROOT = Path(__file__).resolve().parents[3] / "Games/PathOfDawn/Assets"
ART = ROOT / "Art/GalileeAtelier"


def geometry(mesh):
    text = mesh.read_text()
    count = int(re.search(r"m_VertexCount: (\d+)", text)[1])
    raw = bytes.fromhex(re.search(r"_typelessdata: (\w+)", text)[1])
    layout = text.split("m_Channels:", 1)[1].split("m_DataSize:", 1)[0]
    channels = [tuple(map(int, row)) for row in re.findall(
        r"- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", layout)]
    assert channels[0] == (0, 0, 0, 3) and channels[1] == (0, 12, 0, 3)
    assert channels[4] == (1, 0, 0, 2)
    strides = [max(offset + dim * 4 for stream, offset, kind, dim in channels
                   if stream == s and dim and kind == 0) for s in (0, 1)]
    position = np.ndarray((count, 3), '<f4', raw, 0, (strides[0], 4))
    normal = np.ndarray((count, 3), '<f4', raw, 12, (strides[0], 4))
    uv = np.ndarray((count, 2), '<f4', raw, (count * strides[0] + 15) // 16 * 16, (strides[1], 4))
    # Submesh zero is the expressive head/neck. Movable hair, lashes and eyes
    # must not leave permanent contact marks on a blinking or turning actor.
    first = text.split("m_SubMeshes:", 1)[1].split("m_Shapes:", 1)[0]
    index_count = int(re.search(r"indexCount: (\d+)", first)[1])
    indices = bytes.fromhex(re.search(r"m_IndexBuffer: (\w+)", text)[1])
    assert int(re.search(r"m_IndexFormat: (\d+)", text)[1]) == 0
    tri = np.frombuffer(indices, '<u2', index_count).reshape(-1, 3)
    return position, normal, uv, tri


def visibility(position, normal, tri):
    tree = BVHTree.FromPolygons(position.tolist(), tri.tolist(), all_triangles=True)
    amount = np.ones(len(position))
    n_rays = 64
    sample = []
    for i in range(n_rays):
        radius = math.sqrt((i + .5) / n_rays)
        phi = i * math.pi * (3 - math.sqrt(5))
        sample.append((radius * math.cos(phi), radius * math.sin(phi), math.sqrt(1 - radius * radius)))
    for index in np.unique(tri):
        n = Vector(normal[index]).normalized()
        origin = Vector(position[index]) + .0003 * n
        tangent = n.cross(Vector((0, 1, 0)) if abs(n.y) < .9 else Vector((1, 0, 0))).normalized()
        bitangent = n.cross(tangent)
        blocked = 0
        for a, b, h in sample:
            _, _, _, distance = tree.ray_cast(origin, tangent * a + bitangent * b + n * h, .036)
            if distance is not None:
                blocked += (1 - distance / .036) ** 1.25
        amount[index] = 1 - blocked / n_rays
    return amount


def raster(uv, tri, values, size):
    w, h = size
    pixels = uv.copy() * (w, -h) + (-.5, h - .5)
    image = np.full((h, w), np.nan)
    for face in tri:
        a, b, c = pixels[face]
        bx, by = b - a
        cx, cy = c - a
        det = bx * cy - by * cx
        if abs(det) < 1.e-8:
            continue
        lo = np.maximum(np.ceil(np.minimum.reduce([a,b,c])), 0).astype(int)
        hi = np.minimum(np.floor(np.maximum.reduce([a,b,c])), [w-1,h-1]).astype(int)
        if (lo > hi).any():
            continue
        y, x = np.mgrid[lo[1]:hi[1]+1, lo[0]:hi[0]+1]
        dx, dy = x - a[0], y - a[1]
        v, z = (dx * cy - dy * cx) / det, (bx * dy - by * dx) / det
        mask = (v >= 0) & (z >= 0) & (v + z <= 1)
        va, vb, vc = values[face]
        image[y[mask], x[mask]] = (va + v * (vb - va) + z * (vc - va))[mask]
    mask = ~np.isfinite(image)
    distance, near = distance_transform_edt(mask, return_indices=True)
    image = image[tuple(near)]
    image[distance > 5] = 1
    return gaussian_filter(image, .6)


def store(image, file):
    old = np.array(Image.open(file).convert('RGB'))
    old[:,:,2] = np.clip(image * 255 + .5, 0, 255).astype(np.uint8)
    Image.fromarray(old).save(file, quality=94, subsampling=0, optimize=True)


for role in ("Mary", "Joseph", "JesusAdult", "JesusChild", "Teacher"):
    positions, normals, uvs, faces = geometry(ART / (role + " portrait.asset"))
    value = visibility(positions, normals, faces)
    dest = ART / (role + "-relief.jpg")
    ao = raster(uvs, faces, value, Image.open(dest).size)
    store(ao, dest)
    if role == "Mary":
        elder = ROOT / "Resources/Art/GospelVisitation/Elizabeth/Elizabeth-relief.jpg"
        store(raster(uvs, faces, value, Image.open(elder).size), elder)
    print(role, "facial visibility range", value.min(), value.max(), flush=True)
