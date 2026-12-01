"""Bake the adult's existing original portrait into the moving head's UVs.

Usage: adult_portrait.py FITTED_CAST ORIGINAL_ATELIER_TEXTURES OUTPUT
FITTED_CAST is the extracted GalileeAtelier/fitted-cast.zip. Use the original
portrait maps written by the GalileeAtelier pipeline as inputs. The output
contains the actor's updated PNG/JPEG maps under the same Unity asset names.
"""

import argparse
import struct
from pathlib import Path

import cv2
import numpy as np
from PIL import Image
from scipy.interpolate import RBFInterpolator
from scipy.ndimage import distance_transform_edt


def skin_part(head_file):
    def integer(stream):
        return struct.unpack("<i", stream.read(4))[0]

    with head_file.open("rb") as stream:
        if stream.read(4) != b"GH02":
            raise ValueError("Unrecognized head format")
        count, poses = integer(stream), integer(stream)
        for _ in range(poses):
            stream.seek(integer(stream), 1)
        for _ in range(count):
            name = stream.read(integer(stream)).decode()
            vertices, indices = integer(stream), integer(stream)
            surface = np.frombuffer(stream.read(vertices * 32), "<f4").reshape(-1, 8)
            triangles = np.frombuffer(stream.read(indices * 4), "<i4").reshape(-1, 3)
            if name == "skin":
                return surface.astype(float), triangles
            for _ in range(poses):
                stream.seek(integer(stream) * 16, 1)
    raise ValueError("Missing fitted skin")


def skin_atlas(head_file, width, height):
    """Rasterize the unposed mesh's projected position and normal into its UV atlas."""
    vertices, triangles = skin_part(head_file)
    positions, normals, uvs = vertices[:, :3], vertices[:, 3:6], vertices[:, 6:8]
    plane = np.column_stack((255 - positions[:, 0] * 2400, 220 - positions[:, 1] * 2400))
    surface = np.column_stack((plane, normals))
    texels = np.column_stack((uvs[:, 0] * (width - 1), (1 - uvs[:, 1]) * (height - 1)))
    atlas = np.zeros((height, width, surface.shape[1]), np.float32)
    valid = np.zeros((height, width), bool)
    for tri in triangles:
        points = texels[tri]
        lo = np.maximum(np.floor(points.min(0)).astype(int), 0)
        hi = np.minimum(np.ceil(points.max(0)).astype(int) + 1, [width, height])
        if np.any(hi <= lo):
            continue
        basis = (points[1:] - points[0]).T
        if abs(np.linalg.det(basis)) < 1e-6:
            continue
        y, x = np.mgrid[lo[1]:hi[1], lo[0]:hi[0]]
        uv = np.stack((x - points[0, 0], y - points[0, 1]), -1) @ np.linalg.inv(basis).T
        weights = np.dstack((1 - uv.sum(-1), uv))
        region = np.s_[lo[1]:hi[1], lo[0]:hi[0]]
        inside = (weights.min(-1) >= -1e-4) & ~valid[region]
        atlas[region][inside] = weights[inside] @ surface[tri]
        valid[region][inside] = True
    return atlas, valid


def sample(image, pixel):
    return cv2.remap(
        image, np.ascontiguousarray(pixel[:, :, 0], dtype="f4"),
        np.ascontiguousarray(pixel[:, :, 1], dtype="f4"),
        cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE,
    )


def smooth(low, high, value):
    t = np.clip((value - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def face_pigment(raw, master, atlas, valid):
    # Projected brow, lid, nose, lip, cheek and jaw landmarks followed by the
    # corresponding coordinates on the original 591 x 887 portrait painting.
    points = np.array([
        (255,9,312,122),(157,16,247,138),(352,16,372,138),(108,84,210,181),(405,84,419,186),
        (80,163,188,242),(432,163,438,238),(62,256,164,316),(451,256,465,319),
        (80,322,165,372),(435,322,464,374),(93,398,178,446),(418,398,449,450),
        (109,464,196,508),(404,464,432,509),(151,527,233,557),(362,527,390,555),
        (197,562,266,581),(255,580,317,593),(313,562,366,576),
        (255,100,308,206),(254,158,309,244),
        (112,194,196,267),(141,175,218,257),(169,176,244,256),(201,184,268,258),(226,195,287,266),
        (282,195,334,267),(307,185,351,259),(337,176,383,255),(368,175,413,254),(398,193,435,262),
        (122,231,202,295),(143,218,218,285),(167,214,235,282),(192,220,256,285),(211,233,274,297),
        (189,239,255,297),(164,241,234,300),(143,239,217,299),
        (299,233,349,297),(316,220,362,284),(341,214,383,279),(364,218,402,282),(388,231,422,294),
        (367,238,404,296),(341,241,383,298),(316,238,362,298),
        (251,213,308,282),(252,257,308,320),(251,309,310,367),(252,336,310,391),
        (221,328,279,383),(285,328,338,382),(212,342,270,393),(232,346,288,395),
        (252,353,309,402),(275,346,328,397),(296,341,343,392),
        (145,293,225,345),(365,293,390,342),(94,281,180,333),(409,281,447,331),
        (164,399,236,454),(194,392,260,443),(230,383,292,432),(253,388,309,435),
        (274,383,329,432),(306,391,356,443),(343,401,388,453),
        (181,404,248,455),(218,406,283,454),(254,408,307,455),(290,404,342,453),(327,404,376,453),
        (191,425,256,467),(226,434,283,475),(254,436,311,479),(289,432,344,474),(318,424,365,465),
        (191,455,260,490),(253,462,313,498),(319,455,370,488),
        (184,499,257,535),(253,521,315,553),(319,499,367,532)
    ], dtype=float)
    y, x = np.mgrid[0:623:2, 0:513:2]
    grid = np.column_stack((x.ravel(), y.ravel()))
    warp = RBFInterpolator(points[:, :2] / 400, points[:, 2:], smoothing=.00004)
    mapping = np.vstack([warp(section / 400) for section in np.array_split(grid, 24)])
    mapping = mapping.reshape(*x.shape, 2).astype("f4")
    source = sample(mapping, atlas[:, :, :2] / 2)

    gray = master @ np.array([.28, .58, .14], np.float32)
    broad = cv2.GaussianBlur(gray, (0, 0), 24)
    skin = np.clip((master[:, :, 0] - master[:, :, 2] - 15) / 53, 0, 1) * np.clip((gray - 47) / 82, 0, 1)
    lift = np.clip(142 - broad, -24, 33) * (.21 + .08 * skin)
    py, px = np.mgrid[:gray.shape[0], :gray.shape[1]]
    for cx in (238, 388):
        lift += 7.5 * np.exp(-((px - cx) / 53) ** 2 - ((py - 306) / 25) ** 2)
    lit = np.uint8(np.clip(master + lift[:, :, None], 0, 255))

    # Eyeballs are real moving geometry. Fill the exposed paint under the lids
    # with neighbouring pigment so the cornea doesn't appear on a closed eyelid.
    eye_mask = np.zeros(gray.shape, np.uint8)
    eyes = [
        [(203,294),(219,284),(236,281),(254,286),(274,296),(254,297),(233,299),(217,298)],
        [(350,295),(366,283),(383,280),(401,282),(423,293),(408,295),(382,298),(363,297)],
    ]
    cv2.fillPoly(eye_mask, [np.array(eye) for eye in eyes], 255)
    colour = cv2.inpaint(lit, eye_mask, 4, cv2.INPAINT_TELEA).astype("f4")

    outline = np.array([
        (206,150),(245,127),(273,119),(310,112),(358,118),(399,133),(421,163),(425,196),
        (435,246),(445,285),(453,316),(455,354),(447,395),(442,436),(434,475),(424,511),
        (400,541),(367,567),(343,579),(316,587),(290,583),(263,574),(230,553),(203,532),
        (187,503),(176,471),(172,434),(170,400),(169,366),(167,331),(172,298),(180,260),
        (195,225),(206,186),
    ])
    mask = np.zeros(gray.shape, np.uint8)
    cv2.fillPoly(mask, [outline], 255)
    coverage = cv2.GaussianBlur(mask.astype("f4") / 255, (0, 0), 7)
    # The groom supplies the long wisps crossing the forehead.
    coverage *= 1 - np.clip((121 - gray) / 45, 0, 1) * np.clip((247 - py) / 28, 0, 1)
    weight = .94 * sample(coverage, source) * smooth(.08, .64, atlas[:, :, 4]) * valid
    fitted = raw * (1 - weight[:, :, None]) + sample(colour, source) * weight[:, :, None]
    # Continue the same person's bare neck below the measured jaw silhouette.
    # This is the posterior collar tissue of the actual skinned head as well
    # as the visible throat. The donor coordinates remain within the bare
    # strip between the source beard and the tunic, including on a head turn.
    side = atlas[:, :, 0] - 255
    jaw = np.interp(np.abs(side), [0,58,104,146,163,180], [578,562,527,464,413,367])
    below = atlas[:, :, 1] - jaw
    neck_strength = .92 * smooth(-1, 21, below) * (1 - smooth(150,181,np.abs(side))) * valid
    neck_pixel = np.dstack((np.clip(311 + .48 * side, 238, 382),
                            612 + np.clip(.74 * below, 0, 85)))
    neck_colour = sample(colour, neck_pixel)
    fitted = fitted * (1 - neck_strength[:, :, None]) + neck_colour * neck_strength[:, :, None]
    weight = np.maximum(weight, neck_strength.astype("f4"))
    distance, nearest = distance_transform_edt(~valid, return_indices=True)
    pad = (~valid) & (distance < 8)
    fitted[pad] = fitted[tuple(nearest[:, pad])]
    return np.uint8(np.clip(fitted, 0, 255)), weight


def load(folder, suffix, mode):
    return np.asarray(Image.open(folder / ("JesusAdult-" + suffix)).convert(mode), dtype="f4")


def jpeg(pixels, output, quality):
    Image.fromarray(np.uint8(np.clip(pixels, 0, 255))).save(output, quality=quality, subsampling=0, optimize=True)


def bake(cast, base, output):
    output.mkdir(parents=True, exist_ok=True)
    if base.resolve() == output.resolve():
        raise ValueError("Use a distinct output directory so the original maps can be reused")
    skin = load(base, "skin.jpg", "RGB")
    atlas, valid = skin_atlas(cast / "JesusAdult.head", skin.shape[1], skin.shape[0])
    master = np.asarray(Image.open(cast / "plates/JesusAdult.jpg").convert("RGB"), dtype="f4")
    pigment, weight = face_pigment(skin, master, atlas, valid)
    jpeg(pigment, output / "JesusAdult-skin.jpg", 95)

    old_relief = load(base, "relief.jpg", "RGB")
    height, width = old_relief.shape[:2]
    reduced = cv2.resize(pigment, (width, height), interpolation=cv2.INTER_AREA).astype("f4")
    luminance = reduced @ np.array([.27, .59, .14], np.float32)
    gy, gx = np.gradient(luminance - cv2.GaussianBlur(luminance, (0, 0), 2.3))
    normal = np.dstack((-gx * .023, gy * .023, np.ones_like(gx)))
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    weight = cv2.resize(weight, (width, height), interpolation=cv2.INTER_AREA)[:, :, None]
    normal = (old_relief / 127.5 - 1) * (1 - weight) + normal * weight
    normal /= np.maximum(.0001, np.linalg.norm(normal, axis=2, keepdims=True))
    jpeg((normal + .99999) * 127.5, output / "JesusAdult-relief.jpg", 94)

    for name in ("groom-color", "hair", "brows", "wisps"):
        rgba = load(base, name + ".png", "RGBA").copy()
        rgb = rgba[:, :, :3]
        if name == "groom-color":
            # The source was separated from a light studio wall. Antialiased
            # locks retain that wall in RGB even when their alpha is low. Those
            # texels span several millimetres on the turned side of the crown.
            # Extend the nearest well-covered strand colour into the fringe;
            # keep its coverage and the highlights of real opaque fibers.
            alpha = rgba[:, :, 3] / 255
            trusted = alpha > .81
            _, nearest = distance_transform_edt(~trusted, return_indices=True)
            adjacent = rgb[tuple(nearest)]
            recovery = 1 - smooth(.46, .89, alpha)
            rgb[:] = rgb * (1 - recovery[:, :, None]) + adjacent * recovery[:, :, None]
        luminance = (rgb @ np.array([.28, .58, .14], np.float32))[:, :, None] / 255
        rgba[:, :, :3] = np.clip(rgb * [.94, .965, .992] + luminance * [-.4, .35, 1.1], 0, 255)
        if name == "brows":
            rgba[:, :, 3] *= .74
        Image.fromarray(rgba.astype("uint8")).save(output / ("JesusAdult-" + name + ".png"), optimize=True)

    eye = load(base, "iris.jpg", "RGB").copy()
    height, width = eye.shape[:2]
    y, x = np.mgrid[:height, :width]
    # The photographed pupil lies above the open aperture of the fitted MH eyes.
    # Move its pigment within the existing sclera; both eyeballs retain their
    # real geometry and gaze transforms. Positions are in top-down atlas space.
    iris_x, iris_y = .287, .702
    drop = .042
    radius = np.hypot(x / width - iris_x, y / height - iris_y - drop)
    feather = 1 - smooth(.145, .234, radius)
    moved = np.dstack((x, y - height * drop * feather))
    eye = sample(eye, moved)
    ring = smooth(.040, .068, radius) * (1 - smooth(.089, .105, radius))
    rim = smooth(.095, .108, radius) * (1 - smooth(.117, .125, radius))
    eye += ring[:, :, None] * [9, 6.5, 3.5] - rim[:, :, None] * [3.5, 3, 2.5]
    pupil = 1 - smooth(.028, .041, radius)
    eye = eye * (1 - pupil[:, :, None]) + np.array([17, 13, 11]) * pupil[:, :, None]
    exposed_white = smooth(.123, .157, radius) * (1 - smooth(.228, .26, radius))
    eye *= 1 - .055 * exposed_white[:, :, None]
    jpeg(eye, output / "JesusAdult-iris.jpg", 95)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for arg in ("cast", "base", "output"):
        parser.add_argument(arg, type=Path)
    args = parser.parse_args()
    bake(args.cast, args.base, args.output)
