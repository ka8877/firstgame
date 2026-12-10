"""Paint an illustrated UI role using a materialized guide checkout and free offline tools.

Example (one role, writes only to OUTPUT):
    python paint_portraits.py --source BASE --output OUTPUT --sd-cli SD_CLI \
        --model DREAMSHAPER_GGUF --matte U2NETP_ONNX Mary
Use the commit, CPU tool and model checksums in portrait-painting.json.
Requires Pillow, NumPy, scipy, ONNX Runtime and ImageMagick (Elizabeth's guide).
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import tempfile

import numpy as np
import onnxruntime as ort
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter, label, maximum_filter, map_coordinates
from scipy.spatial import Delaunay

SPEC = json.loads(Path(__file__).with_name("portrait-painting.json").read_text())
def digest(path):
    with path.open("rb") as fp:
        return hashlib.file_digest(fp, "sha256").hexdigest()


def source_guide(role, source, destination):
    spec = SPEC["roles"][role]
    source_file = source / SPEC["artRoot"] / spec["guide"]
    if digest(source_file) != spec["guideSHA256"]:
        raise ValueError(f"Unexpected source painting for {role}: {source_file}")
    if role == "Elizabeth":
        subprocess.run(["magick", str(source_file), "-background", "#354345", "-alpha", "remove",
                        "-alpha", "off", "-resize", "448x576!", str(destination)], check=True)
        return
    image = Image.open(source_file).convert("RGBA")
    if role in ("JesusChild", "JesusAdult"):
        adult = role == "JesusAdult"
        image = image.crop((753,37,1525,1020) if adult else (0,55,741,998))
        # Lay in the two performers' mantle colors below the neck; the linen is visible at the collar.
        rgba = np.asarray(image, dtype=np.float32) / 255
        y, x = np.mgrid[:image.height,:image.width]
        x, y = x / image.width, y / image.height
        if adult:
            weight = np.clip((y - (.42 + .73 * (x - .36))) / .033, 0, 1) * np.clip((.98-y)/.02,0,1)
            pigment = np.array([.63,.22,.19])
        else:
            weight = np.clip((y - (.53 + .50 * (.50-x))) / .035,0,1) * np.clip((x-.46-(y-.66)*.19)/.07,0,1)
            pigment = np.array([.36,.47,.60])
        rgba[:,:,:3] *= 1 - weight[:,:,None] * (1 - pigment)
        image = Image.fromarray(np.uint8(rgba * 255))
    image = image.resize(tuple(SPEC["workSize"]), Image.Resampling.LANCZOS)
    studio = Image.new("RGB",image.size,(53,66,67))
    studio.paste(image, (0,0),image)
    studio.save(destination)


def register(image, correspondences):
    target=np.array([n[:2] for n in correspondences],float);source=np.array([n[2:] for n in correspondences],float)
    y,x=np.mgrid[0:576,0:448];points=np.stack((x,y),axis=-1).reshape(-1,2)
    tr=Delaunay(target);part=tr.find_simplex(points);transform=tr.transform[part]
    local=np.einsum('nij,nj->ni',transform[:,:2,:],points-transform[:,2,:])
    weight=np.column_stack((local,1-local.sum(axis=1)))
    sample=np.einsum('ni,nij->nj',weight,source[tr.simplices[part]])
    xy=sample.T[[1,0]]
    values=np.asarray(image.convert('RGB'))
    out=np.stack([map_coordinates(values[:,:,c],xy,order=1,mode='nearest').reshape(576,448) for c in range(3)],axis=2)
    return Image.fromarray(out)
def dress_adult(painted, guide, destination):
    raw=Image.open(painted).convert('RGB')
    source=Image.open(guide).convert('RGB')
    pairs=[(0,0,0,0),(447,0,447,0),(0,575,0,575),(447,575,447,575),
        (126,110,120,112),(205,82,199,84),(305,76,299,78),(355,173,349,175),
        (205,224,199,226),(302,215,296,217),(257,254,251,256),
        (144,272,135,289),(169,267,148,285),(195,292,176,307),(291,367,292,390),
        (300,367,302,392),(287,289,277,299),(309,304,309,313),
        (64,322,54,330),(347,327,361,335),(414,434,420,436),(448,575,448,575)]
    head=register(raw,pairs)
    mask=Image.new('L',raw.size)
    # The hair and neck are painted together. The cloth itself stays in the same lower body plane as the neckline.
    line=[(0,0),(448,0),(448,351),(349,321),(308,299),(286,285),
          (297,319),(302,348),(299,369),(294,377),(279,360),
          (233,315),(194,286),(168,267),(145,269),(127,284),(66,315),(0,348)]
    ImageDraw.Draw(mask).polygon(line,fill=255)
    result=Image.composite(head,source,mask.filter(ImageFilter.GaussianBlur(2.3)))
    result.save(destination)


def tint_joseph(source,destination):
    image=Image.open(source).convert('RGB')
    rgb=np.asarray(image,dtype='float32')
    def region(edge):
        m=Image.new('L',image.size)
        ImageDraw.Draw(m).polygon(edge+[(448,576),(0,576)],fill=255)
        return np.asarray(m.filter(ImageFilter.GaussianBlur(1.8)),np.float32)/255
    cloth=region([(0,453),(42,433),(77,415),(91,414),(89,442),(94,480),(109,497),(143,510),(188,523),(224,532),(253,535),(291,530),(335,517),(372,503),(389,489),(399,465),(401,436),(392,422),(408,425),(448,441)])
    outer=region([(0,452),(86,415),(104,576),(365,576),(385,487),(405,419),(448,444)])
    # Retain the stitched light relief. The carpenter has a muted blue tunic underneath russet leather shoulder bands.
    luminance=rgb.dot([.299,.587,.114]).astype('float32')
    light=np.clip((luminance-47)/169,0,1)[:,:,None]
    wool=np.array([37,52,63])+light*np.array([91,92,88])
    leather=np.array([58,30,20])+light*np.array([119,74,43])
    pigment=wool*(1-outer[:,:,None])+leather*outer[:,:,None]
    amount=(cloth*.86)[:,:,None]
    result=np.uint8(np.clip(rgb*(1-amount)+pigment*amount,0,255))
    Image.fromarray(result).save(destination)


def cutout(painted, matte_model):
    image = Image.open(painted).convert("RGB")
    options = ort.SessionOptions()
    options.intra_op_num_threads = options.inter_op_num_threads = 1
    net = ort.InferenceSession(str(matte_model),options,providers=["CPUExecutionProvider"])
    data = np.asarray(image.resize((320,320),Image.Resampling.BILINEAR), dtype=np.float32) / 255
    data = (data - np.array([.485,.456,.406],np.float32)) / np.array([.229,.224,.225],np.float32)
    silhouette = net.run(None,{net.get_inputs()[0].name:data.transpose(2,0,1)[None]})[0][0,0]
    silhouette = np.clip((silhouette-silhouette.min()) / max(1e-6,silhouette.max()-silhouette.min()),0,1)
    matte = np.asarray(Image.fromarray(silhouette).resize(image.size,Image.Resampling.BICUBIC))
    components,_ = label(matte > .5)
    lengths = np.bincount(components.flat)
    lengths[0] = 0
    if not lengths.any():
        raise ValueError("Foreground matte is empty")
    region = maximum_filter(components == lengths.argmax(), size=11)
    feather = gaussian_filter((np.clip((matte-.08)/.84,0,1)*region).astype(np.float32),.45)
    rgba = image.convert("RGBA")
    rgba.putalpha(Image.fromarray(np.uint8(feather*255)))
    rgba = rgba.resize(tuple(SPEC["outputSize"]),Image.Resampling.LANCZOS)
    color = rgba.convert("RGB").filter(ImageFilter.UnsharpMask(radius=1.5,percent=55,threshold=4))
    color.putalpha(rgba.getchannel("A"))
    return color


def render(args, role, work):
    data = SPEC["roles"][role]
    guide = work / "guide.png"
    painted = work / "painted.png"
    source_guide(role,args.source,guide)
    prompt = data["prompt"]
    command = [str(args.sd_cli), "-m", str(args.model), "-i", str(guide), "-o", str(painted),
               "-p", prompt, "-n", data["negative"],
               "--steps", str(data["steps"]), "--sampling-method", SPEC["sampler"], "--scheduler", SPEC["scheduler"],
               "--strength", str(data["strength"]), "--cfg-scale", str(data["cfg"]), "-s", str(data["seed"]),
               "-W", str(SPEC["workSize"][0]), "-H",str(SPEC["workSize"][1]), "-t","2"]
    subprocess.run(command,env={**os.environ,"OMP_NUM_THREADS":"2"},check=True)
    if role == 'JesusAdult':
        dressed = work / 'draped-adult.png'
        dress_adult(painted, guide, dressed)
        painted = dressed
    elif role == 'Joseph':
        dressed = work / 'dyed-apron.png'
        tint_joseph(painted,dressed)
        painted = dressed
    if role in ('Mary', 'Teacher'):
        # The headcovering touches the frame and its outer folds blend into the backdrop.
        # A generic subject model segments only the face; preserve the project guide's precisely trimmed veil.
        original = Image.open(args.source / SPEC['artRoot'] / data['guide'])
        result = Image.open(painted).convert('RGB').resize(tuple(SPEC['outputSize']),Image.Resampling.LANCZOS)
        result = result.filter(ImageFilter.UnsharpMask(1.5,55,4))
        result.putalpha(original.getchannel('A'))
    else:
        result = cutout(painted,args.matte)
    # Both bust studies start at the waist. In the HUD, align the eye line with
    # the other speakers so that brows and eyes remain readable at 80 px wide.
    ui_crop = data.get('uiCrop')
    if ui_crop:
        result = result.crop(tuple(ui_crop)).resize(tuple(SPEC['outputSize']),Image.Resampling.LANCZOS)
    result.save(args.output / (role + '.png'),optimize=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for arg in ("source", "output", "sd-cli", "model", "matte"):
        parser.add_argument("--"+arg, type=Path, required=True)
    parser.add_argument("roles", choices=SPEC["roles"], nargs="+")
    args = parser.parse_args()
    if digest(args.model) != SPEC["tools"][1]["sha256"] or digest(args.matte) != SPEC["tools"][2]["sha256"]:
        parser.error("Unexpected inference weights; check the model hashes in portrait-painting.json")
    args.output.mkdir(parents=True,exist_ok=True)
    with tempfile.TemporaryDirectory() as temp:
        for role in args.roles:
            render(args,role,Path(temp))
