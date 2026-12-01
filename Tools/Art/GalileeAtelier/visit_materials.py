"""Bake the original 512px pigment and tangent-relief atlas for Mary's travel supplies."""

import argparse
from pathlib import Path

import numpy as np
from PIL import Image

from layout import REPOSITORY


def normalize(values):
    return (values - values.mean()) / (np.std(values) + 1e-6)


def smooth(low, high, values):
    step = np.clip((values - low) / (high - low), 0, 1)
    return step * step * (3 - 2 * step)


def color(base, delta, field):
    return np.array(base) + np.array(delta) * field[:, :, None]


def normal_map(height):
    dy, dx = np.gradient(height)
    normals = np.stack((-dx * 2.3, dy * 2.3, np.ones_like(height)), axis=2)
    normals /= np.linalg.norm(normals, axis=2)[:, :, None]
    return 127.5 * (normals + 1)


def bake(output):
    rng = np.random.default_rng(10442)
    size = 256
    yy, xx = np.indices((size, size))
    x, y = (xx + .5) / size, (yy + .5) / size

    def noise(frequency):
        grain = rng.uniform(0, 255, (frequency, frequency)).astype('uint8')
        enlarged = Image.fromarray(grain).resize((size, size), Image.Resampling.BICUBIC)
        return normalize(np.array(enlarged, float))

    micro, fleck, cloud = noise(155), noise(52), noise(13)
    crust = .27 * noise(5) + .33 * cloud + .32 * fleck + .17 * micro
    burn = smooth(.25, 1.8, .55 * cloud + .48 * noise(31) + .45 * noise(63))
    flour = smooth(.42, 1.1, -(.5 * cloud + .37 * fleck + .36 * micro)) * .70
    bread = color((198, 147, 90), (16, 14, 9), crust)
    bread -= color((0, 0, 0), (66, 64, 59), burn)
    bread += color((0, 0, 0), (39, 45, 49), flour)
    crust_height = .50 + .075 * crust + .045 * burn
    for _ in range(380):
        center_x, center_y = rng.uniform(0, 1, 2)
        radius = rng.uniform(.0011, .0064)
        distance = np.sqrt(((x - center_x) / radius) ** 2 + ((y - center_y) / radius) ** 2)
        pit = np.exp(-3 * distance * distance)
        bread -= color((0, 0, 0), (27, 25, 18), pit)
        crust_height -= .14 * pit

    # Creases divide a continuous oiled hide. Pores sit between the creases.
    grain, dye, grit = noise(28), noise(6), noise(190)
    creases = np.exp(-10 * np.abs(grain + .11 * micro))
    pores = smooth(.43, 1.60, grit * .92 + .18 * fleck)
    leather = color((130, 77, 41), (12, 9, 6), dye + .38 * noise(14))
    leather -= color((0, 0, 0), (30, 20, 14), creases)
    leather -= color((0, 0, 0), (18, 15, 12), pores)
    leather += color((0, 0, 0), (10, 10, 7), np.clip(fleck * .42, 0, 2))
    grain_height = .49 + .06 * dye + .020 * micro - .15 * creases - .13 * pores

    warp = np.cos(2 * np.pi * xx / 4 + .17 * noise(9))
    weft = np.cos(2 * np.pi * yy / 3 + .13 * noise(7))
    over = ((xx // 4 + yy // 3) % 2) == 0
    woven = np.where(over, warp * .8 + weft * .19, weft * .78 + warp * .21)
    cloth = color((72, 100, 102), (8, 10, 9), woven + .42 * grit + .2 * dye)
    border = np.minimum(x, 1 - x)
    for low, high, pigment in [
        (.035, .059, (177, 137, 92)),
        (.066, .084, (149, 78, 57)),
        (.092, .102, (194, 165, 111)),
    ]:
        band = (border > low) & (border < high)
        cloth[band] = color(pigment, (9, 8, 5), woven + .36 * grit)[band]
    lozenge = np.abs(np.mod(x * 16, 1) - .5) + np.abs(np.mod(y * 16, 1) - .5)
    twill = (lozenge < .11) & (border > .13)
    cloth[twill] = color((133, 142, 118), (8, 7, 5), woven)[twill]
    yarn_height = .50 + .14 * woven + .043 * micro

    # Long cut cedar fibres and irregular growth rings run along the table.
    # The knots bend the grain locally without turning it into repeated stripes.
    streak = Image.fromarray(rng.uniform(0,255,(size,15)).astype('uint8'))
    fibre = normalize(np.asarray(streak.resize((size,size),Image.Resampling.BICUBIC),float))
    rings = y*7.2 + .18*np.sin(4.6*x+y)*np.cos(7.7*y-1.3*x) + .15*np.sin(3.5*x+2.6*y)
    for cx, cy, amount in [(.31,.27,.56),(.82,.73,.31)]:
        rings += amount*np.exp(-((x-cx)/.15)**2 - ((y-cy)/.12)**2)
    grainline = np.maximum(0,np.cos(2*np.pi*rings))**5
    wood = color((143,107,75),(8.0,6.0,4.5),.55*fibre+.32*noise(5)+.20*micro)
    wood -= color((0,0,0),(20,17,13),grainline)
    wood_height = .5 + .031*fibre - .059*grainline + .014*micro

    def pack(a, b, c, d):
        return np.concatenate([np.concatenate([a, b], axis=1), np.concatenate([c, d], axis=1)], axis=0)

    pigment = pack(bread, leather, cloth, wood)
    relief = pack(*(normal_map(h) for h in [crust_height, grain_height, yarn_height, wood_height]))
    output.mkdir(parents=True, exist_ok=True)
    for name, data, quality in [('HouseholdPigment', pigment, 84), ('HouseholdRelief', relief, 77)]:
        image = Image.fromarray(np.clip(data, 0, 255).astype('uint8'))
        image.save(output / (name + '.jpg'), quality=quality, optimize=True, subsampling=1)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, default=REPOSITORY / 'Games/PathOfDawn/Assets/Resources/Art/GalileeAtelier')
    bake(parser.parse_args().output)
