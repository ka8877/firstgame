"""Register the illustrated cast's local complexion to the articulated face UVs.

Run against the clean fitted skin exports and the 640×800 illustration masters.
Each correspondence is in pixels. Texture space is the 1024 chart rotated
clockwise so both landmark sets can be inspected as upright portraits.
"""
from pathlib import Path
import argparse
import numpy as np
from PIL import Image, ImageDraw
from scipy.interpolate import RBFInterpolator
from scipy.ndimage import gaussian_filter, map_coordinates


ROOT = Path(__file__).resolve().parents[3] / "Games/PathOfDawn/Assets"
# Forehead and temples, brows, each eyelid (outer-to-inner and top/bottom),
# nose bridge/ala/tip, lips, cheek, jaw. The articulated eyes and inner mouth
# stay completely independent of the illustrated face.
UV = [(456,223),(515,208),(584,223),(417,265),(619,265),
      (442,282),(465,275),(489,280),(550,280),(576,275),(599,282),
      (443,299),(467,294),(489,298),(467,303),
      (551,298),(574,293),(598,298),(574,303),
      (518,291),(518,324),(503,357),(519,353),(536,357),
      (482,397),(518,391),(550,397),(518,404),(518,412),
      (432,352),(600,352),(455,408),(582,409),(517,455)]
STUDIES = {
    "JesusChild": [(347,153),(388,132),(433,146),(307,195),(467,191),
        (326,207),(348,198),(375,200),(428,201),(449,191),(472,194),
        (327,234),(350,224),(375,231),(350,239),
        (428,230),(446,219),(470,224),(448,233),
        (404,219),(405,255),(392,284),(411,279),(429,281),
        (375,315),(407,306),(440,311),(406,317),(407,325),
        (309,262),(470,257),(339,333),(448,333),(400,367)],
    "Mary": [(243,155),(333,96),(425,151),(185,228),(476,219),
        (207,226),(255,216),(292,233),(385,230),(430,214),(471,220),
        (208,284),(252,264),(291,286),(253,294),
        (383,285),(427,261),(470,275),(429,288),
        (338,261),(339,323),(305,381),(341,375),(375,380),
        (283,443),(343,427),(408,440),(342,446),(343,461),
        (203,349),(472,346),(228,461),(457,463),(340,534)],
    "Joseph": [(234,171),(329,115),(422,152),(186,226),(474,226),
        (209,247),(254,230),(295,243),(373,244),(414,229),(461,242),
        (224,288),(259,273),(297,286),(257,295),
        (376,284),(414,268),(453,278),(414,291),
        (338,269),(337,331),(313,383),(340,378),(370,385),
        (278,448),(341,432),(400,443),(343,448),(342,460),
        (192,347),(471,342),(224,460),(455,458),(339,529)],
    "JesusAdult": [(346,130),(388,103),(437,134),(286,178),(456,178),
        (309,178),(341,173),(377,184),(412,191),(436,189),(452,201),
        (322,197),(342,193),(367,201),(340,205),
        (410,209),(429,207),(449,216),(429,219),
        (388,196),(394,233),(375,261),(399,260),(410,266),
        (338,292),(380,291),(414,305),(383,301),(383,310),
        (282,244),(444,248),(302,316),(422,310),(373,354)],
    "Elizabeth": [(239,188),(299,166),(361,199),(203,238),(396,239),
        (219,253),(249,244),(274,251),(312,249),(347,236),(378,245),
        (225,278),(248,270),(271,275),(248,283),
        (325,274),(347,265),(375,269),(347,278),
        (296,265),(295,302),(279,333),(303,333),(322,330),
        (264,371),(304,366),(353,368),(305,374),(307,382),
        (221,328),(377,316),(248,382),(362,380),(306,423)],
}
SKIN_BOUNDARY = {
    "JesusChild": [(310,204),(344,175),(377,151),(402,139),(436,151),
                    (458,181),(474,208),(478,243),(460,300),(442,335),
                    (415,358),(394,364),(363,347),(329,322),(304,286)],
    "Mary": [(194,219),(234,157),(329,102),(405,136),(449,174),(473,232),
             (489,315),(476,393),(451,468),(409,508),(344,531),(299,518),
             (246,487),(218,437),(197,367),(181,298)],
    "Joseph": [(198,210),(235,164),(303,126),(363,123),(425,154),(467,222),
               (475,310),(465,387),(448,468),(408,512),(342,535),(287,520),
               (240,483),(211,436),(191,362),(184,283)],
    "JesusAdult": [(325,168),(348,129),(389,116),(429,137),(447,168),(450,220),
                   (431,273),(410,305),(379,338),(349,329),(313,300),(291,264),(286,225)],
    "Elizabeth": [(218,228),(255,190),(299,173),(344,193),(376,217),(395,255),
                  (384,313),(361,369),(345,395),(309,413),(280,403),(254,380),
                  (231,342),(217,301),(208,268)],
}


def register(role, clean, portrait, dest):
    base = np.asarray(Image.open(clean).transpose(Image.Transpose.ROTATE_270).convert("RGB"),float)
    study = np.asarray(Image.open(portrait).convert("RGB"),float)
    assert base.shape[:2] == (1024,1024) and study.shape[:2] == (800,640)
    uv, src = np.asarray(UV,float),np.asarray(STUDIES[role],float)
    # The final adult illustration was re-centered when its red wrap was fitted.
    origin = np.array([8,-4]) if role == "JesusAdult" else np.array([0,0])
    src = src + origin
    y,x = np.mgrid[192:477,392:648]; positions=np.stack((x,y),axis=-1)
    lookup = RBFInterpolator(uv,src,kernel="thin_plate_spline",smoothing=5)(positions.reshape(-1,2))
    coordinates = lookup[:,::-1].T
    sampled = np.stack([map_coordinates(ch,coordinates,order=1,mode="nearest")
                        for ch in study.transpose(2,0,1)],axis=1).reshape(*x.shape,3)
    # Discard portrait lighting direction. Keep only small, bounded variations
    # from pigmentation, lid folds, freckles and lip color. The broad form in
    # game is lit by its skinned mesh and the scene's real light direction.
    lum = sampled @ [.2126,.7152,.0722]
    source_value = np.log(np.maximum(8.,lum))
    detail = np.clip(source_value-gaussian_filter(source_value,7),-.29,.24)
    original = base[y,x]
    original_lum = original @ [.2126,.7152,.0722]
    original_detail = np.log(np.maximum(8.,original_lum))
    original_detail -= gaussian_filter(original_detail,10)
    skin_hue = sampled/(lum[:,:,None]+1)
    skin_hue = np.clip(skin_hue,[.9,.75,.58],[1.46,1.08,1.04])
    # Use clean broad pigment from the original UV, so no directional shadow
    # or bright eye white can bleed over a moving eyelid.
    pigment = skin_hue * (original_lum*np.exp(.70*detail-.42*original_detail))[:,:,None]
    ellipse = ((x-519)/119)**2 + ((y-329)/133)**2
    alpha = np.clip((1.13-ellipse)/.38,0,1)
    source_skin = Image.new("L",(640,800))
    ImageDraw.Draw(source_skin).polygon([tuple(p+origin) for p in SKIN_BOUNDARY[role]],fill=255)
    trusted = gaussian_filter(np.asarray(source_skin,dtype=float)/255,7)
    alpha *= map_coordinates(trusted,coordinates,order=1,mode="nearest").reshape(x.shape)
    for ex in (466,574):
        opening = ((x-ex)/29)**2+((y-298)/9)**2
        alpha *= np.clip(opening-.75,0,1)
    # Feather before reaching the boundary between moving lips.
    alpha *= 1-.60*np.exp(-((x-518)/30)**6-((y-400)/3.2)**2)
    alpha = .54 * alpha[:,:,None]
    base[y,x] = original*(1-alpha) + pigment*alpha
    out=Image.fromarray(np.clip(base,0,255).astype('uint8')).transpose(Image.Transpose.ROTATE_90)
    out.save(dest,quality=95,subsampling=0,optimize=True)


if __name__ == "__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("clean",type=Path)
    p.add_argument("portraits",type=Path)
    p.add_argument("roles",nargs="*",choices=list(STUDIES))
    args=p.parse_args()
    for role in args.roles or STUDIES:
        dst = ROOT / ("Resources/Art/GospelVisitation/Elizabeth" if role=="Elizabeth" else "Art/GalileeAtelier")
        name=role+"-skin.jpg"
        register(role,args.clean/name,args.portraits/(role+".png"),dst/name)
