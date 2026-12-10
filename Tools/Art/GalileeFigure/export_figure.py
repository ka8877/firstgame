"""Bind the fitted three-dimensional figure and its registered colour maps to the game skeleton."""

import argparse, json, struct
from pathlib import Path
import numpy as np
from mesh_io import ROLES, label
from register_views import Fitting, sm
from tailor import Tailor


def neck_distances(fit):
    """Measure the surface distance from the original portrait's open lower edge."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import dijkstra

    with (fit.root / (fit.role + ".head")).open("rb") as face:
        if face.read(4) != b"GH02":
            raise ValueError("Unsupported portrait")
        parts, poses = struct.unpack("<ii", face.read(8))
        for _ in range(poses):
            label(face)
        if not parts or label(face) != "skin":
            raise ValueError("Missing portrait skin")
        count, indices = struct.unpack("<ii", face.read(8))
        p = np.frombuffer(face.read(32 * count), "<f4").reshape(-1, 8)[:, :3]
        t = np.frombuffer(face.read(4 * indices), "<i4").reshape(-1, 3)
    # Rejoin UV duplicates for adjacency only. Keep the actor's original UVs,
    # vertex order, authored expressions and skin triangles in the actual mesh.
    points, unique = np.unique(p.round(5), axis=0, return_inverse=True)
    tris = unique[t]
    edges = np.vstack((tris[:, [0, 1]], tris[:, [1, 2]], tris[:, [2, 0]]))
    edges, uses = np.unique(np.sort(edges, axis=1), axis=0, return_counts=True)
    rim = np.unique(edges[uses == 1])
    rim = rim[points[rim, 1] < -.12]
    if len(rim) < 20:
        raise ValueError(f"Could not find the lower neck opening for {fit.role}")
    a, b = edges.T
    graph = coo_matrix((np.linalg.norm(points[a] - points[b], axis=1), (a,b)),
                       shape=(len(points), len(points))).tocsr()
    return dijkstra(graph, directed=False, indices=rim, min_only=True)[unique]


def fit_adult_mantle(fit, bones, p, ids, weight, brooch):
    """Sew the adult upper chest with a more level shoulder and room over the deltoids.

    Use the fitted garment's neutral hanging pose. Simply stretching its T-pose
    horizontally would lengthen fingers and sleeves instead of broadening the chest.
    Invert each vertex's existing four-bone skin transform to return it to bind space.
    """
    neutral = json.loads((fit.root / "patterns" / "JesusAdult-idle.json").read_text())
    frames = {f["name"]: np.array(f["matrix"]).reshape(4, 4) for f in neutral["frames"]}
    chest = np.linalg.inv(frames["J_Bip_C_UpperChest"])
    matrices = np.array([chest @ frames[n] for n in bones])
    skin = np.einsum("nk,nkij->nij", weight, matrices[ids])
    linear = skin[:, :3, :3]
    x, y, z = (np.einsum("nij,nj->ni", linear, p) + skin[:, :3, 3]).T
    upper = sm(1.00, 1.30, y) * (1 - sm(1.43, 1.52, y))
    lateral = sm(.063, .194, abs(x))
    girth = np.exp(-((y - 1.28) / .15) ** 2) * sm(.045, .15, abs(x))
    delta = np.zeros_like(p)
    delta[:, 0] = np.sign(x) * (upper * lateral * .034 + girth * .008)
    # A trapezius descends into a round deltoid. Raise the middle of
    # the shoulder slightly, then let the outer edge fall toward the upper arm.
    delta[:, 1] = upper * (.011 * np.exp(-((abs(x) - .118) / .050) ** 2)
                           - .007 * sm(.141, .213, abs(x)))
    delta[:, 2] = (z + .018) * np.exp(-((y - 1.27) / .15) ** 2) * .113
    # A cast bronze disk remains circular when the cloth underneath it opens
    # across the broader shoulder. Form its face in a single tangent plane
    # and relax the cloth immediately underneath to its new mounting.
    original = np.column_stack((x, y, z))
    fitted = original + delta
    ring = fitted[brooch][-56:]
    theta = np.linspace(0, 2 * np.pi, len(ring), endpoint=False)
    polar = np.stack((np.cos(theta), np.sin(theta)), 1)
    center = ring.mean(0)
    axes = np.linalg.lstsq(polar, ring - center, rcond=None)[0]
    normal = np.cross(*axes)
    normal /= np.linalg.norm(normal)
    if normal[2] < 0:
        normal *= -1
    normal = .69 * normal + .31 * np.array([0, 0, 1.])
    normal /= np.linalg.norm(normal)
    across = axes[0] - normal * (axes[0] @ normal)
    across /= np.linalg.norm(across)
    up = np.cross(normal, across)
    up *= np.sign(up @ axes[1])
    circle = .028 * np.stack((across, up))
    local = (fitted - center) @ np.linalg.pinv(axes)
    footprint = (1 - sm(1.07, 1.70, np.linalg.norm(local, axis=1))) * (
        1 - sm(.012, .031, abs((fitted - center) @ normal)))
    delta += (local @ (circle - axes)) * footprint[:, None]
    rings = [.025, .40, .70, .77, .88, .95, 1.]
    relief = [.0016, .0035, .0025, .004, .0026, .0044, .0012]
    # Raised rim and centre stand off the weave by the same amount around
    # the whole piece, even when the mantle forms a fold behind it.
    disk = np.concatenate([center + r * (polar @ circle) + (.004 + d) * normal
                           for r, d in zip(rings, relief)])
    delta[brooch] = disk - original[brooch]
    # Use the same limiting bone set and precision as the serialized runtime garment.
    return p + np.linalg.solve(linear, delta[..., None])[..., 0]


def write_one(fit, output):
    tailor = Tailor(fit)
    parts = tailor.cut()
    sections = []
    count = 0
    faces = []
    for part in parts:
        sections.append(slice(count, count + len(part.p)))
        # Adult skin now spans the neck opening as one shaded surface. The
        # four former clavicle rows only supply fitting/animation landmarks.
        if part.name != "collarbone" or fit.role == "JesusChild":
            faces.append(part.triangles + count)
        count += len(part.p)
    p = np.concatenate([s.p for s in parts])
    t = np.concatenate(faces)
    pixels = [fit.screen(p, i) for i in range(3)]
    score = np.zeros((count, 3))
    score[:, 0] = 1
    for section, region in zip(parts, sections):
        name = section.name
        v = p[region]
        y = v[:, 1]
        if name in ("tailored layers", "turned hem", "neck facing"):
            # Angular weights belong to the underlying cloth, not the fine local fold normals.
            # The profile plate has an arm in front of the waist. Under that arm the two
            # adjacent, exposed sides of the front and rear patterns complete the fabric.
            cosine = np.cos(section.grain[:, 0] / 0.58 * np.pi)
            front = sm(-0.47, 0.47, cosine)
            profile = (1 - sm(0.17, 0.84, abs(cosine))) * (
                0.97 - 0.64 * sm(0.675, 0.728, y) * (1 - sm(0.786, 0.829, y))
            )
            # The profile's isolated garment scan ends at its shoulders.
            # Never project its last scanline across the upper collar.
            profile *= 1 - .98 * sm(.70, .796, y)
            score[region] = np.stack(
                (front * (1 - profile), (1 - front) * (1 - profile), profile), 1
            )
            for j in (0, 1):
                uv = pixels[j][region].copy()
                weight = (1 - sm(0.14, 0.70, abs(cosine))) * 0.10
                uv[:, 0] = 400 + (uv[:, 0] - 400) * (1 - weight)
                # Stay on the fabric side of the real sewn hem, with a full sampling margin.
                uv[:, 1] = np.minimum(uv[:, 1], 986 - (fit.hem + 0.021) * 944)
                if j == 0:
                    # Front plate has a bare neck inside the collar. Keep garment
                    # texels on their own side of the cut, also in a turned pose.
                    neckline = {"Mary": (224, 208, 211), "JesusChild": (225, 217, 219),
                                "JesusAdult": (210, 200, 196), "Joseph": (225, 214, 205),
                                "Teacher": (217, 204, 201)}[fit.role]
                    width = abs(uv[:, 0] - 400)
                    row = np.interp(width, [0, 38, 70, 115], [*neckline, neckline[2] - 5])
                    garment = np.maximum(uv[:, 1], row)
                    if name == "tailored layers":
                        if fit.role == "JesusChild":
                            near_rim = sm(.90, .986, np.repeat(np.linspace(0, 1, 124), 140))
                            garment = garment * (1 - near_rim) + uv[:, 1] * near_rim
                        else:
                            # The sewn neck now supplies all skin right up to this
                            # cut. Follow each photographed fabric opening through
                            # its low centre and higher sides. A flesh-coloured
                            # stripe on the tunic would give it a second neck.
                            cloth_edge = {
                                "JesusAdult": (231, 217, 207, 203, 198, 194, 190),
                                "Joseph": (237, 224, 219, 211, 199, 190, 186),
                                "Mary": (222, 222, 221, 218, 214, 202, 197),
                                "Teacher": (211, 211, 210, 208, 205, 202, 199),
                            }[fit.role]
                            edge_y = np.interp(width, [0, 9, 20, 35, 52, 72, 105], cloth_edge)
                            garment = np.maximum(uv[:, 1], edge_y)
                    uv[:, 1] = garment
                pixels[j][region] = uv
        elif name.startswith("sleeve"):
            ring = 52
            cent = v.reshape(-1, ring, 3).mean(1).repeat(ring, axis=0)
            delta = v - cent
            fraction = delta[:, 2] / np.maximum(0.012, np.linalg.norm(delta, axis=1))
            front = sm(-0.68, 0.68, fraction)
            profile = (1 - sm(0.15, 0.77, abs(fraction))) * 0.76
            score[region] = np.stack(
                (front * (1 - profile), (1 - front) * (1 - profile), profile), 1
            )
            # The profile arm hangs at a steeper angle than the front fitting pose.
            # Sample along the photographed elbow and wrist before wrapping the sleeve.
            side_id = name.split()[-1]
            joints = fit.joints["side"]["points"]
            opp = "L" if side_id == "R" else "R"
            pivots = np.array(
                [
                    (np.array(joints[k + side_id]) + joints[k + opp]) * 0.5
                    for k in ("shoulder", "elbow", "wrist")
                ]
            )
            lengths = np.linalg.norm(np.diff(pivots, axis=0), axis=1)
            hinge = lengths[0] / max(1, lengths.sum())
            travel = section.grain[:, 1]
            profile_uv = np.stack(
                [np.interp(travel, [0, hinge, 1], pivots[:, j]) for j in (0, 1)], 1
            )
            profile_uv[:, 0] += delta[:, 2] * 944 * 0.74
            pixels[2][region] = profile_uv
            for j in (0, 1):
                central = fit.screen(cent, j)
                pix = pixels[j][region]
                edge = (1 - sm(0.10, 0.76, abs(fraction)))[:, None]
                mapped = central + (pix - central) * (1 - 0.34 * edge)
                # The sleeve is sewn under the wrap. Inset this small
                # shoulder margin into the photographed shoulder cloth.
                inset = 1 - sm(0.0, 0.20, travel)
                mapped[:, 0] += (400 - mapped[:, 0]) * 0.13 * inset
                mapped[:, 1] -= 3.5 * inset
                pixels[j][region] = mapped
            cap = 1 - sm(0.0, 0.22, travel)
            score[region, 2] *= 1 - .82 * cap
            if fit.role == "JesusAdult":
                # His crimson mantle covers the trunk. Mixing the front mantle
                # with the ivory sleeve in another view creates a pink deltoid.
                # Follow the photographed turned edge as it passes over the
                # upper arm before opening onto its ivory under-sleeve.
                points = fit.joints["front"]["points"]
                a = np.array(points["shoulder" + side_id])
                b = np.array(points["elbow" + side_id])
                direction = (b - a) / np.linalg.norm(b - a)
                across = np.array([-direction[1], direction[0]])
                distance = np.interp(travel, [-.10, .035, .092, .15, .22, .40],
                                     [.02, .055, .11, .21, .43, .75])
                center = a + distance[:, None] * (b - a)
                fabric = center + (9 * np.cos(section.grain[:, 0] * 6.28))[:, None] * across
                mix = 1 - sm(.24, .41, travel)
                pixels[0][region] = pixels[0][region] * (1 - mix[:, None]) + fabric * mix[:, None]
                score[region] *= 1 - mix[:, None]
                score[region, 0] += mix
        elif name.startswith("leg and foot") and fit.role in ("JesusChild", "Joseph"):
            side = name.split()[-1]
            j = 0 if side == "R" else 1
            edge = fit.views[0].row(fit.views[0].leg_edges[j], y)
            pix = pixels[0][region]
            # Center the scan on the bare shin, clear of the robe and sandal.
            pix[:, 0] = np.clip(pix[:, 0], edge[:, 0] * .84 + edge[:, 1] * .16,
                                edge[:, 0] * .16 + edge[:, 1] * .84)
            pix[:, 1] = np.clip(pix[:, 1], 986 - (fit.hem - .018) * 944, 986 - .108 * 944)
            pixels[0][region] = pix
        elif name == "collarbone":
            # A band of skin below the jaw, sampled clear of hair and robe.
            skin_row = {"JesusAdult": (190, 180), "Joseph": (205, 194),
                        "Mary": (211, 188), "Teacher": (194, 177),
                        "JesusChild": (212, 191)}[fit.role]
            amount = np.repeat(np.linspace(0, 1, 4), len(v) // 4)
            pixels[0][region, 0] = 400 - 944 * np.clip(v[:, 0] * .51, -.018, .018)
            pixels[0][region, 1] = skin_row[0] + amount * (skin_row[1] - skin_row[0])
            score[region] = [1, 0, 0]
        elif name == "woven head covering":
            # Unroll the rear textile across the entire hood. The central area of the
            # rear plate contains only the fabric, including its woven surface detail.
            photo_y = np.clip(y, 0.759, 0.982)
            edges = fit.views[1].row(fit.views[1].edges, photo_y)
            u = section.grain[:, 0]
            pixels[1][region, 0] = edges[:, 0] + (0.11 + 0.78 * u) * (
                edges[:, 1] - edges[:, 0]
            )
            pixels[1][region, 1] = 986 - photo_y * 944
            score[region] = [0, 1, 0]
        elif name == "veil border":
            score[region] = [0, 1, 0]
        elif name.startswith("bronze"):
            score[region] = [1, 0, 0]
    score /= np.maximum(1e-8, score.sum(1, keepdims=True))
    uvs = [fit.atlas_uv(pixels[i], i) for i in range(3)]
    for section, region in zip(parts, sections):
        if section.name in (
            "tailored layers",
            "turned hem",
            "neck facing",
            "woven head covering",
            "veil selvedge",
        ):
            uvs[2][region] = fit.atlas_uv(pixels[2][region], 3)
    w = np.concatenate([s.weights for s in parts])
    indices = np.argsort(w, axis=1)[:, -4:][:, ::-1]
    values = np.take_along_axis(w, indices, axis=1)
    values /= np.maximum(1e-9, values.sum(1)[:, None])
    bound = np.concatenate(
        [s.fixed if s.fixed is not None else tailor.bind(s.p, s.weights) for s in parts]
    )
    if fit.role == "JesusAdult":
        brooch = next(region for part, region in zip(parts, sections) if part.name == "bronze disk")
        bound = fit_adult_mantle(fit, tailor.names, bound, indices, values, brooch)
    if fit.role in ("Mary", "Teacher"):
        # The hood's lining follows the skull. Blend into the old cut below the
        # nape, where the veil already drapes around the moving upper arms.
        eye = np.array([fit.head["eye"][coord] for coord in ("x", "y", "z")])
        pivot = eye - [0, 0, .047]
        if fit.role == "Mary":
            scale, drop = [.890, .814, .891], .012
        else:
            scale, drop = [.869, .788, .856], .015
        for part, region in zip(parts, sections):
            if part.name in ("woven head covering", "veil border"):
                hood = bound[region]
                amount = sm(-.22, -.082, hood[:, 1] - eye[1])[:, None]
                target = pivot + (hood - pivot) * scale - [0, drop, 0]
                bound[region] += amount * (target - hood)
    grain = np.concatenate([s.grain for s in parts])
    kind = np.concatenate([s.kind for s in parts])
    if fit.role != "JesusChild":
        # The former bare bib is now the neckline of a garment, with the same
        # woven lighting response as the rest of that material.
        kind[sections[0], 0] = 0
    if fit.role in ("Mary", "Teacher"):
        from press_headcloth import press_whole
        press_whole(bound, np.isclose(kind[:,2], .24), np.isclose(kind[:,2], .45))
    flow = np.concatenate([s.flutter for s in parts])
    knee = np.zeros((count, 2))
    for part, region in zip(parts, sections):
        if part.name not in ("tailored layers", "turned hem"):
            continue
        x, y, z = part.p.T
        co = np.cos(part.grain[:, 0] / 0.58 * np.pi)
        front = sm(-0.12, 0.82, co)
        influence = (1 - sm(0.34, 0.53, y)) * front
        right = sm(-0.055, 0.055, x)
        knee[region] = np.stack(((1 - right) * influence, right * influence), 1)
    dtype = np.dtype(
        [
            ("p", "<f4", 3),
            ("grain", "<f4", 2),
            ("views", "<f4", 6),
            ("viewWeights", "<f4", 3),
            ("kind", "<f4", 4),
            ("flow", "<f4", 2),
            ("knee", "<f4", 2),
            ("ids", "<i4", 4),
            ("weights", "<f4", 4),
        ]
    )
    v = np.zeros(count, dtype)
    v["p"] = bound
    v["grain"] = grain
    v["views"] = np.column_stack(uvs)
    v["viewWeights"] = score
    v["kind"] = kind
    v["flow"] = flow
    v["knee"] = knee
    v["ids"] = indices
    v["weights"] = values
    if fit.role != "JesusChild":
        # Sew a short inward-facing return to the actual neckline. It shares
        # the outer edge, pigment, grain and weights with the visible cloth;
        # the portrait terminates under that return even as the head turns.
        contact = next(region for part, region in zip(parts, sections) if part.name == "collarbone")
        cols = (contact.stop - contact.start) // 4
        ring = np.arange(sections[0].stop - cols, sections[0].stop, dtype="<i4")
        inside = np.arange(contact.start, contact.start + cols)
        v[inside] = v[ring]
        direction = v["p"][ring] - v["p"][ring].mean(0)
        direction[:, 1] = 0
        direction /= np.maximum(1e-8, np.linalg.norm(direction, axis=1, keepdims=True))
        v["p"][inside] -= direction * .010 + [0, .005, 0]
        next_outer, next_inner = np.roll(ring, -1), np.roll(inside, -1)
        facing = np.column_stack((ring, next_outer, inside, next_outer, next_inner, inside)).reshape(-1, 3)
        t = np.concatenate((t, facing))
    if (
        not np.isfinite(bound).all()
        or not np.isfinite(score).all()
        or np.max(abs(values.sum(1) - 1)) > 0.0001
    ):
        raise ValueError(fit.role)
    if (
        t.ndim != 2
        or t.shape[1] != 3
        or len(t) < count
        or t.min() < 0
        or t.max() >= count
    ):
        raise ValueError(f"Incorrect fitted skin topology for {fit.role}")

    def putint(f, n):
        f.write(struct.pack("<i", n))

    with (output / (fit.role + ".figure")).open("wb") as f:
        f.write(b"GFS3" if fit.role == "JesusChild" else b"GFS4")
        side_eyes = fit.joints["side"]["points"]
        f.write(
            struct.pack(
                "<4f",
                fit.h,
                fit.necky,
                fit.head["eye"]["y"] / fit.h,
                (side_eyes["eyeL"][0] + side_eyes["eyeR"][0]) * 0.5,
            )
        )
        putint(f, len(tailor.names))
        for name in tailor.names:
            data = name.encode()
            putint(f, len(data))
            f.write(data)
        putint(f, len(v))
        putint(f, t.size)
        f.write(v.tobytes())
        f.write(t.astype("<i4").tobytes())
        if fit.role != "JesusChild":
            putint(f, len(ring))
            f.write(ring.tobytes())
            distances = neck_distances(fit).astype("<f4")
            putint(f, len(distances))
            f.write(distances.tobytes())
    fit.atlas(output / (fit.role + "-figure.jpg"))
    print(
        fit.role,
        len(p),
        len(t),
        "height",
        round(fit.h, 3),
        "hem",
        round(fit.hem, 3),
        "body depth",
        np.round(np.ptp(p, axis=0), 3),
        flush=True,
    )


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("inputs", type=Path)
    ap.add_argument("output", type=Path)
    ap.add_argument("roles", nargs="*")
    args = ap.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    for role in args.roles or ROLES:
        write_one(Fitting(args.inputs, role), args.output)
