"""Prepare Elizabeth's registered mature face, silvered groom and household dyes."""

import argparse
import hashlib
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter


def smooth(low, high, value):
    fraction = np.clip((value - low) / (high - low), 0, 1)
    return fraction * fraction * (3 - 2 * fraction)


def mix(base, pigment, amount):
    return base + (pigment - base) * amount[:, :, None]


def bitmap(values):
    return Image.fromarray(np.uint8(np.clip(values, 0, 255)))


def luminance(rgb):
    return rgb[:, :, :3] @ np.array([.279, .575, .146], dtype=np.float32)


def prepare_skin(assets, source, dest):
    import cv2
    if hashlib.sha256(source.read_bytes()).hexdigest() != "ff3e6ceba012b6be73f168b01145aeb4925f7db45b4790ab71b33a28e7ce644b":
        raise ValueError("Unexpected Old Eurasian Female skin")

    # The existing face and the licensed mature skin share MakeHuman's HM08
    # charts. This affine fit agreed on 624 points in the facial sheet.
    registration = np.array([[.721045204, -.000003955, -937.964281],
                             [.000003955, .721045204, -260.166057]])
    raw = np.asarray(Image.open(source).convert("RGB"))
    mature = cv2.warpAffine(raw, registration, (1024, 1024), flags=cv2.INTER_CUBIC,
                            borderMode=cv2.BORDER_REPLICATE).astype(np.float32)
    base = np.asarray(Image.open(assets / "Mary-skin.jpg")).astype(np.float32)
    x, y = np.meshgrid(np.arange(1024) / 1024, np.arange(1024) / 1024)

    def oval(cx, cy, rx, ry):
        return np.exp(-((x - cx) / rx) ** 2 - ((y - cy) / ry) ** 2)

    face = oval(.305, .50, .182, .344)
    area = np.clip(1 - (x - .478) / .041, 0, 1) * np.clip(.58 + face * .43, 0, .96)
    warm = base * [.96, .93, .93] + [2, 2.1, 1.5]
    elder = mature * [.96, .85, .78] + [5, 4, 7]
    light = elder @ np.array([.299, .587, .114])
    elder += np.clip(light - gaussian_filter(light, 3.7), -14, 14)[:, :, None] * .62
    skin = mix(warm, elder, area)
    brows = oval(.289, .431, .009, .034) + oval(.289, .568, .009, .034)
    mouth = oval(.393, .495, .016, .043)
    skin = mix(skin, base, np.clip(.32 * brows + .12 * mouth, 0, .5))
    bitmap(skin).save(dest / "Elizabeth-skin.jpg", quality=94)

    tone = skin @ np.array([.30, .58, .12])
    dy, dx = np.gradient(tone - gaussian_filter(tone, 3.8))
    normal = np.stack((-.048 * dx, .048 * dy, np.ones_like(dx)), -1)
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    relief = bitmap((normal * .5 + .5) * 255).resize((640, 640), Image.Resampling.LANCZOS)
    relief.save(dest / "Elizabeth-relief.jpg", quality=94)


def silver_hair(assets, dest):
    for name, source in [("hair", "hair"), ("groom", "groom-color"), ("wisps", "wisps")]:
        atlas = np.asarray(Image.open(assets / ("Mary-" + source + ".png")).convert("RGBA")).astype(np.float32)
        light = luminance(atlas)
        y, x = np.mgrid[:atlas.shape[0], :atlas.shape[1]]
        locks = .5 + .5 * np.sin(x * .089 + 1.2 * np.sin(y * .009 + x * .012))
        # Several locks retain walnut under the translucent grey fibers. The
        # strongest light comes off individual combed strands at the temples.
        ribbon = smooth(.32, .87, locks)
        silver = np.stack((light * 1.06 + 48 + 37 * ribbon,
                           light * 1.07 + 45 + 37 * ribbon,
                           light * 1.08 + 41 + 36 * ribbon), -1)
        if name == "groom":
            silver = mix(atlas[:, :, :3], silver, smooth(12, 120, atlas[:, :, 3]))
        atlas[:, :, :3] = silver
        bitmap(atlas).save(dest / ("Elizabeth-" + name + ".png"), optimize=True)


def dye_cloth(assets, dest):
    sheet = Image.open(assets / "Mary-figure.jpg").convert("RGB")
    rgb = np.asarray(sheet).astype(np.float32)
    hue = np.asarray(sheet.convert("HSV")).astype(np.float32)[:, :, 0] / 255
    light = luminance(rgb)
    red = np.maximum(smooth(.91, .965, hue), 1 - smooth(.014, .043, hue))
    red *= smooth(2, 16, rgb[:, :, 0] - rgb[:, :, 1])
    green = smooth(.37, .46, hue) * (1 - smooth(.59, .67, hue))
    green *= smooth(1, 8, rgb[:, :, 1] - rgb[:, :, 0])
    indigo = np.stack((light * .70 + 7, light * .89 + 10, light * 1.29 + 15), -1)
    flax = np.stack((light * 1.20 + 78, light * 1.08 + 61, light * .84 + 44), -1)
    bitmap(mix(mix(rgb, indigo, red), flax, green)).save(dest / "Elizabeth-figure.jpg", quality=93, optimize=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("assets", type=Path, help="PathOfDawn Unity Assets directory")
    parser.add_argument("inputs", type=Path, help="External directory prepared by fetch_sources.py")
    args = parser.parse_args()
    source = args.inputs / "packs/skins01/skins/onlytheghosts_old_eurasian_female/old_eurasian_female_diffuse.png"
    dest = args.assets / "Resources/Art/GospelVisitation/Elizabeth"
    dest.mkdir(parents=True, exist_ok=True)
    atelier = args.assets / "Art/GalileeAtelier"
    prepare_skin(atelier, source, dest)
    silver_hair(atelier, dest)
    dye_cloth(args.assets / "Art/GalileeFigure", dest)
