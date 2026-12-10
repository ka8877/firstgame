"""Stitch the cast's work-apron, linen cuffs and mantle borders on the fitted view charts.

Run on the clean GalileeFigure/visitation costume plates after export_figure.py
and visitation.py. Path units are texels in the authored 2048×1024 chart.
"""
from pathlib import Path
import argparse
import numpy as np
from PIL import Image, ImageDraw
from scipy.interpolate import PchipInterpolator


ART = Path(__file__).resolve().parents[3] / "Games/PathOfDawn/Assets"
# Each border follows its garment even where the cloth crosses another layer.
# Alternating paired stitches depict olive leaves on a couching thread.
BORDERS = {
    "JesusAdult": [
        ("madder", 10, [(324,221),(341,246),(369,279),(400,317),(428,354),(455,386),(479,408)]),
        ("madder", 8, [(1045,608),(1073,647),(1107,682),(1159,723),(1182,689),(1225,635),(1252,590)]),
        ("ivory", 8, [(110,428),(135,439),(157,456),(173,469)]),
        ("ivory", 8, [(601,467),(619,453),(645,435),(658,431)]),
        ("ivory", 6, [(295,572),(291,664),(288,772),(283,884),(303,916)]),
    ],
    "Mary": [
        ("indigo", 7, [(435,265),(415,289),(383,323),(350,353),(323,382),(285,427),(265,459)]),
        ("madder", 6, [(301,213),(316,222),(343,230),(365,233),(391,233),(416,226)]),
        ("madder", 6, [(676,428),(656,421),(637,405),(625,395)]),
        ("madder", 6, [(104,418),(118,400),(132,389),(145,382)]),
        ("indigo", 8, [(1072,498),(1080,562),(1097,611),(1122,656),(1156,676),(1191,653),(1234,600)]),
    ],
    "Elizabeth": [
        ("flax", 8, [(436,261),(412,294),(377,327),(345,362),(302,401),(266,451)]),
        ("navy", 7, [(301,213),(319,222),(349,232),(383,234),(412,227)]),
        ("navy", 7, [(676,428),(656,421),(637,405),(625,395)]),
        ("navy", 7, [(104,418),(118,400),(132,389),(145,382)]),
    ],
    "Joseph": [
        ("hide", 6, [(324,250),(321,282),(317,325),(310,367)]),
        ("hide", 6, [(455,251),(457,284),(459,328),(463,367)]),
        ("hide", 8, [(288,581),(286,625),(287,657),(303,667),(370,670),(443,668),(482,664)]),
        ("navy", 7, [(153,398),(172,412),(190,424),(204,430)]),
        ("navy", 7, [(575,431),(592,421),(608,409),(625,399)]),
    ],
    "JesusChild": [
        ("indigo", 7, [(345,244),(362,268),(387,304),(419,343),(446,375),(472,396)]),
        ("ivory", 7, [(311,771),(345,780),(383,780),(430,784),(466,774)]),
    ],
    "Teacher": [
        ("plum", 8, [(293,290),(316,285),(350,280),(386,267),(427,249),(457,222)]),
        ("sage", 7, [(107,433),(129,442),(151,456),(171,469)]),
        ("sage", 7, [(592,472),(611,457),(632,443),(651,433)]),
    ],
}
# Dyes are linen, walnut, madder, weld and indigo. Reuse the photographic fold
# illumination below rather than painting a luminous flat line across a crease.
DYES = {
    "madder": ((66,33,34),(175,117,67),(227,181,119)),
    "navy": ((40,49,68),(135,112,80),(209,174,119)),
    "indigo": ((37,53,57),(154,124,80),(219,181,121)),
    "ivory": ((89,67,53),(147,96,72),(202,151,96)),
    "flax": ((92,73,57),(133,112,73),(199,167,107)),
    "hide": ((64,41,30),(115,75,41),(175,127,78)),
    "plum": ((67,44,48),(155,113,78),(204,165,107)),
    "sage": ((64,65,48),(145,127,89),(191,169,111)),
}


def ribbon(draw, family, width, knots):
    p = np.asarray(knots, float)
    dist = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]
    line = PchipInterpolator(dist, p)
    def at(t, offset=0):
        d = line.derivative()(t)
        n = np.stack((-d[...,1], d[...,0]), axis=-1)
        n /= np.maximum(1e-5, np.linalg.norm(n,axis=-1,keepdims=True))
        return line(t) + offset*n
    def stroke(points, color, size):
        draw.line([tuple(np.round(x*3).astype(int)) for x in points], fill=(*color,255),
                  width=max(1, round(3*size)), joint="curve")
    base, dyed, flax = DYES[family]
    t = np.linspace(0, dist[-1], int(dist[-1])+1)
    stroke(at(t), base, width + 1.6)
    for side in (-1,1):
        stroke(at(t,side*(width*.46)), dyed, 1.2)
    stroke(at(t), dyed, max(.94, width*.16))
    step = width*1.07
    for center in np.arange(step*.6, dist[-1]-step*.75, step):
        for side in (-1,1):
            d = center + step * (.22 if side > 0 else 0)
            stroke([at(d), at(d+step*.25,side*width*.25), at(d+step*.47,side*width*.24)], flax, width*.13)


def stitch(role, src, dest):
    src = Image.open(src).convert("RGB")
    assert src.size == (2048,1024)
    layer = Image.new("RGBA", (6144,3072))
    draw = ImageDraw.Draw(layer)
    for args in BORDERS[role]:
        ribbon(draw,*args)
    stitch = np.asarray(layer.resize(src.size, Image.Resampling.LANCZOS),dtype=float)
    cloth = np.asarray(src,dtype=float)
    alpha = .83 * stitch[:,:,3:4]/255
    lum = cloth @ [.2126,.7152,.0722]
    modulation = np.clip(.57 + lum/205, .64, 1.18)
    result = cloth*(1-alpha) + stitch[:,:,:3]*modulation[:,:,None]*alpha
    Image.fromarray(np.clip(result,0,255).astype('uint8')).save(dest,quality=94,subsampling=0,optimize=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("clean",type=Path,help="Directory with original *-figure.jpg plates, including Elizabeth")
    args = parser.parse_args()
    for role in BORDERS:
        folder = ART / ("Resources/Art/GospelVisitation/Elizabeth" if role == "Elizabeth" else "Art/GalileeFigure")
        name = role + "-figure.jpg"
        stitch(role, args.clean / name, folder / name)
