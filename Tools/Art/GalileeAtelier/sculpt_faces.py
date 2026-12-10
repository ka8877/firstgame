"""Finish the neutral face planes after baking the fitted character meshes.

Run on clean Unity baked portraits, e.g. sculpt_faces.py /path/to/clean/GalileeAtelier.
All other streams, indices, bones, seam weights and existing expression deltas are preserved.
"""
from pathlib import Path
import argparse
import re
import numpy as np
from scipy.spatial import cKDTree


ART = Path(__file__).resolve().parents[3] / "Games/PathOfDawn/Assets/Art/GalileeAtelier"
# Millimeters: malar projection, mandibular width, chin depth, brow lift, nasal width.
PLANES = {
    "Mary":       (2.9, -2.3, 1.3, 1.25, -.55),
    "JesusAdult": (3.0, -1.9, 2.2, 1.80, -1.05),
    "Joseph":     (1.9,  1.1, 1.3, 1.15,  .55),
    "Teacher":    (1.1,  1.5, 1.0,  .72,  .35),
    "JesusChild": (2.8,  1.0,  .6,  .65, -.25),
}


def open_mesh(path):
    text=path.read_text()
    n=int(re.search(r"m_VertexCount: (\d+)",text)[1])
    match=re.search(r"_typelessdata: (\w+)",text)
    raw=bytearray.fromhex(match[1])
    layout=text.split("m_Channels:",1)[1].split("m_DataSize:",1)[0]
    channels=[tuple(map(int,row)) for row in re.findall(
        r"- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)",layout)]
    assert channels[:3]==[(0,0,0,3),(0,12,0,3),(0,24,0,4)]
    assert channels[4:8]==[(1,0,0,2),(1,8,0,4),(1,24,0,4),(1,40,0,2)]
    geom=np.ndarray((n,10),dtype='<f4',buffer=raw)
    uv=np.ndarray((n,12),dtype='<f4',offset=(n*40+15)//16*16,buffer=raw)[:,:2]
    assert int(re.search(r"m_IndexFormat: (\d+)",text)[1]) == 0
    blocks=[int(v) for v in re.findall(r"indexCount: (\d+)",text.split("m_SubMeshes:",1)[1].split("m_Shapes:",1)[0])]
    indices=np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: (\w+)",text)[1]),dtype='<u2')
    assert sum(blocks)==len(indices)
    sections=np.split(indices,np.cumsum(blocks)[:-1])
    return geom,uv,sections,lambda dest:dest.write_text(text[:match.start(1)]+raw.hex()+text[match.end(1):])


def bell(x, center, width):
    return np.exp(-np.square((x-center)/width))


def planes(points, landmark, mm):
    x,y,z=points.T
    side=np.abs(x)
    eye,nose,mouth,chin=landmark[:,1]
    forehead=landmark[0,2]
    # The fields live under the skin. Do not touch ears, neck below the jaw,
    # back of the head, the corneal pivots or the moving lip and eyelid rims.
    front=np.clip((z-forehead+.030)/.031,0,1)
    front=front*front*(3-2*front)
    cheeks=bell(side,.041,.020)*bell(y,.48*eye+.52*nose,.023)
    jaw=bell(side,.045,.020)*bell(y,.46*mouth+.54*chin,.025)
    chin_tip=bell(side,.003,.019)*bell(y,chin,.014)
    brow=bell(side,.035,.018)*bell(y,eye+.013,.007)
    nose_wing=bell(side,.0125,.006)*bell(y,nose,.008)
    orbit=1-bell(side,.033,.021)*bell(y,eye,.0085)
    lip=1-bell(side,0,.028)*bell(y,mouth,.010)
    lock=front*orbit*lip*.001
    malar, width, point, lift, alar=mm
    result = points + np.column_stack((
        np.sign(x)*(width*jaw+alar*nose_wing + .23*malar*cheeks),
        .26*malar*cheeks + lift*brow,
        malar*cheeks + point*chin_tip - .40*lift*brow,
    ))*lock[:,None]
    # Under the ear the paired neck muscles converge towards the clavicle.
    # Preserve the sewn ring where this moving head meets its costume.
    below = np.clip((chin - y) / .082, 0, 1)
    throat_front = np.clip((z + .105) / .055,0,1)
    tendon = bell(side,.052-.030*below,.009) * np.sin(np.pi*below)**2 * throat_front
    result[:,0] += .0009 * np.sign(x) * tendon
    result[:,2] += .0022 * tendon
    return result


def finish(role, source):
    data,uv,sub,save=open_mesh(source)
    pos=data[:,:3].astype(float)
    ids=np.unique(sub[0])
    chart=cKDTree(uv[ids,::-1]*1024)
    landmarks=pos[ids[chart.query([(466,298),(518,356),(518,400),(518,453)])[1]]]
    # Use the same deformation on cut brow and lash pieces across skin seams.
    # Cornea and inset teeth retain their original axes of rotation.
    visible=np.unique(np.concatenate([sub[0],sub[3],sub[4]]))
    original=pos[visible]
    def moved(p):
        return planes(p,landmarks,PLANES[role])
    change=moved(original)
    eps=.00004
    jacobian=np.stack([(moved(original+e)-moved(original-e))/(2*eps) for e in np.eye(3)*eps],axis=2)
    assert np.min(np.linalg.det(jacobian))>.70
    # The area outside the new rest planes retains its original normals exactly.
    change_mask=np.max(np.abs(change-original),axis=1)>.000001
    idx=visible[change_mask]
    J=jacobian[change_mask]
    normal=np.linalg.solve(J.transpose(0,2,1),data[idx,3:6,None])[:,:,0]
    normal/=np.maximum(np.linalg.norm(normal,axis=1)[:,None],1e-9)
    tangent=np.einsum('ijk,ik->ij',J,data[idx,6:9])
    tangent-=normal*np.sum(normal*tangent,axis=1)[:,None]
    tangent/=np.maximum(np.linalg.norm(tangent,axis=1)[:,None],1e-9)
    data[idx,:3]=change[change_mask]
    data[idx,3:6]=normal
    data[idx,6:9]=tangent
    assert np.isfinite(data).all()
    save(ART/(role+" portrait.asset"))
    print(role,len(idx),"sculpted vertices; maximum millimeters",
          round(1000*np.linalg.norm(change-original,axis=1).max(),2))


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("clean",type=Path)
    args=parser.parse_args()
    for role in PLANES:
        finish(role,args.clean/(role+" portrait.asset"))
